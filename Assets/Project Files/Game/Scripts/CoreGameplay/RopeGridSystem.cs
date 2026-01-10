using UnityEngine;
using System.Collections.Generic;
using Obi;
using Sirenix.OdinInspector;

/// <summary>
/// Grid System - quản lý vị trí pegs trên lưới
/// Mỗi cell có thể chứa 1 peg hoặc slot
/// </summary>
public class RopeGridSystem : MonoBehaviour
{
    [Header("Grid Configuration")]
    [SerializeField] private int gridWidth = 10;
    [SerializeField] private int gridHeight = 10;
    [SerializeField] private float cellSize = 1f;
    [SerializeField] private Vector3 gridOrigin = Vector3.zero;
    
    [Header("Slot Prefab")]
    [Tooltip("Prefab để spawn tại mỗi grid cell (RopeTangledPegSlot)")]
    [SerializeField] private GameObject slotPrefab;
    [SerializeField] private bool autoSpawnSlots;
    [SerializeField] private Transform slotsParent;
    
    [Header("Test Rope Group")]
    [Tooltip("RopeGroup prefab để test spawn (1 dây: Peg1↔Peg2)")]
    [SerializeField] private GameObject testRopeGroupPrefab;
    [SerializeField] private Transform ropeGroupParent;
    [Tooltip("Test spawn tại grid positions")]
    [SerializeField] private Vector2Int testPeg1Pos = new Vector2Int(1, 1);
    [SerializeField] private Vector2Int testPeg2Pos = new Vector2Int(3, 1);
    
    [Header("Visual")]
    [SerializeField] private bool showGrid = true;
    [SerializeField] private Color gridColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
    
    // Grid data
    private Dictionary<int, GridCell> gridCells = new Dictionary<int, GridCell>();
    private Dictionary<int, Vector3> uidToWorldPosition = new Dictionary<int, Vector3>();
    private List<GameObject> spawnedSlots = new List<GameObject>();
    
    private void Awake()
    {
        InitializeGrid();
        
        // ✅ Auto spawn slots nếu enabled
        if (autoSpawnSlots && slotPrefab != null)
        {
            SpawnAllSlots();
        }
    }
    
