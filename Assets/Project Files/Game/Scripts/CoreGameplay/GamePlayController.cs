using UnityEngine;
using UnityEngine.Events;
using Obi;

namespace Obi.Samples
{
    [RequireComponent(typeof(ObiSolver))]
    public class GamePlayController : MonoBehaviour
    {
        public RopeTangledPegSlot[] pegSlots;
        public float pegHoverHeight = 1f;
        public float maxPegDistanceFromSlot = 1.5f;
        public int framesWithoutContactsToWin = 30;
        public UnityEvent onFinish = new UnityEvent();

        [Header("Gizmos - Only When Dragging")]
        public bool showPegZonesWhenDragging = true;
        public Color slotZoneColor = new Color(0, 1, 0, 0.25f);
        public Color hoverPlaneColor = new Color(1, 1, 0, 0.15f);
        public Color nearestSlotColor = new Color(0, 1, 1, 0.5f);

        private RopeTangledPeg selectedPeg;
        private Plane floor = new Plane(Vector3.up, 0);
        private int framesSinceLastContact = 0;
        private ObiSolver solver;
        private bool isGameFinished = false;

        void Awake()
        {
            solver = GetComponent<ObiSolver>();
        }

        void OnEnable()
        {
            solver.OnParticleCollision += Solver_OnParticleCollision;
            isGameFinished = false;
            framesSinceLastContact = 0;
        }

        void OnDisable()
        {
            solver.OnParticleCollision -= Solver_OnParticleCollision;
        }

        void Update()
        {
            // if (isGameFinished) return;

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

            if (Input.GetMouseButtonDown(0))
            {
                if (Physics.Raycast(ray, out RaycastHit hit) &&
                    hit.transform.TryGetComponent(out RopeTangledPeg peg) &&
                    peg.currentSlot != null)
                {
                    selectedPeg = peg;
                    selectedPeg.UndockFromCurrentSlot();
                }
            }

            if (selectedPeg != null)
            {
                if (floor.Raycast(ray, out float enter))
                {
                    Vector3 target =
                        ray.GetPoint(enter) + Vector3.up * pegHoverHeight;

                    selectedPeg.SetDragTarget(target);
                }

                RopeTangledPegSlot closest = FindCandidateSlot(selectedPeg);
                if (closest != null)
                    closest.Tint();

                if (Input.GetMouseButtonUp(0))
                {
                    if (closest != null)
                        selectedPeg.DockInSlot(closest);
                    else if (selectedPeg.currentSlot != null)
                        selectedPeg.DockInSlot(selectedPeg.currentSlot);

                    selectedPeg = null;
                }
            }

            if (framesSinceLastContact >= framesWithoutContactsToWin && !isGameFinished)
            {
                isGameFinished = true;
                onFinish.Invoke();
            }
        }

        private RopeTangledPegSlot FindCandidateSlot(RopeTangledPeg peg)
        {
            RopeTangledPegSlot closest = null;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < pegSlots.Length; i++)
            {
                var slot = pegSlots[i];
                slot.ResetColor();
                
                if (slot.currentPeg != null)
                    continue;

                Vector3 a = floor.ClosestPointOnPlane(slot.transform.position);
                Vector3 b = floor.ClosestPointOnPlane(peg.transform.position);

                float sqrDistance = (a - b).sqrMagnitude;
                float maxSqrDistance = maxPegDistanceFromSlot * maxPegDistanceFromSlot;

                if (sqrDistance < closestDistance * closestDistance && 
                    sqrDistance < maxSqrDistance)
                {
                    closest = slot;
                    closestDistance = Mathf.Sqrt(sqrDistance);
                }
            }
            
            return closest;
        }

        private void Solver_OnParticleCollision(ObiSolver s, ObiNativeContactList e)
        {
            int ropeContacts = 0;
            
            for (int i = 0; i < e.count; ++i)
            {
                var contact = e[i];
                var actorA = s.particleToActor[s.simplices[contact.bodyA]].actor;
                var actorB = s.particleToActor[s.simplices[contact.bodyB]].actor;
                
                if (actorA != actorB)
                {
                    ropeContacts++;
                }
            }

            framesSinceLastContact = ropeContacts == 0
                ? framesSinceLastContact + 1
                : 0;
        }

        // ================= GIZMOS - CHỈ KHI DRAG =================

        void OnDrawGizmos()
        {
            // ✅ CHỈ SHOW KHI ĐANG DRAG
            if (!showPegZonesWhenDragging) return;
            if (selectedPeg == null) return;

            // ✅ 1. DRAW HOVER PLANE
            Gizmos.color = hoverPlaneColor;
            Vector3 planeCenter = Vector3.up * pegHoverHeight;
            Gizmos.DrawCube(planeCenter, new Vector3(20f, 0.01f, 20f));

            // ✅ 2. DRAW ALL SLOT ZONES
            RopeTangledPegSlot nearestSlot = FindCandidateSlot(selectedPeg);

            foreach (var slot in pegSlots)
            {
                if (slot == null) continue;

                Vector3 slotPos = slot.transform.position;
                bool isOccupied = slot.currentPeg != null;
                bool isNearest = slot == nearestSlot;

                // Skip occupied slots
                if (isOccupied)
                {
                    Gizmos.color = new Color(1, 0, 0, 0.3f);
                    Gizmos.DrawWireSphere(slotPos, 0.15f);
                    continue;
                }

                // Highlight nearest slot
                Color zoneColor = isNearest ? nearestSlotColor : slotZoneColor;
                Gizmos.color = zoneColor;

                // Draw snap zone cylinder
                DrawWireCylinder(slotPos, maxPegDistanceFromSlot, pegHoverHeight * 2f);

                // Draw slot marker
                Gizmos.color = isNearest ? Color.cyan : Color.green;
                Gizmos.DrawWireSphere(slotPos, isNearest ? 0.2f : 0.1f);

                // Draw line from peg to nearest slot
                if (isNearest)
                {
                    Gizmos.color = new Color(0, 1, 1, 0.5f);
                    Gizmos.DrawLine(selectedPeg.transform.position, slotPos);
                }
            }

            // ✅ 3. DRAW SELECTED PEG INDICATOR
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(selectedPeg.transform.position, 0.25f);
            Gizmos.DrawLine(selectedPeg.transform.position, selectedPeg.transform.position + Vector3.up * 0.5f);
        }

        // Helper to draw cylinder
        private void DrawWireCylinder(Vector3 center, float radius, float height)
        {
            Vector3 top = center + Vector3.up * height * 0.5f;
            Vector3 bottom = center - Vector3.up * height * 0.5f;

            // Top and bottom circles
            DrawWireCircle(top, radius, 16);
            DrawWireCircle(bottom, radius, 16);

            // Vertical lines (4 corners)
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                Gizmos.DrawLine(top + offset, bottom + offset);
            }
        }

        private void DrawWireCircle(Vector3 center, float radius, int segments)
        {
            float angleStep = Mathf.PI * 2f / segments;
            Vector3 prevPoint = center + new Vector3(radius, 0, 0);

            for (int i = 1; i <= segments; i++)
            {
                float angle = i * angleStep;
                Vector3 newPoint = center + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
                Gizmos.DrawLine(prevPoint, newPoint);
                prevPoint = newPoint;
            }
        }
    }
}