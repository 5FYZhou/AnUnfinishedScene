using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class EventCenter
{
    public static event Action<bool> ChangeCamera;

    public static void CallChangeCamera(bool isScreen)
    {
        ChangeCamera?.Invoke(isScreen);
    }

    public static event Action<string> GetKey;

    public static void CallGetKey(string keyName)
    {
        GetKey?.Invoke(keyName);
    }

    public static event Action TouchDoor;

    public static void CallTouchDoor()
    {
        TouchDoor?.Invoke();
    }
}
