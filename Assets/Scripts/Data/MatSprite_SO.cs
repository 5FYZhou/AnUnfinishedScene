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
}
}
