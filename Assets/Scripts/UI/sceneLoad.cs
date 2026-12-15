using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;



public class sceneLoad : MonoBehaviour
{
    public float fadeTime = 0.5f;
    public Button nextButton;
    public RectTransform levelPanel;

    // Start is called before the first frame updat
    private void Start()
    {
        if (nextButton != null)
        {
            nextButton.gameObject.SetActive(false);
        }
        if (levelPanel != null)
        {
            levelPanel.gameObject.SetActive(false);
        }
    }



    public void levelSelected()
    {
        levelPanel.gameObject.SetActive(true);
        nextButton.gameObject.SetActive(true);
        //levelPanel.DOAnchorPos(new Vector2(0, 0), fadeTime).SetEase(Ease.OutQuad).From(new Vector2(0, -500)).SetUpdate(true);
    }

    public void levelUnselected()
    {
        //levelPanel.DOAnchorPos(new Vector2(0, -500), fadeTime).SetEase(Ease.InQuad).OnComplete(() => levelPanel.gameObject.SetActive(false)).SetUpdate(true);
    }

}
