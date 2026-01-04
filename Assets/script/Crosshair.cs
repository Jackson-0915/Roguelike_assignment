using UnityEngine;

public class UICrosshair : MonoBehaviour
{
    private RectTransform rectTransform;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    void Start()
    {
        // 初始狀態：先隱藏滑鼠
        Cursor.visible = false;
        // 先設定為 None 避免初始化時被鎖死，下一幀 LateUpdate 會自動修正為 Confined
        Cursor.lockState = CursorLockMode.None;
    }

    void LateUpdate()
    {
        // 1. 禮讓機制：如果滑鼠顯示出來了（例如打開了商店 Tab），準星就暫停跟隨
        // 這樣你在點按鈕時，準星圖案不會擋住滑鼠，也不會跟著跑
        if (Cursor.visible) return;

        // 2. 同步準星位置：將 UI 移動到滑鼠座標
        rectTransform.position = Input.mousePosition;

        // 3. 強制限制範圍：把滑鼠限制在遊戲視窗內 (Confined)
        // 這能防止你在激動甩槍時，滑鼠飛到第二個螢幕或桌面點到外面
        if (Cursor.lockState != CursorLockMode.Confined)
        {
            Cursor.lockState = CursorLockMode.Confined;
        }
    }
}