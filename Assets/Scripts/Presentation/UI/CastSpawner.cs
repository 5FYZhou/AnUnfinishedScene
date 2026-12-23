using Unfinished.Data;
using Unfinished.Logic;
using UnityEngine;

namespace Unfinished.Presentation.UI
{
/// <summary>
/// 皮影生成器：替代 GGJ 的 spawnCast。
/// 监听 UI 图标点击事件，从配置里取对应 prefab，实例化到自身节点下。
/// </summary>
public class CastSpawner : MonoBehaviour
{
    [Tooltip("可放置的皮影配置表")]
    public CastSpawn_SO config;

    [Tooltip("放置父节点（设为场景的 DefaultShadow 可让初始位置与其下实例一致）；留空则用自身节点")]
    public Transform spawnParent;

    private void OnEnable()
    {
        EventCenter.SpawnCastByIndex += OnSpawnRequested;
        EventCenter.RequestCastIconPaths += OnRequestCastIconPaths;
    }

    private void OnDisable()
    {
        EventCenter.SpawnCastByIndex -= OnSpawnRequested;
        EventCenter.RequestCastIconPaths -= OnRequestCastIconPaths;
    }

    private void OnRequestCastIconPaths()
    {
        if (config == null)
        {
            Debug.LogError("CastSpawner: 未设置皮影配置表 CastSpawn_SO");
            return;
        }

        var entries = new EventCenter.CastIconEntry[config.casts.Count];
        for (int i = 0; i < entries.Length; i++)
        {
            CastSpawnPair info = config.casts[i];
            entries[i] = new EventCenter.CastIconEntry(info.castName, info.iconPath);
        }
        EventCenter.CallCastIconPathsProvided(entries);
    }

    private void OnSpawnRequested(int index)
    {
        if (config == null)
        {
            Debug.LogError("CastSpawner: 未设置皮影配置表 CastSpawn_SO");
            return;
        }
        if (index < 0 || index >= config.casts.Count)
        {
            Debug.LogError($"CastSpawner: 图标索引越界 {index}，配置数={config.casts.Count}");
            return;
        }

        CastSpawnPair info = config.casts[index];
        if (info.prefab == null)
        {
            Debug.LogError($"CastSpawner: 条目 {index}（{info.castName}）未设置 prefab");
            return;
        }

        GameObject cast = Instantiate(info.prefab, spawnParent != null ? spawnParent : transform);
        cast.name = string.IsNullOrEmpty(info.castName) ? info.prefab.name : info.castName;
        cast.transform.localScale = info.scaleXYZ;
        cast.transform.localPosition = info.initPosition;

        if (!string.IsNullOrEmpty(info.tag) && info.tag != "Untagged")
            cast.tag = info.tag;

        var mov = cast.GetComponent<Movable>();
        if (mov != null)
        {
            mov.maxLeft = info.BorderXY.x;
            mov.maxRight = info.BorderXY.x;
            mov.maxUp = info.BorderXY.y;
            mov.maxDown = info.BorderXY.y;
            mov.maxForward = info.BorderZ.x;
            mov.maxBackward = info.BorderZ.y;
            mov.MOVABLE = info.isMovable;
            //移动边界以生成位置为基准，Awake 时记录的实例化位置已过时
            mov.InitPos = cast.transform.position;
        }
    }
}
}
