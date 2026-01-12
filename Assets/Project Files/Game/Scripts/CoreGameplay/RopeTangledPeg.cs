using UnityEngine;

public enum PegType
{
    Fixed,      // Không di chuyển được
    Movable,    // Di chuyển tự do
    Limited     // Di chuyển có giới hạn
}

[RequireComponent(typeof(Rigidbody))]
public class RopeTangledPeg : MonoBehaviour
{
    [Header("References")]
    public RopeGroupItem ropeGroup; // ✅ Reference to RopeGroupItem
    public RopeTangledPegSlot currentSlot;
    public Collider floorCollider;
    
    [Header("Rope Attachment")]
    [Tooltip("Control point - điểm nối rope với peg (nếu null, dùng transform.position)")]
    public Transform controlPoint;

    [Header("Peg Properties")]
    public PegType pegType = PegType.Movable;
    public int pegIndex; // 0, 1, or 2
    public int colorType;
    
    [Header("Movement")]
    public float stiffness = 100f;
    public float damping = 10f;
    public float maxAccel = 50f;
    public float minDistance = 0.05f;
    
    [Header("Drag Mode")]
    [Tooltip("Nếu true: dùng physics spring. Nếu false: move trực tiếp (smooth)")]
    public bool usePhysicsDrag = true;
    public float smoothDragSpeed = 15f;

    [Header("Visual")]
    public Renderer pegRenderer;
    public Color normalColor = Color.white;
    public Color highlightColor = Color.yellow;
    public Color fixedColor = Color.gray;

    public Rigidbody rb { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (floorCollider != null)
            Physics.IgnoreCollision(GetComponent<Collider>(), floorCollider);

        if (currentSlot != null)
        {
            currentSlot.currentPeg = this;
            transform.position = currentSlot.transform.position;
        }
        
        // ✅ AUTO-DETECT control point nếu có child tên "RopeAttachPoint"
        if (controlPoint == null)
        {
            Transform attachPoint = transform.Find("RopeAttachPoint");
            if (attachPoint != null)
            {
                controlPoint = attachPoint;
                Debug.Log($"[Peg] Auto-detected RopeAttachPoint in {gameObject.name}");
            }
        }
        
        // Apply initial color based on type
        UpdateVisual();
    }

    /// <summary>
    /// ✅ DI CHUYỂN PEG THEO TARGET - Prevents jitter during drag
    /// </summary>
    public float MoveTowards(Vector3 target)
    {
        // ✅ CHECK IF CAN MOVE
        if (pegType == PegType.Fixed)
        {
            return 0f; // Fixed peg không di chuyển
        }
        
        // ✅ GET VALID TARGET FROM ROPE GROUP (check constraints)
        if (ropeGroup != null)
        {
            target = ropeGroup.GetRopeDragTargetPos(this, target);
        }
        
        Vector3 delta = target - transform.position;
        float distance = delta.magnitude;
        
        // ✅ DIRECT POSITION CONTROL - No physics forces to prevent rope pulling back
        // Khi drag, dùng kinematic để rope không kéo peg về
        if (distance > minDistance)
        {
            // Set kinematic để tắt physics forces từ rope
            rb.isKinematic = true;
            
            // Direct position update - smooth lerp
            Vector3 newPos = Vector3.Lerp(transform.position, target, smoothDragSpeed * Time.deltaTime);
            transform.position = newPos;
            
            // Clear velocity để không bị jerk khi thả
            rb.velocity = Vector3.zero;
        }

        return distance;
    }

    /// <summary>
    /// ✅ UNDOCK FROM SLOT
    /// </summary>
    public void UndockFromCurrentSlot()
    {
        if (pegType == PegType.Fixed)
        {
            Debug.Log($"[Peg {gameObject.name}] Cannot undock - peg is FIXED");
            return;
        }
        
        if (currentSlot != null)
            currentSlot.currentPeg = null;

        currentSlot = null;
        rb.isKinematic = false;

        // ✅ NOTIFY ROPE GROUP
        if (ropeGroup != null)
        {
            ropeGroup.BeginDrag(this);
        }
        else
        {
            Debug.LogWarning($"[Peg {gameObject.name}] ropeGroup is not assigned!");
        }
    }

    /// <summary>
    /// ✅ DOCK IN SLOT
    /// </summary>
    public void DockInSlot(RopeTangledPegSlot slot)
    {
        currentSlot = slot;
        slot.currentPeg = this;

        transform.position = slot.transform.position;
        transform.rotation = slot.transform.rotation;

        rb.isKinematic = true;

        // ✅ NOTIFY ROPE GROUP
        if (ropeGroup != null)
        {
            ropeGroup.OnDropPeg(this);
        }
    }

    // ================= SETUP METHODS =================

    public void SetGroup(RopeGroupItem group)
    {
        ropeGroup = group;
    }

    public void SetPegIndex(int index)
    {
        pegIndex = index;
        gameObject.name = $"Peg_{index}";
    }

    public void SetPegType(PegType type)
    {
        pegType = type;
        UpdateVisual();
    }

    public void SetColorType(int type)
    {
        colorType = type;
        UpdateVisual();
    }

    public void SetColor(Color color)
    {
        normalColor = color;
        UpdateVisual();
    }

    public void SetHighlight(bool highlight)
    {
        if (pegRenderer != null)
        {
            pegRenderer.material.color = highlight ? highlightColor : normalColor;
        }
    }

    private void UpdateVisual()
    {
        if (pegRenderer == null) return;

        Color targetColor = normalColor;
        
        switch (pegType)
        {
            case PegType.Fixed:
                targetColor = fixedColor;
                break;
            case PegType.Movable:
                targetColor = normalColor;
                break;
            case PegType.Limited:
                targetColor = Color.Lerp(normalColor, fixedColor, 0.5f);
                break;
        }
        
        pegRenderer.material.color = targetColor;
    }

    // ================= GRID POSITION METHODS =================

    public void SetGridPosition(int x, int y)
    {
        // Convert grid coordinates to world position
        // Will be handled by GridSystem
    }

    public Vector2Int GetGridPosition()
    {
        // Convert world position to grid coordinates
        return Vector2Int.zero;
    }
    
    // ================= CONTROL POINT METHODS =================
    
    /// <summary>
    /// ✅ GET CONTROL POINT POSITION - Điểm nối rope thực tế
    /// </summary>
    public Vector3 GetControlPointPosition()
    {
        // Nếu có control point riêng, dùng vị trí đó
        if (controlPoint != null)
        {
            return controlPoint.position;
        }
        
        // Nếu không, dùng vị trí của peg (center)
        return transform.position;
    }
    
    /// <summary>
    /// ✅ GET CONTROL POINT TRANSFORM - Để attach rope
    /// </summary>
    public Transform GetControlPointTransform()
    {
        // Nếu có control point riêng, return transform đó
        if (controlPoint != null)
        {
            return controlPoint;
        }
        
        // Nếu không, return transform của peg
        return transform;
    }
    
    /// <summary>
    /// ✅ SET CONTROL POINT - Assign control point programmatically
    /// </summary>
    public void SetControlPoint(Transform point)
    {
        controlPoint = point;
    }

    // ================= DEBUG =================

    private void OnDrawGizmos()
    {
        if (pegType == PegType.Fixed)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.down * 1f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        #if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 1f, 
            $"Peg {pegIndex}\n" +
            $"Type: {pegType}\n" +
            $"Color: {colorType}\n" +
            $"In Slot: {(currentSlot != null ? currentSlot.name : "None")}");
        #endif
    }
}