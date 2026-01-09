using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RopeTangledPeg : MonoBehaviour
{
    [Header("References")]
    public Obi.RopeController ropeController;
    public RopeTangledPegSlot currentSlot;
    public Collider floorCollider;

    [Header("Drag Follow")]
    public float followSpeed = 20f; // chỉ để smoothing
    public float snapDistance = 0.001f;

    public Rigidbody rb { get; private set; }

    private bool isDragging;
    private Vector3 targetPosition;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (floorCollider != null)
            Physics.IgnoreCollision(GetComponent<Collider>(), floorCollider);

        if (currentSlot != null)
        {
            currentSlot.currentPeg = this;
            transform.position = currentSlot.transform.position;
        }
    }

    // =========================
    // DRAG API
    // =========================

    public void SetDragTarget(Vector3 worldPos)
    {
        targetPosition = worldPos;
    }

    void FixedUpdate()
    {
        if (!isDragging)
            return;

        // ⚠️ KINEMATIC MOVE – KHÔNG PHYSICS
        Vector3 current = transform.position;
        Vector3 toTarget = targetPosition - current;

        if (toTarget.sqrMagnitude <= snapDistance * snapDistance)
            return;

        float step = followSpeed * Time.fixedDeltaTime;
        Vector3 newPos = Vector3.MoveTowards(current, targetPosition, step);

        transform.position = newPos;
    }

    // =========================
    // SLOT FLOW
    // =========================

    public void UndockFromCurrentSlot()
    {
        if (currentSlot != null)
            currentSlot.currentPeg = null;

        currentSlot = null;

        // 🔴 QUAN TRỌNG NHẤT
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        isDragging = true;

        if (ropeController != null)
            ropeController.BeginDrag(this.transform);
    }

    public void DockInSlot(RopeTangledPegSlot slot)
    {
        isDragging = false;

        currentSlot = slot;
        slot.currentPeg = this;

        transform.position = slot.transform.position;
        transform.rotation = slot.transform.rotation;

        // 🔴 TRẢ PEG LẠI CHO PHYSICS
        rb.isKinematic = false;

        if (ropeController != null)
            ropeController.OnDropPeg();
    }
}
