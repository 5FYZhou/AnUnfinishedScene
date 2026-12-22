using System.Collections.Generic;
using UnityEngine;

namespace Unfinished.Data
{
[CreateAssetMenu(
    fileName = "MaterialSprite_SO",
    menuName = "Material Sprite SO/new"
)]
public class MatSprite_SO : ScriptableObject
{
    public List<MaterialSpritePair> pairs = new();
}

[System.Serializable]
public class MaterialSpritePair
{
    public string name;
    public Sprite sprite;
    [Tooltip("生成的影子碰撞体是否为触发器")]
    public bool isTrigger = false;
    [Tooltip("生成的影子 Tag，默认 Untagged")]
    [TagSelector]
    public string tag = "Untagged";
    [Tooltip("生成影子的 Order in Layer，越大越靠前")]
    public int orderInLayer = 0;
}

public class TagSelectorAttribute : PropertyAttribute
{
}
}
