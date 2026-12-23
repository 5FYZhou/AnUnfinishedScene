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

/// <summary>
/// 一个可由 UI 放置的皮影条目，字段对应 GGJ 的 Constants.castInfor。
/// </summary>
[System.Serializable]
public class CastSpawnPair
{
    [Tooltip("皮影名称，同时作为点击后生成的实例名（影子系统按此名匹配 SO）")]
    public string castName;

    [Tooltip("要生成的皮影预制体（Resources 路径由 prefab 自身决定，这里直接引用）")]
    public GameObject prefab;

    [Tooltip("UI 图标的 Resources 相对路径（不含 Assets/Resources/ 与扩展名）；Multiple 贴图用 #子图名 指定子 sprite，留空则不加载图标")]
    public string iconPath;

    [Tooltip("是否可由 Movable 拖动")]
    public bool isMovable = true;

    [Tooltip("生成实例的 Tag")]
    public string tag = "Untagged";

    [Tooltip("生成实例相对父节点的缩放")]
    public Vector3 scaleXYZ = Vector3.one;

    [Tooltip("生成时相对放置父节点（spawnParent）的初始位置，对齐 DefaultShadow 里的默认摆位")]
    public Vector3 initPosition;

    [Tooltip("界面上显示的边界 X/Y（保留 GGJ 字段，供 Movable 使用）")]
    public Vector2 BorderXY;

    [Tooltip("生成时沿 Z 轴向幕后推的距离 = -BorderZ.x（保留 GGJ 字段）")]
    public Vector2 BorderZ;
}
}
