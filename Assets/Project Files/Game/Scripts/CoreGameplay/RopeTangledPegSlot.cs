using UnityEngine;

public class RopeTangledPegSlot : MonoBehaviour
{
    public RopeTangledPeg currentPeg;
    public Color tintColor;

    private Material instance;
    private Color normalColor;

    void Awake()
    {
        instance = GetComponent<Renderer>().material;
        normalColor = instance.color;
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