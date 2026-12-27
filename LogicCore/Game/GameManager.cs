using System.Collections.Generic;

namespace Unfinished.Logic.Game
{
    public sealed class GameManager
    {
        private readonly Stack<GameState> _overlays = new();

        public GameState BaseState { get; private set; } = GameState.Menu;

        public GameState CurrentState => _overlays.Count > 0 ? _overlays.Peek() : BaseState;

        public void ChangeState(GameState state)
        {
            GameState before = CurrentState;

            if (state == GameState.Paused)
            {
                if (before == GameState.Paused) return;
                _overlays.Push(GameState.Paused);
            }
            else
            {
                BaseState = state;
                _overlays.Clear();
            }

            if (CurrentState == before && BaseState == state)
                return;

            EventCenter.CallGameStateChanged(CurrentState, GetFlags(CurrentState));
        }

        private static EventCenter.GameStateFlags GetFlags(GameState state)
        {
            switch (state)
            {
                case GameState.Dialogue:
                    return new EventCenter.GameStateFlags(false, true, false);
                case GameState.Backstage:
                case GameState.Frontstage:
                    return new EventCenter.GameStateFlags(true, true, false);
                case GameState.Menu:
                    return new EventCenter.GameStateFlags(false, true, false);
                case GameState.Paused:
                    return new EventCenter.GameStateFlags(false, false, true);
                default:
                    return new EventCenter.GameStateFlags(false, false, false);
            }
        }
    }
}
