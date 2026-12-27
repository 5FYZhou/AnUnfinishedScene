using Unfinished.Data;
using Unfinished.Logic.Game;

namespace Unfinished.Logic.UI
{
    public readonly struct UIFrame
    {
        public readonly bool HasDialogueText;
        public readonly string DialogueText;

        public UIFrame(string text)
        {
            HasDialogueText = text != null;
            DialogueText = text;
        }
    }

    public sealed class UILogic
    {
        private readonly GameManager _gameManager;
        private readonly IUIView _view;
        private readonly DialogueLogic _dialogue;
        private bool _subscribed;

        public UILogic(GameManager gameManager, IUIView view, in DialogueConfig config)
        {
            _gameManager = gameManager;
            _view = view;
            _dialogue = new DialogueLogic(in config);
        }

        public void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            EventCenter.GameStateChanged += OnGameStateChanged;
            Apply(_gameManager.CurrentState);
        }

        public void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            EventCenter.GameStateChanged -= OnGameStateChanged;
        }

        public void Begin()
        {
            _gameManager.ChangeState(_dialogue.Finished ? GameState.Backstage : GameState.Dialogue);
            Apply(_gameManager.CurrentState);
        }

        public UIFrame Tick(float deltaTime, in InputSnapshot input)
        {
            if (_dialogue.Finished) return default;

            DialogueFrame frame = _dialogue.Tick(deltaTime, in input);
            if (frame.Finished) _gameManager.ChangeState(GameState.Backstage);
            return new UIFrame(frame.Text);
        }

        private void OnGameStateChanged(GameState state, EventCenter.GameStateFlags flags)
        {
            Apply(state);
        }

        private void Apply(GameState state)
        {
            _view.SetSpawnMenu(state == GameState.Backstage);
            _view.SetDialoguePanel(state == GameState.Dialogue);
        }
    }
}
