using UnityEngine;
using UnityEngine.Events;

namespace Obi.Samples
{
    [RequireComponent(typeof(ObiSolver))]
    public class GamePlayController : MonoBehaviour
    {
        [Header("Systems")]
        public RopeInputManager inputManager;
        public RopeLevelManager levelManager;
        public RopeGridSystem gridSystem;
        
        [Header("Slots")]
        public RopeTangledPegSlot[] pegSlots;
        public float maxPegDistanceFromSlot = 1.5f;
        
        [Header("Win Condition")]
        public int framesWithoutContactsToWin = 30;
        public UnityEvent onFinish = new UnityEvent();

        [Header("Gizmos")]
        public bool showPegZonesWhenDragging = true;
        public Color slotZoneColor = new Color(0, 1, 0, 0.25f);
        public Color hoverPlaneColor = new Color(1, 1, 0, 0.15f);
        public Color nearestSlotColor = new Color(0, 1, 1, 0.5f);

        private RopeTangledPeg _selectedPeg;
        private Plane _floor = new Plane(Vector3.up, 0);
        private int _framesSinceLastContact;
        private ObiSolver _solver;
        private bool _isGameFinished;

        void Awake()
        {
            _solver = GetComponent<ObiSolver>();
            
            // ✅ FIND SYSTEMS
            if (inputManager == null) inputManager = FindObjectOfType<RopeInputManager>();
            if (levelManager == null) levelManager = FindObjectOfType<RopeLevelManager>();
            if (gridSystem == null) gridSystem = FindObjectOfType<RopeGridSystem>();
        }

        void OnEnable()
        {
            _solver.OnParticleCollision += Solver_OnParticleCollision;
            _isGameFinished = false;
            _framesSinceLastContact = 0;
            
            // ✅ SUBSCRIBE TO INPUT EVENTS
            if (inputManager != null)
            {
                inputManager.OnPegSelected += HandlePegSelected;
                inputManager.OnPegDragged += HandlePegDragged;
                inputManager.OnPegDropped += HandlePegDropped;
            }
        }

        void OnDisable()
        {
            _solver.OnParticleCollision -= Solver_OnParticleCollision;
            
            // ✅ UNSUBSCRIBE FROM INPUT EVENTS
            if (inputManager != null)
            {
                inputManager.OnPegSelected -= HandlePegSelected;
                inputManager.OnPegDragged -= HandlePegDragged;
                inputManager.OnPegDropped -= HandlePegDropped;
            }
        }

        void Update()
        {
            // ✅ HIGHLIGHT NEAREST SLOT
            if (_selectedPeg != null)
            {
                RopeTangledPegSlot closest = FindCandidateSlot(_selectedPeg);
                
                // Reset all slot colors
                foreach (var slot in pegSlots)
                {
                    if (slot != null) slot.ResetColor();
                }
                
                // Tint nearest slot
                if (closest != null)
                {
                    closest.Tint();
                }
            }

            // ✅ CHECK WIN CONDITION
            if (_framesSinceLastContact >= framesWithoutContactsToWin && !_isGameFinished)
            {
                _isGameFinished = true;
                onFinish.Invoke();
                Debug.Log("[GamePlayController] LEVEL COMPLETED!");
            }
        }
        
        // ================= INPUT HANDLERS =================
        
        /// <summary>
        /// ✅ HANDLE PEG SELECTED
        /// </summary>
        private void HandlePegSelected(RopeTangledPeg peg)
        {
            if (peg == null || peg.pegType == PegType.Fixed)
            {
                return;
            }
            
            _selectedPeg = peg;
            _selectedPeg.UndockFromCurrentSlot();
            _selectedPeg.SetHighlight(true);
            
            Debug.Log($"[GamePlay] Peg selected: {peg.name}");
        }
        
        /// <summary>
        /// ✅ HANDLE PEG DRAGGED
        /// </summary>
        private void HandlePegDragged(Vector3 worldPos)
        {
            if (_selectedPeg == null) return;
            
            // ✅ MOVE PEG TO TARGET
            _selectedPeg.MoveTowards(worldPos);
        }
        
