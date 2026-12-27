using Unfinished.Data;
using Unfinished.Logic;
using Unfinished.Logic.UI;
using Unfinished.Presentation.Root;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Unfinished.Presentation.UI
{
    public class UIMgr : MonoBehaviour, ISceneRoot, IRenderTicked, IUIView
    {
        public int Order => SceneOrder.Entry + 1;

        [Tooltip("放置皮影的菜单面板")]
        public GameObject spawnMenu;

        [Tooltip("对话面板根节点")]
        public GameObject dialogueRoot;

        private DialogueUI _dialogue;
        private UILogic _logic;

        private void OnEnable()
        {
            GameRoot.Instance.RegisterSceneRoot(this);
        }

        private void OnDisable()
        {
            _logic?.Unsubscribe();
            _logic = null;
            _dialogue = null;
            GameRoot.Instance.UnregisterSceneRoot(this);
        }

        public void Attach()
        {
            _dialogue = dialogueRoot != null ? dialogueRoot.GetComponent<DialogueUI>() : null;
            if (_dialogue == null || !_dialogue.HasTextComponent)
                Debug.LogError("UIMgr: 对话面板缺少 DialogueUI 或文本组件，跳过开场对话");
            else
                _dialogue.SetText(string.Empty);

            bool levelOk = SceneName.TryGetLevelId(SceneManager.GetActiveScene().name, out int levelId);
            if (!levelOk) Debug.LogError("UIMgr: 无法解析关卡 id，跳过开场对话");

            bool canDialogue = levelOk && _dialogue != null && _dialogue.HasTextComponent;
            DialogueConfig config = canDialogue ? DialogueTable.Get(levelId) : default;

            _logic = new UILogic(GameRoot.Instance.GameManager, this, in config);
            _logic.Subscribe();
            _logic.Begin();
        }

        public void RenderTick(float deltaTime, in InputSnapshot input)
        {
            if (_logic == null) return;

            UIFrame frame = _logic.Tick(deltaTime, in input);
            if (frame.HasDialogueText) _dialogue?.SetText(frame.DialogueText);
        }

        public void SetSpawnMenu(bool show)
        {
            if (spawnMenu != null) spawnMenu.SetActive(show);
        }

        public void SetDialoguePanel(bool show)
        {
            if (dialogueRoot != null) dialogueRoot.SetActive(show);
        }
    }
}
