﻿using System.Collections.Generic;
using UnityEngine;
using Unfinished.Data;
using Unfinished.Logic;

namespace Unfinished.Presentation
{
public class CreatShadow : MonoBehaviour
{
    public MatSprite_SO database;

    [Header("生成设置")]
    public GameObject curtain;
    public Transform parent;
    public Vector3 offset = Vector3.zero;
    public Light spotLight;
    public LayerMask curtainLayer;
    public Quaternion initialRot;

    [Header("影子透明度")]
    [Tooltip("影子按离幕布距离改透明度的总开关；关闭后所有影子保持原透明度")]
    public bool enableShadowAlpha = true;
    [Tooltip("离幕布在这个距离以内影子完全不透明")]
    public float opaqueDistanceZ = 0.5f;
    [Tooltip("最远投影位置相对幕布的 z 偏移 n：最远投影位置 = 幕布 z + n（当前场景光源在幕布 -z 侧，n 填负数）")]
    public float farthestOffsetZ = -3f;
    [Tooltip("最远投影位置处的影子透明度")]
    [Range(0f, 1f)]
    public float minShadowAlpha = 0.2f;

    [Header("公鸡出生")]
    [Tooltip("运行时生成的公鸡预制体")]
    public GameObject playerPre;
    [Tooltip("皮影出生点：切到幕前时在此 Transform 位置生成公鸡")]
    public Transform birthPoint;
    [Tooltip("相对出生点的偏移")]
    public Vector3 playerPosOffSet = Vector3.zero;

    //影子对皮影 键是影子 值是皮影
    private Dictionary<GameObject, GameObject> shadows = new();
    //运行时生成的公鸡
    private GameObject spawnedPlayer;

    private void OnEnable()
    {
        EventCenter.ChangeCamera += OnChangeCamera;
    }

    private void OnDisable()
    {
        EventCenter.ChangeCamera -= OnChangeCamera;
        Clear();
    }

    private void OnChangeCamera(bool isScreen)
    {
        if (isScreen)
        {
            Generate();
            SpawnPlayer();
        }
        else
        {
            Clear();
            ClearPlayer();
        }
    }

    private void SpawnPlayer()
    {
        ClearPlayer();
        if (playerPre == null || birthPoint == null)
        {
            Debug.LogWarning("CreatShadow: 公鸡预制体或出生点未设置，跳过生成公鸡");
            return;
        }
        spawnedPlayer = Instantiate(playerPre, birthPoint.position + playerPosOffSet, birthPoint.rotation);
        if (parent) spawnedPlayer.transform.SetParent(parent);
    }

    private void ClearPlayer()
    {
        if (spawnedPlayer)
            Destroy(spawnedPlayer);
        spawnedPlayer = null;
    }

    private void Generate()
    {
        if (database == null)
        {
            Debug.LogError("MatSprite_SO 未设置");
            return;
        }

        Clear();

        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);

        foreach (var r in renderers)
        {
            string targetName = r.gameObject.name;

            foreach (var pair in database.pairs)
            {
                if (IsNameMatch(targetName, pair))
                {
                    Vector3 shadowPos = ProjectToCurtain(spotLight.transform, r.transform, curtainLayer);
                    if (shadowPos != Vector3.zero)
                    {
                        float angle = r.gameObject.transform.eulerAngles.x - 90;
                        angle *= r.gameObject.transform.eulerAngles.z == 90 ? 1 : -1;

                        Quaternion rot = r.gameObject.transform.rotation;
                        r.gameObject.transform.rotation = initialRot;
                        Create2DItem(pair, shadowPos + offset, targetName, r.gameObject, angle);
                        r.gameObject.transform.rotation = rot;
                    }
                    break;
                }
            }
        }
    }

    private bool IsNameMatch(string goName, MaterialSpritePair pair)
    {
        if (string.IsNullOrEmpty(pair.name) || pair.sprite == null)
            return false;

        return goName.Contains(pair.name);
    }

    private void Create2DItem(MaterialSpritePair pair, Vector3 position, string sourceName, GameObject parentObj, float angle)
    {
        Sprite sprite = pair.sprite;
        bool isTrigger = pair.isTrigger;
        string shadowTag = pair.tag;

        GameObject go = new GameObject("2D_" + sourceName);
        if (parent) go.transform.SetParent(parent);

        go.transform.position = position;
        go.layer = isTrigger ? LayerMask.NameToLayer("Default") : LayerMask.NameToLayer("Ground");
        go.transform.eulerAngles = new Vector3(0f, 0f, angle);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = pair.orderInLayer;
        //皮影戏：幕前观众看到的影子应是幕后(灯侧)看皮影的左右镜像。
        //SpriteRenderer 默认把原图正面朝幕前相机显示，与幕后看到的皮影同向，
        //故水平翻转一次，恢复"幕后麦穗朝左 -> 幕前影子麦穗朝右"的镜像关系。
        sr.flipX = true;

        //皮影离幕布越远，影子透明度越低（总开关关闭时不改透明度）
        if (enableShadowAlpha)
        {
            Color color = sr.color;
            color.a = GetShadowAlpha(parentObj.transform.position);
            sr.color = color;
        }

        ApplySpriteScale(sr, parentObj);
        ApplyCollider(go, isTrigger, shadowTag);

        shadows.Add(go, parentObj);
    }

