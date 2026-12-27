using Unfinished.Logic;
using Unfinished.Presentation.Root;
using UnityEngine;

namespace Unfinished.Presentation.UI
{
    public class UIMgr : MonoBehaviour, ISceneRoot, IRenderTicked
    {
        public int Order => SceneOrder.Entry + 1;

        [Tooltip("放置皮影的菜单面板")]
        public GameObject spawnMenu;

        [Tooltip("对话面板根节点")]
        public GameObject dialogueRoot;

        [Tooltip("主相机：当它启用时显示放置菜单；留空则仅按游戏状态控制")]
        public Camera mainCamera;

        private DialogueUI _dialogue;

        private void OnEnable()
        {
            EventCenter.GameStateChanged += OnGameStateChanged;
            GameRoot.Instance.RegisterSceneRoot(this);
        }

        private void OnDisable()
        {
            EventCenter.GameStateChanged -= OnGameStateChanged;
            GameRoot.Instance.UnregisterSceneRoot(this);
            _dialogue = null;
        }

        public void Attach()
        {
            Apply(GameRoot.Instance.GameManager.CurrentState);

            if (dialogueRoot != null)
                _dialogue = dialogueRoot.GetComponent<DialogueUI>();

            if (_dialogue != null)
                _dialogue.Init();
            else
                Debug.LogError("UIMgr: 对话面板未挂 DialogueUI，跳过开场对话");
        }

        public void RenderTick(float deltaTime, in InputSnapshot input)
        {
            _dialogue?.Tick(deltaTime, in input);
        }

        private void OnGameStateChanged(GameState state, EventCenter.GameStateFlags flags)
        {
            Apply(state);
        }

        private void Apply(GameState state)
        {
            bool showSpawn = state == GameState.Backstage &&
                (mainCamera == null || mainCamera.enabled);
            if (spawnMenu != null) spawnMenu.SetActive(showSpawn);
            if (dialogueRoot != null) dialogueRoot.SetActive(state == GameState.Dialogue);
        }
    }
}
