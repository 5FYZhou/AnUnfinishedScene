using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Constants;
public class spawnCast : MonoBehaviour
{
    public levelControl lc;
    private void OnEnable()
    {
        _event.OnNewCastSpawn += newCastSpawning;
    }
    private void OnDisable()
    {
        _event.OnNewCastSpawn -= newCastSpawning;
    }

    private void newCastSpawning(string name)
    {
        castInfor ci = lc.castList[int.Parse(name)];

        if (ci == null)
        {
            Debug.LogError($"未找到角色: {name}");
        }

        string prefabPath = PATH.prefabCastPath + ci.castName + PATH.prefabPathBACK;
        GameObject prefab = Resources.Load<GameObject>(prefabPath);

        if (prefab == null)
        {
            Debug.LogError($"预制体不存在: {prefabPath}");
        }

        GameObject cast = Instantiate(prefab, transform);

        // 设置缩放和位置
        cast.transform.localScale = ci.scaleXYZ;
        Movable mov=cast.GetComponent<Movable>();
        if (mov != null)
        {
            mov.maxLeft=ci.BorderXY[0];
            mov.maxRight = ci.BorderXY[0];
            mov.maxUp = ci.BorderXY[1];
            mov.maxDown = ci.BorderXY[1];
            mov.maxForward = ci.BorderZ[0];
            mov.maxBackward = ci.BorderZ[1];
            mov.MOVABLE = ci.isMovable;
        }
        if (ci.tag != null)
        {
        cast.tag = ci.tag;
        }
        cast.transform.localPosition = new Vector3(0, 0, -ci.BorderZ[0]);
    }
}
