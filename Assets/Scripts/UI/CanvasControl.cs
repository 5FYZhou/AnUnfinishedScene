using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CanvasControl : MonoBehaviour
{
    public GameObject SpawnMenu;
    private Camera mainCam;
    private void Start()
    {
        mainCam = Camera.main;
    }
    void Update()
    {
        if (mainCam.enabled)
        {
            SpawnMenu.SetActive(true);
        }
        else {
            SpawnMenu.SetActive(false);
        }

    }
}
