using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Unfinished.Presentation.UI
{
    /// <summary>全屏黑幕：转场时淡入淡出，走 unscaled 时间不受暂停影响</summary>
    /// <remarks>运行时自建常驻 Overlay Canvas，sortingOrder 取 32760 压在场景 Canvas 之上，不依赖场景对象</remarks>
    public sealed class TransitionMask : MonoBehaviour
    {
        private const int SortingOrder = 32760;

        [Tooltip("淡入/淡出时长（秒，不受 timeScale 影响）；0 表示瞬切，低于 0.05 会看出跳帧")]
        [SerializeField] private float fadeDuration = 0.25f;

        private Image _image;

        public float FadeDuration => fadeDuration;

        public bool IsCovered => _image != null && _image.color.a >= 0.999f;

        public static TransitionMask CreatePersistent()
        {
            GameObject canvasGo = new("TransitionCanvas", typeof(Canvas), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            DontDestroyOnLoad(canvasGo);

            GameObject go = new("TransitionMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TransitionMask));
            go.transform.SetParent(canvasGo.transform, false);

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            TransitionMask mask = go.GetComponent<TransitionMask>();
            mask.Init();
            return mask;
        }

        private void Init()
        {
            _image = GetComponent<Image>();
            SetAlpha(0f);
        }

        public IEnumerator CoFadeIn()
        {
            if (_image == null) yield break;

            yield return CoFade(_image.color.a, 1f);
        }

        public IEnumerator CoFadeOut()
        {
            if (_image == null) yield break;

            yield return CoFade(_image.color.a, 0f);
        }

        private IEnumerator CoFade(float from, float to)
        {
            if (_image == null || Mathf.Approximately(from, to)) yield break;

            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(from, to, fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f));
                yield return null;
            }

            SetAlpha(to);
        }

        private void SetAlpha(float alpha)
        {
            if (_image == null) return;

            alpha = Mathf.Clamp01(alpha);
            _image.color = new Color(0f, 0f, 0f, alpha);
            // 透明时不拦点击，遮住画面时才吃射线
            _image.raycastTarget = alpha > 0.001f;
        }
    }
}
