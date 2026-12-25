using System.Collections.Generic;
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

        [Header("公鸡出生")]
        [Tooltip("运行时生成的公鸡预制体")]
        public GameObject playerPre;
        [Tooltip("皮影出生点：切到幕前时在此 Transform 位置生成公鸡")]
        public Transform birthPoint;
        [Tooltip("相对出生点的偏移")]
        public Vector3 playerPosOffSet = Vector3.zero;

        private sealed class ShadowEntry
        {
            public GameObject Paper;
            public GameObject Shadow;

            public ShadowEntry(GameObject paper, GameObject shadow)
            {
                Paper = paper;
                Shadow = shadow;
            }
        }

        //影子对皮影
        private readonly List<ShadowEntry> shadows = new();
        //运行时生成的公鸡
        private GameObject spawnedPlayer;
        private bool _inFrontstage;
        private bool _hasSavedPlayerPose;
        private Vector3 _savedPlayerPos;
        private Quaternion _savedPlayerRot;

        private void OnEnable()
        {
            EventCenter.GameStateChanged += OnGameStateChanged;
        }

        private void OnDisable()
        {
            EventCenter.GameStateChanged -= OnGameStateChanged;
            DestroyAllShadows();
            DestroyPlayer();
        }

        private void OnGameStateChanged(GameState state, EventCenter.GameStateFlags flags)
        {
            if (state != GameState.Frontstage && state != GameState.Backstage) return;
            bool inFrontstage = state == GameState.Frontstage;
            if (_inFrontstage == inFrontstage) return;
            _inFrontstage = inFrontstage;

            if (inFrontstage)
            {
                SyncShadows();
                ShowPlayer();
            }
            else
            {
                HideShadows();
                HidePlayer();
            }
        }

        private void ShowPlayer()
        {
            if (spawnedPlayer == null)
            {
                if (playerPre == null || birthPoint == null)
                {
                    Debug.LogWarning("CreatShadow: 公鸡预制体或出生点未设置，跳过生成公鸡");
                    return;
                }
                spawnedPlayer = Instantiate(playerPre, birthPoint.position + playerPosOffSet, birthPoint.rotation);
                if (parent) spawnedPlayer.transform.SetParent(parent);
                _hasSavedPlayerPose = false;
            }

            if (_hasSavedPlayerPose)
                spawnedPlayer.transform.SetPositionAndRotation(_savedPlayerPos, _savedPlayerRot);

            spawnedPlayer.SetActive(true);

            Rigidbody2D rb = spawnedPlayer.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        private void HidePlayer()
        {
            if (spawnedPlayer == null) return;

            _savedPlayerPos = spawnedPlayer.transform.position;
            _savedPlayerRot = spawnedPlayer.transform.rotation;
            _hasSavedPlayerPose = true;

            Rigidbody2D rb = spawnedPlayer.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;

            if (spawnedPlayer.activeSelf)
                spawnedPlayer.SetActive(false);
        }

        private void DestroyPlayer()
        {
            if (spawnedPlayer != null)
                Destroy(spawnedPlayer);
            spawnedPlayer = null;
            _hasSavedPlayerPose = false;
        }

        private void SyncShadows()
        {
            if (database == null)
            {
                Debug.LogError("MatSprite_SO 未设置");
                return;
            }

            for (int i = shadows.Count - 1; i >= 0; i--)
            {
                ShadowEntry entry = shadows[i];
                if (entry.Paper == null)
                {
                    if (entry.Shadow != null) Destroy(entry.Shadow);
                    shadows.RemoveAt(i);
                }
                else if (entry.Shadow == null)
                {
                    shadows.RemoveAt(i);
                }
            }

            HashSet<GameObject> shadowObjects = new HashSet<GameObject>();
            for (int i = 0; i < shadows.Count; i++)
            {
                if (shadows[i].Shadow != null)
                    shadowObjects.Add(shadows[i].Shadow);
            }

            Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);

            foreach (var r in renderers)
            {
                if (r == null || shadowObjects.Contains(r.gameObject)) continue;

                string targetName = r.gameObject.name;

                foreach (var pair in database.pairs)
                {
                    if (IsNameMatch(targetName, pair))
                    {
                        ShadowEntry exists = FindShadow(r.gameObject);
                        if (exists == null)
                            CreateShadow(pair, r.gameObject, targetName);
                        else
                        {
                            PlaceShadow(exists.Shadow, pair, r.gameObject);
                        }
                        break;
                    }
                }
            }
        }

        private ShadowEntry FindShadow(GameObject paper)
        {
            for (int i = 0; i < shadows.Count; i++)
            {
                if (shadows[i].Paper == paper)
                    return shadows[i];
            }
            return null;
        }

        private void HideShadows()
        {
            for (int i = 0; i < shadows.Count; i++)
            {
                if (shadows[i].Shadow != null)
                    shadows[i].Shadow.SetActive(false);
            }
        }

        private void DestroyAllShadows()
        {
            for (int i = 0; i < shadows.Count; i++)
            {
                if (shadows[i].Shadow != null)
                    Destroy(shadows[i].Shadow);
            }
            shadows.Clear();
        }

        private bool IsNameMatch(string goName, MaterialSpritePair pair)
        {
            if (string.IsNullOrEmpty(pair.name) || pair.sprite == null)
                return false;

            return goName.Contains(pair.name);
        }

        private void CreateShadow(MaterialSpritePair pair, GameObject paper, string sourceName)
        {
            GameObject go = new GameObject("2D_" + sourceName);
            if (parent) go.transform.SetParent(parent);

            go.layer = pair.isTrigger ? LayerMask.NameToLayer("Default") : LayerMask.NameToLayer("Ground");

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = pair.sprite;
            sr.sortingOrder = pair.orderInLayer;
            //皮影戏：幕前观众看到的影子应是幕后(灯侧)看皮影的左右镜像。
            //SpriteRenderer 默认把原图正面朝幕前相机显示，与幕后看到的皮影同向，
            //故水平翻转一次，恢复"幕后麦穗朝左 -> 幕前影子麦穗朝右"的镜像关系。
            sr.flipX = true;

            ApplyCollider(go, pair.isTrigger, pair.tag);

            ShadowEntry entry = new ShadowEntry(paper, go);
            shadows.Add(entry);
            PlaceShadow(go, pair, paper);
        }

        private void PlaceShadow(GameObject go, MaterialSpritePair pair, GameObject paper)
        {
            Vector3 shadowPos = ProjectToCurtain(spotLight.transform, paper.transform, curtainLayer);
            if (shadowPos == Vector3.zero)
            {
                go.SetActive(false);
                return;
            }

            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) return;
            sr.sprite = pair.sprite;
            sr.sortingOrder = pair.orderInLayer;

            float angle = paper.transform.eulerAngles.x - 90f;
            angle *= paper.transform.eulerAngles.z == 90f ? 1f : -1f;

            Quaternion rot = paper.transform.rotation;
            paper.transform.rotation = initialRot;

            go.transform.position = shadowPos + offset;
            go.transform.eulerAngles = new Vector3(0f, 0f, angle);
            ApplySpriteScale(sr, paper);
            go.SetActive(true);

            paper.transform.rotation = rot;
        }

#if UNITY_EDITOR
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
