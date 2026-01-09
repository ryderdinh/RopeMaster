using UnityEngine;

namespace Obi
{
    [RequireComponent(typeof(ObiRopeCursor))]
    public class RopeController : MonoBehaviour
    {
        public ObiRopeCursor cursor;
        public ObiRope rope;

        [Header("Rope Ends")]
        public Transform endA; // Peg A
        public Transform endB; // Peg B

        [Header("Roll out/in thresholds")]
        public float outThreshold = 0.5f;
        public float inThreshold = 0.2f;

        [Header("Roll out/in speeds")]
        public float outSpeed = 8;
        public float inSpeed = 3;

        public float maxLength = 10;

        [Header("Drag Behavior")]
        public float dragOutSpeedMultiplier = 2f;
        public bool disableRetractWhileDragging = true;

        [Header("Gizmos - Movement Zones")]
        public bool showMovementZones = true;
        public float groundHeight = 0f;
        
        [Header("Zone Colors")]
        public Color maxReachColor = new Color(0, 0, 1, 0.4f); // ✅ Đậm hơn để luôn thấy
        public Color currentRestColor = new Color(1, 1, 0, 0.35f);
        public Color extendZoneColor = new Color(1, 0.5f, 0, 0.3f);
        public Color retractZoneColor = new Color(0, 1, 0, 0.25f);

        private float restLength;
        private bool isDragging = false;
        private Transform currentDraggedPeg;
        private Transform currentAnchor;

        public void Awake()
        {
            restLength = rope.restLength;
        }

        public void OnValidate()
        {
            outThreshold = Mathf.Max(inThreshold, outThreshold);
        }

        void Update()
        {
            float length = rope.CalculateLength();
            float diff = Mathf.Max(0, length - restLength);
            float lengthChange = 0;

            float activeOutSpeed = isDragging ? outSpeed * dragOutSpeedMultiplier : outSpeed;
            float activeInSpeed = (isDragging && disableRetractWhileDragging) ? 0 : inSpeed;

            if (diff > outThreshold)
                lengthChange = activeOutSpeed * Time.deltaTime;

            if (diff < inThreshold)
                lengthChange = -activeInSpeed * Time.deltaTime;

            lengthChange -= Mathf.Max(0, restLength + lengthChange - maxLength);
            restLength = cursor.ChangeLength(lengthChange);
        }

        public void BeginDrag(Transform draggedPeg)
        {
            isDragging = true;
            currentDraggedPeg = draggedPeg;

            if (draggedPeg == endA)
                currentAnchor = endB;
            else if (draggedPeg == endB)
                currentAnchor = endA;
            else
                Debug.LogWarning($"[RopeController] Unknown peg: {draggedPeg.name}");
        }

        public void OnDropPeg()
        {
            isDragging = false;
            currentDraggedPeg = null;
            currentAnchor = null;
        }

        // ================= GIZMOS - ĐẦY ĐỦ CÁC VÒNG KHI DRAG =================

        void OnDrawGizmos()
        {
            if (!showMovementZones) return;
            if (!isDragging || !Application.isPlaying) return;
            if (currentAnchor == null || rope == null) return;

            Vector3 anchorGroundPos = new Vector3(
                currentAnchor.position.x, 
                groundHeight, 
                currentAnchor.position.z
            );

            // ✅ 1. MAX REACH CIRCLE (LUÔN VẼ - vòng ngoài cùng xanh dương)
            Gizmos.color = maxReachColor;
            DrawCircleOnGround(anchorGroundPos, maxLength, 64);

            // ✅ 2. EXTEND ZONE CIRCLE (cam - vượt qua thì dài ra)
            Gizmos.color = extendZoneColor;
            float extendRadius = restLength + outThreshold;
            DrawCircleOnGround(anchorGroundPos, extendRadius, 48);

            // ✅ 3. CURRENT REST LENGTH CIRCLE (vàng - vị trí hiện tại)
            Gizmos.color = currentRestColor;
            DrawCircleOnGround(anchorGroundPos, restLength, 48);

            // ✅ 4. RETRACT ZONE CIRCLE (xanh lá - vào trong thì thu ngắn)
            float retractRadius = Mathf.Max(0, restLength - inThreshold);
            if (retractRadius > 0.1f)
            {
                Gizmos.color = retractZoneColor;
                DrawCircleOnGround(anchorGroundPos, retractRadius, 48);
            }

            // ✅ 5. ANCHOR MARKER (đỏ - peg cố định)
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(anchorGroundPos, 0.25f);
            Gizmos.DrawLine(anchorGroundPos, anchorGroundPos + Vector3.up * 2f);

            // ✅ 6. DRAGGED PEG MARKER (vàng - peg đang kéo)
            if (currentDraggedPeg != null)
            {
                Vector3 pegGroundPos = new Vector3(
                    currentDraggedPeg.position.x,
                    groundHeight,
                    currentDraggedPeg.position.z
                );

                Gizmos.color = Color.yellow;
                Gizmos.DrawSphere(pegGroundPos, 0.25f);
                Gizmos.DrawLine(pegGroundPos, pegGroundPos + Vector3.up * 1f);

                // Line nối anchor và dragged peg
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(anchorGroundPos, pegGroundPos);
            }
        }

