using UnityEngine;

public class ModelAnchor : MonoBehaviour
{
    [Header("鎖定目標")]
    public Transform rootObject; // 拖入最上層的 Monster 3

    [Header("位置微調")]
    public Vector3 fixOffset = new Vector3(0, -0.85f, 0); // 在這裡調整高度

    void LateUpdate()
    {
        // LateUpdate 會在動畫播放完之後執行
        if (rootObject != null)
        {
            // 1. 強制把位置抓回 (Root位置 + 偏移量)
            // 這樣不管動畫怎麼跳，模型都會被釘在這一點
            transform.position = rootObject.position + fixOffset;

            // 2. 強制同步旋轉 (避免轉身時分離)
            transform.rotation = rootObject.rotation;
        }
    }
}