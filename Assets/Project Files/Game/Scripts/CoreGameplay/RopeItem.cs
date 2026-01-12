using System.Linq;
using UnityEngine;
using Obi;
using Sirenix.OdinInspector;

/// <summary>
/// RopeItem - Encapsulates all references for a single rope
/// Used by RopeGroupItem to access rope components easily
/// </summary>
public class RopeItem : MonoBehaviour
{
    [Header("Obi Components")]
    [SerializeField] private ObiRope rope;
    [SerializeField] private ObiRopeCursor cursor;
    [SerializeField] private ObiPathSmoother pathSmoother;
    [SerializeField] private ObiRopeExtrudedRenderer extrudedRenderer;
    
    [Header("Connected Pegs")]
    [SerializeField] private RopeTangledPeg pegStart;
    [SerializeField] private RopeTangledPeg pegEnd;
    
    // ✅ Properties for easy access
    public ObiRope Rope => rope;
    public ObiRopeCursor Cursor => cursor;
    public ObiPathSmoother PathSmoother => pathSmoother;
    public ObiRopeExtrudedRenderer ExtrudedRenderer => extrudedRenderer;
    
    [ShowInInspector, ReadOnly]
    public ObiParticleAttachment particleAttachmentStart;
    [ShowInInspector, ReadOnly]
    public ObiParticleAttachment particleAttachmentEnd;
    
    public RopeTangledPeg PegStart => pegStart;
    public RopeTangledPeg PegEnd => pegEnd;
    
    // ✅ Convenience properties
    public bool IsActive => rope != null && rope.gameObject.activeInHierarchy;
    public float RestLength => rope != null ? rope.restLength : 0f;
    public bool IsLoaded => rope != null && rope.isLoaded;
    
    // ✅ Helper methods
    public void SetActive(bool active)
    {
        if (rope != null)
            rope.gameObject.SetActive(active);
    }
    
    public void SetPegs(RopeTangledPeg start, RopeTangledPeg end)
    {
        pegStart = start;
        pegEnd = end;
    }
    
    public void SetAttachments()
    {
        ObiParticleAttachment attachment1 = gameObject.AddComponent<ObiParticleAttachment>();
        attachment1.target = PegStart.transform;
        attachment1.particleGroup = Rope.ropeBlueprint.groups[0]; // Start group
        attachment1.attachmentType = ObiParticleAttachment.AttachmentType.Dynamic;
        attachment1.breakThreshold = float.PositiveInfinity; // ✅ INFINITY - Never break!
        
        ObiParticleAttachment attachment2 = gameObject.AddComponent<ObiParticleAttachment>();
        attachment2.target = PegEnd.transform;
        attachment2.particleGroup = Rope.ropeBlueprint.groups.Last(); // End group
        attachment2.attachmentType = ObiParticleAttachment.AttachmentType.Dynamic;
        attachment2.breakThreshold = float.PositiveInfinity; // ✅ INFINITY - Never break!
    }
    
    public float CalculateLength()
    {
        return rope != null ? rope.CalculateLength() : 0f;
    }
    
    // public void SetSourceMu
}