using System;

namespace Unfinished.Logic
{
    public static class EventCenter
    {
        public static event Action<bool> ChangeCamera;

        public static void CallChangeCamera(bool isScreen)
        {
            ChangeCamera?.Invoke(isScreen);
        }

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

        public static event Action<bool> InputEnabledChanged;

        public static void CallInputEnabledChanged(bool enabled)
        {
            InputEnabledChanged?.Invoke(enabled);
        }

        public static event Action DialogueFinished;

        public static void CallDialogueFinished()
        {
            DialogueFinished?.Invoke();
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
