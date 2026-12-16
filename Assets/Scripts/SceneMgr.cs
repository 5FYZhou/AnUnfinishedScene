using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneMgr : SingletonAutomatic<SceneMgr>
{
    public bool isLoad;
    public GameObject transMask;

    public void ChangeToNextScene()
    {
        //string nextSceneName = FindObjectOfType<CreatShadow>()?.nextSceneName;
        //LoadSceneAsyn(nextSceneName);
    }

    //异步切换场景的方法
    public void LoadSceneAsyn(string name, UnityAction callBack = null)
    {
        StartCoroutine(ReallyLoadSceneAsyn(name, callBack));
    }

    private IEnumerator ReallyLoadSceneAsyn(string name, UnityAction callBack)
    {
        isLoad = true;
        //MusicMgr.Instance.ClearSound();

        StartCoroutine(Fade(0, 1, 0.2f));

        yield return new WaitForSeconds(0.2f);

        AsyncOperation ao = SceneManager.LoadSceneAsync(name);
        //不停的在协同程序中每帧检测是否加载结束 如果加载结束就不会进这个循环每帧执行了
        while (!ao.isDone)
        {
            //可以在这里利用事件中心 每一帧将进度发送给想要得到的地方
            //EventCenter.Instance.EventTrigger<float>(E_EventType.E_SceneLoadChange, ao.progress);
            yield return 0;
        }

        //var cameraData = Camera.main.GetUniversalAdditionalCameraData();
        //cameraData.cameraStack.Add(UIMgr.Instance.uiCamera);
        //避免最后一帧直接结束了 没有同步1出去
        //EventCenter.Instance.EventTrigger<float>(E_EventType.E_SceneLoadChange, 1);

        StartCoroutine(Fade(1, 0, 0.5f));

        yield return new WaitForSecondsRealtime(0.2f);

        callBack?.Invoke();
        callBack = null;

        isLoad = false;
    }


    private IEnumerator Fade(int startAlpha, int endAlpha, float time)
    {
        if (transMask == null) yield break;

        transMask.SetActive(true);

        Image img = transMask.GetComponent<Image>();
        if (img == null) yield break;

        Color color = img.color;
        color.a = startAlpha;
        img.color = color;

        float timer = 0f;

        while (timer < time)
        {
            timer += Time.unscaledDeltaTime; // 不受 Time.timeScale 影响
            float t = timer / time;

            color.a = Mathf.Lerp(startAlpha, endAlpha, t);
            img.color = color;

            yield return null;
        }

        // 保证结束时是目标值
        color.a = endAlpha;
        img.color = color;

        // 如果是淡出（1 -> 0），可以关闭遮罩
        if (endAlpha <= 0f)
        {
            transMask.SetActive(false);
        }
    }

}
