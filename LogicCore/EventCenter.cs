using System;

namespace Unfinished.Logic
{
    public static class EventCenter
    {
        public readonly struct GameStateFlags
        {
            public bool GameplayInputEnabled { get; }
            public bool SubmitEnabled { get; }
            public bool IsPaused { get; }

            public GameStateFlags(bool gameplayInputEnabled, bool submitEnabled, bool isPaused)
            {
                GameplayInputEnabled = gameplayInputEnabled;
                SubmitEnabled = submitEnabled;
                IsPaused = isPaused;
            }
        }

        public static event Action<GameState, GameStateFlags> GameStateChanged;

        public static void CallGameStateChanged(GameState state, GameStateFlags flags)
        {
            GameStateChanged?.Invoke(state, flags);
        }
    }
}
