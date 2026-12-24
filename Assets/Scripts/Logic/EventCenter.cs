using System;

namespace Unfinished.Logic
{
    public static class EventCenter
    {
        public static event Action<string> GetKey;

        public static void CallGetKey(string keyName)
        {
            GetKey?.Invoke(keyName);
        }

        public static event Action TouchDoor;

        public static void CallTouchDoor()
        {
            TouchDoor?.Invoke();
        }

        public static event Action<int> SpawnCastByIndex;

        public static void CallSpawnCastByIndex(int index)
        {
            SpawnCastByIndex?.Invoke(index);
        }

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

        public readonly struct CastIconEntry
        {
            public string Name { get; }
            public string IconPath { get; }

            public CastIconEntry(string name, string iconPath)
            {
                Name = name;
                IconPath = iconPath;
            }
        }

        public static event Action RequestCastIconPaths;

        public static void CallRequestCastIconPaths()
        {
            RequestCastIconPaths?.Invoke();
        }

        public static event Action<CastIconEntry[]> CastIconPathsProvided;

        public static void CallCastIconPathsProvided(CastIconEntry[] entries)
        {
            CastIconPathsProvided?.Invoke(entries);
        }
    }
}
