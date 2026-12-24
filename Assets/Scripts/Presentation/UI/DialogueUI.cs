using System.Reflection;
using Unfinished.Data;
using Unfinished.Logic;
using Unfinished.Presentation.Root;
using UnityEngine;

namespace Unfinished.Presentation.UI
{
    public class DialogueUI : MonoBehaviour, ISceneRoot, IRenderTicked
    {
        public int Order => SceneOrder.Entry + 1;

        private void OnEnable() => GameRoot.Instance.RegisterSceneRoot(this);
        private void OnDisable() => GameRoot.Instance.UnregisterSceneRoot(this);

        [Tooltip("开场对话内容 SO；留空或没有句子时直接结束对话")]
        public Dialogue_SO dialogue;

        [Tooltip("对话文本组件，拖入 Dialogue 下的 Text (TMP)")]
        public Transform textComponent;

        [Tooltip("对话面板根节点；留空则用本组件所在节点")]
        public GameObject dialogueRoot;

        [Tooltip("逐字出现速度（字/秒）")]
        [Min(1f)]
        public float charsPerSecond = 30f;

        private PropertyInfo _textProperty;
        private Component _textTarget;
        private GameRoot _gameRoot;
        private GameObject _root;
        private bool _attached;
        private bool _finished;
        private int _sentenceIndex;
        private string _current = string.Empty;
        private float _visibleChars;
        private int _shownChars;

        public void Attach()
        {
            if (_attached) return;
            _attached = true;

            _gameRoot = GameRoot.Instance;
            _root = dialogueRoot != null ? dialogueRoot : gameObject;
            _root.SetActive(true);

            if (textComponent != null)
                FindTextComponent();

            if (_textProperty == null)
            {
                Debug.LogError("DialogueUI: 未找到可写入的文本组件（需要 TextMeshProUGUI 或 Text），跳过开场对话");
                Finish();
                return;
            }

            int first = NextNonEmpty(0);
            if (dialogue == null || dialogue.sentences == null || first >= dialogue.sentences.Count)
            {
                Finish();
                return;
            }

            _gameRoot.GameManager.ChangeState(GameState.Dialogue);
            StartSentence(first);
        }

        public void RenderTick(float deltaTime, in InputSnapshot input)
        {
            if (!_attached || _finished) return;

            if (_shownChars < _current.Length)
            {
                _visibleChars += Mathf.Max(0f, charsPerSecond) * deltaTime;
                int count = Mathf.Min(_current.Length, Mathf.FloorToInt(_visibleChars));
                if (count != _shownChars)
                {
                    _shownChars = count;
                    SetText(_current.Substring(0, count));
                }
            }

            if (input.SubmitPressed)
                Advance();
        }

        private void Advance()
        {
            if (_shownChars < _current.Length)
            {
                _shownChars = _current.Length;
                _visibleChars = _current.Length;
                SetText(_current);
                return;
            }

            int next = NextNonEmpty(_sentenceIndex + 1);
            if (dialogue == null || dialogue.sentences == null || next >= dialogue.sentences.Count)
            {
                Finish();
                return;
            }

            StartSentence(next);
        }

        private void StartSentence(int index)
        {
            _sentenceIndex = index;
            _current = dialogue.sentences[index] ?? string.Empty;
            _visibleChars = 0f;
            _shownChars = 0;
            SetText(string.Empty);
        }

        private int NextNonEmpty(int start)
        {
            if (dialogue == null || dialogue.sentences == null) return int.MaxValue;

            int i = start;
            while (i < dialogue.sentences.Count && string.IsNullOrEmpty(dialogue.sentences[i])) i++;
            return i;
        }

        private void Finish()
        {
            _finished = true;
            if (_root != null) _root.SetActive(false);
            if (_gameRoot != null) _gameRoot.GameManager.ChangeState(GameState.Backstage);
        }

        private void SetText(string value)
        {
            if (_textProperty == null || _textTarget == null) return;
            _textProperty.SetValue(_textTarget, value);
        }

        //TMP 与 UGUI Text 都以 string text 暴露正文，按属性探测即可兼容两者
        private void FindTextComponent()
        {
            Component[] candidates = textComponent.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < candidates.Length; i++)
            {
                Component c = candidates[i];
                if (c == null) continue;

                PropertyInfo prop = c.GetType().GetProperty("text");
                if (prop == null || !prop.CanWrite || prop.PropertyType != typeof(string)) continue;

                _textProperty = prop;
                _textTarget = c;
                return;
            }
        }
    }
}
