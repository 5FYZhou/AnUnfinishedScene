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
    [Header("人物")]
    public GameObject playerPre;
    public Vector3 playerPosOffSet;
    public bool hasKey;
    [Header("下一个场景名称")]
    public string nextSceneName;

    //影子对皮影 键是影子 值是皮影
    private Dictionary<GameObject, GameObject> shadows = new();

    private void OnEnable()
    {
        EventCenter.ChangeCamera += OnChangeCamera;
        EventCenter.GetKey += OnGetKey;
    }

    private void OnDisable()
    {
        EventCenter.ChangeCamera -= OnChangeCamera;
        EventCenter.GetKey -= OnGetKey;
    }

    private void OnChangeCamera(bool isScreen)
    {
        if (isScreen)
        {
            hasKey = false;
            Generate();
        }
        else
        {
            Clear();
        }
    }

    private void OnGetKey(string shadowName)
    {
        hasKey = true;
        foreach (var go in shadows)
        {
            if (go.Key && go.Key.name == shadowName)
            {
                go.Key.SetActive(false);
                go.Value.SetActive(false);
                Debug.Log("隐藏影子和皮影：" + shadowName);
                break;
            }
        }
    }

    private void Start()
    {
        hasKey = false;
    }

    private void Generate()
    {
        if (database == null)
        {
            Debug.LogError("PrefabNameSpriteSO 未设置");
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
                    //Debug.Log($"MATCH: {targetName} -> {pair.sprite.name}");

                    Vector3 shadowPos = ProjectToCurtain(spotLight.transform, r.transform, curtainLayer);
                    if (shadowPos != Vector3.zero)
                    {
                        //计算影子的旋转角度
                        float angle = r.gameObject.transform.eulerAngles.x - 90;
                        angle *= r.gameObject.transform.eulerAngles.z == 90 ? 1 : -1;

                        //先把皮影转回初始旋转，生成阴影后再转回来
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
        if (string.IsNullOrEmpty(pair.name))
            return false;

        return goName.Contains(pair.name);
    }

    private void Create2DItem(Sprite sprite, Vector3 position, string sourceName, GameObject parentObj, float angle)
    {
        //创建新的GameObject
        GameObject go = new GameObject($"2D_{sourceName}");
        if (parent) go.transform.SetParent(parent);

        //设置位置和图层
        go.transform.position = position;
        go.layer = LayerMask.NameToLayer("Ground");

        //同步旋转（只改 Z 轴）
        go.transform.eulerAngles = new Vector3(0f, 0f, angle);

        //设置sprite
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        //sr.sortingOrder = 10;
        sr.color = Color.black;        

        // 应用缩放
        ApplySpriteScale(sr, parentObj);

        ApplyTagAndCollider(go, parentObj);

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

    private Vector3 ProjectToCurtain(Transform lightTf, Transform shadowCaster, LayerMask curtainMask)
    {
        Vector3 dir = (shadowCaster.position - lightTf.position).normalized;
        Ray ray = new Ray(lightTf.position, dir);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, curtainMask))
        {
            return hit.point;
        }

        return Vector3.zero;
    }

    private void ApplyTagAndCollider(GameObject go, GameObject parentObj)
    {
        //添加碰撞体
        var colloder = go.AddComponent<PolygonCollider2D>();
        Debug.Log(parentObj.tag);
        switch (parentObj.tag)
        {
            case "BirthPlace":
                Debug.Log("player");
                colloder.isTrigger = true;
                //生成玩家
                GameObject player = Instantiate(playerPre, go.transform.position + playerPosOffSet, Quaternion.identity);
                player.transform.SetParent(parent);
                shadows.Add(player, null);
                break;
            case "Key":
                colloder.isTrigger = true;
                go.AddComponent<key_trigger>();
                break;
            case "Door":
                colloder.isTrigger = true;
                go.AddComponent<door_trigger>();
                break;
            case "Ground":
                colloder.isTrigger = false;
                break;
            //其他先都设为触发器 不产生物理碰撞
            default:
                colloder.isTrigger = true;
                break;
        }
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
