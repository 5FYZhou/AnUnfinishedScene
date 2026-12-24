using UnityEngine;
using UnityEngine.InputSystem;
using Unfinished.Logic;

namespace Unfinished.Presentation.Input
{
    public sealed class InputProvider
    {
        private bool _gameplayEnabled = true;
        private bool _submitEnabled = true;
        private InputSnapshot _render;
        private InputSnapshot _step;
        private bool _jump;

        public InputSnapshot RenderSnapshot => _render;
        public InputSnapshot Snapshot => _step;

        public void Init()
        {
            EventCenter.GameStateChanged += OnGameStateChanged;
        }

        public void Dispose()
        {
            EventCenter.GameStateChanged -= OnGameStateChanged;
            Clear();
        }

        private void OnGameStateChanged(GameState state, EventCenter.GameStateFlags flags)
        {
            if (_gameplayEnabled == flags.GameplayInputEnabled && _submitEnabled == flags.SubmitEnabled) return;
            _gameplayEnabled = flags.GameplayInputEnabled;
            _submitEnabled = flags.SubmitEnabled;
            if (!_gameplayEnabled) Clear();
        }

        public void Tick()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            bool clickPressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool spacePressed = kb != null && kb.spaceKey.wasPressedThisFrame;
            Vector2 pointerPos = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool submitPressed = clickPressed || spacePressed;

            if (!_gameplayEnabled)
            {
                _jump = false;
                _render = new InputSnapshot(Vector2.zero, false, false, false, pointerPos, false, false, false, false, _submitEnabled && submitPressed);
                return;
            }

            Vector2 move = Vector2.zero;
            bool forward = false;
            bool back = false;
            bool rotateLeft = false;
            bool rotateRight = false;
            bool tab = false;

            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;

                forward = kb.eKey.isPressed;
                back = kb.qKey.isPressed;
                rotateLeft = kb.rKey.isPressed;
                rotateRight = kb.tKey.isPressed;
                tab = kb.tabKey.wasPressedThisFrame;
            }

            if (spacePressed) _jump = true;

            _render = new InputSnapshot(move, spacePressed, tab, clickPressed, pointerPos, forward, back, rotateLeft, rotateRight, submitPressed);
        }

        public void BeginStep()
        {
            _step = new InputSnapshot(_render.Move, _gameplayEnabled && _jump, false, false, Vector2.zero, false, false, false, false, false);
            _jump = false;
        }

        public void EndStep()
        {
            _step = default;
        }

        private void Clear()
        {
            _jump = false;
            _render = default;
            _step = default;
        }
    }
}
