using System.Collections.Generic;
using Unfinished.Data;
using Unfinished.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace Unfinished.Presentation.UI
{
/// <summary>
/// 皮影图标列表：替代 GGJ 的 newCastControl。
/// 挂在 Canvas 的 Content 节点上，运行时按配置表生成图标按钮并绑定点击。
/// </summary>
public class CastIconList : MonoBehaviour
{
    [Tooltip("可放置的皮影配置表")]
    public CastSpawn_SO config;

    [Tooltip("图标按钮预制体（需含 Button + Image + CastIconButton）")]
    public GameObject iconPrefab;

    [Tooltip("已有图标的 Tag，重建时清除（对应 GGJ 的 icon tag）")]
    public string iconTag = "icon";

    private void Start()
    {
        Rebuild();
    }

    public void Rebuild()
    {
        if (iconPrefab == null)
        {
            Debug.LogError("CastIconList: 未设置图标预制体 iconPrefab");
            return;
        }
        if (config == null)
        {
            Debug.LogError("CastIconList: 未设置皮影配置表 CastSpawn_SO");
            return;
        }

        // 清除旧图标
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (!string.IsNullOrEmpty(iconTag) && child.CompareTag(iconTag))
                Destroy(child.gameObject);
        }

        for (int i = 0; i < config.casts.Count; i++)
        {
            CastSpawnPair info = config.casts[i];
            GameObject icon = Instantiate(iconPrefab, transform);
            icon.name = i.ToString();
            if (!string.IsNullOrEmpty(iconTag))
                icon.tag = iconTag;

            var btn = icon.GetComponent<CastIconButton>();
            if (btn != null)
            {
                btn.nameIsIndex = true;
                btn.hideOnClick = true;
            }

            Image image = icon.GetComponentInChildren<Image>();
            if (image != null)
            {
                Sprite sprite = info.icon;
                if (sprite != null)
                    image.sprite = sprite;
                else
                    Debug.LogWarning($"CastIconList: 条目 {i}（{info.castName}）未配置图标 sprite，请在 CastSpawn_SO 里指定");
            }
        }
    }

    private void OnEnable()
    {
        EventCenter.SpawnCastByIndex += OnSpawned;
    }

    private void OnDisable()
    {
        EventCenter.SpawnCastByIndex -= OnSpawned;
    }

    // GGJ 中生成一个皮影就销毁对应图标；此处默认不销毁（可重复放置），
    // 保留事件订阅以便将来按需求开启消费行为。
    private void OnSpawned(int index)
    {
        // 需要"生成即移除图标"时，可在此处 Destroy(transform.Find(index.ToString())?.gameObject);
    }
}
}
