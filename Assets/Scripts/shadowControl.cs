using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class shadowControl : MonoBehaviour
{
    [ExecuteInEditMode]
    public Light spotLight;
    public Transform curtain;

    [Header("自动映射设置")]
    [Tooltip("最小阴影强度 (最近距离)")]
    [Range(0f, 1f)] public float minShadowStrength = 0.8f;

    [Tooltip("最大阴影强度 (最远距离)")]
    [Range(0f, 1f)] public float maxShadowStrength = 0.2f;

    [Tooltip("自动检测的范围")]
    public float detectionRange = 50f;

    [Tooltip("检测图层")]
    public LayerMask detectionLayer = -1;

    [Tooltip("使用连续映射 (true) 或 分段映射 (false)")]
    public bool useContinuousMapping = true;

    [Header("分段映射设置 (useContinuousMapping为false时生效)")]
    [Range(2, 10)] public int segmentCount = 3;

    [Header("调试")]
    public bool debugVisualization = false;
    public Color gizmoColor = Color.yellow;

    // 存储已处理的遮挡物
    private Dictionary<Renderer, float> processedRenderers = new Dictionary<Renderer, float>();

    void Update()
    {
        if (spotLight == null || curtain == null) return;

        // 自动查找范围内的遮挡物
        FindAndProcessObstacles();

        // 更新所有遮挡物的阴影强度
        UpdateShadowStrengths();
    }

    void FindAndProcessObstacles()
    {
        // 方法1: 使用物理检测（性能较好）
        ProcessWithPhysics();

        // 或者方法2: 使用场景中所有渲染器（更全面）
        // ProcessAllRenderersInScene();
    }

    void ProcessWithPhysics()
    {
        // 从聚光灯位置向幕布方向检测
        Vector3 lightToCurtain = (curtain.position - spotLight.transform.position).normalized;

        // 方案A: 射线检测
        RaycastHit[] hits = Physics.RaycastAll(
            spotLight.transform.position,
            lightToCurtain,
            detectionRange,
            detectionLayer
        );

        foreach (RaycastHit hit in hits)
        {
            ProcessRenderer(hit.collider.GetComponent<Renderer>());
        }

        // 方案B: 球体检测（更全面的检测）
        Collider[] colliders = Physics.OverlapSphere(
            spotLight.transform.position,
            detectionRange,
            detectionLayer
        );

        foreach (Collider col in colliders)
        {
            // 确保在聚光灯和幕布之间
            if (IsBetweenLightAndCurtain(col.transform.position))
            {
                ProcessRenderer(col.GetComponent<Renderer>());
            }
        }
    }

    void ProcessAllRenderersInScene()
    {
        // 获取场景中所有渲染器
        Renderer[] allRenderers = FindObjectsOfType<Renderer>();

        foreach (Renderer renderer in allRenderers)
        {
            // 检查是否在图层中
            if (((1 << renderer.gameObject.layer) & detectionLayer) == 0) continue;

            // 检查距离
            float distanceToLight = Vector3.Distance(
                renderer.transform.position,
                spotLight.transform.position
            );

            if (distanceToLight > detectionRange) continue;

            // 检查是否在聚光灯和幕布之间
            if (!IsBetweenLightAndCurtain(renderer.transform.position)) continue;

            ProcessRenderer(renderer);
        }
    }

    void ProcessRenderer(Renderer renderer)
    {
        if (renderer == null) return;

        // 计算到幕布的距离
        float distanceToCurtain = Vector3.Distance(
            renderer.transform.position,
            curtain.position
        );

        // 计算阴影强度
        float shadowStrength = CalculateShadowStrength(distanceToCurtain);

        // 存储或更新
        if (processedRenderers.ContainsKey(renderer))
        {
            processedRenderers[renderer] = shadowStrength;
        }
        else
        {
            processedRenderers.Add(renderer, shadowStrength);
        }
    }

    bool IsBetweenLightAndCurtain(Vector3 position)
    {
        Vector3 lightPos = spotLight.transform.position;
        Vector3 curtainPos = curtain.position;

        // 检查点是否在聚光灯和幕布之间
        float lightToCurtainDist = Vector3.Distance(lightPos, curtainPos);
        float lightToPointDist = Vector3.Distance(lightPos, position);
        float pointToCurtainDist = Vector3.Distance(position, curtainPos);

        // 使用一个小容差值
        return Mathf.Abs(lightToPointDist + pointToCurtainDist - lightToCurtainDist) < 0.1f;
    }

    float CalculateShadowStrength(float distance)
    {
        if (useContinuousMapping)
        {
            return CalculateContinuousStrength(distance);
        }
        else
        {
            return CalculateSegmentedStrength(distance);
        }
    }

    float CalculateContinuousStrength(float distance)
    {
        // 获取距离范围
        float minDist = 0f; // 最近距离（幕布处）
        float maxDist = Vector3.Distance(spotLight.transform.position, curtain.position);

        // 归一化距离（0-1，0表示在幕布上，1表示在聚光灯处）
        float normalizedDist = Mathf.Clamp01(distance / maxDist);

        // 线性插值：距离越小，阴影强度越大
        return Mathf.Lerp(minShadowStrength, maxShadowStrength, normalizedDist);
    }

    float CalculateSegmentedStrength(float distance)
    {
        // 自动创建分段
        float maxDist = Vector3.Distance(spotLight.transform.position, curtain.position);
        float segmentSize = maxDist / segmentCount;

        // 确定当前距离属于哪个分段
        int segmentIndex = Mathf.FloorToInt(distance / segmentSize);
        segmentIndex = Mathf.Clamp(segmentIndex, 0, segmentCount - 1);

        // 为每个分段计算强度
        float strengthStep = (minShadowStrength - maxShadowStrength) / (segmentCount - 1);
        return minShadowStrength - (strengthStep * segmentIndex);
    }

    void UpdateShadowStrengths()
    {
        // 清理已销毁的渲染器
        CleanupDestroyedRenderers();

        // 更新所有渲染器的阴影强度
        foreach (var kvp in processedRenderers)
        {
            if (kvp.Key == null) continue;

            // 确保材质支持_ShadowStrength属性
            Material mat = kvp.Key.material;
            if (mat.HasProperty("_ShadowStrength"))
            {
                mat.SetFloat("_ShadowStrength", kvp.Value);
            }
            else if (mat.HasProperty("_ShadowIntensity"))
            {
                mat.SetFloat("_ShadowIntensity", kvp.Value);
            }
            // 如果以上属性都没有，使用自定义属性
            else
            {
                // 尝试使用颜色的alpha通道存储阴影强度
                Color currentColor = mat.color;
                mat.color = new Color(currentColor.r, currentColor.g, currentColor.b, kvp.Value);
            }
        }
    }

    void CleanupDestroyedRenderers()
    {
        List<Renderer> toRemove = new List<Renderer>();

        foreach (var renderer in processedRenderers.Keys)
        {
            if (renderer == null)
            {
                toRemove.Add(renderer);
            }
        }

        foreach (var renderer in toRemove)
        {
            processedRenderers.Remove(renderer);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!debugVisualization || spotLight == null || curtain == null) return;

        // 绘制检测范围
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(spotLight.transform.position, detectionRange);

        // 绘制聚光灯到幕布的连线
        Gizmos.DrawLine(spotLight.transform.position, curtain.position);

        // 绘制已处理的遮挡物
        foreach (var renderer in processedRenderers.Keys)
        {
            if (renderer == null) continue;

            // 根据阴影强度设置颜色
            float strength = processedRenderers[renderer];
            Color color = Color.Lerp(Color.green, Color.red, strength);
            Gizmos.color = color;

            Gizmos.DrawWireCube(renderer.bounds.center, renderer.bounds.size);
        }
    }

    // 可选：使用协程优化性能
    IEnumerator UpdateShadowsPeriodically(float interval = 0.1f)
    {
        while (true)
        {
            FindAndProcessObstacles();
            UpdateShadowStrengths();
            yield return new WaitForSeconds(interval);
        }
    }

    void OnEnable()
    {
        processedRenderers.Clear();

        // 启动协程（如果不需要每帧更新）
        // StartCoroutine(UpdateShadowsPeriodically());
    }

    void OnDisable()
    {
        // 停止协程
        // StopAllCoroutines();

        // 重置所有材质
        foreach (var renderer in processedRenderers.Keys)
        {
            if (renderer == null) continue;

            Material mat = renderer.material;
            if (mat.HasProperty("_ShadowStrength"))
            {
                mat.SetFloat("_ShadowStrength", 1f);
            }
        }

        processedRenderers.Clear();
    }
}
