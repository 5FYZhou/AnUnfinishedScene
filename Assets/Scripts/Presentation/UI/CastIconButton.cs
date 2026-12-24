using Unfinished.Logic;
using UnityEngine;

namespace Unfinished.Presentation.UI
{
    /// <summary>
    /// 皮影图标按钮：替代 GGJ 的 buttonManager。
    /// 挂在图标按钮上，点击时用自身名字（对应配置索引）发出生成事件；
    /// 若置了 consumeOnClick，则生成后隐藏自己（GGJ 里图标被销毁的行为）。
    /// </summary>
    public class CastIconButton : MonoBehaviour
    {
        [Tooltip("图标名字是否为配置索引（默认用 int.Parse(游戏对象名)）")]
        public bool nameIsIndex = true;

        [Tooltip("点击生成后是否隐藏该图标（可重复放置请保持 false）")]
        public bool hideOnClick = false;

        [Tooltip("手动指定的索引；nameIsIndex 为 false 时生效")]
        public int fixedIndex = 0;

        public void OnClicked()
        {
            int index = fixedIndex;
            if (nameIsIndex && !int.TryParse(gameObject.name, out index))
            {
                Debug.LogWarning($"CastIconButton: 无法从名字「{gameObject.name}」解析索引，改用 fixedIndex={fixedIndex}");
                index = fixedIndex;
            }

            EventCenter.CallSpawnCastByIndex(index);

            if (hideOnClick)
                gameObject.SetActive(false);
        }
    }
}
