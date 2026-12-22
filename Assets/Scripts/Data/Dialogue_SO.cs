using System.Collections.Generic;
using UnityEngine;

namespace Unfinished.Data
{
[CreateAssetMenu(
    fileName = "Dialogue_SO",
    menuName = "Material Sprite SO/Dialogue SO"
)]
public class Dialogue_SO : ScriptableObject
{
    [Tooltip("开场对话，每一项为一句，按列表顺序播放")]
    public List<string> sentences = new();
}
}
