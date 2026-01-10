using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Obi
{
    [RequireComponent(typeof(ObiRopeCursor))]
    public class RopeController : MonoBehaviour
    {
        public ObiRopeCursor cursor;
        public ObiRope rope;

        [Header("Rope Ends")]
        public Transform endA;
        public Transform endB;

        [Header("Roll out/in thresholds")]
        public float outThreshold = 0.5f;
        public float inThreshold = 0.2f;

        [Header("Roll out/in speeds")]
        public float outSpeed = 8;
        public float inSpeed = 3;

        [Header("Movement Limit")]
        [Tooltip("Bán kính tối đa peg có thể di chuyển từ anchor (straight distance)")]
        public float maxMovementRadius = 5f;

        [Header("Drag Behavior")]
        public float dragOutSpeedMultiplier = 2f;
        public bool disableRetractWhileDragging = true;
        
        [Header("After Drop Behavior")]
        [Tooltip("Delay trước khi bắt đầu retract sau khi drop (seconds)")]
        public float retractDelay = 0.3f;
        
        [Tooltip("Tốc độ retract sau khi drop (nhanh hơn bình thường)")]
        public float postDropRetractSpeed = 5f;

        [Header("Gizmos - Movement Zones")]
        public bool showMovementZones = true;
        public float groundHeight = 0f;
        
        [Header("Zone Colors")]
        public Color maxReachColor = new Color(0, 0, 1, 0.4f);
        public Color currentRestColor = new Color(1, 1, 0, 0.35f);
        public Color extendZoneColor = new Color(1, 0.5f, 0, 0.3f);
        public Color retractZoneColor = new Color(0, 1, 0, 0.25f);

        private float restLength;
        private bool isDragging = false;
        private Transform currentDraggedPeg;
        private Transform currentAnchor;
        
        // ✅ Retract timer
        private float timeSinceDropped = 0f;
        private bool justDropped = false;
        
        private bool started = false;

        public void Awake()
        {
            restLength = rope.restLength;
        }

        public void OnValidate()
        {
            outThreshold = Mathf.Max(inThreshold, outThreshold);
        }

        private void Start()
        {
            UniTask.Void(async () =>
            {
                await UniTask.NextFrame();
                started = true;
            });
        }

        void Update()
        {
            if (!started) return;
            
            float length = rope.CalculateLength();
            float diff = Mathf.Max(0, length - restLength);
            float lengthChange = 0;

            // ✅ ACTIVE SPEEDS
            float activeOutSpeed = isDragging ? outSpeed * dragOutSpeedMultiplier : outSpeed;
            float activeInSpeed;
            
            // ✅ XÁC ĐỊNH IN SPEED
            if (isDragging && disableRetractWhileDragging)
            {
                activeInSpeed = 0f; // Không retract khi đang drag
            }
            else if (justDropped && timeSinceDropped < retractDelay)
            {
                activeInSpeed = 0f; // Delay sau khi drop
            }
            else if (justDropped && timeSinceDropped >= retractDelay)
            {
                activeInSpeed = postDropRetractSpeed; // Retract nhanh sau drop
            }
            else
            {
                activeInSpeed = inSpeed; // Retract bình thường
            }

            // ✅ EXTEND: Khi rope căng vượt ngưỡng
            if (diff > outThreshold)
            {
                lengthChange = activeOutSpeed * Time.deltaTime;
                justDropped = false; // Reset flag khi rope đang extend
            }

            // ✅ RETRACT: Khi rope chùng dưới ngưỡng
            if (diff < inThreshold && activeInSpeed > 0f)
            {
                lengthChange = -activeInSpeed * Time.deltaTime;
            }

            // ✅ Apply length change
            if (Mathf.Abs(lengthChange) > 0.0001f)
            {
                restLength = cursor.ChangeLength(lengthChange);
            }

            // ✅ Update timer
            if (justDropped)
            {
                timeSinceDropped += Time.deltaTime;
                
                // ✅ Reset justDropped flag khi đã retract đủ
                if (diff < inThreshold * 0.5f) // Khi rope gần về trạng thái bình thường
                {
                    justDropped = false;
                }
            }
        }

        public void BeginDrag(Transform draggedPeg)
        {
            isDragging = true;
            currentDraggedPeg = draggedPeg;
            justDropped = false; // Cancel retract behavior
            timeSinceDropped = 0f;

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
            
            // ✅ BẮT ĐẦU POST-DROP RETRACT
            justDropped = true;
            timeSinceDropped = 0f;
        }

        // ✅ CLAMP VÀO VÙNG DI CHUYỂN
        public Vector3 ClampToMovementRadius(Transform draggedPeg, Vector3 targetPosition)
        {
            if (!isDragging || currentAnchor == null)
                return targetPosition;

            Vector3 anchorPos = currentAnchor.position;
            Vector3 toTarget = targetPosition - anchorPos;
            float distance = toTarget.magnitude;

            if (distance > maxMovementRadius)
            {
                return anchorPos + toTarget.normalized * maxMovementRadius;
            }

            return targetPosition;
        }

        // ================= HELPER METHODS =================

        public Vector3 GetAnchorPosition(Transform draggedPeg)
        {
            if (!isDragging) return Vector3.zero;

            if (currentAnchor != null)
                return currentAnchor.position;

            if (draggedPeg == endA)
                return endB != null ? endB.position : Vector3.zero;
            else if (draggedPeg == endB)
                return endA != null ? endA.position : Vector3.zero;

            return Vector3.zero;
        }

        public float GetCurrentDistance()
        {
            if (currentDraggedPeg == null || currentAnchor == null)
                return 0f;
            
            return Vector3.Distance(currentDraggedPeg.position, currentAnchor.position);
        }

        public float GetRopeLength()
        {
            return rope != null ? rope.CalculateLength() : 0f;
        }

        public float GetTension()
        {
            return Mathf.Max(0, rope.CalculateLength() - restLength);
        }

        // ================= GIZMOS =================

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

            // 1. MOVEMENT RADIUS CIRCLE
            Gizmos.color = maxReachColor;
            DrawCircleOnGround(anchorGroundPos, maxMovementRadius, 64);

            // 2. EXTEND ZONE CIRCLE
            Gizmos.color = extendZoneColor;
            float extendRadius = restLength + outThreshold;
            if (extendRadius <= maxMovementRadius)
            {
                DrawCircleOnGround(anchorGroundPos, extendRadius, 48);
            }

            // 3. CURRENT REST LENGTH CIRCLE
            Gizmos.color = currentRestColor;
            if (restLength <= maxMovementRadius)
            {
                DrawCircleOnGround(anchorGroundPos, restLength, 48);
            }

            // 4. RETRACT ZONE CIRCLE
            float retractRadius = Mathf.Max(0, restLength - inThreshold);
            if (retractRadius > 0.1f && retractRadius <= maxMovementRadius)
            {
                Gizmos.color = retractZoneColor;
                DrawCircleOnGround(anchorGroundPos, retractRadius, 48);
            }

            // 5. ANCHOR MARKER
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(anchorGroundPos, 0.25f);
            Gizmos.DrawLine(anchorGroundPos, anchorGroundPos + Vector3.up * 2f);

            // 6. DRAGGED PEG MARKER
            if (currentDraggedPeg != null)
            {
                Vector3 pegGroundPos = new Vector3(
                    currentDraggedPeg.position.x,
                    groundHeight,
                    currentDraggedPeg.position.z
                );

                float currentDistance = GetCurrentDistance();
                float usagePercent = (currentDistance / maxMovementRadius) * 100f;

                if (usagePercent >= 98f)
                {
                    Gizmos.color = Color.red;
                }
                else if (usagePercent >= 85f)
                {
                    Gizmos.color = new Color(1f, 0.5f, 0f);
                }
                else
                {
                    Gizmos.color = Color.yellow;
                }

                Gizmos.DrawSphere(pegGroundPos, 0.25f);
                Gizmos.DrawLine(pegGroundPos, pegGroundPos + Vector3.up * 1f);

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

            UnityEditor.Handles.color = new Color(0, 0, 1, 0.05f);
            UnityEditor.Handles.DrawSolidDisc(anchorGroundPos, Vector3.up, maxMovementRadius);

            UnityEditor.Handles.color = maxReachColor;
            UnityEditor.Handles.DrawWireDisc(anchorGroundPos, Vector3.up, maxMovementRadius);

            if (restLength + outThreshold <= maxMovementRadius)
            {
                UnityEditor.Handles.color = extendZoneColor;
                UnityEditor.Handles.DrawWireDisc(anchorGroundPos, Vector3.up, restLength + outThreshold);
            }

            if (restLength <= maxMovementRadius)
            {
                UnityEditor.Handles.color = currentRestColor;
                UnityEditor.Handles.DrawWireDisc(anchorGroundPos, Vector3.up, restLength);
            }

            float retractRadius = Mathf.Max(0, restLength - inThreshold);
            if (retractRadius > 0.1f && retractRadius <= maxMovementRadius)
            {
                UnityEditor.Handles.color = retractZoneColor;
                UnityEditor.Handles.DrawWireDisc(anchorGroundPos, Vector3.up, retractRadius);
            }

            Vector3 maxRadiusLabelPos = anchorGroundPos + Vector3.right * maxMovementRadius + Vector3.forward * 0.3f;
            UnityEditor.Handles.Label(maxRadiusLabelPos, $"🔵 Movement Limit: {maxMovementRadius:F1}m");

            float ropeLength = GetRopeLength();
            float tension = GetTension();
            
            UnityEditor.Handles.Label(anchorGroundPos + Vector3.up * 2.5f, 
                $"⚓ ANCHOR: {currentAnchor.name}\n" +
                $"🎯 DRAGGING: {(currentDraggedPeg != null ? currentDraggedPeg.name : "None")}\n" +
                $"━━━━━━━━━━━━━━━━\n" +
                $"🔵 Movement Radius: {maxMovementRadius:F1}m\n" +
                $"🟡 Rest Length: {restLength:F2}m\n" +
                $"📏 Rope Length: {ropeLength:F2}m\n" +
                $"⚡ Tension: {tension:F3}m\n" +
                $"🔄 Just Dropped: {justDropped}\n" +
                $"⏱️ Time Since Drop: {timeSinceDropped:F2}s");

            if (currentDraggedPeg != null)
            {
                float straightDistance = GetCurrentDistance();
                Vector3 midpoint = (currentAnchor.position + currentDraggedPeg.position) * 0.5f;
                
                float usagePercent = (straightDistance / maxMovementRadius) * 100f;
                string status;
                Color statusColor;
                
                if (usagePercent >= 98f)
                {
                    status = "🔴 AT EDGE";
                    statusColor = Color.red;
                }
                else if (usagePercent >= 85f)
                {
                    status = "⚠️ NEAR EDGE";
                    statusColor = new Color(1f, 0.5f, 0f);
                }
                else if (tension > outThreshold)
                {
                    status = "🔴 EXTENDING";
                    statusColor = Color.red;
                }
                else if (tension < inThreshold)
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
                    $"Distance: {straightDistance:F2}m / {maxMovementRadius:F1}m\n" +
                    $"Usage: {usagePercent:F1}%\n" +
                    $"Rope: {ropeLength:F2}m | Tension: {tension:F3}m");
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