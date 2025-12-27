using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CoinPickUp : MonoBehaviour
{
    // 注意：因為勾選了 Is Trigger，所以要用 OnTriggerEnter，不能用 OnCollisionEnter
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // --- 新增這行 ---
            // 呼叫 UICoinsAmount 的 AddCoin 函式，加 1 元
            UICoinsAmount.Instance.AddCoin(5);
            // ----------------

            Destroy(gameObject); // 銷毀金幣
        }
    }
}
