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
        // 再次确保鼠标状态
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;
    }

    // 使用 LateUpdate 防止位置抖动或滞后
    void LateUpdate()
    {
        // 强制将 UI 位置对准系统鼠标位置
        rectTransform.position = Input.mousePosition;

        // 如果点击屏幕，再次确保鼠标不会跑出去
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Confined;
        }
    }
}