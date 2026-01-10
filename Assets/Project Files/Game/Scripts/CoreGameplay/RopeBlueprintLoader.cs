using UnityEngine;
using Obi;
using System.Collections.Generic;

/// <summary>
/// Rope Blueprint Loader - load và generate rope blueprints
/// Dùng để tạo rope với particle positions được bake sẵn
/// </summary>
public class RopeBlueprintLoader : MonoBehaviour
{
    [Header("Blueprint Settings")]
    [SerializeField] private float ropeThickness = 0.1f;
    [SerializeField] private float resolution = 0.5f;
    [SerializeField] private int poolSize = 3;
    
    [Header("Prefabs")]
    [SerializeField] private ObiRope ropePrefab;
    
    // Blueprint cache
    private Dictionary<string, ObiRopeBlueprint> _blueprintCache = new Dictionary<string, ObiRopeBlueprint>();
    
    /// <summary>
    /// ✅ CREATE BLUEPRINT FROM PARTICLE POSITIONS
    /// </summary>
    public ObiRopeBlueprint CreateBlueprintFromPositions(
        List<Vector3> particlePositions, 
        string blueprintName = "CustomRope")
    {
        // Check cache
        if (_blueprintCache.ContainsKey(blueprintName))
        {
            return _blueprintCache[blueprintName];
        }
        
        // Create new blueprint
        ObiRopeBlueprint blueprint = ScriptableObject.CreateInstance<ObiRopeBlueprint>();
        blueprint.name = blueprintName;
        
        // ✅ GENERATE PATH FROM PARTICLES
        ObiPath path = new ObiPath();
        path.Clear();
        
        for (int i = 0; i < particlePositions.Count; i++)
        {
            Vector3 pos = particlePositions[i];
            Vector3 tangent = Vector3.forward * 0.1f;
            
            // Add control point with correct parameters
            path.AddControlPoint(
                position: pos,
                inTangentVector: -tangent,
                outTangentVector: tangent,
                normal: Vector3.up,
                mass: 1f,
                rotationalMass: 1f,
                thickness: ropeThickness,
                filter: 1,
                color: Color.white,
                name: $"Point_{i}"
            );
        }
        
        path.FlushEvents();
        
        // ✅ GENERATE BLUEPRINT
        blueprint.path = path;
        blueprint.resolution = resolution;
        blueprint.thickness = ropeThickness;
        blueprint.pooledParticles = poolSize;
        
        // Generate particles
        blueprint.GenerateImmediate();
        
        // Cache blueprint
        _blueprintCache[blueprintName] = blueprint;
        
        Debug.Log($"[BlueprintLoader] Created blueprint '{blueprintName}' with {particlePositions.Count} points");
        
        return blueprint;
    }
    
    /// <summary>
    /// ✅ CREATE STRAIGHT ROPE BLUEPRINT
    /// </summary>
    public ObiRopeBlueprint CreateStraightRope(Vector3 start, Vector3 end, int segments = 10)
    {
        List<Vector3> positions = new List<Vector3>();
        
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            Vector3 pos = Vector3.Lerp(start, end, t);
            positions.Add(pos);
        }
        
        string blueprintName = $"StraightRope_{start}_{end}";
        return CreateBlueprintFromPositions(positions, blueprintName);
    }
    
    /// <summary>
    /// ✅ CREATE CURVED ROPE BLUEPRINT
    /// </summary>
    public ObiRopeBlueprint CreateCurvedRope(
        Vector3 start, 
        Vector3 end, 
        Vector3 controlPoint, 
        int segments = 20)
    {
        List<Vector3> positions = new List<Vector3>();
        
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            
            // Quadratic Bezier curve
            Vector3 pos = Mathf.Pow(1 - t, 2) * start +
                         2 * (1 - t) * t * controlPoint +
                         Mathf.Pow(t, 2) * end;
            
            positions.Add(pos);
        }
        
        string blueprintName = $"CurvedRope_{start}_{end}";
        return CreateBlueprintFromPositions(positions, blueprintName);
    }
    
    /// <summary>
    /// ✅ LOAD BLUEPRINT FROM ROPE ELEMENT DATA
    /// </summary>
    public ObiRopeBlueprint LoadBlueprintFromData(RopeElementData data, int ropeIndex)
    {
        List<Vector3> positions = ropeIndex == 0 
            ? data.particlePositionsData 
            : data.particlePositionsData2;
        
        if (positions == null || positions.Count == 0)
        {
            Debug.LogWarning($"[BlueprintLoader] No particle data for rope {ropeIndex}");
            return null;
        }
        
        string blueprintName = $"Rope_{data.g1Uid}_{data.g2Uid}_{ropeIndex}";
        return CreateBlueprintFromPositions(positions, blueprintName);
    }
    
    /// <summary>
    /// ✅ APPLY BLUEPRINT TO ROPE
    /// </summary>
    public void ApplyBlueprintToRope(ObiRope rope, ObiRopeBlueprint blueprint)
    {
        if (rope == null || blueprint == null)
        {
            Debug.LogError("[BlueprintLoader] Rope or blueprint is null");
            return;
        }
        
        rope.ropeBlueprint = blueprint;
        
        Debug.Log($"[BlueprintLoader] Applied blueprint '{blueprint.name}' to rope '{rope.name}'");
    }
    
    /// <summary>
    /// ✅ SAVE CURRENT ROPE SHAPE
    /// </summary>
    public List<Vector3> SaveRopeShape(ObiRope rope)
    {
        if (rope == null || rope.solver == null)
        {
            Debug.LogError("[BlueprintLoader] Cannot save rope shape - rope or solver is null");
            return new List<Vector3>();
        }
        
        List<Vector3> positions = new List<Vector3>();
        
        // Get all particle positions
        for (int i = 0; i < rope.activeParticleCount; i++)
        {
            int solverIndex = rope.solverIndices[i];
            Vector3 worldPos = rope.solver.transform.TransformPoint(rope.solver.positions[solverIndex]);
            positions.Add(worldPos);
        }
        
        Debug.Log($"[BlueprintLoader] Saved {positions.Count} particle positions from rope '{rope.name}'");
        
        return positions;
    }
    
    /// <summary>
    /// ✅ CLEAR BLUEPRINT CACHE
    /// </summary>
    public void ClearCache()
    {
        foreach (var blueprint in _blueprintCache.Values)
        {
            if (blueprint != null)
            {
                Destroy(blueprint);
            }
        }
        
        _blueprintCache.Clear();
        Debug.Log("[BlueprintLoader] Cleared blueprint cache");
    }
}