        /// <summary>
        /// ✅ HANDLE PEG DROPPED
        /// </summary>
        private void HandlePegDropped(RopeTangledPeg peg, RopeTangledPegSlot nearestSlot)
        {
            if (peg == null) return;
            
            peg.SetHighlight(false);
            
            // ✅ DOCK IN NEAREST SLOT OR RETURN TO ORIGINAL
            if (nearestSlot != null)
            {
                peg.DockInSlot(nearestSlot);
                Debug.Log($"[GamePlay] Peg docked in slot: {nearestSlot.name}");
            }
            else if (peg.currentSlot != null)
            {
                peg.DockInSlot(peg.currentSlot);
                Debug.Log($"[GamePlay] Peg returned to original slot");
            }
            
            _selectedPeg = null;
        }
        
        // ================= SLOT FINDING =================

        private RopeTangledPegSlot FindCandidateSlot(RopeTangledPeg peg)
        {
            if (pegSlots == null || pegSlots.Length == 0) return null;
            
            RopeTangledPegSlot closest = null;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < pegSlots.Length; i++)
            {
                var slot = pegSlots[i];
                if (slot == null) continue;
                
                slot.ResetColor();
                
                if (slot.currentPeg != null && slot.currentPeg != peg)
                    continue;

                Vector3 a = _floor.ClosestPointOnPlane(slot.transform.position);
                Vector3 b = _floor.ClosestPointOnPlane(peg.transform.position);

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
        
        // ================= COLLISION HANDLER =================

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

            _framesSinceLastContact = ropeContacts == 0
                ? _framesSinceLastContact + 1
                : 0;
        }
        
        // ================= PUBLIC API =================
        
        /// <summary>
        /// ✅ RESTART LEVEL
        /// </summary>
        public async void RestartLevel()
        {
            if (levelManager != null)
            {
                await levelManager.ReloadLevel();
            }
            
            _isGameFinished = false;
            _framesSinceLastContact = 0;
        }
        
        /// <summary>
        /// ✅ LOAD NEXT LEVEL
        /// </summary>
        public async void LoadNextLevel()
        {
            if (levelManager != null)
            {
                await levelManager.LoadNextLevel();
            }
            
            _isGameFinished = false;
            _framesSinceLastContact = 0;
        }

        // ================= GIZMOS =================
        
        void OnDrawGizmos()
        {
            if (!showPegZonesWhenDragging) return;
            if (_selectedPeg == null) return;

            float pegHoverHeight = 1f;

            Gizmos.color = hoverPlaneColor;
            Vector3 planeCenter = Vector3.up * pegHoverHeight;
            Gizmos.DrawCube(planeCenter, new Vector3(20f, 0.01f, 20f));

            RopeTangledPegSlot nearestSlot = FindCandidateSlot(_selectedPeg);

            foreach (var slot in pegSlots)
            {
                if (slot == null) continue;

                Vector3 slotPos = slot.transform.position;
                bool isOccupied = slot.currentPeg != null;
                bool isNearest = slot == nearestSlot;

                if (isOccupied)
                {
                    Gizmos.color = new Color(1, 0, 0, 0.3f);
                    Gizmos.DrawWireSphere(slotPos, 0.15f);
                    continue;
                }

                Color zoneColor = isNearest ? nearestSlotColor : slotZoneColor;
                Gizmos.color = zoneColor;

                DrawWireCylinder(slotPos, maxPegDistanceFromSlot, pegHoverHeight * 2f);

                Gizmos.color = isNearest ? Color.cyan : Color.green;
                Gizmos.DrawWireSphere(slotPos, isNearest ? 0.2f : 0.1f);

                if (isNearest)
                {
                    Gizmos.color = new Color(0, 1, 1, 0.5f);
                    Gizmos.DrawLine(_selectedPeg.transform.position, slotPos);
                }
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_selectedPeg.transform.position, 0.25f);
            Gizmos.DrawLine(_selectedPeg.transform.position, _selectedPeg.transform.position + Vector3.up * 0.5f);
        }

        private void DrawWireCylinder(Vector3 center, float radius, float height)
        {
            Vector3 top = center + Vector3.up * height * 0.5f;
            Vector3 bottom = center - Vector3.up * height * 0.5f;

            DrawWireCircle(top, radius, 16);
            DrawWireCircle(bottom, radius, 16);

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