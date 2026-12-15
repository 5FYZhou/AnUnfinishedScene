using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class startAnim : MonoBehaviour
{
    [Header("UI组件")]
    public Image screenText;  // 背景图片
    public TextMeshProUGUI text;  // 文字组件
    public Button startButton; // 开始按钮
    public GameObject skipButton; // 开始按钮

    [Header("动画设置")]
    [Tooltip("每段文字显示时间")]
    public float displayDuration = 2f;
    [Tooltip("淡入淡出时间")]
    public float fadeDuration = 1f;
    [Tooltip("段落后间隔时间")]
    public float paragraphInterval = 4f;
    [Tooltip("开始前的延迟时间")]
    public float startDelay = 0f;
    [Tooltip("按钮淡入时间")]
    public float buttonFadeDuration = 1f;
    [Tooltip("按钮显示延迟时间（最后一段淡出后延迟多久显示按钮）")]
    public float buttonDisplayDelay = 3f;

    [Header("文字内容")]
    [TextArea(3, 5)]
    public List<string> introduceText = new List<string>
    {
        "你是一位皮影戏的传承人，时常带着班子来到村里表演一些经典戏目",
        "曾经，这个小小的屋子里坐满了人，孩子的笑声、大人们聊天嗑瓜子的声音将屋子挤得满满当当",
        "可日子一天天过去，来的人越来越少，班子里要离开的人也越来越多。",
        "作为班主，你决心要拯救这一切并编写了一些新剧本,请完成演出并重新获得大家的喜爱吧！"
    };

    private Coroutine animationCoroutine;
    private bool isFirstParagraph = true; // 标记是否为第一段文字
    private CanvasGroup buttonCanvasGroup; // 按钮的CanvasGroup组件

    void Start()
    {
        // 确保文字组件存在
        if (text == null)
        {
            text = GetComponentInChildren<TextMeshProUGUI>();
            if (text == null)
            {
                Debug.LogError("未找到TextMeshProUGUI组件！");
                return;
            }
        }

        // 确保图片组件存在
        if (screenText == null)
        {
            screenText = GetComponent<Image>();
            if (screenText == null)
            {
                Debug.LogError("未找到Image组件！");
                return;
            }
        }

        // 确保按钮存在
        if (startButton == null)
        {
            Debug.LogError("未找到开始按钮！");
            return;
        }

        // 获取或添加按钮的CanvasGroup组件
        buttonCanvasGroup = startButton.GetComponent<CanvasGroup>();
        if (buttonCanvasGroup == null)
        {
            buttonCanvasGroup = startButton.gameObject.AddComponent<CanvasGroup>();
        }

        // 初始状态：图片显示，文字隐藏，按钮隐藏且不可交互
        SetImageAlpha(1f);  // 图片完全不透明
        SetTextAlpha(0f);   // 文字完全透明
        text.text = "";

        // 设置按钮初始状态：完全透明且不可交互
        buttonCanvasGroup.alpha = 0f;
        buttonCanvasGroup.interactable = false;
        buttonCanvasGroup.blocksRaycasts = false;

        // 开始文字动画
        StartTextAnimation();
    }

    // 开始文字动画序列
    public void StartTextAnimation()
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }
        isFirstParagraph = true; // 重置为第一段
        animationCoroutine = StartCoroutine(TextAnimationSequence());
    }

    // 文字动画序列协程
    private IEnumerator TextAnimationSequence()
    {
        // 开始延迟
        yield return new WaitForSeconds(startDelay);

        // 遍历所有文本段落
        for (int i = 0; i < introduceText.Count; i++)
        {
            // 设置当前文本
            text.text = introduceText[i];

            // 根据是否为第一段决定动画方式
            if (isFirstParagraph)
            {
                // 第一段：只淡入文字（图片已经显示）
                yield return StartCoroutine(FadeText(0f, 1f, fadeDuration));
                isFirstParagraph = false; // 后续段落不再使用第一段模式
            }
            else
            {
                // 其他段落：同时淡入文字和图片
                yield return StartCoroutine(FadeBoth(0f, 1f, fadeDuration));
            }

            // 显示持续时间
            yield return new WaitForSeconds(displayDuration);

            // 如果是最后一段
            if (i == introduceText.Count - 1)
            {
                // 最后一段：同时淡出文字和图片
                yield return StartCoroutine(FadeBoth(1f, 0f, fadeDuration));

                // 延迟显示按钮
                yield return new WaitForSeconds(buttonDisplayDelay);

                // 所有文字显示完毕，淡入按钮
                yield return StartCoroutine(FadeButton(0f, 1f, buttonFadeDuration));
            }
            else
            {
                // 非最后一段：同时淡出文字和图片
                yield return StartCoroutine(FadeBoth(1f, 0f, fadeDuration));

                // 段落后间隔
                yield return new WaitForSeconds(paragraphInterval);
            }
        }
    }

    // 文字淡入淡出效果（仅文字）
    private IEnumerator FadeText(float fromAlpha, float toAlpha, float duration)
    {
        float elapsedTime = 0f;

        // 记录文字初始颜色
        Color textStartColor = text.color;
        Color textEndColor = new Color(textStartColor.r, textStartColor.g, textStartColor.b, toAlpha);
        textStartColor.a = fromAlpha;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);

            // 只更新文字透明度
            text.color = Color.Lerp(textStartColor, textEndColor, t);

            yield return null;
        }

        text.color = textEndColor;
    }

    // 同时淡入淡出文字和图片
    private IEnumerator FadeBoth(float fromAlpha, float toAlpha, float duration)
    {
        float elapsedTime = 0f;

        // 记录文字初始颜色
        Color textStartColor = text.color;
        Color textEndColor = new Color(textStartColor.r, textStartColor.g, textStartColor.b, toAlpha);
        textStartColor.a = fromAlpha;

        // 记录图片初始颜色
        Color imageStartColor = screenText.color;
        Color imageEndColor = new Color(imageStartColor.r, imageStartColor.g, imageStartColor.b, toAlpha);
        imageStartColor.a = fromAlpha;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);

            // 同时更新文字和图片透明度
            text.color = Color.Lerp(textStartColor, textEndColor, t);
            screenText.color = Color.Lerp(imageStartColor, imageEndColor, t);

            yield return null;
        }

        text.color = textEndColor;
        screenText.color = imageEndColor;
    }

    // 按钮淡入效果
    private IEnumerator FadeButton(float fromAlpha, float toAlpha, float duration)
    {
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);

            // 更新按钮透明度
            buttonCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);

            yield return null;
        }

        buttonCanvasGroup.alpha = toAlpha;

        // 按钮完全显示后才可交互
        buttonCanvasGroup.interactable = true;
        buttonCanvasGroup.blocksRaycasts = true;
        skipButton.SetActive(false);
    }

    // 设置文字透明度
    private void SetTextAlpha(float alpha)
    {
        Color textColor = text.color;
        textColor.a = alpha;
        text.color = textColor;
    }

    // 设置图片透明度
    private void SetImageAlpha(float alpha)
    {
        Color imageColor = screenText.color;
        imageColor.a = alpha;
        screenText.color = imageColor;
    }

    // 当脚本被禁用时停止协程
    void OnDisable()
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }
    }

    // 跳过动画，直接显示按钮
    public void SkipAnimation()
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        // 立即淡出所有内容
        StartCoroutine(SkipToButton());
    }

    // 跳过动画协程
    private IEnumerator SkipToButton()
    {
        // 淡出文字和图片
        yield return StartCoroutine(FadeBoth(1f, 0f, fadeDuration / 2f));

        // 延迟后显示按钮
        yield return new WaitForSeconds(buttonDisplayDelay);

        // 淡入按钮
        yield return StartCoroutine(FadeButton(0f, 1f, buttonFadeDuration));
    }
}
