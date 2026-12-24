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
        [Tooltip("图标按钮预制体（需含 Button + Image + CastIconButton）")]
        public GameObject iconPrefab;

        [Tooltip("已有图标的 Tag，重建时清除（对应 GGJ 的 icon tag）")]
        public string iconTag = "icon";

        private void Start()
        {
            EventCenter.CallRequestCastIconPaths();
        }

        public void Rebuild(EventCenter.CastIconEntry[] entries)
        {
            if (iconPrefab == null)
            {
                Debug.LogError("CastIconList: 未设置图标预制体 iconPrefab");
                return;
            }
            if (entries == null)
            {
                Debug.LogError("CastIconList: 未收到图标路径列表");
                return;
            }

            // 清除旧图标
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (!string.IsNullOrEmpty(iconTag) && child.CompareTag(iconTag))
                    Destroy(child.gameObject);
            }

            for (int i = 0; i < entries.Length; i++)
            {
                EventCenter.CastIconEntry entry = entries[i];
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
                    Sprite sprite = LoadIcon(entry.IconPath);
                    if (sprite != null)
                        image.sprite = sprite;
                    else
                        Debug.LogError($"CastIconList: 条目 {i}（{entry.Name}）图标加载失败，路径「{entry.IconPath}」");
                }
            }
        }

        private static Sprite LoadIcon(string iconPath)
        {
            if (string.IsNullOrEmpty(iconPath)) return null;

            int hash = iconPath.IndexOf('#');
            string path = hash >= 0 ? iconPath.Substring(0, hash) : iconPath;
            string spriteName = hash >= 0 ? iconPath.Substring(hash + 1) : null;

            if (string.IsNullOrEmpty(spriteName))
                return Resources.Load<Sprite>(path);

            Sprite[] sprites = Resources.LoadAll<Sprite>(path);
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i].name == spriteName)
                    return sprites[i];
            }
            return null;
        }

        private void OnEnable()
        {
            EventCenter.SpawnCastByIndex += OnSpawned;
            EventCenter.CastIconPathsProvided += OnCastIconPathsProvided;
        }

        private void OnDisable()
        {
            EventCenter.SpawnCastByIndex -= OnSpawned;
            EventCenter.CastIconPathsProvided -= OnCastIconPathsProvided;
        }

        private void OnCastIconPathsProvided(EventCenter.CastIconEntry[] entries)
        {
            Rebuild(entries);
        }

        // GGJ 中生成一个皮影就销毁对应图标；此处默认不销毁（可重复放置），
        // 保留事件订阅以便将来按需求开启消费行为。
        private void OnSpawned(int index)
        {
            // 需要"生成即移除图标"时，可在此处 Destroy(transform.Find(index.ToString())?.gameObject);
        }
    }
}
