﻿using System.Collections.Generic;
using Obi;
using UnityEngine;

/// <summary>
/// Rope Group Item - quản lý rope logic giống game mẫu
/// Compatible với Obi 7.1
/// Pegs luôn nằm trong prefab, không spawn riêng
/// Rope Count: 1 (Peg1-Peg2) hoặc 2 (Peg1-Peg2-Peg3)
/// </summary>
public class RopeGroupItem : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("1 = chỉ dùng Rope1 (Peg1↔Peg2), 2 = dùng cả Rope1+Rope2 (Peg1↔Peg2↔Peg3)")]
    [SerializeField] private int ropeCount = 2;
    
    [Header("Rope Items")]
    [SerializeField] private RopeItem ropeItem1;
    [SerializeField] private RopeItem ropeItem2;
    
    [Header("Pegs (Climbers)")]
    [SerializeField] private RopeTangledPeg peg1;
    [SerializeField] private RopeTangledPeg peg2;
    [SerializeField] private RopeTangledPeg peg3;
    
    [Header("Visual")]
    [SerializeField] public Transform keysParent;
    [SerializeField] public Transform locksParent;
    [SerializeField] public Material material0;
    
    [Header("Roll out/in thresholds")]
    [Tooltip("Rope extend threshold - set VERY LOW để rope extend ngay lập tức")]
    public float outThreshold = 0.01f;  // ✅ Rất thấp để rope extend immediately
    public float inThreshold = 0.2f;
    
    [Header("Roll out/in speeds")]
    [Tooltip("Rope extend speed - set HIGH để rope theo kịp peg")]
    public float outSpeed = 50f;  // ✅ Rất nhanh để theo kịp peg movement
    public float inSpeed = 3f;
    
    [Header("Length Limits")]
    [Tooltip("Bán kính di chuyển tối đa từ anchor peg - tăng giá trị này để peg di chuyển xa hơn")]
    public float maxMovementRadius = 10f;  // ✅ Tăng lên 10m (có thể adjust theo nhu cầu)
    
    [Header("Drag Behavior")]
    [Tooltip("Speed multiplier khi drag - rope extend CỰC NHANH để không giới hạn peg")]
    public float dragOutSpeedMultiplier = 5f;  // ✅ 5x faster khi drag
    public bool disableRetractWhileDragging = true;
    public float retractDelay = 0.3f;
    public float postDropRetractSpeed = 5f;
    
    [Header("Tension Limit")]
    public float maxTensionAllowed = 2f;
    public bool blockOnMaxTension = true;
    
    // Private data
    private int index;
    private int category;
    private RopeElementData ropeData;
    
    private bool isEliminate;
    private bool isEliminateRope1;
    private bool isEliminateRope2;
    
    private bool isSpecialColor1;
    private bool isSpecialColor2;
    
    // Rope 1 state
    private float restLength1;
    private bool isDragging1;
    private Transform currentDraggedPeg1;
    private Transform currentAnchor1;
    private float timeSinceDropped1;
    private bool justDropped1;
    
    // Rope 2 state
    private float restLength2;
    private bool isDragging2;
    private Transform currentDraggedPeg2;
    private Transform currentAnchor2;
    private float timeSinceDropped2;
    private bool justDropped2;
    
    // Systems
    private RopeGridSystem gridSystem;
    private RopeBlueprintLoader blueprintLoader;
    private RopeCollisionHandler collisionHandler;
    
    // ✅ Backward compatibility - access through RopeItem
    public RopeItem Rope1 => ropeItem1;
    public RopeItem Rope2 => ropeItem2;
    
    public int RopeCount => ropeCount;
    public bool UsesTwoRopes => ropeCount >= 2;
    
    public int Index
    {
        get => index;
        set => index = value;
    }
    
    public int Category => category;
    public RopeElementData RopeData => ropeData;
    public bool IsThreeClimber => ropeCount >= 2 && peg3 != null;
    public RopeTangledPeg Climber1 => peg1;
    public RopeTangledPeg Climber2 => peg2;
    public RopeTangledPeg Climber3 => peg3;
    public int LockCount => locksParent != null ? locksParent.childCount : 0;
    public bool IsEliminate => isEliminate;
    
    private void Awake()
    {
        gridSystem = FindObjectOfType<RopeGridSystem>();
        blueprintLoader = FindObjectOfType<RopeBlueprintLoader>();
        collisionHandler = FindObjectOfType<RopeCollisionHandler>();
        
        // ✅ AUTO-DETECT ROPE COUNT từ active state
        AutoDetectRopeCount();
        
        // ✅ SETUP ROPES theo rope count
        SetupRopesByCount();
    }
    
    /// <summary>
    /// ✅ AUTO-DETECT số lượng rope từ active state
    /// </summary>
    private void AutoDetectRopeCount()
    {
        bool rope1Active = ropeItem1 != null && ropeItem1.IsActive;
        bool rope2Active = ropeItem2 != null && ropeItem2.IsActive;
        
        if (rope1Active && rope2Active)
        {
            ropeCount = 2;
        }
        else if (rope1Active)
        {
            ropeCount = 1;
        }
        else
        {
            Debug.LogWarning($"[RopeGroupItem] No active ropes found in {gameObject.name}");
            ropeCount = 0;
        }
    }
    
    /// <summary>
    /// ✅ SETUP ropes và pegs theo rope count
    /// </summary>
    private void SetupRopesByCount()
    {
        if (ropeCount == 1)
        {
            // ✅ Chỉ dùng Rope 1 (Peg1 ↔ Peg2)
            if (ropeItem1 != null) ropeItem1.SetActive(true);
            if (ropeItem2 != null) ropeItem2.SetActive(false);
            
            if (peg1 != null) peg1.gameObject.SetActive(true);
            if (peg2 != null) peg2.gameObject.SetActive(true);
            if (peg3 != null) peg3.gameObject.SetActive(false); // ✅ TẮT PEG 3
            
            Debug.Log($"[RopeGroupItem] {gameObject.name} setup: 1 rope (Peg1↔Peg2)");
        }
        else if (ropeCount >= 2)
        {
            // ✅ Dùng cả Rope 1 và Rope 2 (Peg1 ↔ Peg2 ↔ Peg3)
            if (ropeItem1 != null) ropeItem1.SetActive(true);
            if (ropeItem2 != null) ropeItem2.SetActive(true);
            
            if (peg1 != null) peg1.gameObject.SetActive(true);
            if (peg2 != null) peg2.gameObject.SetActive(true);
            if (peg3 != null) peg3.gameObject.SetActive(true); // ✅ BẬT PEG 3
            
            Debug.Log($"[RopeGroupItem] {gameObject.name} setup: 2 ropes (Peg1↔Peg2↔Peg3)");
        }
    }
    
    private void Start()
    {
        // ✅ Chỉ init ropes đang active
        if (ropeItem1 != null && ropeItem1.IsActive)
        {
            restLength1 = ropeItem1.RestLength;
        }
        
        if (ropeItem2 != null && ropeItem2.IsActive && ropeCount >= 2)
        {
            restLength2 = ropeItem2.RestLength;
        }
    }
    
    private void OnDestroy()
    {
        // Cleanup
    }
    
    // ================= INITIALIZATION =================
    
    public void InitRope(int index, int category, RopeElementData ropeData, float ropeStretching, int environmentIndex)
    {
        this.index = index;
        this.category = category;
        this.ropeData = ropeData;
        
        // ✅ Chỉ init rope 1 (luôn có)
        if (ropeItem1 != null && ropeItem1.IsActive && ropeItem1.Rope != null)
        {
            ropeItem1.Rope.stretchingScale = ropeStretching;
        }
        
        // ✅ Chỉ init rope 2 nếu dùng 2 ropes
        if (ropeCount >= 2 && ropeItem2 != null && ropeItem2.IsActive && ropeItem2.Rope != null)
        {
            ropeItem2.Rope.stretchingScale = ropeStretching;
        }
        
        // ✅ Set group cho active pegs
        if (peg1 != null && peg1.gameObject.activeInHierarchy) peg1.SetGroup(this);
        if (peg2 != null && peg2.gameObject.activeInHierarchy) peg2.SetGroup(this);
        if (ropeCount >= 2 && peg3 != null && peg3.gameObject.activeInHierarchy) peg3.SetGroup(this);
        
        Debug.Log($"[RopeGroupItem] Initialized: Index={index}, Category={category}, RopeCount={ropeCount}");
    }
    
    public void InitFromRopeElementData(RopeElementData data, int groupIndex)
    {
        this.index = groupIndex;
        this.ropeData = data;
        this.category = data.materialType;
        
        // ✅ Setup Peg 1 (luôn có)
        SetupPegFromData(peg1, data.g1Uid, data.climberXCoord, data.climberYCoord, 
                         data.fixed1, data.cType1, 0);
        
        // ✅ Setup Peg 2 (luôn có)
        SetupPegFromData(peg2, data.g2Uid, data.flagXCoord, data.flagYCoord, 
                         data.fixed2, data.cType2, 1);
        
        // ✅ Setup Peg 3 CHỈ KHI dùng 2 ropes
        if (ropeCount >= 2 && data.isThreeClimber && peg3 != null)
        {
            SetupPegFromData(peg3, data.g3Uid, data.threeXCoord, data.threeYCoord, 
                             data.fixed3, data.cType3, 2);
        }
        else if (peg3 != null)
        {
            // ✅ Tắt peg3 nếu chỉ dùng 1 rope
            peg3.gameObject.SetActive(false);
        }
        
        if (blueprintLoader != null)
        {
            if (data.particlePositionsData != null && data.particlePositionsData.Count > 0)
            {
                ObiRopeBlueprint blueprint1 = blueprintLoader.LoadBlueprintFromData(data, 0);
                if (blueprint1 != null)
                {
                    SetRopeBlueprint1(blueprint1);
                }
            }
            
            if (data.isThreeClimber && data.particlePositionsData2 != null && data.particlePositionsData2.Count > 0)
            {
                ObiRopeBlueprint blueprint2 = blueprintLoader.LoadBlueprintFromData(data, 1);
                if (blueprint2 != null)
                {
                    SetRopeBlueprint2(blueprint2);
                }
            }
        }
        
        if (data.keys != null)
        {
            SetupKeys(data.keys);
        }
        
        SetColor(data.materialType, true);
        
        Debug.Log($"[RopeGroupItem] Initialized from data: Index={groupIndex}, 3-Peg={data.isThreeClimber}");
    }
    
    private void SetupPegFromData(
        RopeTangledPeg peg, 
        int gUid, 
        int gridX, 
        int gridY, 
        bool isFixed, 
        int climberType, 
        int pegIndex)
    {
        if (peg == null) return;
        
        peg.SetGroup(this);
        peg.SetPegIndex(pegIndex);
        peg.SetPegType(isFixed ? PegType.Fixed : PegType.Movable);
        peg.SetColorType(climberType);
        
        if (gridSystem != null)
        {
            Vector3 worldPos = gridSystem.GetWorldPosition(gUid);
            peg.transform.position = worldPos;
            gridSystem.OccupyCell(gridX, gridY, peg.gameObject);
        }
        else
        {
            Debug.LogWarning($"[RopeGroupItem] GridSystem not found, using direct coordinates");
            peg.transform.position = new Vector3(gridX, 0, gridY);
        }
    }
    
    private void SetupKeys(List<KeyInfo> keys)
    {
        if (keysParent == null)
        {
            Debug.LogWarning("[RopeGroupItem] keysParent not assigned");
            return;
        }
        
        foreach (var keyInfo in keys)
        {
            GameObject keyObj = new GameObject($"Key_{keyInfo.keyId}");
            keyObj.transform.SetParent(keysParent);
            keyObj.transform.position = keyInfo.position;
        }
    }
    
    // ================= COLOR MANAGEMENT =================
    
    public void SetColor(int colorType, bool isInit = false)
    {
        if (isEliminate) return;
        
        if (Rope1 != null && !isEliminateRope1)
        {
            SetColor1(colorType);
        }
        
        if (Rope2 != null && !isEliminateRope2)
        {
            SetColor2(colorType);
        }
    }
    
    private void SetColor1(int colorType)
    {
        if (Rope1 == null) return;
        
        Color color = GetColorFromType(colorType);
        var renderer = ropeItem1.ExtrudedRenderer;
        if (renderer != null && renderer.material != null)
        {
            renderer.material.color = color;
        }
    }
    
    private void SetColor2(int colorType)
    {
        if (Rope2 == null) return;
        
        Color color = GetColorFromType(colorType);
        var renderer = ropeItem2.ExtrudedRenderer;
        if (renderer != null && renderer.material != null)
        {
            renderer.material.color = color;
        }
    }
    
    private void SetSpecialColor1()
    {
        isSpecialColor1 = true;
    }
    
    private void SetSpecialColor2()
    {
        isSpecialColor2 = true;
    }
    
    private Color GetColorFromType(int colorType)
    {
        switch (colorType)
        {
            case 0: return Color.red;
            case 1: return Color.blue;
            case 2: return Color.green;
            case 3: return Color.yellow;
            case 4: return Color.magenta;
            case 5: return Color.cyan;
            default: return Color.white;
        }
    }
    
    // ================= PEG SETUP =================
    
    public void SetClimber1(int x, int y, int climberType, bool isFixed, int color)
    {
        if (peg1 != null)
        {
            peg1.SetPegType(isFixed ? PegType.Fixed : PegType.Movable);
            peg1.SetColorType(color);
        }
    }
    
    public void SetClimber2(int x, int y, int climberType, bool isFixed, int color)
    {
        if (peg2 != null)
        {
            peg2.SetPegType(isFixed ? PegType.Fixed : PegType.Movable);
            peg2.SetColorType(color);
        }
    }
    
    public void SetClimber3(int x, int y, int climberType, bool isFixed, int color)
    {
        if (peg3 != null)
        {
            peg3.SetPegType(isFixed ? PegType.Fixed : PegType.Movable);
            peg3.SetColorType(color);
        }
    }
    
    public void SetClimber1(int gUid, int climberType, bool isFixed, int color)
    {
        // Alternative setup
    }
    
    public void SetClimber2(int gUid, int climberType, bool isFixed, int color)
    {
        // Alternative setup
    }
    
    public void SetClimber3(int gUid, int climberType, bool isFixed, int color)
    {
        // Alternative setup
    }
    
    // ================= BLUEPRINT LOADING - OBI 7.1 =================
    
    /// <summary>
    /// ✅ SET BLUEPRINT FOR ROPE 1 - OBI 7.1 VERSION
    /// </summary>
    public void SetRopeBlueprint1(ObiRopeBlueprint blueprint)
    {
        if (Rope1 == null || blueprint == null)
        {
            Debug.LogWarning("[RopeGroupItem] Cannot set blueprint - rope1 or blueprint is null");
            return;
        }
        
        // ✅ OBI 7.1: Directly set blueprint
        ropeItem1.Rope.ropeBlueprint = blueprint;
        
        // ✅ Wait for blueprint to load, then update rest length
        StartCoroutine(WaitForBlueprintLoad1(blueprint));
    }
    
    private System.Collections.IEnumerator WaitForBlueprintLoad1(ObiRopeBlueprint blueprint)
    {
        // Wait a frame for blueprint to be applied
        yield return null;
        
        if (Rope1 != null)
        {
            restLength1 = ropeItem1.Rope.restLength;
            Debug.Log($"[RopeGroupItem] Rope1 blueprint set: {blueprint.name}, restLength={restLength1:F2}");
        }
    }
    
    /// <summary>
    /// ✅ SET BLUEPRINT FOR ROPE 2 - OBI 7.1 VERSION
    /// </summary>
    public void SetRopeBlueprint2(ObiRopeBlueprint blueprint)
    {
        if (Rope2 == null || blueprint == null)
        {
            Debug.LogWarning("[RopeGroupItem] Cannot set blueprint - rope2 or blueprint is null");
            return;
        }
        
        // ✅ OBI 7.1: Directly set blueprint
        ropeItem2.Rope.ropeBlueprint = blueprint;
        
        // ✅ Wait for blueprint to load, then update rest length
        StartCoroutine(WaitForBlueprintLoad2(blueprint));
    }
    
    private System.Collections.IEnumerator WaitForBlueprintLoad2(ObiRopeBlueprint blueprint)
    {
        // Wait a frame for blueprint to be applied
        yield return null;
        
        if (Rope2 != null)
        {
            restLength2 = ropeItem2.Rope.restLength;
            Debug.Log($"[RopeGroupItem] Rope2 blueprint set: {blueprint.name}, restLength={restLength2:F2}");
        }
    }
    
    // ================= UTILITY =================
    
    public void DelPinHole()
    {
        // Delete pin holes logic
    }
    
    public bool IsCorrectPos(int minX, int maxY)
    {
        return false;
    }
    
    public int GetCategory1()
    {
        return category;
    }
    
    public int GetCategory2()
    {
        return category;
    }
    
    // ================= TENSION CHECKING =================
    
    public bool IsMaxTenser()
    {
        // ✅ Luôn check rope 1
        float tension1 = GetRopeTension(ropeItem1.Rope, restLength1);
        if (tension1 >= maxTensionAllowed) return true;
        
        // ✅ Chỉ check rope 2 nếu dùng 2 ropes
        if (ropeCount >= 2 && Rope2 != null && Rope2.gameObject.activeInHierarchy)
        {
            float tension2 = GetRopeTension(ropeItem2.Rope, restLength2);
            if (tension2 >= maxTensionAllowed) return true;
        }
        
        return false;
    }
    
    public bool IsMaxTenser(RopeTangledPeg climber)
    {
        // ✅ Check rope 1 (Peg1 ↔ Peg2)
        if (climber == peg1 || climber == peg2)
        {
            float tension = GetRopeTension(ropeItem1.Rope, restLength1);
            return tension >= maxTensionAllowed;
        }
        
        // ✅ Check rope 2 (Peg2 ↔ Peg3) - CHỈ KHI dùng 2 ropes
        if (ropeCount >= 2 && (climber == peg2 || climber == peg3))
        {
            if (Rope2 != null && Rope2.gameObject.activeInHierarchy)
            {
                float tension = GetRopeTension(ropeItem2.Rope, restLength2);
                return tension >= maxTensionAllowed;
            }
        }
        
        return false;
    }
    
    private float GetRopeTension(ObiRope rope, float restLength)
    {
        if (rope == null) return 0f;
        float currentLength = rope.CalculateLength();
        return Mathf.Max(0, currentLength - restLength);
    }
    
    /// <summary>
    /// ✅ GET ROPE TENSION FOR PEG - Return normalized tension (0-1) for smooth movement
    /// </summary>
    public float GetRopeTensionForPeg(RopeTangledPeg peg)
    {
        if (peg == null) return 0f;
        
        float maxTension = 3f; // Max tension threshold
        float totalTension = 0f;
        int ropeCount = 0;
        
        // Check rope 1 if peg is connected to it
        if (peg == peg1 || peg == peg2)
        {
            if (ropeItem1 != null && ropeItem1.IsActive && ropeItem1.Rope != null)
            {
                float tension = GetRopeTension(ropeItem1.Rope, restLength1);
                totalTension += tension;
                ropeCount++;
            }
        }
        
        // Check rope 2 if peg is connected to it
        if (ropeCount >= 2 && (peg == peg2 || peg == peg3))
        {
            if (ropeItem2 != null && ropeItem2.IsActive && ropeItem2.Rope != null)
            {
                float tension = GetRopeTension(ropeItem2.Rope, restLength2);
                totalTension += tension;
                ropeCount++;
            }
        }
        
        if (ropeCount == 0) return 0f;
        
        // Average tension, normalized to 0-1
        float avgTension = totalTension / ropeCount;
        return Mathf.Clamp01(avgTension / maxTension);
    }
    
    public int GetRopeIndex(ObiRope rope)
    {
        if (rope == Rope1.Rope) return 0;
        if (rope == Rope2.Rope) return 1;
        return -1;
    }
    
    // ================= MAIN UPDATE LOOP =================
    
    private void Update()
    {
        // ✅ Luôn update rope 1 (nếu active và không eliminated)
        if (ropeItem1 != null && ropeItem1.IsActive && 
            ropeItem1.Cursor != null && !isEliminateRope1)
        {
            UpdateRope(
                ropeItem1.Rope, ropeItem1.Cursor, 
                ref restLength1, 
                ref isDragging1, 
                ref timeSinceDropped1, 
                ref justDropped1
            );
        }
        
        // ✅ Chỉ update rope 2 nếu dùng 2 ropes
        if (ropeCount >= 2 && ropeItem2 != null && ropeItem2.IsActive && 
            ropeItem2.Cursor != null && !isEliminateRope2)
        {
            UpdateRope(
                ropeItem2.Rope, ropeItem2.Cursor, 
                ref restLength2, 
                ref isDragging2, 
                ref timeSinceDropped2, 
                ref justDropped2
            );
        }
        
        // ✅ Check untangle
        if (!isEliminate && IsGroupUntangled())
        {
            Eliminate();
        }
    }
    
    private void UpdateRope(
        ObiRope rope, 
        ObiRopeCursor cursor,
        ref float restLength,
        ref bool isDragging,
        ref float timeSinceDropped,
        ref bool justDropped)
    {
        // ✅ SIMPLE OBIROПЕРEEL LOGIC - Exactly like the example
        float length = rope.CalculateLength();
        float diff = Mathf.Max(0, length - restLength);
        float lengthChange = 0;

        // if the rope has been stretched beyond the reel out threshold, increase its rest length:
        if (diff > outThreshold)
            lengthChange = outSpeed * Time.deltaTime;

        // if the rope is not stretched past the reel in threshold, decrease its rest length:
        if (diff < inThreshold)
            lengthChange = -inSpeed * Time.deltaTime;

        // set the new rest length:
        restLength = cursor.ChangeLength(lengthChange);
    }
    
    // ================= DRAG CONTROL =================
    
    public void BeginDrag(RopeTangledPeg peg)
    {
        // ✅ Peg 1: Luôn thuộc rope 1
        if (peg == peg1)
        {
            isDragging1 = true;
            currentDraggedPeg1 = peg1.transform;
            currentAnchor1 = peg2.transform;
            justDropped1 = false;
            timeSinceDropped1 = 0f;
        }
        // ✅ Peg 2:
        // - Nếu 1 rope (ropeCount=1): chỉ drag rope 1 với anchor là peg1
        // - Nếu 2 ropes (ropeCount>=2): drag cả rope 1 và rope 2
        else if (peg == peg2)
        {
            isDragging1 = true;
            currentDraggedPeg1 = peg2.transform;
            currentAnchor1 = peg1.transform;
            justDropped1 = false;
            timeSinceDropped1 = 0f;
            
            // ✅ Chỉ drag rope 2 nếu dùng 2 ropes
            if (ropeCount >= 2 && peg3 != null && peg3.gameObject.activeInHierarchy)
            {
                isDragging2 = true;
                currentDraggedPeg2 = peg2.transform;
                currentAnchor2 = peg3.transform;
                justDropped2 = false;
                timeSinceDropped2 = 0f;
            }
        }
        // ✅ Peg 3: Chỉ drag rope 2 (chỉ khi dùng 2 ropes)
        else if (peg == peg3 && ropeCount >= 2)
        {
            isDragging2 = true;
            currentDraggedPeg2 = peg3.transform;
            currentAnchor2 = peg2.transform;
            justDropped2 = false;
            timeSinceDropped2 = 0f;
        }
    }
    
    public void OnDropPeg(RopeTangledPeg peg)
    {
        // ✅ Peg 1: Luôn thuộc rope 1
        if (peg == peg1)
        {
            isDragging1 = false;
            currentDraggedPeg1 = null;
            currentAnchor1 = null;
            justDropped1 = true;
            timeSinceDropped1 = 0f;
        }
        // ✅ Peg 2:
        // - Nếu 1 rope: chỉ drop rope 1
        // - Nếu 2 ropes: drop cả rope 1 và rope 2
        else if (peg == peg2)
        {
            isDragging1 = false;
            currentDraggedPeg1 = null;
            currentAnchor1 = null;
            justDropped1 = true;
            timeSinceDropped1 = 0f;
            
            // ✅ Chỉ drop rope 2 nếu dùng 2 ropes
            if (ropeCount >= 2 && peg3 != null && peg3.gameObject.activeInHierarchy)
            {
                isDragging2 = false;
                currentDraggedPeg2 = null;
                currentAnchor2 = null;
                justDropped2 = true;
                timeSinceDropped2 = 0f;
            }
        }
        // ✅ Peg 3: Chỉ drop rope 2 (chỉ khi dùng 2 ropes)
        else if (peg == peg3 && ropeCount >= 2)
        {
            isDragging2 = false;
            currentDraggedPeg2 = null;
            currentAnchor2 = null;
            justDropped2 = true;
            timeSinceDropped2 = 0f;
        }
    }
    
    public Vector3 GetRopeDragTargetPos(RopeTangledPeg climber, Vector3 dragPos)
    {
        Transform anchor = GetAnchorForPeg(climber);
        if (anchor == null) return dragPos;
        
        Vector3 anchorPos = anchor.position;
        Vector3 toTarget = dragPos - anchorPos;
        float distance = toTarget.magnitude;
        
        // ✅ RADIUS-BASED CONSTRAINT - Di chuyển dựa vào bán kính từ anchor peg
        // Rope sẽ tự động extend/retract, KHÔNG giới hạn movement
        if (distance > maxMovementRadius)
        {
            // Clamp position to radius boundary
            return anchorPos + toTarget.normalized * maxMovementRadius;
        }
        
        // ✅ Trong bán kính → Di chuyển tự do
        return dragPos;
    }
    
    private Transform GetAnchorForPeg(RopeTangledPeg peg)
    {
        // ✅ Peg 1: Anchor là Peg 2 (rope 1)
        if (peg == peg1) return peg2 != null ? peg2.transform : null;
        
        // ✅ Peg 2:
        // - Nếu 1 rope: anchor là peg1
        // - Nếu 2 ropes: anchor là peg1 (cho rope1), peg3 (cho rope2) - lấy peg1 làm primary
        if (peg == peg2) return peg1 != null ? peg1.transform : null;
        
        // ✅ Peg 3: Anchor là Peg 2 (rope 2) - chỉ khi dùng 2 ropes
        if (peg == peg3 && ropeCount >= 2) return peg2 != null ? peg2.transform : null;
        
        return null;
    }
    
    public void GetRopeDragDirection(RopeTangledPeg climber, List<Vector3> points)
    {
        // Calculate valid drag directions
    }
    
    // ================= COLLISION DETECTION =================
    
    public bool IsGroupColliding()
    {
        if (collisionHandler == null) return false;
        
        bool rope1Colliding = Rope1 != null && collisionHandler.IsRopeColliding(ropeItem1.Rope);
        bool rope2Colliding = Rope2 != null && collisionHandler.IsRopeColliding(ropeItem2.Rope);
        
        return rope1Colliding || rope2Colliding;
    }
    
    public bool IsGroupUntangled()
    {
        if (collisionHandler == null) return false;
        
        int rope1Frames = Rope1 != null ? collisionHandler.GetRopeNoCollisionFrames(ropeItem1.Rope) : 0;
        int rope2Frames = Rope2 != null ? collisionHandler.GetRopeNoCollisionFrames(ropeItem2.Rope) : 0;
        
        int requiredFrames = 30;
        
        if (Rope2 == null)
        {
            return rope1Frames >= requiredFrames;
        }
        else
        {
            return rope1Frames >= requiredFrames && rope2Frames >= requiredFrames;
        }
    }
    
    // ================= ELIMINATION =================
    
    public void SetSelect(bool isSelect)
    {
        // Highlight rope
    }
    
    public void Eliminate()
    {
        if (isEliminate) return;
        
        isEliminate = true;
        isEliminateRope1 = true;
        isEliminateRope2 = true;
        
        Debug.Log($"[RopeGroupItem {index}] Eliminated!");
        
        HideRope();
    }
    
    public void EliminateRope(ObiRope rope)
    {
        if (rope == Rope1.Rope)
        {
            isEliminateRope1 = true;
        }
        
        if (rope == Rope2.Rope)
        {
            isEliminateRope2 = true;
        }
        
        if ((Rope2 == null && isEliminateRope1) || 
            (isEliminateRope1 && isEliminateRope2))
        {
            Eliminate();
        }
    }
    
    public void DestoryRopeGroup()
    {
        Destroy(gameObject);
    }
    
    public void HideRope()
    {
        if (Rope1 != null) Rope1.gameObject.SetActive(false);
        if (Rope2 != null) Rope2.gameObject.SetActive(false);
    }
    
    // ================= SAVE/LOAD =================
    
    public RopeElementData SaveToRopeElementData()
    {
        RopeElementData data = new RopeElementData
        {
            isThreeClimber = IsThreeClimber,
            materialType = category,
            lengthId = 0
        };
        
        if (peg1 != null && gridSystem != null)
        {
            Vector2Int gridPos = gridSystem.WorldToGrid(peg1.transform.position);
            data.climberXCoord = gridPos.x;
            data.climberYCoord = gridPos.y;
            data.g1Uid = gridSystem.GetUID(gridPos.x, gridPos.y);
            data.fixed1 = peg1.pegType == PegType.Fixed;
            data.cType1 = peg1.colorType;
        }
        
        if (peg2 != null && gridSystem != null)
        {
            Vector2Int gridPos = gridSystem.WorldToGrid(peg2.transform.position);
            data.flagXCoord = gridPos.x;
            data.flagYCoord = gridPos.y;
            data.g2Uid = gridSystem.GetUID(gridPos.x, gridPos.y);
            data.fixed2 = peg2.pegType == PegType.Fixed;
            data.cType2 = peg2.colorType;
        }
        
        if (peg3 != null && gridSystem != null)
        {
            Vector2Int gridPos = gridSystem.WorldToGrid(peg3.transform.position);
            data.threeXCoord = gridPos.x;
            data.threeYCoord = gridPos.y;
            data.g3Uid = gridSystem.GetUID(gridPos.x, gridPos.y);
            data.fixed3 = peg3.pegType == PegType.Fixed;
            data.cType3 = peg3.colorType;
        }
        
        if (blueprintLoader != null)
        {
            if (Rope1 != null)
            {
                data.particlePositionsData = blueprintLoader.SaveRopeShape(Rope1.Rope);
            }
            
            if (Rope2 != null)
            {
                data.particlePositionsData2 = blueprintLoader.SaveRopeShape(Rope2.Rope);
            }
        }
        
        return data;
    }
    
    public float GetParticleMu(int solverParticleIndex, ObiRope rope)
    {
        if (rope == null || rope.solver == null) return 0f;
        
        // Obi 7.1: friction từ collision material
        if (rope.collisionMaterial != null)
        {
            return rope.collisionMaterial.dynamicFriction;
        }
        
        // Default friction
        return 0.5f;
    }
}