using UnityEngine;

namespace Unfinished.Foundation
{
    /// <summary>常驻单例：场景里没人摆时按需造一个，实例一律挂 DontDestroyOnLoad</summary>
    /// <remarks>派生类的 Awake 必须先调 base.Awake() 再判 Instance != this；重复实例要到帧末才销毁，那一帧 Awake 照样走完</remarks>
    public class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T _instance;

        public static T Instance
        {
            get
            {
                if (_instance != null) return _instance;

                _instance = FindFirstObjectByType<T>();

                if (_instance == null)
                {
                    var go = new GameObject(typeof(T).Name);
                    _instance = go.AddComponent<T>();
                }

                return _instance;
            }
        }

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this as T;
            DontDestroyOnLoad(gameObject);
        }
    }
}
