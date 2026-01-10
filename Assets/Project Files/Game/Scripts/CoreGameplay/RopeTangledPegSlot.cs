using UnityEngine;

public class RopeTangledPegSlot : MonoBehaviour
{
    public RopeTangledPeg currentPeg;
    public Color tintColor;
    
    // Grid position
    private int gridX;
    private int gridY;

    private Material instance;
    private Color normalColor;

    void Awake()
    {
        instance = GetComponent<Renderer>().material;
        normalColor = instance.color;
    }
    
    /// <summary>
    /// ✅ SET GRID POSITION - Called by RopeGridSystem
    /// </summary>
    public void SetGridPosition(int x, int y)
    {
        gridX = x;
        gridY = y;
        gameObject.name = $"Slot_({x},{y})";
    }
    
    /// <summary>
    /// ✅ GET GRID POSITION
    /// </summary>
    public Vector2Int GetGridPosition()
    {
        return new Vector2Int(gridX, gridY);
    }

    public void Tint()
    {
        instance.color = tintColor;
    }

    public void ResetColor()
    {
        instance.color = normalColor;
    }

    void OnDestroy()
    {
        Destroy(instance);
    }
}