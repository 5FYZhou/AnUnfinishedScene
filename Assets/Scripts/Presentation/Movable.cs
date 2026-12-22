using System.Collections.Generic;
using UnityEngine;

namespace Unfinished.Presentation
{
public class Movable : MonoBehaviour
{
    [Header("Move Limits")]
    private Vector3 initPos;
    public float maxUp = 1f;
    public float maxDown = 1f;
    public float maxLeft = 1f;
    public float maxRight = 1f;
    public float maxForward = 1f;
    public float maxBackward = 1f;

    [Header("Highlight")]
    public Color highlightColor;

    public bool MOVABLE ;
    private Renderer rend;
    private List<Renderer> childRenderers = new List<Renderer>();
    private List<int> colorPropIds = new List<int>();
    private List<Color> originalColors = new List<Color>();

    public Vector3 InitPos { get => initPos; set => initPos = value; }

    void Awake()
    {
        rend = GetComponent<Renderer>();
        InitPos = transform.position;
        GetAllRenderers();
    }

    public void Highlight()
    {
        for (int i = 0; i < childRenderers.Count; i++)
        {
            updateColors(childRenderers[i], colorPropIds[i], highlightColor);
        }
    }
    public void ClearHighlight()
    {
        for(int i = 0; i < childRenderers.Count; i++)
        {
            updateColors(childRenderers[i], colorPropIds[i], originalColors[i]);
        }          
    }
    void updateColors(Renderer render, int propId, Color realColor)
    {
        if (render == null) return;
        MaterialPropertyBlock propBlock = new MaterialPropertyBlock();
        render.GetPropertyBlock(propBlock);
        propBlock.SetColor(propId, realColor);
        render.SetPropertyBlock(propBlock);
    }
    void GetAllRenderers()
    {
        childRenderers.Clear();
        colorPropIds.Clear();
        originalColors.Clear();

        if (rend != null)
            AddRenderer(rend);

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            if (renderer != rend)
                AddRenderer(renderer);
        }
    }

    void AddRenderer(Renderer renderer)
    {
        if (renderer == null) return;
        Material mat = renderer.sharedMaterial;
        if (mat == null) return;

        string propName = null;
        if (mat.HasProperty("_BaseColor")) propName = "_BaseColor";
        else if (mat.HasProperty("_baseColor")) propName = "_baseColor";
        if (propName == null) return;

        childRenderers.Add(renderer);
        colorPropIds.Add(Shader.PropertyToID(propName));
        originalColors.Add(mat.GetColor(propName));
    }


}
}
