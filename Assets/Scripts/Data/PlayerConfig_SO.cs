using UnityEngine;

namespace Unfinished.Data
{
[CreateAssetMenu(fileName = "PlayerConfig_SO", menuName = "Material Sprite SO/Player Config SO")]
public class PlayerConfig_SO : ScriptableObject
{
    [Tooltip("水平移动速度（单位/秒）；0 表示不移动")]
    [Min(0f)] public float moveSpeed = 1f;

    [Tooltip("起跳初速度（单位/秒）；0 表示不跳")]
    [Min(0f)] public float jumpSpeed = 4f;

    public PlayerConfig ToConfig() => new PlayerConfig(moveSpeed, jumpSpeed);
}
}
