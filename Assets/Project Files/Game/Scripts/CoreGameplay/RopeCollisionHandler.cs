using System.Collections.Generic;
using Obi;
using UnityEngine;

/// <summary>
/// Rope Collision Handler - detect và track rope collisions
/// Dùng để check win condition (no collisions = untangled)
/// </summary>
[RequireComponent(typeof(ObiSolver))]
public class RopeCollisionHandler : MonoBehaviour
{
    private ObiSolver _solver;
    private ObiNativeContactList _contactList;
    
    [Header("Collision Tracking")]
    [SerializeField] private bool startCheck;
    [SerializeField] private int framesRequiredForWin = 30;
    
    [Header("Logging")]
    [SerializeField] private bool logCollisions = true;
    [SerializeField] private bool logKnots = true;
    [SerializeField] private bool logKnotStateChanges = true;
    
    [Header("Debug")]
    [SerializeField] private bool showDebugInfo;
    
    // Raycast query
    private int _queryIndex;
    private Obi.QueryResult _result;
    
    // Collision tracking
    private HashSet<int> _collisionRopes = new HashSet<int>();
    private Dictionary<int, int> _ropeNoCollisionFrame = new Dictionary<int, int>();
    private long _continuousCollisionFrames;
    private long _continuousNoCollisionFrames;
    
    // ✅ Knot tracking - để detect khi knot mới tạo hoặc được giải tỏa
    private HashSet<string> _activeKnots = new HashSet<string>();
    private int _lastKnotCount = 0;
    
    // Properties
    public bool StartCheck => startCheck;
    public long ContinuousCollisionFrames => _continuousCollisionFrames;
    public long ContinuousNoCollisionFrames => _continuousNoCollisionFrames;
    public bool IsUntangled => _continuousNoCollisionFrames >= framesRequiredForWin;
    
