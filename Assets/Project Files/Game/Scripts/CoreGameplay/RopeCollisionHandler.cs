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
                
                if (showDebugInfo)
                {
                    Debug.Log($"[Collision] {ropeA.name} <-> {ropeB.name} at particle {contact.bodyA}/{contact.bodyB}");
                }
            }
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
    /// ✅ DEBUG GUI
    /// </summary>
    private void OnGUI()
    {
        if (!showDebugInfo) return;
        
        GUILayout.BeginArea(new Rect(10, 10, 300, 200));
        GUILayout.Box("Rope Collision Debug");
        GUILayout.Label($"Checking: {startCheck}");
        GUILayout.Label($"Collision Frames: {_continuousCollisionFrames}");
        GUILayout.Label($"No-Collision Frames: {_continuousNoCollisionFrames}");
        GUILayout.Label($"Colliding Ropes: {_collisionRopes.Count}");
        GUILayout.Label($"Untangled: {IsUntangled}");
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