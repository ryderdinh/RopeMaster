using UnityEngine;

/// <summary>
/// ✅ GRID SETUP HELPER - Giúp visualize và test grid
/// Attach vào GameObject bất kỳ để test grid system
/// </summary>
public class GridSetupHelper : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RopeGridSystem gridSystem;
    
    [Header("Test Settings")]
    [SerializeField] private bool autoFindGrid = true;
    [SerializeField] private bool showLabels = true;
    
    [Header("Test Pegs")]
    [SerializeField] private Transform[] testPegs;
    
    private void Start()
    {
        if (autoFindGrid && gridSystem == null)
        {
            gridSystem = FindObjectOfType<RopeGridSystem>();
        }
        
        if (gridSystem == null)
        {
            Debug.LogError("[GridHelper] RopeGridSystem not found!");
            return;
        }
        
        LogGridInfo();
        
        if (testPegs != null && testPegs.Length > 0)
        {
            SnapPegsToGrid();
        }
    }
    
    /// <summary>
    /// ✅ LOG GRID INFORMATION
    /// </summary>
    private void LogGridInfo()
    {
        Debug.Log("========== GRID SYSTEM INFO ==========");
        Debug.Log($"Grid Size: {GetGridWidth()}x{GetGridHeight()}");
        Debug.Log($"Cell Size: {GetCellSize()}");
        Debug.Log($"Grid Origin: {GetGridOrigin()}");
        Debug.Log($"Total Cells: {GetGridWidth() * GetGridHeight()}");
        Debug.Log("======================================");
        
        // Test some conversions
        Vector3 center = gridSystem.GridToWorld(GetGridWidth() / 2, GetGridHeight() / 2);
        Debug.Log($"Grid Center ({GetGridWidth()/2}, {GetGridHeight()/2}) → World: {center}");
    }
    
    /// <summary>
    /// ✅ SNAP PEGS TO NEAREST GRID CELL
    /// </summary>
    private void SnapPegsToGrid()
    {
        Debug.Log("========== SNAPPING PEGS TO GRID ==========");
        
        for (int i = 0; i < testPegs.Length; i++)
        {
            if (testPegs[i] == null) continue;
            
            Vector3 currentPos = testPegs[i].position;
            Vector2Int gridPos = gridSystem.WorldToGrid(currentPos);
            Vector3 snappedPos = gridSystem.GridToWorld(gridPos.x, gridPos.y);
            
            testPegs[i].position = snappedPos;
            
            Debug.Log($"Peg {i}: {currentPos} → Grid({gridPos.x},{gridPos.y}) → {snappedPos}");
        }
        
        Debug.Log("===========================================");
    }
    
    /// <summary>
    /// ✅ GIZMOS - Draw grid coordinates
    /// </summary>
    private void OnDrawGizmos()
    {
        if (!showLabels || gridSystem == null) return;
        
        for (int x = 0; x < GetGridWidth(); x++)
        {
            for (int y = 0; y < GetGridHeight(); y++)
            {
                Vector3 worldPos = gridSystem.GridToWorld(x, y);
                
                #if UNITY_EDITOR
                UnityEditor.Handles.Label(
                    worldPos + Vector3.up * 0.1f, 
                    $"({x},{y})",
                    new GUIStyle() 
                    { 
                        normal = new GUIStyleState() { textColor = Color.white },
                        fontSize = 10,
                        alignment = TextAnchor.MiddleCenter
                    }
                );
                #endif
            }
        }
    }
    
    // Helper methods to get grid properties via reflection
    private int GetGridWidth()
    {
        var field = typeof(RopeGridSystem).GetField("gridWidth", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return field != null ? (int)field.GetValue(gridSystem) : 10;
    }
    
    private int GetGridHeight()
    {
        var field = typeof(RopeGridSystem).GetField("gridHeight", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return field != null ? (int)field.GetValue(gridSystem) : 10;
    }
    
    private float GetCellSize()
    {
        var field = typeof(RopeGridSystem).GetField("cellSize", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return field != null ? (float)field.GetValue(gridSystem) : 1f;
    }
    
    private Vector3 GetGridOrigin()
    {
        var field = typeof(RopeGridSystem).GetField("gridOrigin", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return field != null ? (Vector3)field.GetValue(gridSystem) : Vector3.zero;
    }
}

