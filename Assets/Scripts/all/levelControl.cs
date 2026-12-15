using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Constants;
public class levelControl : MonoBehaviour
{
    public List<castInfor> castList = new List<castInfor>();
    public void nextScene(int Index)
    {
        MusicMgr.Instance.PlayBGM("µã»÷Ò»´Î");
        SceneManager.LoadScene(Index);

    }
}
