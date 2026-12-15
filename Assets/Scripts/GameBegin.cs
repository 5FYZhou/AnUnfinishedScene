using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameBegin : MonoBehaviour
{
    public string nextSceneName = "Level1";

    private void Start()
    {
        MusicMgr.Instance.PlayBGM("bgm");
    }

    public void BtnStart()
    {   MusicMgr.Instance.PlayBGM("点击一次");
        SceneMgr.Instance.LoadSceneAsyn(nextSceneName);
       
    }

    public void BtnExit()
    {    MusicMgr.Instance.PlayBGM("点击一次");
        Application.Quit();
       
    }

}
