using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class key_trigger : MonoBehaviour
{



    // 触发检测：当有物体进入key的触发区域时调用（2D场景，对应你之前的2D玩家）
    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("有物体进入了key的触发区域！物体名称：" + other.gameObject.name);
        // 1. 判断进入触发区域的是不是player（通过Tag筛选，避免其他物体误触发）
        if (other.CompareTag("Player"))
        {
            MusicMgr.Instance.PlaySound("获得筷子状物体");

            Debug.Log("玩家碰到了钥匙！");

            EventCenter.CallGetKey(this.name);

            /*
            // 2. 找到player身上的脚本，获取getkey变量并设为true
            // 注意：替换「PlayerMove」为你player实际挂载的脚本名称（比如之前的playerMove）
            playerMove playerScript = other.GetComponent<playerMove>();
            if (playerScript != null)
            {  
                // 3. 给player的getkey赋值为true（必须保证player脚本中的getkey是public）
                playerScript.getKey = true;
                Debug.Log("玩家已获取钥匙，getkey = true");

                // 4. 可选：获取钥匙后隐藏/销毁key，避免重复触发（更符合游戏逻辑）
                gameObject.SetActive(false); // 隐藏key（可恢复）
                // Destroy(gameObject); // 销毁key（不可恢复）

                EventCenter.CallGetKey(this.name);

            }
            else
            {
                Debug.LogError("未在player上找到指定脚本，请检查脚本名称是否正确！");
            }*/
        }
    }
}