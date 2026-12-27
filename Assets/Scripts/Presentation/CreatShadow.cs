using System.Collections.Generic;
using Numerics = System.Numerics;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unfinished.Data;
using Unfinished.Logic;
using Unfinished.Logic.CreatShadow;

namespace Unfinished.Presentation.CreatShadow
{
    public class CreatShadow : MonoBehaviour, IShadowView
    {
        public MatSprite_SO database;

        [Header("生成设置")]
        public GameObject curtain;
        public Transform parent;
        public Vector3 offset = Vector3.zero;
        public Light spotLight;
        public LayerMask curtainLayer;

        private readonly Dictionary<int, GameObject> shadows = new();
        private Renderer[] _renderers;
        private int _scanIndex;
        private int _levelId;
        private Vector3 _lightPos;
        private Vector3 _curtainOrigin;
        private Vector3 _curtainNormal;
        private ShadowLogic _logic;

        private void OnEnable()
        {
            _logic ??= new ShadowLogic(this);
            _logic.Subscribe();
        }

        private void OnDisable()
        {
            _logic?.Unsubscribe();
        }

        public void Show()
        {
            foreach (var pair in shadows)
            {
                if (pair.Value != null) pair.Value.SetActive(false);
            }

            _renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            _scanIndex = 0;
            if (!SceneName.TryGetLevelId(SceneManager.GetActiveScene().name, out _levelId))
            {
                Debug.LogError("CreatShadow: 当前场景不是合法关卡名，跳过影子生成", this);
                _renderers = null;
                return;
            }

            _curtainOrigin = curtain.transform.position;
            _lightPos = spotLight.transform.position;
            _curtainNormal = _curtainOrigin - _lightPos;
        }

        public void Hide()
        {
            foreach (var pair in shadows)
            {
                if (pair.Value != null) pair.Value.SetActive(false);
            }
        }

        public bool TryGetNextProjectionInput(out ShadowProjectionInput input)
        {
            while (_renderers != null && _scanIndex < _renderers.Length)
            {
                Renderer r = _renderers[_scanIndex++];
                if (r == null) continue;

                GameObject source = r.gameObject;
                if (!ShadowMappings.TryResolve(_levelId, source.name, out ShadowMapping mapping)) continue;

                input = new ShadowProjectionInput(source.GetInstanceID(), source.name,
                    ToNumerics(_lightPos), ToNumerics(_curtainOrigin), ToNumerics(_curtainNormal),
                    ToNumerics(r.transform.position), ToNumerics(r.bounds.min), ToNumerics(r.bounds.max),
                    ToNumerics(offset), in mapping);
                return true;
            }

            input = default;
            return false;
        }

        public void ApplyProjection(in ShadowProjectionOutput output)
        {
            if (!output.Hit) return;

            if (!shadows.TryGetValue(output.CasterKey, out GameObject shadowGo))
            {
                Sprite sprite = ResolveSprite(output.Mapping.SpriteId);
                if (sprite == null)
                {
                    Debug.LogError($"CreatShadow: 图片 id「{output.Mapping.SpriteId}」未在 SO 中找到", this);
                    return;
                }

                shadowGo = Create2DItem(in output, sprite);
                shadows.Add(output.CasterKey, shadowGo);
            }
            else
            {
                RefreshShadow(shadowGo, in output);
            }

            shadowGo.SetActive(true);
        }

        private Sprite ResolveSprite(string spriteId)
        {
            if (string.IsNullOrEmpty(spriteId) || database == null || database.pairs == null) return null;

            for (int i = 0; i < database.pairs.Count; i++)
            {
                if (database.pairs[i].name == spriteId)
                    return database.pairs[i].sprite;
            }
            return null;
        }

        private bool IsNameMatch(string goName, MaterialSpritePair pair)
        {
            if (string.IsNullOrEmpty(pair.name) || pair.sprite == null)
                return false;

            return goName.Contains(pair.name);
        }

        private GameObject Create2DItem(in ShadowProjectionOutput output, Sprite sprite)
        {
            GameObject go = new GameObject("2D_" + output.CasterName);
            if (parent) go.transform.SetParent(parent);

            go.transform.position = ToUnity(output.Position);
            go.layer = output.Mapping.IsTrigger
                ? LayerMask.NameToLayer("Default")
                : LayerMask.NameToLayer("Ground");

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = output.Mapping.OrderInLayer;
            //皮影戏：幕前观众看到的影子应是幕后(灯侧)看皮影的左右镜像。
            //SpriteRenderer 默认把原图正面朝幕前相机显示，与幕后看到的皮影同向，
            //故水平翻转一次，恢复"幕后麦穗朝左 -> 幕前影子麦穗朝右"的镜像关系。
            sr.flipX = true;

            ApplySpriteScale(sr, in output);
            ApplyCollider(go, output.Mapping.IsTrigger, output.Mapping.Tag);
            return go;
        }

        private void RefreshShadow(GameObject shadowGo, in ShadowProjectionOutput output)
        {
            shadowGo.transform.position = ToUnity(output.Position);
            SpriteRenderer sr = shadowGo.GetComponent<SpriteRenderer>();
            if (sr != null) ApplySpriteScale(sr, in output);
        }

        private void ApplySpriteScale(SpriteRenderer sr, in ShadowProjectionOutput output)
        {
            Vector2 spriteSize = sr.sprite.bounds.size;

            sr.transform.localScale = new Vector3(
                output.Size.X / spriteSize.x,
                output.Size.Y / spriteSize.y,
                1f
            );
        }
        private static Numerics.Vector3 ToNumerics(Vector3 v) => new Numerics.Vector3(v.x, v.y, v.z);
        private static Vector3 ToUnity(Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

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

#if UNITY_EDITOR
        //编辑器下可视化从光源射向各投影物并落到幕布上的射线
        private void OnDrawGizmos()
        {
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
    }
}
