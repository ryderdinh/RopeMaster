using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RopeTangledPeg : MonoBehaviour
{
    [Header("References")]
    public Obi.RopeController ropeController;
    public RopeTangledPegSlot currentSlot;
    public Collider floorCollider;

    [Header("Movement")]
    public float stiffness = 100f;
    public float damping = 10f;
    public float maxAccel = 50f;
    public float minDistance = 0.05f;

    public Rigidbody rb { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (floorCollider != null)
            Physics.IgnoreCollision(GetComponent<Collider>(), floorCollider);

        if (currentSlot != null)
        {
            currentSlot.currentPeg = this;
            transform.position = currentSlot.transform.position;
        }
    }

    public float MoveTowards(Vector3 target)
    {
        Vector3 delta = target - transform.position;
        float distance = delta.magnitude;

        Vector3 accel = stiffness * delta - damping * rb.velocity;
        accel = Vector3.ClampMagnitude(accel, maxAccel);

        rb.AddForce(accel, ForceMode.Acceleration);
        return distance;
    }

    public void UndockFromCurrentSlot()
    {
        if (currentSlot != null)
            currentSlot.currentPeg = null;

        currentSlot = null;
        rb.isKinematic = false;

        if (ropeController != null)
        {
            ropeController.BeginDrag(this.transform);
        }
    }

    public void DockInSlot(RopeTangledPegSlot slot)
    {
        currentSlot = slot;
        slot.currentPeg = this;

        transform.position = slot.transform.position;
        transform.rotation = slot.transform.rotation;

        rb.isKinematic = true;

        if (ropeController != null)
        {
            ropeController.OnDropPeg();
        }
    }
}