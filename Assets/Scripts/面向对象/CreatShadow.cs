using System.Collections.Generic;
using UnityEngine;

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

    //影子对皮影 键是影子 值是皮影
    private Dictionary<GameObject, GameObject> shadows = new();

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
            Generate();
        else
            Clear();
    }

    private void Generate()
    {
        if (database == null)
        {
            Debug.LogError("MatSprite_SO 未设置");
            return;
        }

        Clear();

        Renderer[] renderers = FindObjectsOfType<Renderer>();

        foreach (var r in renderers)
        {
            string targetName = r.gameObject.name;

            foreach (var pair in database.pairs)
            {
                if (IsNameMatch(targetName, pair))
                {
                    Vector3 shadowPos = ProjectToCurtain(spotLight.transform, r.transform, curtainLayer);
                    Debug.Log(shadowPos);
                    if (shadowPos != Vector3.zero)
                    {
                        Debug.Log(targetName + " " + pair.ToString());
                        float angle = r.gameObject.transform.eulerAngles.x - 90;
                        angle *= r.gameObject.transform.eulerAngles.z == 90 ? 1 : -1;

                        Quaternion rot = r.gameObject.transform.rotation;
                        r.gameObject.transform.rotation = initialRot;
                        Create2DItem(pair.sprite, shadowPos + offset, targetName, r.gameObject, angle);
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

    private void Create2DItem(Sprite sprite, Vector3 position, string sourceName, GameObject parentObj, float angle)
    {
        GameObject go = new GameObject("2D_" + sourceName);
        if (parent) go.transform.SetParent(parent);

        go.transform.position = position;
        go.layer = LayerMask.NameToLayer("Ground");
        go.transform.eulerAngles = new Vector3(0f, 0f, angle);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = Color.black;

        ApplySpriteScale(sr, parentObj);
        ApplyCollider(go, parentObj);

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

#if UNITY_EDITOR
    //编辑器下可视化从光源射向各投影物并落到幕布上的射线
    private void OnDrawGizmos()
    {
        if (spotLight == null || curtain == null || database == null || database.pairs == null)
            return;

        Vector3 lightPos = spotLight.transform.position;
        Renderer[] renderers = FindObjectsOfType<Renderer>();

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
    private void ApplyCollider(GameObject go, GameObject parentObj)
    {
        var collider = go.AddComponent<PolygonCollider2D>();
        collider.isTrigger = !parentObj.CompareTag("Ground");
        go.tag = parentObj.tag;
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
