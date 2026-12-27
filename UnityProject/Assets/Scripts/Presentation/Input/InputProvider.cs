using Numerics = System.Numerics;
using UnityEngine;
using UnityEngine.InputSystem;
using Unfinished.Logic;

namespace Unfinished.Presentation.Input
{
    public sealed class InputProvider
    {
        private readonly InputKeyMap _map;
        private bool _gameplayEnabled = true;
        private bool _submitEnabled = true;
        private InputSnapshot _render;
        private InputSnapshot _step;
        private bool _jump;

        public InputProvider(InputKeyMap map = null)
        {
            _map = map ?? new InputKeyMap();
        }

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
            bool jumpPressed = kb != null && kb[_map.Jump].wasPressedThisFrame;
            Vector2 pointerPos = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool submitPressed = clickPressed || (kb != null && kb[_map.Submit].wasPressedThisFrame);

            if (!_gameplayEnabled)
            {
                _jump = false;
                _render = new InputSnapshot(default(Numerics.Vector2), false, false, false, ToNumerics(pointerPos), false, false, _submitEnabled && submitPressed);
                return;
            }

            Vector2 move = Vector2.zero;
            bool forward = false;
            bool back = false;
            bool tab = false;

            if (kb != null)
            {
                if (AnyHeld(kb, _map.MoveLeft)) move.x -= 1f;
                if (AnyHeld(kb, _map.MoveRight)) move.x += 1f;
                if (AnyHeld(kb, _map.MoveDown)) move.y -= 1f;
                if (AnyHeld(kb, _map.MoveUp)) move.y += 1f;

                forward = kb[_map.Forward].isPressed;
                back = kb[_map.Back].isPressed;
                tab = kb[_map.SwitchView].wasPressedThisFrame;
            }

            if (jumpPressed) _jump = true;

            _render = new InputSnapshot(ToNumerics(move), jumpPressed, tab, clickPressed, ToNumerics(pointerPos), forward, back, submitPressed);
        }

        private static bool AnyHeld(Keyboard kb, Key[] keys)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                if (kb[keys[i]].isPressed) return true;
            }
            return false;
        }

        public void BeginStep()
        {
            _step = new InputSnapshot(_render.Move, _gameplayEnabled && _jump, false, false, default, false, false, false);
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

        private static Numerics.Vector2 ToNumerics(Vector2 v) => new Numerics.Vector2(v.x, v.y);
    }
}
