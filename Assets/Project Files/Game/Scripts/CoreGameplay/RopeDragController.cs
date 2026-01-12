using UnityEngine;
using Sirenix.OdinInspector;

/// <summary>
/// RopeDragController - Quản lý drag mode cho pegs
/// Hỗ trợ cả snap-to-grid và free drag
/// </summary>
public class RopeDragController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RopeInputManager inputManager;
    [SerializeField] private RopeGridSystem gridSystem;
    
    [Header("Drag Mode")]
    [SerializeField] private DragMode dragMode = DragMode.SnapToGrid;
    
    [Header("Free Drag Settings")]
    [Tooltip("Khi free drag, peg có thể di chuyển trong radius này từ vị trí ban đầu")]
    [SerializeField] private float maxDragRadius = 5f;
    [SerializeField] private bool constrainToOriginalPosition = true;
    [SerializeField] private bool smoothDrag = true;
    [SerializeField] private float smoothSpeed = 15f;
    [SerializeField] private float pegHoverHeight = 1f; // ✅ Độ cao nâng peg khi drag
    
    [Header("Visual Feedback")]
    [SerializeField] private bool showDragRadius = true;
    [SerializeField] private Color dragRadiusColor = new Color(1f, 1f, 0f, 0.3f);
    
    // State
    private RopeTangledPeg currentDraggedPeg;
    private Vector3 originalPegPosition;
    private bool isDragging;
    
    // Properties
    public DragMode CurrentDragMode => dragMode;
    public bool IsDragging => isDragging;
    
    private void Awake()
    {
        if (inputManager == null)
            inputManager = FindObjectOfType<RopeInputManager>();
            
        if (gridSystem == null)
            gridSystem = FindObjectOfType<RopeGridSystem>();
    }
    
    private void OnEnable()
    {
        if (inputManager != null)
        {
            inputManager.OnPegSelected += HandlePegSelected;
            inputManager.OnPegDragged += HandlePegDragged;
            inputManager.OnPegDropped += HandlePegDropped;
        }
    }
    
    private void OnDisable()
    {
        if (inputManager != null)
        {
            inputManager.OnPegSelected -= HandlePegSelected;
            inputManager.OnPegDragged -= HandlePegDragged;
            inputManager.OnPegDropped -= HandlePegDropped;
        }
    }
    
    /// <summary>
    /// ✅ HANDLE PEG SELECTED
    /// </summary>
    private void HandlePegSelected(RopeTangledPeg peg)
    {
        if (peg == null || peg.pegType == PegType.Fixed) return;
        
        currentDraggedPeg = peg;
        originalPegPosition = peg.transform.position;
        isDragging = true;
        
        // Undock from slot
        peg.UndockFromCurrentSlot();
        
        // Configure drag mode
        if (dragMode == DragMode.FreeDrag)
        {
            peg.usePhysicsDrag = !smoothDrag;
            if (smoothDrag)
                peg.smoothDragSpeed = smoothSpeed;
        }
        
        Debug.Log($"[DragController] Selected {peg.name} at {originalPegPosition}");
    }
    
    /// <summary>
    /// ✅ HANDLE PEG DRAGGED
    /// </summary>
    private void HandlePegDragged(Vector3 worldPos)
    {
        if (currentDraggedPeg == null) return;
        
        Vector3 targetPos = worldPos;
        
        // ✅ THÊM HOVER HEIGHT - Nâng peg lên khi drag
        targetPos.y += pegHoverHeight;
        
        // ✅ FREE DRAG MODE
        if (dragMode == DragMode.FreeDrag)
        {
            // Constrain to max radius nếu enabled
            if (constrainToOriginalPosition)
            {
                Vector3 offset = targetPos - originalPegPosition;
                // Chỉ constrain horizontal (XZ), không constrain Y
                Vector3 horizontalOffset = new Vector3(offset.x, 0, offset.z);
                if (horizontalOffset.magnitude > maxDragRadius)
                {
                    horizontalOffset = horizontalOffset.normalized * maxDragRadius;
                    targetPos = originalPegPosition + new Vector3(horizontalOffset.x, pegHoverHeight, horizontalOffset.z);
                }
            }
        }
        // ✅ SNAP TO GRID MODE
        else if (dragMode == DragMode.SnapToGrid)
        {
            if (gridSystem != null)
            {
                // Find nearest grid position
                Vector2Int gridPos = gridSystem.WorldToGrid(targetPos);
                int uid = gridSystem.GetUID(gridPos.x, gridPos.y);
                Vector3 gridWorldPos = gridSystem.GetWorldPosition(uid);
                targetPos = new Vector3(gridWorldPos.x, pegHoverHeight, gridWorldPos.z);
            }
        }
        
        // Move peg
        currentDraggedPeg.MoveTowards(targetPos);
    }
    
    /// <summary>
    /// ✅ HANDLE PEG DROPPED
    /// </summary>
    private void HandlePegDropped(RopeTangledPeg peg, RopeTangledPegSlot slot)
    {
        if (peg == null) return;
        
        // ✅ SNAP TO GRID MODE - dock vào slot
        if (dragMode == DragMode.SnapToGrid)
        {
            if (slot != null && slot.currentPeg == null)
            {
                peg.DockInSlot(slot);
                Debug.Log($"[DragController] Docked {peg.name} in {slot.name}");
            }
            else
            {
                // Return to original position
                if (peg.currentSlot != null)
                {
                    peg.DockInSlot(peg.currentSlot);
                }
                else
                {
                    peg.transform.position = originalPegPosition;
                    peg.rb.isKinematic = true;
                }
                Debug.Log($"[DragController] No valid slot, returned to original position");
            }
        }
        // ✅ FREE DRAG MODE - Animate peg xuống floor
        else if (dragMode == DragMode.FreeDrag)
        {
            // Start coroutine để animate peg xuống
            StartCoroutine(AnimatePegDrop(peg));
            Debug.Log($"[DragController] Free drag - animating peg drop");
        }
        
        // Reset state
        currentDraggedPeg = null;
        isDragging = false;
    }
    
    /// <summary>
    /// ✅ ANIMATE PEG DROP - Hạ peg xuống floor mượt mà
    /// </summary>
    private System.Collections.IEnumerator AnimatePegDrop(RopeTangledPeg peg)
    {
        // Get floor Y position (default = 0, hoặc raycast to floor)
        float floorY = 0f;
        
        // Raycast xuống để tìm floor
        RaycastHit hit;
        if (Physics.Raycast(peg.transform.position, Vector3.down, out hit, 100f))
        {
            floorY = hit.point.y;
        }
        
        Vector3 startPos = peg.transform.position;
        Vector3 targetPos = new Vector3(startPos.x, floorY, startPos.z);
        
        // Disable physics during animation
        peg.rb.isKinematic = true;
        
        float dropDuration = 0.3f; // 0.3 giây để hạ xuống
        float elapsed = 0f;
        
        while (elapsed < dropDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dropDuration;
            
            // Ease out curve cho natural drop
            t = 1f - Mathf.Pow(1f - t, 3f);
            
            peg.transform.position = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }
        
        // Ensure final position
        peg.transform.position = targetPos;
        peg.rb.velocity = Vector3.zero;
        
        // ✅ NOTIFY ROPE GROUP - Cho phép rope retract
        if (peg.ropeGroup != null)
        {
            peg.ropeGroup.OnDropPeg(peg);
        }
        
        Debug.Log($"[DragController] Peg dropped to floor at {targetPos}, rope can now retract");
    }
    
    /// <summary>
    /// ✅ SWITCH DRAG MODE
    /// </summary>
    [Button("Switch Drag Mode")]
    public void SwitchDragMode()
    {
        dragMode = dragMode == DragMode.SnapToGrid ? DragMode.FreeDrag : DragMode.SnapToGrid;
        Debug.Log($"[DragController] Switched to {dragMode}");
    }
    
    [Button("Set Snap To Grid")]
    public void SetSnapToGrid()
    {
        dragMode = DragMode.SnapToGrid;
        Debug.Log($"[DragController] Mode: Snap To Grid");
    }
    
    [Button("Set Free Drag")]
    public void SetFreeDrag()
    {
        dragMode = DragMode.FreeDrag;
        Debug.Log($"[DragController] Mode: Free Drag");
    }
    
    /// <summary>
    /// ✅ GIZMOS - Hiển thị drag radius
    /// </summary>
    private void OnDrawGizmos()
    {
        if (!showDragRadius) return;
        if (!isDragging || currentDraggedPeg == null) return;
        if (dragMode != DragMode.FreeDrag) return;
        if (!constrainToOriginalPosition) return;
        
        Gizmos.color = dragRadiusColor;
        Gizmos.DrawWireSphere(originalPegPosition, maxDragRadius);
        
        // Draw line from original to current
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(originalPegPosition, currentDraggedPeg.transform.position);
    }
}

/// <summary>
/// Drag Mode enum
/// </summary>
public enum DragMode
{
    [Tooltip("Peg snap vào grid positions")]
    SnapToGrid,
    
    [Tooltip("Peg di chuyển tự do, không snap")]
    FreeDrag
}

