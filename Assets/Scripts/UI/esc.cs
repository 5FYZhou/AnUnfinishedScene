using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public class esc : MonoBehaviour
{
    public GameObject escLayer;
   
    // Start is called before the first frame update
    void Start()
    {
        escLayer.SetActive(false);
        
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if (escLayer.activeSelf == false)
            { escLayer.SetActive(true); }
            else
            {
                escLayer.SetActive(false);
            }
        }
       
    }

   public void OnClickYes()
    {
        escLayer.SetActive(false);
        SceneManager.LoadScene("Begin");
    }

    public void OnClickNo()
    {
        escLayer.SetActive(false);
    }
}
