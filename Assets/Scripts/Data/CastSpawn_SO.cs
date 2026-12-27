using System.Collections.Generic;
using UnityEngine;

namespace Unfinished.Data
{
[CreateAssetMenu(
    fileName = "CastSpawn_SO",
    menuName = "Material Sprite SO/Cast Spawn SO"
)]
public class CastSpawn_SO : ScriptableObject
{
    public List<CastSpawnPair> casts = new();
}

[System.Serializable]
public class CastSpawnPair
{
    [Tooltip("要生成的皮影预制体")]
    public GameObject prefab;

    [Tooltip("按钮上显示的图标")]
    public Sprite sprite;
}
}