    private void Clear()
    {
        foreach (var go in shadows)
        {
            if (go.Key)
            {
                if (go.Value != null)
                    go.Value.SetActive(true);
                Destroy(go.Key);
            }
        }
        shadows.Clear();
    }

    //在 z 轴上按皮影离幕布的距离计算透明度：
    //距离 <= opaqueDistanceZ 时完全不透明，之后到最远投影位置(z=curtain.z+n)之间线性插值到 minShadowAlpha
    private float GetShadowAlpha(Vector3 casterPos)
    {
        float maxDistance = Mathf.Abs(farthestOffsetZ);
        if (curtain == null || maxDistance <= opaqueDistanceZ)
            return 1f;

        float distance = Mathf.Abs(casterPos.z - curtain.transform.position.z);
        float t = Mathf.InverseLerp(opaqueDistanceZ, maxDistance, distance);
        return Mathf.Lerp(1f, minShadowAlpha, t);
    }

#if UNITY_EDITOR
    //编辑器下可视化透明度插值范围：幕布 -> 全不透明边界 -> 最远投影位置（幕布 z + n）
    private void DrawAlphaRangeGizmo()
    {
        if (curtain == null) return;

        Vector3 curtainPos = curtain.transform.position;
        float sign = farthestOffsetZ < 0f ? -1f : 1f;
        Vector3 opaquePos = curtainPos + Vector3.forward * (sign * Mathf.Min(opaqueDistanceZ, Mathf.Abs(farthestOffsetZ)));
        Vector3 farPos = curtainPos + Vector3.forward * farthestOffsetZ;

        //总开关关闭时不绘制任何透明度相关内容
        if (!enableShadowAlpha)
            return;

        //幕布到全不透明边界：始终不透明
        Gizmos.color = Color.white;
        Gizmos.DrawLine(curtainPos, opaquePos);

        //全不透明边界到最远投影位置：线性变淡
        const int segments = 12;
        for (int i = 0; i < segments; i++)
        {
            float t0 = i / (float)segments;
            float t1 = (i + 1) / (float)segments;
            Color c = Color.white;
            c.a = Mathf.Lerp(1f, minShadowAlpha, (t0 + t1) * 0.5f);
            Gizmos.color = c;
            Gizmos.DrawLine(Vector3.Lerp(opaquePos, farPos, t0), Vector3.Lerp(opaquePos, farPos, t1));
        }

        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(curtainPos, 0.12f);
        Gizmos.DrawWireSphere(opaquePos, 0.1f);
        Gizmos.color = new Color(1f, 1f, 1f, minShadowAlpha);
        Gizmos.DrawWireSphere(farPos, 0.12f);

        UnityEditor.Handles.Label(curtainPos + Vector3.up * 0.25f, "幕布 α=1");
        UnityEditor.Handles.Label(opaquePos + Vector3.up * 0.25f, $"不透明边界 α=1 ({opaqueDistanceZ:0.00})");
        UnityEditor.Handles.Label(farPos + Vector3.up * 0.25f, $"最远投影位置 α={minShadowAlpha:0.00}");
    }

    //编辑器下预览公鸡出生点；地面检测射线由 playerMove 画在公鸡自身上。
    //播放时不再画静态射线，避免公鸡移动后射线留在出生点造成"不跟随"的错觉。
    private void DrawBirthPointGizmo()
    {
        if (birthPoint == null) return;

        Vector3 bp = birthPoint.position + playerPosOffSet;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(bp, 0.15f);

        UnityEditor.Handles.color = Color.cyan;
        UnityEditor.Handles.Label(bp + Vector3.up * 0.3f,
            playerPre != null ? "公鸡出生点" : "公鸡出生点(未设预制体)");

        if (Application.isPlaying) return;

        //编辑态静态预览：蓝色粗线，保留出生点的 z
        const float rayDistance = 1f;
        Vector3 origin = bp + new Vector3(0f, -0.1f, 0f);
        Vector3 end = origin + Vector3.down * rayDistance;

        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, rayDistance);
        bool grounded = hit.collider != null;

        Color blue = grounded ? new Color(0.2f, 0.6f, 1f, 1f) : new Color(0.1f, 0.25f, 0.5f, 1f);
        Gizmos.color = blue;
        UnityEditor.Handles.color = blue;
        UnityEditor.Handles.DrawAAPolyLine(4f, origin, end);

