using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class levelLock : MonoBehaviour
{
    public GameObject levelSelectPanel;
    Button[] levelSelectButtons;
    int unlockedLevelIndex;
    // Start is called before the first frame update
    void Start()
    {
        unlockedLevelIndex = PlayerPrefs.GetInt("unlockedLevelIndex");
        levelSelectButtons = new Button[levelSelectPanel.transform.childCount];
        for (int i = 0; i < levelSelectPanel.transform.childCount; i++)
        {
            levelSelectButtons[i] = levelSelectPanel.transform.GetChild(i).GetComponent<Button>();
        }
        //Setup_weather those buttons and interactable
        for (int i = 1; i < levelSelectButtons.Length; i++)
        {
            levelSelectButtons[i].interactable = false;
            levelSelectButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = (i + 1).ToString();
        }
        //Setup interactable and setup onclick listener
        for (int i = 1; i < unlockedLevelIndex; i++)
        {
            levelSelectButtons[i].interactable = true;
        }
    }

    public void levelChange(string nextSceneName)
    {
        SceneMgr.Instance.LoadSceneAsyn(nextSceneName);
    }

}
