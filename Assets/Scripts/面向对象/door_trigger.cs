using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class door_trigger : MonoBehaviour
{

    // 触发检测：当有物体进入key的触发区域时调用（2D场景，对应你之前的2D玩家）
    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("有物体进入了key的触发区域！物体名称：" + other.gameObject.name);
        // 1. 判断进入触发区域的是不是player（通过Tag筛选，避免其他物体误触发）
        if (other.CompareTag("Player"))
        {
           
            Debug.Log("玩家碰到了门！");

            // 2. 找到player身上的脚本，获取getkey变量并设为true
            // 注意：替换「PlayerMove」为你player实际挂载的脚本名称（比如之前的playerMove）
            playerMove playerScript = other.GetComponent<playerMove>();

            CreatShadow creatShadow = FindObjectOfType<CreatShadow>();

            //if (creatShadow.hasKey)
            //{  
            //    MusicMgr.Instance.PlaySound("WIN");

            //    Debug.Log("开门，WIN！");

            //    // 4. 可选：获取钥匙后隐藏/销毁key，避免重复触发（更符合游戏逻辑）
            //    gameObject.SetActive(false); // 隐藏key（可恢复）
            //    // Destroy(gameObject); // 销毁key（不可恢复）

            //    // 禁用玩家输入，防止继续移动
            //    playerScript.DisableInput();
            //    // 切换到下一个场景
            //    SceneMgr.Instance.ChangeToNextScene();
            //}
            //else
            //{
            //    Debug.Log("缺少钥匙！");

            //    MusicMgr.Instance.PlaySound("error");
            //}
        }
    }
}