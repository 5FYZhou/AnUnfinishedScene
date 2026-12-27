using Unfinished.Data;
using Unfinished.Logic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Unfinished.Presentation.UI
{
    public class CastPlacementUI : MonoBehaviour
    {
        [Tooltip("皮影资源表：条目顺序需与当前关卡的纯 C# 配置表一致")]
        public CastSpawn_SO config;

        [Tooltip("图标按钮预制体（需含 Button + Image）")]
        public GameObject iconPrefab;

        [Tooltip("按钮生成的父节点（滚动视图 Content）")]
        public Transform contentRoot;

        [Tooltip("皮影放置父节点（场景的 DefaultShadow）；留空则用自身节点")]
        public Transform spawnParent;

        private void Start()
        {
            BuildButtons();
        }

        private void BuildButtons()
        {
            if (config == null)
            {
                Debug.LogError("CastPlacementUI: 未设置皮影资源表 config");
                return;
            }
            if (iconPrefab == null)
            {
                Debug.LogError("CastPlacementUI: 未设置图标预制体 iconPrefab");
                return;
            }
            if (!SceneName.TryGetLevelId(SceneManager.GetActiveScene().name, out int levelId))
            {
                Debug.LogError("CastPlacementUI: 当前场景名不符合 Level_正整数 约定");
                return;
            }

            CastPlacementEntry[] entries = CastPlacementTable.Get(levelId);
            if (entries.Length != config.casts.Count)
            {
                Debug.LogError($"CastPlacementUI: 关卡 {levelId} 配置数 {entries.Length} 与 SO 条目数 {config.casts.Count} 不一致");
                return;
            }

            Transform parent = contentRoot != null ? contentRoot : transform;
            for (int i = 0; i < entries.Length; i++)
            {
                CastPlacementEntry entry = entries[i];
                CastSpawnPair pair = config.casts[i];
                if (pair.prefab == null)
                {
                    Debug.LogError($"CastPlacementUI: 条目 {i}（{entry.CastId}）未设置 prefab");
                    continue;
                }

                GameObject icon = Instantiate(iconPrefab, parent);
                Image image = icon.GetComponentInChildren<Image>();
                if (image != null) image.sprite = pair.sprite;

                Button button = icon.GetComponentInChildren<Button>();
                if (button == null)
                {
                    Debug.LogError($"CastPlacementUI: 条目 {i}（{entry.CastId}）的按钮预制体缺少 Button");
                    continue;
                }

                GameObject iconGO = icon;
                GameObject prefab = pair.prefab;
                button.onClick.AddListener(() => PlaceCast(entry, prefab, iconGO));
            }
        }

        private void PlaceCast(CastPlacementEntry entry, GameObject prefab, GameObject iconGO)
        {
            Transform parent = spawnParent != null ? spawnParent : transform;
            GameObject cast = Instantiate(prefab, parent);
            cast.name = entry.CastId;
            cast.transform.localScale = new Vector3(
                entry.LocalScale.X, entry.LocalScale.Y, entry.LocalScale.Z);
            cast.transform.localPosition = new Vector3(
                entry.LocalPosition.X, entry.LocalPosition.Y, entry.LocalPosition.Z);

            if (!string.IsNullOrEmpty(entry.Tag) && entry.Tag != "Untagged")
                cast.tag = entry.Tag;

            iconGO.SetActive(false);
        }
    }
}
