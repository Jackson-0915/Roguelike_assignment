//using UnityEngine;

//[RequireComponent(typeof(CharacterController))]
//public class PlayerMovement : MonoBehaviour
//{
//    public float moveSpeed = 5f;
//    public float gravity = 20f;

//    private CharacterController controller;
//    private Vector3 moveInput;
//    private Vector3 velocity;

//    void Awake()
//    {
//        controller = GetComponent<CharacterController>();
//        // 强制确保鼠标不会被物理锁定在中心
//        Cursor.lockState = CursorLockMode.Confined;
//        Cursor.visible = false;
//    }

//    void Update()
//    {
//        // 1. 移动输入
//        moveInput = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical")).normalized;

//        // 2. 只有当鼠标在屏幕内移动时才处理旋转
//        RotatePlayerToMouse();

//        // 调试用：如果按 R 键可以重置鼠标状态
//        if (Input.GetKeyDown(KeyCode.R))
//        {
//            Cursor.lockState = CursorLockMode.Confined;
//        }
//    }

//    void RotatePlayerToMouse()
//    {
//        // 直接使用屏幕坐标，即使鼠标没被显示也能获取位置
//        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
//        Plane groundPlane = new Plane(Vector3.up, transform.position);

//        if (groundPlane.Raycast(ray, out float hitDist))
//        {
//            Vector3 targetPoint = ray.GetPoint(hitDist);
//            Vector3 lookDir = targetPoint - transform.position;
//            lookDir.y = 0;

//            if (lookDir.sqrMagnitude > 0.01f)
//            {
//                transform.rotation = Quaternion.LookRotation(lookDir);
//            }
//        }
//    }

//    void FixedUpdate()
//    {
//        Vector3 motion = moveInput * moveSpeed;
//        if (controller.isGrounded && velocity.y < 0) velocity.y = -2f;
//        else velocity.y -= gravity * Time.fixedDeltaTime;

//        motion.y = velocity.y;
//        controller.Move(motion * Time.fixedDeltaTime);
//    }
//}
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("數值設定")]
    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float gravity = 20f;

    [Header("元件設定")]
    public Animator soldierAnimator;

    private CharacterController controller;
    private Vector3 moveInput;
    private Vector3 velocity;
    private float currentSpeed;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        // 初始化：釋放滑鼠控制權，並隱藏系統游標
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    void Update()
    {
        // ★ 強制檢查：防止 Build 裡面的其他機制(如點擊視窗)把滑鼠鎖回去
        // 如果發現滑鼠被鎖住了，馬上解鎖，並確保隱藏
        if (Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false; // ★ 這裡一定要是 false，不然會看到兩個滑鼠
        }

        // 1. 旋轉邏輯
        RotateToMouse();

        // 2. 移動輸入
        HandleMovementInput();
    }

    void HandleMovementInput()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        moveInput = new Vector3(h, 0f, v).normalized;
        bool isSprinting = Input.GetKey(KeyCode.LeftShift);
        currentSpeed = isSprinting ? runSpeed : walkSpeed;
    }

    void RotateToMouse()
    {
        if (Camera.main == null) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, transform.position);

        Vector3 targetPoint;

        // 1. 嘗試打地板 (數學平面)
        if (groundPlane.Raycast(ray, out float hitDist))
        {
            // 如果打到地板，就看那個點
            targetPoint = ray.GetPoint(hitDist);
        }
        else
        {
            // ★ 關鍵修正：如果打到天空 (沒打到地板)
            // 就假裝目標在射線方向的 1000 公尺遠處
            // 這樣角色還是會轉向那個方向，不會卡住
            targetPoint = ray.GetPoint(1000f);
        }

        // --- 剩下的旋轉邏輯保持不變 ---

        // 畫線除錯 (看你要不要留)
        // Debug.DrawLine(transform.position, targetPoint, Color.yellow);

        Vector3 lookDir = targetPoint - transform.position;
        lookDir.y = 0; // 強制水平旋轉

        if (lookDir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }

    void FixedUpdate()
    {
        Vector3 motion = moveInput * currentSpeed;

        if (controller.isGrounded && velocity.y < 0) velocity.y = -2f;
        else velocity.y -= gravity * Time.fixedDeltaTime;

        motion.y = velocity.y;
        controller.Move(motion * Time.fixedDeltaTime);
    }
    // ★ 把這段加在 PlayerMovement.cs 的最後面 (Class 結束前) ★
    void OnGUI()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 30;
        style.normal.textColor = Color.red;
        style.fontStyle = FontStyle.Bold;

        // 1. 顯示滑鼠座標
        // 如果這個數字一直卡在螢幕中間 (例如 960, 540) 不動，代表滑鼠被鎖死了！
        GUILayout.Label($"Mouse Pos: {Input.mousePosition}", style);

        // 2. 顯示滑鼠鎖定狀態
        // 如果這裡顯示 "Locked"，代表還有其他腳本在搞鬼！
        GUILayout.Label($"Cursor State: {Cursor.lockState}", style);

        // 3. 顯示射線檢測結果
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, transform.position);
        if (groundPlane.Raycast(ray, out float hitDist))
        {
            GUILayout.Label($"Hit Point: {ray.GetPoint(hitDist)}", style);
        }
        else
        {
            GUILayout.Label("RAYCAST MISSING! (射線沒打到地板)", style);
        }
    }
}