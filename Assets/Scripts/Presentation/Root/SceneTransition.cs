using System;
using System.Collections;
using Unfinished.Logic;
using Unfinished.Presentation.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Unfinished.Presentation.Root
{
    /// <summary>跨关换场：淡入黑幕、加载目标关卡、淡出黑幕，由常驻的 GameRoot 持有</summary>
    public sealed class SceneTransition : MonoBehaviour
    {
        private TransitionMask _mask;
        private Coroutine _loading;

        public static SceneTransition CreatePersistent()
        {
            GameObject go = new("SceneTransition");
            DontDestroyOnLoad(go);

            SceneTransition transition = go.AddComponent<SceneTransition>();
            transition._mask = TransitionMask.CreatePersistent();
            return transition;
        }

        /// <summary>按 SceneName 约定加载下一关；正在转场或当前场景名非法时返回 false 并留在本关</summary>
        public bool RequestNextLevel()
        {
            if (_loading != null) return false;

            string current = SceneManager.GetActiveScene().name;

            if (!SceneName.TryGetLevelId(current, out int id))
            {
                Debug.LogError($"[SceneTransition] 当前场景 \"{current}\" 不符合 {SceneName.GetLevelName(1)} 这类命名，无法推导下一关。");
                return false;
            }

            return LoadLevel(id + 1);
        }

        public bool ReloadCurrentLevel()
        {
            if (_loading != null) return false;

            string current = SceneManager.GetActiveScene().name;

            if (!SceneName.TryGetLevelId(current, out int id))
            {
                Debug.LogError($"[SceneTransition] 当前场景 \"{current}\" 不符合 {SceneName.GetLevelName(1)} 这类命名，无法重载。");
                return false;
            }

            return LoadLevel(id);
        }

        /// <summary>加载指定关卡 id 的场景；id 非正数或目标不在 Build Settings 时返回 false</summary>
        public bool LoadLevel(int levelId)
        {
            if (_loading != null) return false;

            if (levelId <= 0)
            {
                Debug.LogError($"[SceneTransition] 关卡 id 必须为正整数，收到 {levelId}。");
                return false;
            }

            string sceneName = SceneName.GetLevelName(levelId);

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneTransition] 场景 \"{sceneName}\" 不存在或未加入 Build Settings，留在当前场景。");
                return false;
            }

            _loading = StartCoroutine(CoTransition(sceneName));
            return true;
        }

        private IEnumerator CoTransition(string sceneName)
        {
            if (_mask != null) yield return _mask.CoFadeIn();

            yield return null;

            bool loaded = true;

            try
            {
                SceneManager.LoadScene(sceneName);
            }
            catch (Exception ex)
            {
                loaded = false;
                Debug.LogError($"[SceneTransition] 加载场景 \"{sceneName}\" 失败：{ex.Message}");
            }

            if (!loaded)
            {
                if (_mask != null) yield return _mask.CoFadeOut();
                _loading = null;
                yield break;
            }

            // 新场景的 Awake/OnEnable 已在 LoadScene 内跑完，再等一帧让初始画面就绪才揭开黑幕
            yield return null;

            if (_mask != null) yield return _mask.CoFadeOut();

            _loading = null;
        }
    }
}
