using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using static Constants;
public class newCastControl : MonoBehaviour
{
    public GameObject level;
    public GameObject prefabsIcon;
    private levelControl lc;

    void Start()
    {
        lc=level.GetComponent<levelControl>();
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.CompareTag(tags.iconTag))
            {
                Destroy(child.gameObject);
            }
        }
        GenerateCastIcons();
    }

    void GenerateCastIcons()
    {
        for (int i = 0; i < lc.castList.Count; i++)
        {
            castInfor castInfo = lc.castList[i];
            GameObject icon = Instantiate(prefabsIcon, transform);
            // 1. 将预制体改名为castName
            icon.name = i.ToString();
            // 2. 查找Image组件并设置图片
            SetImageSprite(icon, castInfo.castName);

        }
    }

    void SetImageSprite(GameObject icon, string castName)
    {
        Image image = icon.transform.GetChild(0).GetComponent<Image>();
        if (image != null)
        {
            // 加载图片
            string imagePath = PATH.iconImagePath + castName;
            Sprite sprite = Resources.Load<Sprite>(imagePath);

            if (sprite != null)
            {
                image.sprite = sprite;
                Debug.Log($"成功加载图片: {castName}");
            }
            else
            {
                Debug.LogWarning($"未找到图片: {imagePath}");
            }
        }
        else
        {
            Debug.LogError($"在预制体 {icon.name} 中未找到Image组件");
        }
    }

    private void OnEnable()
    {
        _event.OnNewCastSpawn += OnClickButton;
    }
    private void OnDisable()
    {
        _event.OnNewCastSpawn -= OnClickButton;
    }
    private void OnClickButton(string name)
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name==name)
            {
                Destroy(child.gameObject);
                return;
            }
        }
    }

}