        void OnDrawGizmosSelected()
        {
            if (!showMovementZones) return;
            if (!isDragging || !Application.isPlaying) return;
            if (currentAnchor == null || rope == null) return;

            #if UNITY_EDITOR
            Vector3 anchorGroundPos = new Vector3(
                currentAnchor.position.x, 
                groundHeight, 
                currentAnchor.position.z
            );

            // ✅ VẼ FILLED DISCS (khi select)
            // Max reach filled disc (nền xanh dương nhạt)
            UnityEditor.Handles.color = new Color(0, 0, 1, 0.03f);
            UnityEditor.Handles.DrawSolidDisc(anchorGroundPos, Vector3.up, maxLength);

            // ✅ VẼ WIRE DISCS (rõ hơn)
            UnityEditor.Handles.color = maxReachColor;
            UnityEditor.Handles.DrawWireDisc(anchorGroundPos, Vector3.up, maxLength);

            UnityEditor.Handles.color = extendZoneColor;
            UnityEditor.Handles.DrawWireDisc(anchorGroundPos, Vector3.up, restLength + outThreshold);

            UnityEditor.Handles.color = currentRestColor;
            UnityEditor.Handles.DrawWireDisc(anchorGroundPos, Vector3.up, restLength);

            float retractRadius = Mathf.Max(0, restLength - inThreshold);
            if (retractRadius > 0.1f)
            {
                UnityEditor.Handles.color = retractZoneColor;
                UnityEditor.Handles.DrawWireDisc(anchorGroundPos, Vector3.up, retractRadius);
            }

            // ✅ LABELS CHO CÁC VÒNG
            // Max reach label
            Vector3 maxLabelPos = anchorGroundPos + Vector3.right * maxLength + Vector3.forward * 0.3f;
            UnityEditor.Handles.Label(maxLabelPos, $"🔵 Max: {maxLength:F1}m");

            // Extend zone label
            Vector3 extendLabelPos = anchorGroundPos + Vector3.right * (restLength + outThreshold) + Vector3.forward * 0.2f;
            UnityEditor.Handles.Label(extendLabelPos, $"🟠 Extend: {(restLength + outThreshold):F2}m");

            // Rest length label
            Vector3 restLabelPos = anchorGroundPos + Vector3.right * restLength + Vector3.forward * 0.1f;
            UnityEditor.Handles.Label(restLabelPos, $"🟡 Rest: {restLength:F2}m");

            // Retract zone label
            if (retractRadius > 0.1f)
            {
                Vector3 retractLabelPos = anchorGroundPos + Vector3.right * retractRadius;
                UnityEditor.Handles.Label(retractLabelPos, $"🟢 Retract: {retractRadius:F2}m");
            }

            // Anchor info label
            UnityEditor.Handles.Label(anchorGroundPos + Vector3.up * 2.5f, 
                $"⚓ ANCHOR: {currentAnchor.name}\n" +
                $"🎯 DRAGGING: {(currentDraggedPeg != null ? currentDraggedPeg.name : "None")}\n" +
                $"━━━━━━━━━━━━━━━━\n" +
                $"🔵 Max Length: {maxLength:F1}m\n" +
                $"🟡 Rest Length: {restLength:F2}m\n" +
                $"🟠 Extend At: {(restLength + outThreshold):F2}m\n" +
                $"🟢 Retract At: {retractRadius:F2}m");

            // Distance info
            if (currentDraggedPeg != null)
            {
                float distance = Vector3.Distance(currentAnchor.position, currentDraggedPeg.position);
                Vector3 midpoint = (currentAnchor.position + currentDraggedPeg.position) * 0.5f;
                
                string status;
                Color statusColor;
                if (distance > restLength + outThreshold)
                {
                    status = "🔴 EXTENDING";
                    statusColor = Color.red;
                }
                else if (distance < restLength - inThreshold)
                {
                    status = "🟢 RETRACTING";
                    statusColor = Color.green;
                }
                else
                {
                    status = "⚪ STABLE";
                    statusColor = Color.white;
                }

                UnityEditor.Handles.color = statusColor;
                UnityEditor.Handles.Label(midpoint + Vector3.up * 0.5f, 
                    $"{status}\n" +
                    $"Distance: {distance:F2}m / {maxLength:F1}m\n" +
                    $"Usage: {(distance / maxLength * 100f):F1}%");
            }
            #endif
        }

        private void DrawCircleOnGround(Vector3 center, float radius, int segments)
        {
            if (radius <= 0) return;

            float angleStep = 360f / segments;
            Vector3 prevPoint = center + new Vector3(radius, 0, 0);

            for (int i = 1; i <= segments; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                Vector3 newPoint = center + new Vector3(
                    Mathf.Cos(angle) * radius,
                    0,
                    Mathf.Sin(angle) * radius
                );

                Gizmos.DrawLine(prevPoint, newPoint);
                prevPoint = newPoint;
            }
        }
    }
}