    private void Awake()
    {
        _solver = GetComponent<ObiSolver>();
        
        if (_solver == null)
        {
            Debug.LogError("[RopeCollisionHandler] ObiSolver not found!");
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _solver.OnParticleCollision += Solver_OnParticleCollision;
        _solver.OnCollision += Solver_OnCollision;
        _solver.OnSpatialQueryResults += Solver_OnSpatialQueryResults;
    }

    private void OnDestroy()
    {
        if (_solver != null)
        {
            _solver.OnParticleCollision -= Solver_OnParticleCollision;
            _solver.OnCollision -= Solver_OnCollision;
            _solver.OnSpatialQueryResults -= Solver_OnSpatialQueryResults;
        }
    }

    /// <summary>
    /// ✅ MAIN COLLISION EVENT - detect rope-to-rope collisions
    /// </summary>
    private void Solver_OnParticleCollision(object sender, ObiNativeContactList e)
    {
        if (!startCheck) return;
        
        _contactList = e;
        _collisionRopes.Clear();
        
        int ropeToRopeCollisions = 0;
        HashSet<string> loggedPairs = new HashSet<string>(); // Tránh log duplicate
        
        // ✅ ITERATE THROUGH ALL CONTACTS
        for (int i = 0; i < e.count; i++)
        {
            var contact = e[i];
            
            // Get actors involved in collision
            var actorA = _solver.particleToActor[_solver.simplices[contact.bodyA]].actor;
            var actorB = _solver.particleToActor[_solver.simplices[contact.bodyB]].actor;
            
            // ✅ CHECK IF BOTH ARE ROPES AND DIFFERENT ROPES
            if (actorA is ObiRope ropeA && actorB is ObiRope ropeB && actorA != actorB)
            {
                ropeToRopeCollisions++;
                
                // Track which ropes are colliding
                int ropeAIndex = GetRopeIndex(ropeA);
                int ropeBIndex = GetRopeIndex(ropeB);
                
                if (ropeAIndex >= 0) _collisionRopes.Add(ropeAIndex);
                if (ropeBIndex >= 0) _collisionRopes.Add(ropeBIndex);
                
                // ✅ LOG COLLISION (chỉ 1 lần per pair per frame)
                string pairId = GetPairId(ropeA, ropeB);
                if (!loggedPairs.Contains(pairId))
                {
                    loggedPairs.Add(pairId);
                    
                    if (logCollisions)
                    {
                        Debug.Log($"<color=cyan>[Collision] {ropeA.name} <-> {ropeB.name}</color>");
                    }
                }
            }
        }
        
        // ✅ LOG KNOTS sau khi process tất cả collisions
        if (ropeToRopeCollisions > 0)
        {
            LogKnots();
        }
        
        // ✅ UPDATE COLLISION FRAMES
        if (ropeToRopeCollisions > 0)
        {
            _continuousCollisionFrames++;
            _continuousNoCollisionFrames = 0;
        }
        else
        {
            _continuousCollisionFrames = 0;
            _continuousNoCollisionFrames++;
        }
        
        // ✅ UPDATE PER-ROPE NO-COLLISION FRAMES
        UpdateRopeNoCollisionFrames();
    }

    /// <summary>
    /// ✅ LOG KNOTS - Ghi log khi phát hiện knots
    /// </summary>
    private void LogKnots()
    {
        if (!logKnots) return; // Skip nếu logging disabled
        
        var knots = GetAllKnots();
        HashSet<string> currentKnots = new HashSet<string>();
        
        // Build current knot set
        foreach (var knot in knots)
        {
            string knotId = GetPairId(knot.RopeA, knot.RopeB);
            currentKnots.Add(knotId);
        }
        
        // ✅ CHECK FOR NEW KNOTS
        if (logKnotStateChanges)
        {
            foreach (var knotId in currentKnots)
            {
                if (!_activeKnots.Contains(knotId))
                {
                    // New knot created!
                    var knot = knots.Find(k => GetPairId(k.RopeA, k.RopeB) == knotId);
                    Debug.Log($"<color=red>🔴 NEW KNOT CREATED: {knot.RopeA.name} <-> {knot.RopeB.name} ({knot.CollisionCount} contacts)</color>");
                }
            }
            
            // ✅ CHECK FOR RESOLVED KNOTS
            foreach (var knotId in _activeKnots)
            {
                if (!currentKnots.Contains(knotId))
                {
                    // Knot resolved!
                    Debug.Log($"<color=green>✅ KNOT RESOLVED: {knotId}</color>");
                }
            }
        }
        
        // ✅ LOG TOTAL KNOTS if count changed
        if (knots.Count != _lastKnotCount)
        {
            if (knots.Count > 0)
            {
                Debug.Log($"<color=yellow>⚠️ Total Knots: {knots.Count}</color>");
            }
            else
            {
                Debug.Log($"<color=green>✅ All Knots Resolved! No knots remaining.</color>");
            }
            
            _lastKnotCount = knots.Count;
        }
        
        // Update active knots
        _activeKnots = currentKnots;
    }

    /// <summary>
    /// Update frame count cho mỗi rope không va chạm
    /// </summary>
    private void UpdateRopeNoCollisionFrames()
    {
        // Get all ropes in scene
        ObiRope[] allRopes = FindObjectsOfType<ObiRope>();
        
        foreach (var rope in allRopes)
        {
            int ropeIndex = GetRopeIndex(rope);
            if (ropeIndex < 0) continue;
            
            if (_collisionRopes.Contains(ropeIndex))
            {
                // Rope is colliding - reset counter
                _ropeNoCollisionFrame[ropeIndex] = 0;
            }
            else
            {
                // Rope not colliding - increment counter
                if (!_ropeNoCollisionFrame.ContainsKey(ropeIndex))
                {
                    _ropeNoCollisionFrame[ropeIndex] = 0;
                }
                _ropeNoCollisionFrame[ropeIndex]++;
            }
        }
    }

    /// <summary>
    /// Get rope index from rope instance
    /// </summary>
    private int GetRopeIndex(ObiRope rope)
    {
        if (rope == null) return -1;
        
        // Extract index from name or use GetInstanceID
        // Customize based on your naming convention
        return rope.GetInstanceID();
    }

    /// <summary>
    /// ✅ START/STOP CHECKING COLLISIONS
    /// </summary>
    public void CheckRopeCollision(bool check)
    {
        startCheck = check;
        
        if (check)
        {
            // Reset counters
            _continuousCollisionFrames = 0;
            _continuousNoCollisionFrames = 0;
            _collisionRopes.Clear();
            _ropeNoCollisionFrame.Clear();
            
            Debug.Log("[RopeCollisionHandler] Started checking collisions");
        }
        else
        {
            Debug.Log($"[RopeCollisionHandler] Stopped checking. No-collision frames: {_continuousNoCollisionFrames}");
        }
    }

    /// <summary>
    /// ✅ CHECK IF SPECIFIC PARTICLE IS COLLIDING
    /// </summary>
    public bool RopeParticleIndexIsCollision(int particleIndex)
    {
        if (_contactList == null) return false;
        
        for (int i = 0; i < _contactList.count; i++)
        {
            var contact = _contactList[i];
            
            // Check if this particle is involved in collision
            if (_solver.simplices[contact.bodyA] == particleIndex ||
                _solver.simplices[contact.bodyB] == particleIndex)
            {
                return true;
            }
        }
        
        return false;
    }

    /// <summary>
    /// ✅ CHECK IF SPECIFIC ROPE IS COLLIDING
    /// </summary>
    public bool IsRopeColliding(ObiRope rope)
    {
        int ropeIndex = GetRopeIndex(rope);
        return _collisionRopes.Contains(ropeIndex);
    }

    /// <summary>
    /// ✅ GET NO-COLLISION FRAME COUNT FOR ROPE
    /// </summary>
    public int GetRopeNoCollisionFrames(ObiRope rope)
    {
        int ropeIndex = GetRopeIndex(rope);
        
        if (_ropeNoCollisionFrame.ContainsKey(ropeIndex))
        {
            return _ropeNoCollisionFrame[ropeIndex];
        }
        
        return 0;
    }

    /// <summary>
    /// ✅ ENQUEUE RAYCAST QUERY
    /// Dùng để detect rope khi click
    /// </summary>
    public void EnqueueRaycast(Ray ray, int filter)
    {
        if (_solver == null) return;
        
        // Create identity transform
        var affineTransform = new AffineTransform(
            Vector3.zero,
            Quaternion.identity,
            Vector3.one
        );
        
        // Enqueue spatial query
        _queryIndex = _solver.EnqueueSpatialQuery(
            new QueryShape
            {
                type = QueryShape.QueryType.Ray,
                center = ray.origin,
                size = ray.direction,
                contactOffset = 0.1f,
                maxDistance = 100f,
                filter = filter
            },
            affineTransform
        );
    }

    /// <summary>
    /// ✅ RAYCAST RESULTS CALLBACK
    /// </summary>
    private void Solver_OnSpatialQueryResults(ObiSolver s, ObiNativeQueryResultList queryResults)
    {
        if (queryResults == null || queryResults.count == 0) return;
        
        // Process query results
        for (int i = 0; i < queryResults.count; i++)
        {
            var queryResult = queryResults[i];
            
            if (queryResult.queryIndex == _queryIndex)
            {
                _result = queryResult;
                
                // Get hit rope
                if (s.particleToActor[queryResult.simplexIndex].actor is ObiRope hitRope)
                {
                    Debug.Log($"[Raycast] Hit rope: {hitRope.name} at distance {queryResult.queryPoint}");
                }
            }
        }
    }

    /// <summary>
    /// ✅ GENERIC COLLISION CALLBACK
    /// </summary>
    private void Solver_OnCollision(ObiSolver obiSolver, ObiNativeContactList e)
    {
        // Additional collision handling if needed
    }

    /// <summary>
    /// ✅ GET ALL COLLIDING ROPES
    /// </summary>
    public List<ObiRope> GetCollidingRopes()
    {
        List<ObiRope> collidingRopes = new List<ObiRope>();
        ObiRope[] allRopes = FindObjectsOfType<ObiRope>();
        
        foreach (var rope in allRopes)
        {
            if (IsRopeColliding(rope))
            {
                collidingRopes.Add(rope);
            }
        }
        
        return collidingRopes;
    }

    /// <summary>
    /// ✅ GET COLLISION PAIRS - Biết dây nào đang dính với dây nào
    /// </summary>
    public List<RopeCollisionPair> GetRopeCollisionPairs()
    {
        List<RopeCollisionPair> pairs = new List<RopeCollisionPair>();
        
        if (_contactList == null || !startCheck) return pairs;
        
        HashSet<string> processedPairs = new HashSet<string>();
        
        // ✅ Iterate through all contacts
        for (int i = 0; i < _contactList.count; i++)
        {
            var contact = _contactList[i];
            
            // Get actors involved
            var actorA = _solver.particleToActor[_solver.simplices[contact.bodyA]].actor;
            var actorB = _solver.particleToActor[_solver.simplices[contact.bodyB]].actor;
            
            // Only rope-to-rope collisions
            if (actorA is ObiRope ropeA && actorB is ObiRope ropeB && actorA != actorB)
            {
                // Create unique pair ID to avoid duplicates
                string pairId = GetPairId(ropeA, ropeB);
                
                if (!processedPairs.Contains(pairId))
                {
                    processedPairs.Add(pairId);
                    
                    pairs.Add(new RopeCollisionPair
                    {
                        RopeA = ropeA,
                        RopeB = ropeB,
                        CollisionCount = CountCollisionsBetween(ropeA, ropeB),
                        IsKnot = IsKnotBetween(ropeA, ropeB)
                    });
                }
            }
        }
        
        return pairs;
    }

    /// <summary>
    /// ✅ CHECK IF TWO ROPES FORM A KNOT
    /// Knot = nhiều collision points + collision liên tục qua nhiều frames
    /// </summary>
    public bool IsKnotBetween(ObiRope ropeA, ObiRope ropeB)
    {
        if (_contactList == null) return false;
        
        int collisionCount = CountCollisionsBetween(ropeA, ropeB);
        
        // Knot criteria:
        // 1. At least 3 collision points (ropes wrapped around each other)
        // 2. Collision exists for multiple frames (stable knot)
        return collisionCount >= 3 && _continuousCollisionFrames >= 10;
    }

    /// <summary>
    /// ✅ COUNT COLLISION POINTS BETWEEN TWO ROPES
    /// </summary>
    private int CountCollisionsBetween(ObiRope ropeA, ObiRope ropeB)
    {
        if (_contactList == null) return 0;
        
        int count = 0;
        
        for (int i = 0; i < _contactList.count; i++)
        {
            var contact = _contactList[i];
            
            var actorA = _solver.particleToActor[_solver.simplices[contact.bodyA]].actor;
            var actorB = _solver.particleToActor[_solver.simplices[contact.bodyB]].actor;
            
            // Check if this contact involves both ropes
            if ((actorA == ropeA && actorB == ropeB) || 
                (actorA == ropeB && actorB == ropeA))
            {
                count++;
            }
        }
        
        return count;
    }

    /// <summary>
    /// ✅ GET UNIQUE PAIR ID for rope pair
    /// </summary>
    private string GetPairId(ObiRope ropeA, ObiRope ropeB)
    {
        int idA = ropeA.GetInstanceID();
        int idB = ropeB.GetInstanceID();
        
        // Ensure consistent ordering
        if (idA > idB)
        {
            int temp = idA;
            idA = idB;
            idB = temp;
        }
        
        return $"{idA}_{idB}";
    }

    /// <summary>
    /// ✅ GET ALL KNOTS IN SCENE
    /// </summary>
    public List<RopeCollisionPair> GetAllKnots()
    {
        List<RopeCollisionPair> knots = new List<RopeCollisionPair>();
        
        var allPairs = GetRopeCollisionPairs();
        
        foreach (var pair in allPairs)
        {
            if (pair.IsKnot)
            {
                knots.Add(pair);
            }
        }
        
        return knots;
    }

    /// <summary>
    /// ✅ CHECK IF SPECIFIC ROPE IS IN A KNOT
    /// </summary>
    public bool IsRopeInKnot(ObiRope rope)
    {
        var knots = GetAllKnots();
        
        foreach (var knot in knots)
        {
            if (knot.RopeA == rope || knot.RopeB == rope)
            {
                return true;
            }
        }
        
        return false;
    }

    /// <summary>
    /// ✅ GET ALL ROPES CONNECTED TO A SPECIFIC ROPE
    /// Trả về tất cả dây đang dính với dây này
    /// </summary>
    public List<ObiRope> GetConnectedRopes(ObiRope targetRope)
    {
        List<ObiRope> connectedRopes = new List<ObiRope>();
        
        var allPairs = GetRopeCollisionPairs();
        
        foreach (var pair in allPairs)
        {
            if (pair.RopeA == targetRope && !connectedRopes.Contains(pair.RopeB))
            {
                connectedRopes.Add(pair.RopeB);
            }
            else if (pair.RopeB == targetRope && !connectedRopes.Contains(pair.RopeA))
            {
                connectedRopes.Add(pair.RopeA);
            }
        }
        
        return connectedRopes;
    }

    /// <summary>
    /// ✅ DEBUG GUI
    /// </summary>
    private void OnGUI()
    {
        if (!showDebugInfo) return;
        
        GUILayout.BeginArea(new Rect(10, 10, 400, 400));
        GUILayout.Box("Rope Collision Debug");
        GUILayout.Label($"Checking: {startCheck}");
        GUILayout.Label($"Collision Frames: {_continuousCollisionFrames}");
        GUILayout.Label($"No-Collision Frames: {_continuousNoCollisionFrames}");
        GUILayout.Label($"Colliding Ropes: {_collisionRopes.Count}");
        GUILayout.Label($"Untangled: {IsUntangled}");
        
        GUILayout.Space(10);
        GUILayout.Label("=== Collision Pairs ===");
        
        var pairs = GetRopeCollisionPairs();
        foreach (var pair in pairs)
        {
            GUILayout.Label(pair.ToString());
        }
        
        GUILayout.Space(10);
        GUILayout.Label($"=== Knots: {GetAllKnots().Count} ===");
        
        var knots = GetAllKnots();
        foreach (var knot in knots)
        {
            GUILayout.Label($"🔴 {knot.ToString()}");
        }
        
        GUILayout.EndArea();
    }
}

/// <summary>
/// Query result wrapper
/// </summary>
public struct QueryResult
{
    public int QueryIndex;
    public Vector3 QueryPoint;
    public int SimplexIndex;
}

/// <summary>
/// ✅ ROPE COLLISION PAIR - Thông tin chi tiết về 2 dây đang dính nhau
/// </summary>
public struct RopeCollisionPair
{
    /// <summary>Dây thứ nhất</summary>
    public ObiRope RopeA;
    
    /// <summary>Dây thứ hai</summary>
    public ObiRope RopeB;
    
    /// <summary>Số điểm collision giữa 2 dây</summary>
    public int CollisionCount;
    
    /// <summary>Có phải là knot không (quấn chặt)</summary>
    public bool IsKnot;
    
    public override string ToString()
    {
        string knotStatus = IsKnot ? "KNOT" : "collision";
        return $"{RopeA.name} <-> {RopeB.name} ({CollisionCount} contacts, {knotStatus})";
    }
}