    /// <summary>
    /// Khởi tạo grid
    /// </summary>
    private void InitializeGrid()
    {
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                int uid = GetUID(x, y);
                Vector3 worldPos = GridToWorld(x, y);
                
                gridCells[uid] = new GridCell
                {
                    x = x,
                    y = y,
                    uid = uid,
                    worldPosition = worldPos,
                    isOccupied = false,
                    occupant = null,
                    slotObject = null
                };
                
                uidToWorldPosition[uid] = worldPos;
            }
        }
        
        Debug.Log($"[GridSystem] Initialized {gridWidth}x{gridHeight} grid with {gridCells.Count} cells");
    }
    
    /// <summary>
    /// ✅ CONVERT GRID COORD TO UID
    /// </summary>
    public int GetUID(int x, int y)
    {
        return y * gridWidth + x;
    }
    
    /// <summary>
    /// ✅ CONVERT UID TO GRID COORD
    /// </summary>
    public Vector2Int GetGridCoord(int uid)
    {
        int y = uid / gridWidth;
        int x = uid % gridWidth;
        return new Vector2Int(x, y);
    }
    
    /// <summary>
    /// ✅ CONVERT GRID COORD TO WORLD POSITION
    /// </summary>
    public Vector3 GridToWorld(int x, int y)
    {
        return gridOrigin + new Vector3(x * cellSize, 0, y * cellSize);
    }
    
    /// <summary>
    /// ✅ CONVERT WORLD POSITION TO GRID COORD
    /// </summary>
    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        Vector3 localPos = worldPos - gridOrigin;
        int x = Mathf.RoundToInt(localPos.x / cellSize);
        int y = Mathf.RoundToInt(localPos.z / cellSize);
        
        x = Mathf.Clamp(x, 0, gridWidth - 1);
        y = Mathf.Clamp(y, 0, gridHeight - 1);
        
        return new Vector2Int(x, y);
    }
    
    /// <summary>
    /// ✅ GET WORLD POSITION FROM UID
    /// </summary>
    public Vector3 GetWorldPosition(int uid)
    {
        if (uidToWorldPosition.ContainsKey(uid))
        {
            return uidToWorldPosition[uid];
        }
        
        Debug.LogWarning($"[GridSystem] UID {uid} not found");
        return Vector3.zero;
    }
    
    /// <summary>
    /// ✅ OCCUPY CELL
    /// </summary>
    public bool OccupyCell(int x, int y, GameObject occupant)
    {
        int uid = GetUID(x, y);
        
        if (!gridCells.ContainsKey(uid))
        {
            Debug.LogWarning($"[GridSystem] Cell ({x}, {y}) does not exist");
            return false;
        }
        
        if (gridCells[uid].isOccupied)
        {
            Debug.LogWarning($"[GridSystem] Cell ({x}, {y}) is already occupied");
            return false;
        }
        
        gridCells[uid].isOccupied = true;
        gridCells[uid].occupant = occupant;
        
        return true;
    }
    
    /// <summary>
    /// ✅ FREE CELL
    /// </summary>
    public void FreeCell(int x, int y)
    {
        int uid = GetUID(x, y);
        
        if (gridCells.ContainsKey(uid))
        {
            gridCells[uid].isOccupied = false;
            gridCells[uid].occupant = null;
        }
    }
    
    /// <summary>
    /// ✅ CHECK IF CELL IS OCCUPIED
    /// </summary>
    public bool IsCellOccupied(int x, int y)
    {
        int uid = GetUID(x, y);
        
        if (gridCells.ContainsKey(uid))
        {
            return gridCells[uid].isOccupied;
        }
        
        return false;
    }
    
    /// <summary>
    /// ✅ GET NEAREST EMPTY CELL
    /// </summary>
    public Vector2Int GetNearestEmptyCell(Vector3 worldPos)
    {
        Vector2Int startCell = WorldToGrid(worldPos);
        
        // Spiral search for empty cell
        for (int radius = 0; radius <= Mathf.Max(gridWidth, gridHeight); radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius)
                        continue;
                    
                    int x = startCell.x + dx;
                    int y = startCell.y + dy;
                    
                    if (x < 0 || x >= gridWidth || y < 0 || y >= gridHeight)
                        continue;
                    
                    if (!IsCellOccupied(x, y))
                    {
                        return new Vector2Int(x, y);
                    }
                }
            }
        }
        
        return startCell;
    }
    
    /// <summary>
    /// ✅ CLEAR GRID
    /// </summary>
    public void ClearGrid()
    {
        foreach (var cell in gridCells.Values)
        {
            cell.isOccupied = false;
            cell.occupant = null;
        }
    }
    
    // ================= SLOT SPAWNING =================
    
    /// <summary>
    /// ✅ SPAWN ALL SLOTS - Tạo slot prefab tại mỗi grid cell
    /// </summary>
    public void SpawnAllSlots()
    {
        if (slotPrefab == null)
        {
            Debug.LogWarning("[GridSystem] Slot prefab is null! Cannot spawn slots.");
            return;
        }
        
        // Clear existing slots
        ClearAllSlots();
        
        Transform parent = slotsParent != null ? slotsParent : transform;
        
        // ✅ Rotation 90° quanh X để slot nằm ngang trên sàn
        Quaternion slotRotation = Quaternion.Euler(90f, 0f, 0f);
        
        foreach (var cell in gridCells.Values)
        {
            GameObject slotObj = Instantiate(slotPrefab, cell.worldPosition, slotRotation, parent);
            slotObj.name = $"Slot_{cell.x}_{cell.y}";
            
            // Link slot to cell
            cell.slotObject = slotObj;
            spawnedSlots.Add(slotObj);
            
            // Setup slot component nếu có
            var slotComponent = slotObj.GetComponent<RopeTangledPegSlot>();
            if (slotComponent != null)
            {
                slotComponent.SetGridPosition(cell.x, cell.y);
            }
        }
        
        Debug.Log($"[GridSystem] Spawned {spawnedSlots.Count} slot prefabs (rotated 90° on X-axis)");
    }
    
    /// <summary>
    /// ✅ SPAWN SLOT AT SPECIFIC POSITION
    /// </summary>
    public GameObject SpawnSlotAt(int x, int y)
    {
        if (slotPrefab == null)
        {
            Debug.LogWarning("[GridSystem] Slot prefab is null!");
            return null;
        }
        
        int uid = GetUID(x, y);
        if (!gridCells.ContainsKey(uid))
        {
            Debug.LogWarning($"[GridSystem] Cell ({x}, {y}) does not exist");
            return null;
        }
        
        var cell = gridCells[uid];
        
        // Nếu đã có slot, return existing
        if (cell.slotObject != null)
        {
            return cell.slotObject;
        }
        
        Transform parent = slotsParent != null ? slotsParent : transform;
        
        // ✅ Rotation 90° quanh X để slot nằm ngang trên sàn
        Quaternion slotRotation = Quaternion.Euler(90f, 0f, 0f);
        
        GameObject slotObj = Instantiate(slotPrefab, cell.worldPosition, slotRotation, parent);
        slotObj.name = $"Slot_{x}_{y}";
        
        cell.slotObject = slotObj;
        spawnedSlots.Add(slotObj);
        
        var slotComponent = slotObj.GetComponent<RopeTangledPegSlot>();
        if (slotComponent != null)
        {
            slotComponent.SetGridPosition(x, y);
        }
        
        return slotObj;
    }
    
    /// <summary>
    /// ✅ CLEAR ALL SPAWNED SLOTS
    /// </summary>
    public void ClearAllSlots()
    {
        foreach (var slotObj in spawnedSlots)
        {
            if (slotObj != null)
            {
                Destroy(slotObj);
            }
        }
        
        spawnedSlots.Clear();
        
        // Clear slot references in cells
        foreach (var cell in gridCells.Values)
        {
            cell.slotObject = null;
        }
        
        Debug.Log("[GridSystem] Cleared all spawned slots");
    }
    
    /// <summary>
    /// ✅ GET SLOT AT POSITION
    /// </summary>
    public GameObject GetSlotAt(int x, int y)
    {
        int uid = GetUID(x, y);
        if (gridCells.ContainsKey(uid))
        {
            return gridCells[uid].slotObject;
        }
        return null;
    }
    
    // ================= TEST ROPE GROUP SPAWNING =================
    
    /// <summary>
    /// ✅ SPAWN TEST ROPE GROUP - Để test xem đã spawn được rope group chưa
    /// </summary>
    [Button("Test Spawn Rope Group (1 dây)")]
    public void TestSpawnRopeGroup()
    {
        if (testRopeGroupPrefab == null)
        {
            Debug.LogError("[GridSystem] Test Rope Group Prefab is null! Assign prefab trong Inspector.");
            return;
        }
        
        Debug.Log("[GridSystem] ========== TEST SPAWN ROPE GROUP ==========");
        
        // Get world positions
        Vector3 peg1WorldPos = GridToWorld(testPeg1Pos.x, testPeg1Pos.y);
        Vector3 peg2WorldPos = GridToWorld(testPeg2Pos.x, testPeg2Pos.y);
        
        Debug.Log($"[GridSystem] Peg1 Grid({testPeg1Pos.x},{testPeg1Pos.y}) → World: {peg1WorldPos}");
        Debug.Log($"[GridSystem] Peg2 Grid({testPeg2Pos.x},{testPeg2Pos.y}) → World: {peg2WorldPos}");
        
        // Calculate center position
        Vector3 centerPos = (peg1WorldPos + peg2WorldPos) / 2f;
        
        // Spawn rope group
        Transform parent = ropeGroupParent != null ? ropeGroupParent : transform;
        GameObject ropeGroupObj = Instantiate(testRopeGroupPrefab, centerPos, Quaternion.identity, parent);
        ropeGroupObj.name = "TestRopeGroup_1Rope";
        
        Debug.Log($"[GridSystem] Spawned: {ropeGroupObj.name} at {centerPos}");
        
        // Get RopeGroupItem component
        RopeGroupItem ropeGroup = ropeGroupObj.GetComponent<RopeGroupItem>();
        if (ropeGroup == null)
        {
            Debug.LogError("[GridSystem] RopeGroupItem component not found!");
            return;
        }
        
        // ✅ TẮT Rope2 và Peg3 cho 1 rope mode
        if (ropeGroup.Rope2 != null)
        {
            ropeGroup.Rope2.gameObject.SetActive(false);
            Debug.Log("[GridSystem] Rope2 disabled (1 rope mode)");
        }
        
        if (ropeGroup.Climber3 != null)
        {
            ropeGroup.Climber3.gameObject.SetActive(false);
            Debug.Log("[GridSystem] Peg3 disabled (1 rope mode)");
        }
        
        // Position pegs tại grid cells
        if (ropeGroup.Climber1 != null)
        {
            ropeGroup.Climber1.transform.position = peg1WorldPos;
            Debug.Log($"[GridSystem] Peg1 positioned at {peg1WorldPos}");
        }
        
        if (ropeGroup.Climber2 != null)
        {
            ropeGroup.Climber2.transform.position = peg2WorldPos;
            Debug.Log($"[GridSystem] Peg2 positioned at {peg2WorldPos}");
        }
        
        // ✅ CREATE BLUEPRINT CHO ROPE 1
        StartCoroutine(CreateBlueprintForRope1(ropeGroup, peg1WorldPos, peg2WorldPos));
        
        // Occupy cells
        OccupyCell(testPeg1Pos.x, testPeg1Pos.y, ropeGroup.Climber1.gameObject);
        OccupyCell(testPeg2Pos.x, testPeg2Pos.y, ropeGroup.Climber2.gameObject);
        
        Debug.Log("[GridSystem] ========== TEST SPAWN COMPLETE ==========");
        Debug.Log($"[GridSystem] Success! Check Hierarchy: {ropeGroupObj.name}");
        Debug.Log($"[GridSystem] RopeCount: {ropeGroup.RopeCount}");
        Debug.Log($"[GridSystem] Pegs: Peg1={ropeGroup.Climber1 != null}, Peg2={ropeGroup.Climber2 != null}, Peg3={ropeGroup.Climber3 != null}");
    }
    
    /// <summary>
    /// ✅ CREATE BLUEPRINT FOR ROPE 1
    /// </summary>
    private System.Collections.IEnumerator CreateBlueprintForRope1(RopeGroupItem ropeGroup, Vector3 startPos, Vector3 endPos)
    {
        yield return null; // Wait 1 frame
        
        if (ropeGroup.Rope1 == null)
        {
            Debug.LogError("[GridSystem] Rope1 is null!");
            yield break;
        }
        
        Debug.Log("[GridSystem] ========== CREATING BLUEPRINT ==========");
        
        // ✅ Create blueprint với settings tối ưu
        ObiRopeBlueprint blueprint = ScriptableObject.CreateInstance<ObiRopeBlueprint>();
        blueprint.path.Clear();
        blueprint.pooledParticles = 100;
        blueprint.resolution = 1.0f; // ✅ Tăng lên để có nhiều particles hơn
        blueprint.thickness = 0.15f;
        
        // ✅ Build rope path với 2 control points (start → end)
        int filter = ObiUtils.MakeFilter(ObiUtils.CollideWithEverything, 0);
        
        // Transform to local space
        Vector3 startLs = ropeGroup.transform.InverseTransformPoint(startPos);
        Vector3 endLs = ropeGroup.transform.InverseTransformPoint(endPos);
        float distance = Vector3.Distance(startLs, endLs);
        Vector3 tangent = (endLs - startLs).normalized * (distance * 0.1f); // Scale tangent with distance
        
        Debug.Log($"[GridSystem] Start Local: {startLs}, End Local: {endLs}, Distance: {distance:F2}");
        
        // Add control points với mass cao hơn để stable hơn
        blueprint.path.AddControlPoint(
            position: startLs,
            inTangentVector: -tangent,
            outTangentVector: tangent,
            normal: Vector3.up,
            mass: 0.2f, // ✅ Tăng mass
            rotationalMass: 0.2f,
            thickness: 1f,
            filter: filter,
            color: Color.red,
            name: "start"
        );
        
        blueprint.path.AddControlPoint(
            position: endLs,
            inTangentVector: -tangent,
            outTangentVector: tangent,
            normal: Vector3.up,
            mass: 0.2f, // ✅ Tăng mass
            rotationalMass: 0.2f,
            thickness: 1f, // ✅ Match start thickness
            filter: filter,
            color: Color.red,
            name: "end"
        );
        
        blueprint.path.FlushEvents();
        
        Debug.Log($"[GridSystem] Path created: {blueprint.path.ControlPointCount} control points");
        
        // ✅ GENERATE blueprint (tạo particles) - wait for completion
        yield return StartCoroutine(blueprint.Generate());
        
        Debug.Log($"[GridSystem] Blueprint generated: {blueprint.particleCount} particles");
        
        // ✅ CREATE PARTICLE GROUPS cho start và end
        CreateParticleGroups(blueprint);
        
        // ✅ Set blueprint to rope
        ropeGroup.Rope1.ropeBlueprint = blueprint;
        
        Debug.Log($"[GridSystem] Blueprint assigned to Rope1");
        Debug.Log($"[GridSystem] Rope1 restLength: {ropeGroup.Rope1.restLength}");
        
        // ✅ Wait for rope to load blueprint
        yield return null;
        yield return null;
        
        // ✅ Setup attachments với particle groups
        SetupRopeAttachments(ropeGroup);
        
        Debug.Log("[GridSystem] ========== BLUEPRINT COMPLETE ==========");
    }
    
    /// <summary>
    /// ✅ CREATE PARTICLE GROUPS cho start và end points
    /// </summary>
    private void CreateParticleGroups(ObiRopeBlueprint blueprint)
    {
        if (blueprint.particleCount == 0)
        {
            Debug.LogWarning("[GridSystem] No particles generated!");
            return;
        }
        
        Debug.Log($"[GridSystem] Creating particle groups for {blueprint.particleCount} particles");
        
        // ✅ Clear existing groups
        blueprint.groups.Clear();
        
        // ✅ Xác định số particles cho mỗi group
        // Nếu quá ít particles, chia đều cho 2 groups
        int particlesPerGroup = Mathf.Max(1, Mathf.Min(3, blueprint.particleCount / 3));
        
        // ✅ Create START group (first N particles)
        ObiParticleGroup startGroup = ScriptableObject.CreateInstance<ObiParticleGroup>();
        startGroup.name = "Start";
        
        for (int i = 0; i < particlesPerGroup && i < blueprint.particleCount; i++)
        {
            startGroup.particleIndices.Add(i);
        }
        
        blueprint.groups.Add(startGroup);
        Debug.Log($"[GridSystem] Start group created: {startGroup.particleIndices.Count} particles [0-{particlesPerGroup-1}]");
        
        // ✅ Create END group (last N particles, không overlap với start)
        ObiParticleGroup endGroup = ScriptableObject.CreateInstance<ObiParticleGroup>();
        endGroup.name = "End";
        
        int endStartIndex = Mathf.Max(particlesPerGroup, blueprint.particleCount - particlesPerGroup);
        for (int i = endStartIndex; i < blueprint.particleCount; i++)
        {
            endGroup.particleIndices.Add(i);
        }
        
        blueprint.groups.Add(endGroup);
        Debug.Log($"[GridSystem] End group created: {endGroup.particleIndices.Count} particles [{endStartIndex}-{blueprint.particleCount-1}]");
        Debug.Log($"[GridSystem] Total groups: {blueprint.groups.Count}");
    }
    
    /// <summary>
    /// ✅ SETUP ROPE ATTACHMENTS - Link particle groups với pegs
    /// </summary>
    private void SetupRopeAttachments(RopeGroupItem ropeGroup)
    {
        if (ropeGroup.Rope1 == null || ropeGroup.Rope1.ropeBlueprint == null)
        {
            Debug.LogWarning("[GridSystem] Cannot setup attachments - rope1 or blueprint is null");
            return;
        }
        
        var blueprint = ropeGroup.Rope1.ropeBlueprint;
        
        if (blueprint.groups.Count < 2)
        {
            Debug.LogError($"[GridSystem] Not enough particle groups! Found: {blueprint.groups.Count}, Need: 2");
            return;
        }
        
        Debug.Log("[GridSystem] ========== SETUP ATTACHMENTS ==========");
        
        // ✅ Clear existing attachments
        var existingAttachments = ropeGroup.Rope1.GetComponents<ObiParticleAttachment>();
        foreach (var attachment in existingAttachments)
        {
            Debug.Log($"[GridSystem] Destroying existing attachment: {attachment.name}");
            if (Application.isPlaying)
                Destroy(attachment);
            else
                DestroyImmediate(attachment);
        }
        
        // ✅ Create attachment cho Peg1 (START) - DYNAMIC TYPE
        if (ropeGroup.Climber1 != null)
        {
            ObiParticleAttachment attachment1 = ropeGroup.Rope1.gameObject.AddComponent<ObiParticleAttachment>();
            attachment1.target = ropeGroup.Climber1.transform;
            attachment1.particleGroup = blueprint.groups[0]; // Start group
            attachment1.attachmentType = ObiParticleAttachment.AttachmentType.Dynamic; // ✅ DYNAMIC!
            attachment1.constrainOrientation = false; // ✅ Allow rotation
            attachment1.compliance = 0; // Rigid attachment
            attachment1.breakThreshold = float.PositiveInfinity; // ✅ INFINITY - Never break!
            
            Debug.Log($"[GridSystem] Attachment1 created:");
            Debug.Log($"  - Target: {ropeGroup.Climber1.name}");
            Debug.Log($"  - Particle Group: {blueprint.groups[0].name} ({blueprint.groups[0].particleIndices.Count} particles)");
            Debug.Log($"  - Type: Dynamic");
            Debug.Log($"  - Break Threshold: Infinity");
        }
        
        // ✅ Create attachment cho Peg2 (END) - DYNAMIC TYPE
        if (ropeGroup.Climber2 != null)
        {
            ObiParticleAttachment attachment2 = ropeGroup.Rope1.gameObject.AddComponent<ObiParticleAttachment>();
            attachment2.target = ropeGroup.Climber2.transform;
            attachment2.particleGroup = blueprint.groups[1]; // End group
            attachment2.attachmentType = ObiParticleAttachment.AttachmentType.Dynamic; // ✅ DYNAMIC!
            attachment2.constrainOrientation = false; // ✅ Allow rotation
            attachment2.compliance = 0; // Rigid attachment
            attachment2.breakThreshold = float.PositiveInfinity; // ✅ INFINITY - Never break!
            
            Debug.Log($"[GridSystem] Attachment2 created:");
            Debug.Log($"  - Target: {ropeGroup.Climber2.name}");
            Debug.Log($"  - Particle Group: {blueprint.groups[1].name} ({blueprint.groups[1].particleIndices.Count} particles)");
            Debug.Log($"  - Type: Dynamic");
            Debug.Log($"  - Break Threshold: Infinity");
        }
        
        // ✅ BIND attachments sau khi rope loaded vào solver
        StartCoroutine(BindAttachmentsWhenReady(ropeGroup.Rope1));
        
        Debug.Log("[GridSystem] ✅ Attachments setup complete: Peg1 ↔ Rope1 ↔ Peg2");
        Debug.Log("[GridSystem] ========================================");
    }
    
    /// <summary>
    /// ✅ BIND ATTACHMENTS - Đợi rope load vào solver rồi bind
    /// </summary>
    private System.Collections.IEnumerator BindAttachmentsWhenReady(ObiRope rope)
    {
        Debug.Log("[GridSystem] Waiting for rope to load into solver...");
        
        // ✅ Đợi rope được load vào solver
        int maxWaitFrames = 60; // Max 1 second at 60fps
        int frameCount = 0;
        
        while (!rope.isLoaded && frameCount < maxWaitFrames)
        {
            yield return null;
            frameCount++;
        }
        
        if (!rope.isLoaded)
        {
            Debug.LogError("[GridSystem] Rope failed to load into solver after 60 frames!");
            yield break;
        }
        
        Debug.Log($"[GridSystem] Rope loaded after {frameCount} frames");
        
        // ✅ Trigger binding bằng cách disable/enable attachments
        var attachments = rope.GetComponents<ObiParticleAttachment>();
        foreach (var attachment in attachments)
        {
            if (attachment.enabled)
            {
                attachment.enabled = false;
                yield return null;
                attachment.enabled = true;
                Debug.Log($"[GridSystem] Re-enabled attachment to {attachment.target.name}");
            }
        }
        
        Debug.Log("[GridSystem] ✅ All attachments re-enabled and bound!");
    }
    
    /// <summary>
    /// ✅ CLEAR TEST ROPE GROUP
    /// </summary>
    [Button("Clear Test Rope Groups")]
    public void ClearTestRopeGroups()
    {
        Transform parent = ropeGroupParent != null ? ropeGroupParent : transform;
        
        // Find và destroy tất cả test rope groups
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name.Contains("TestRopeGroup") || child.GetComponent<RopeGroupItem>() != null)
            {
                Debug.Log($"[GridSystem] Destroying: {child.name}");
                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }
        
        // Clear occupied cells
        ClearGrid();
        
        Debug.Log("[GridSystem] Cleared all test rope groups");
    }
    
    // ================= GIZMOS =================
    
    private void OnDrawGizmos()
    {
        if (!showGrid) return;
        
        Gizmos.color = gridColor;
        
        // Draw grid lines
        for (int x = 0; x <= gridWidth; x++)
        {
            Vector3 start = gridOrigin + new Vector3(x * cellSize, 0, 0);
            Vector3 end = gridOrigin + new Vector3(x * cellSize, 0, gridHeight * cellSize);
            Gizmos.DrawLine(start, end);
        }
        
        for (int y = 0; y <= gridHeight; y++)
        {
            Vector3 start = gridOrigin + new Vector3(0, 0, y * cellSize);
            Vector3 end = gridOrigin + new Vector3(gridWidth * cellSize, 0, y * cellSize);
            Gizmos.DrawLine(start, end);
        }
        
        // Draw occupied cells
        if (Application.isPlaying)
        {
            foreach (var cell in gridCells.Values)
            {
                if (cell.isOccupied)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireCube(cell.worldPosition, Vector3.one * cellSize * 0.8f);
                }
            }
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        #if UNITY_EDITOR
        if (!Application.isPlaying) return;
        
        // Draw cell coordinates
        foreach (var cell in gridCells.Values)
        {
            Vector3 labelPos = cell.worldPosition + Vector3.up * 0.5f;
            UnityEditor.Handles.Label(labelPos, $"({cell.x},{cell.y})\nUID:{cell.uid}");
        }
        #endif
    }
}

/// <summary>
/// Grid cell data
/// </summary>
[System.Serializable]
public class GridCell
{
    public int x;
    public int y;
    public int uid;
    public Vector3 worldPosition;
    public bool isOccupied;
    public GameObject occupant;
    public GameObject slotObject; // ✅ Reference to spawned slot prefab
}