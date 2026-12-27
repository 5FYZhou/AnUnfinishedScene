using TMPro;
using UnityEngine;

namespace Unfinished.Presentation.UI
{
    public class DialogueUI : MonoBehaviour
    {
        [Tooltip("对话文本组件，拖入 Dialogue 下的 Text (TMP)")]
        public TMP_Text textComponent;

        public bool HasTextComponent => textComponent != null;

        public void SetText(string value)
        {
            if (textComponent != null) textComponent.text = value;
        }
    }
}
