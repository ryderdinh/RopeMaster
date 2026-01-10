using UnityEngine;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Obi;

/// <summary>
/// ✅ ROPE LEVEL MANAGER - Quản lý level, spawn ropes, pegs, slots
/// Tối ưu cho mobile: object pooling, async loading
/// </summary>
public class RopeLevelManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ObiSolver obiSolver;
    [SerializeField] private RopeGridSystem gridSystem;
    [SerializeField] private RopeBlueprintLoader blueprintLoader;
    [SerializeField] private RopeCollisionHandler collisionHandler;
    [SerializeField] private Transform ropeGroupParent;
    
    [Header("Prefabs")]
    [SerializeField] private GameObject ropeGroupPrefab;
    [SerializeField] private GameObject slotPrefab;
    [Tooltip("Pegs are now inside RopeGroup prefab, not spawned separately")]
    
    [Header("Level Settings")]
    [SerializeField] private int currentLevelIndex;
    [SerializeField] private float ropeStretching = 1.1f;
    
    [Header("Spawn Settings")]
    [SerializeField] private float spawnDelay = 0.1f;
    [SerializeField] private bool asyncSpawn = true;
    
    // Current level data
    private List<RopeGroupItem> _activeRopeGroups = new List<RopeGroupItem>();
    private List<RopeTangledPeg> _activePegs = new List<RopeTangledPeg>();
    private List<RopeTangledPegSlot> _activeSlots = new List<RopeTangledPegSlot>();
    
    // Level data storage
    private RopeLevelData _currentLevelData;
    
    // Properties
    public List<RopeGroupItem> ActiveRopeGroups => _activeRopeGroups;
    public int CurrentLevel => currentLevelIndex;
    public bool IsLevelLoaded { get; private set; }
    
    private void Awake()
    {
        // Validate references
        if (obiSolver == null) obiSolver = FindObjectOfType<ObiSolver>();
        if (gridSystem == null) gridSystem = FindObjectOfType<RopeGridSystem>();
        if (blueprintLoader == null) blueprintLoader = FindObjectOfType<RopeBlueprintLoader>();
        if (collisionHandler == null) collisionHandler = FindObjectOfType<RopeCollisionHandler>();
        
        if (ropeGroupParent == null)
        {
            ropeGroupParent = new GameObject("RopeGroups").transform;
            ropeGroupParent.SetParent(transform);
        }
    }
    
    /// <summary>
    /// ✅ LOAD LEVEL FROM DATA
    /// </summary>
    public async UniTask LoadLevel(RopeLevelData levelData)
    {
        if (levelData == null)
        {
            Debug.LogError("[LevelManager] Level data is null!");
            return;
        }
        
        Debug.Log($"[LevelManager] Loading level: {levelData.levelName}");
        
        // Clear previous level
        await ClearLevel();
        
        _currentLevelData = levelData;
        IsLevelLoaded = false;
        
        // Setup grid
        if (gridSystem != null)
        {
            // Grid system đã được setup trong inspector
            gridSystem.ClearGrid();
        }
        
        // Spawn slots
        await SpawnSlots(levelData);
        
        // Spawn rope groups
        if (asyncSpawn)
        {
            await SpawnRopeGroupsAsync(levelData);
        }
        else
        {
            SpawnRopeGroupsImmediate(levelData);
        }
        
        // Start collision checking
        if (collisionHandler != null)
        {
            collisionHandler.CheckRopeCollision(true);
        }
        
        IsLevelLoaded = true;
        Debug.Log($"[LevelManager] Level loaded: {_activeRopeGroups.Count} rope groups, {_activePegs.Count} pegs");
    }
    
    /// <summary>
    /// ✅ SPAWN SLOTS
    /// </summary>
    private async UniTask SpawnSlots(RopeLevelData levelData)
    {
        if (slotPrefab == null || levelData.slotPositions == null) return;
        
        foreach (var slotData in levelData.slotPositions)
        {
            GameObject slotObj = Instantiate(slotPrefab, slotData.position, Quaternion.identity, transform);
            slotObj.name = $"Slot_{slotData.x}_{slotData.y}";
            
            var slot = slotObj.GetComponent<RopeTangledPegSlot>();
            if (slot != null)
            {
                _activeSlots.Add(slot);
            }
            
            if (asyncSpawn)
            {
                await UniTask.Yield();
            }
        }
        
        Debug.Log($"[LevelManager] Spawned {_activeSlots.Count} slots");
    }
    
    /// <summary>
    /// ✅ SPAWN ROPE GROUPS ASYNC (tối ưu mobile)
    /// </summary>
    private async UniTask SpawnRopeGroupsAsync(RopeLevelData levelData)
    {
        if (levelData.ropeElements == null) return;
        
        for (int i = 0; i < levelData.ropeElements.Count; i++)
        {
            var ropeData = levelData.ropeElements[i];
            
            // Spawn rope group
            RopeGroupItem ropeGroup = await SpawnRopeGroup(ropeData, i);
            if (ropeGroup != null)
            {
                _activeRopeGroups.Add(ropeGroup);
            }
            
            // Delay để tránh spike frame
            if (spawnDelay > 0)
            {
                await UniTask.Delay((int)(spawnDelay * 1000));
            }
            else
            {
                await UniTask.Yield();
            }
        }
    }
    
    /// <summary>
    /// ✅ SPAWN ROPE GROUPS IMMEDIATE
    /// </summary>
    private void SpawnRopeGroupsImmediate(RopeLevelData levelData)
    {
        if (levelData.ropeElements == null) return;
        
        for (int i = 0; i < levelData.ropeElements.Count; i++)
        {
            var ropeData = levelData.ropeElements[i];
            
            var ropeGroup = SpawnRopeGroup(ropeData, i).GetAwaiter().GetResult();
            if (ropeGroup != null)
            {
                _activeRopeGroups.Add(ropeGroup);
            }
        }
    }
    
    /// <summary>
    /// ✅ SPAWN SINGLE ROPE GROUP
    /// </summary>
    private async UniTask<RopeGroupItem> SpawnRopeGroup(RopeElementData ropeData, int groupIndex)
    {
        if (ropeGroupPrefab == null)
        {
            Debug.LogError("[LevelManager] RopeGroupPrefab is null!");
            return null;
        }
        
        // Instantiate rope group
        GameObject groupObj = Instantiate(ropeGroupPrefab, ropeGroupParent);
        groupObj.name = $"RopeGroup_{groupIndex}";
        
        var ropeGroup = groupObj.GetComponent<RopeGroupItem>();
        if (ropeGroup == null)
        {
            Debug.LogError($"[LevelManager] RopeGroupItem component not found on prefab!");
            Destroy(groupObj);
            return null;
        }
        
        // Initialize rope group from data
        ropeGroup.InitFromRopeElementData(ropeData, groupIndex);
        
        // Collect pegs
        if (ropeGroup.Climber1 != null) _activePegs.Add(ropeGroup.Climber1);
        if (ropeGroup.Climber2 != null) _activePegs.Add(ropeGroup.Climber2);
        if (ropeGroup.Climber3 != null) _activePegs.Add(ropeGroup.Climber3);
        
        await UniTask.Yield();
        
        return ropeGroup;
    }
    
    /// <summary>
    /// ✅ CLEAR LEVEL
    /// </summary>
    public async UniTask ClearLevel()
    {
        Debug.Log("[LevelManager] Clearing level...");
        
        // Destroy rope groups
        foreach (var ropeGroup in _activeRopeGroups)
        {
            if (ropeGroup != null)
            {
                Destroy(ropeGroup.gameObject);
            }
        }
        _activeRopeGroups.Clear();
        
        // Clear pegs
        _activePegs.Clear();
        
        // Destroy slots
        foreach (var slot in _activeSlots)
        {
            if (slot != null)
            {
                Destroy(slot.gameObject);
            }
        }
        _activeSlots.Clear();
        
        // Clear grid
        if (gridSystem != null)
        {
            gridSystem.ClearGrid();
        }
        
        // Clear blueprint cache
        if (blueprintLoader != null)
        {
            blueprintLoader.ClearCache();
        }
        
        IsLevelLoaded = false;
        
        await UniTask.Yield();
        
        // Force GC (chỉ khi cần thiết)
        System.GC.Collect();
    }
    
    /// <summary>
    /// ✅ CREATE SIMPLE LEVEL (for testing)
    /// </summary>
    public RopeLevelData CreateSimpleLevel()
    {
        RopeLevelData levelData = new RopeLevelData
        {
            levelName = "Test Level",
            levelIndex = 0,
            gridWidth = 10,
            gridHeight = 10
        };
        
        // Create slots
        levelData.slotPositions = new List<SlotPositionData>
        {
            new SlotPositionData { x = 0, y = 0, position = new Vector3(0, 0, 0) },
            new SlotPositionData { x = 5, y = 0, position = new Vector3(5, 0, 0) },
            new SlotPositionData { x = 0, y = 5, position = new Vector3(0, 0, 5) },
            new SlotPositionData { x = 5, y = 5, position = new Vector3(5, 0, 5) }
        };
        
        // Create simple rope group
        levelData.ropeElements = new List<RopeElementData>
        {
            new RopeElementData
            {
                isThreeClimber = false,
                materialType = 0,
                climberXCoord = 1,
                climberYCoord = 1,
                flagXCoord = 4,
                flagYCoord = 4,
                g1Uid = 11,
                g2Uid = 44,
                fixed1 = false,
                fixed2 = false,
                cType1 = 0,
                cType2 = 0
            }
        };
        
        return levelData;
    }
    
    /// <summary>
    /// ✅ CHECK WIN CONDITION
    /// </summary>
    public bool CheckWinCondition()
    {
        if (collisionHandler == null) return false;
        
        // Check if all ropes are untangled
        bool allUntangled = true;
        foreach (var ropeGroup in _activeRopeGroups)
        {
            if (ropeGroup == null || ropeGroup.IsEliminate) continue;
            
            if (ropeGroup.IsGroupColliding())
            {
                allUntangled = false;
                break;
            }
        }
        
        return allUntangled && collisionHandler.IsUntangled;
    }
    
    /// <summary>
    /// ✅ RELOAD CURRENT LEVEL
    /// </summary>
    public async UniTask ReloadLevel()
    {
        if (_currentLevelData != null)
        {
            await LoadLevel(_currentLevelData);
        }
    }
    
    /// <summary>
    /// ✅ NEXT LEVEL
    /// </summary>
    public async UniTask LoadNextLevel()
    {
        currentLevelIndex++;
        // Load level data from file/resources
        // await LoadLevel(nextLevelData);
    }
}

/// <summary>
/// ✅ LEVEL DATA
/// </summary>
[System.Serializable]
public class RopeLevelData
{
    public string levelName;
    public int levelIndex;
    public int gridWidth;
    public int gridHeight;
    public List<RopeElementData> ropeElements;
    public List<SlotPositionData> slotPositions;
}

/// <summary>
/// ✅ SLOT POSITION DATA
/// </summary>
[System.Serializable]
public class SlotPositionData
{
    public int x;
    public int y;
    public Vector3 position;
}

