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
        foreach (Renderer childRend in childRenderers)
        {
            updateColors(childRend, highlightColor);
        }
    }
    public void ClearHighlight()
    {
        for(int i = 0; i < childRenderers.Count; i++)
        {
            updateColors(childRenderers[i], originalColors[i]);
        }          
    }
    void updateColors(Renderer render,Color realColor)
    {
        if (render == null) return;
        MaterialPropertyBlock propBlock = new MaterialPropertyBlock();
        render.GetPropertyBlock(propBlock);
       propBlock.SetColor("_baseColor", realColor);
        render.SetPropertyBlock(propBlock);
    }
    void GetAllRenderers()
    {
        childRenderers.Clear();
        // 添加自身的Renderer
        if (rend != null)
        {
            childRenderers.Add(rend);
            originalColors.Add(rend.material.GetColor("_baseColor"));
        }

        // 添加所有子物体的Renderer
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            if (renderer != rend) // 跳过自身（如果已经添加过）
            {
                childRenderers.Add(renderer);
                originalColors.Add(renderer.material.GetColor("_baseColor"));
            }
        }
    }


}
}
