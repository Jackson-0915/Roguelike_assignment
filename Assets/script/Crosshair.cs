//using UnityEngine;

//public class UICrosshair : MonoBehaviour
//{
//    private RectTransform rectTransform;

//    void Awake()
//    {
//        rectTransform = GetComponent<RectTransform>();
//    }

//    void Start()
//    {
//        // 初始状态：建议先设置为 None，等一帧后再限制，防止 Build 初始化错误
//        Cursor.visible = false;
//        Cursor.lockState = CursorLockMode.None;
//    }

//    void LateUpdate()
//    {
//        // 如果正在升级菜单中，不执行准星同步
//        if (Cursor.visible) return;

//        // 每一帧同步准星 UI 到鼠标位置
//        rectTransform.position = Input.mousePosition;

//        // 确保鼠标被限制在窗口内，但不要使用 Locked（Locked 会把坐标定死在中心）
//        if (Cursor.lockState != CursorLockMode.Confined)
//        {
//            Cursor.lockState = CursorLockMode.Confined;
//        }
//    }
//}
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
        // 初始化：釋放滑鼠，並隱藏系統游標
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.None;
    }

    void Update()
    {
        // 每一幀同步準星 UI 到滑鼠位置
        // 因為 CursorLockMode.None，Input.mousePosition 即使在 Build 也是準的
        rectTransform.position = Input.mousePosition;

        // 再次確保滑鼠是隱藏的 (防止點擊後系統滑鼠跑出來)
        if (Cursor.visible) Cursor.visible = false;
    }
}