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

        /// <summary>UI 点击皮影图标：参数是 CastSpawn_SO 中条目的索引</summary>
        public static event Action<int> SpawnCastByIndex;

        public static void CallSpawnCastByIndex(int index)
        {
            SpawnCastByIndex?.Invoke(index);
        }
    }
}
