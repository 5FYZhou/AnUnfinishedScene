using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class Constants 
{

    [System.Serializable]
    public class castInfor
    {
        public string castName;
        public bool isMovable;
        public string tag;
        public Vector3 scaleXYZ;
        public Vector2 BorderXY;
        public Vector2 BorderZ;
    }
    static public class tags
    {
        public const string iconTag = "icon";
    }

    static public class PATH
    {
        public const string iconImagePath = "image/";
        public const string prefabCastPath = "prefabs/paper/";
        public const string prefabPathBACK = " Variant";
    }



    public static class _event {
        public static Action<string> OnNewCastSpawn;
        public static void NewCastSpawning(string name)
        {
            OnNewCastSpawn?.Invoke(name);
        }
    }
}