        Vector3 tip = grounded ? new Vector3(hit.point.x, hit.point.y, origin.z) : end;
        Gizmos.DrawWireSphere(tip, 0.1f);
    }

    //编辑器下可视化从光源射向各投影物并落到幕布上的射线
    private void OnDrawGizmos()
    {
        DrawAlphaRangeGizmo();
        DrawBirthPointGizmo();

        if (spotLight == null || curtain == null || database == null || database.pairs == null)
            return;

        Vector3 lightPos = spotLight.transform.position;
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);

        foreach (var r in renderers)
        {
            if (r == null) continue;

            foreach (var pair in database.pairs)
            {
                if (!IsNameMatch(r.gameObject.name, pair)) continue;

                Vector3 target = r.transform.position;
                Vector3 dir = (target - lightPos).normalized;
                Ray ray = new Ray(lightPos, dir);

                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(target, 0.1f);

                if (Physics.Raycast(ray, out RaycastHit hit, 100f, curtainLayer))
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawLine(lightPos, hit.point);
                    Gizmos.DrawWireSphere(hit.point, 0.15f);
                }
                else
                {
                    Gizmos.color = new Color(1f, 0.5f, 0f);
                    Gizmos.DrawLine(lightPos, lightPos + dir * 100f);
                }

                break;
            }
        }
    }
#endif

    private Vector3 ProjectToCurtain(Transform lightTf, Transform shadowCaster, LayerMask curtainMask)
    {
        Vector3 dir = (shadowCaster.position - lightTf.position).normalized;
        Ray ray = new Ray(lightTf.position, dir);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, curtainMask))
            return hit.point;

        return Vector3.zero;
    }

    //只给影子加一个多边形碰撞体，不再生成 player / key / door 相关逻辑
    private void ApplyCollider(GameObject go, bool isTrigger, string shadowTag)
    {
        var collider = go.AddComponent<BoxCollider2D>();
        collider.isTrigger = isTrigger;

        string tag = string.IsNullOrEmpty(shadowTag) ? "Untagged" : shadowTag;
        try
        {
            go.tag = tag;
        }
        catch (UnityException)
        {
            Debug.LogWarning($"CreatShadow: Tag \"{tag}\" 不存在，影子改用 Untagged", go);
            go.tag = "Untagged";
        }
    }

    #region 缩放
    private Vector3[] GetBoundsCorners(Bounds b)
    {
        Vector3 c = b.center;
        Vector3 e = b.extents;

        return new Vector3[]
        {
            c + new Vector3( e.x,  e.y,  e.z),
            c + new Vector3( e.x,  e.y, -e.z),
            c + new Vector3( e.x, -e.y,  e.z),
            c + new Vector3( e.x, -e.y, -e.z),
            c + new Vector3(-e.x,  e.y,  e.z),
            c + new Vector3(-e.x,  e.y, -e.z),
            c + new Vector3(-e.x, -e.y,  e.z),
            c + new Vector3(-e.x, -e.y, -e.z),
        };
    }

    private void ApplySpriteScale(SpriteRenderer sr, GameObject parentObj)
    {
        Renderer r = parentObj.GetComponent<Renderer>();
        if (!r) return;

        Bounds worldBounds = r.bounds;
        Vector3[] corners = GetBoundsCorners(worldBounds);

        Vector3 planeNormal = (curtain.transform.position - spotLight.transform.position).normalized;
        Vector3 planeRight = Vector3.Cross(Vector3.up, planeNormal).normalized;
        Vector3 planeUp = Vector3.Cross(planeNormal, planeRight).normalized;

        Plane curtainPlane = new Plane(planeNormal, curtain.transform.position);

        Vector2 min = new(float.MaxValue, float.MaxValue);
        Vector2 max = new(float.MinValue, float.MinValue);

        foreach (var corner in corners)
        {
            Vector3 dir = (corner - spotLight.transform.position).normalized;
            Ray ray = new Ray(spotLight.transform.position, dir);

            if (curtainPlane.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                Vector3 toPoint = hit - curtain.transform.position;

                float x = Vector3.Dot(toPoint, planeRight);
                float y = Vector3.Dot(toPoint, planeUp);

                min.x = Mathf.Min(min.x, x);
                min.y = Mathf.Min(min.y, y);
                max.x = Mathf.Max(max.x, x);
                max.y = Mathf.Max(max.y, y);
            }
        }

        Vector2 worldSize = max - min;
        Vector2 spriteSize = sr.sprite.bounds.size;

        sr.transform.localScale = new Vector3(
            worldSize.x / spriteSize.x,
            worldSize.y / spriteSize.y,
            1f
        );
    }
    #endregion
}
}
