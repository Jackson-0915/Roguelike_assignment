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
        if (Camera.main == null)
        {
            // 防止場景切換時找不到相機報錯
            return;
        }

        // 1. 因為上面強制設為 None，這裡的 Input.mousePosition 在 Build 裡也會是正確的螢幕座標
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, transform.position);

        if (groundPlane.Raycast(ray, out float hitDist))
        {
            Vector3 targetPoint = ray.GetPoint(hitDist);
            Vector3 lookDir = targetPoint - transform.position;
            lookDir.y = 0;

            if (lookDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(lookDir);
            }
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
}