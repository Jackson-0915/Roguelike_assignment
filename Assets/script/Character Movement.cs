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
    public float walkSpeed = 3f;  // 走路速度
    public float runSpeed = 5f;   // 跑步速度 (按住 Shift)
    public float turnSpeed = 15f; // 轉身速度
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

        // 顯示游標，這樣才瞄準得到
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        // 1. 移動輸入
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        moveInput = new Vector3(h, 0f, v).normalized;

        // 2. 判斷狀態
        bool isSprinting = Input.GetKey(KeyCode.LeftShift);
        bool isAiming = Input.GetMouseButton(1); // 按住右鍵瞄準

        // 3. 決定速度 (瞄準時強制慢走)
        currentSpeed = (isSprinting && !isAiming) ? runSpeed : walkSpeed;

        // --- ★ 旋轉邏輯 ★ ---
        HandleRotation(isAiming);
        // -------------------

        // --- ★ 動畫控制 ★ ---

        // A. 移動動畫
        if (moveInput.sqrMagnitude > 0.01f)
        {
            soldierAnimator.SetBool("IsRunning", true);
            // 如果沒在瞄準且有按Shift，才是快跑動畫；否則都是慢動作(走路)
            soldierAnimator.speed = (isSprinting && !isAiming) ? 1f : 0.5f;
        }
        else
        {
            soldierAnimator.SetBool("IsRunning", false);
            soldierAnimator.speed = 1f;
        }

        // B. 射擊動畫
        if (Input.GetMouseButtonDown(0))
        {
            soldierAnimator.SetTrigger("Shoot");
            // 如果沒在瞄準時開槍，為了準確度，瞬間轉向滑鼠
            if (!isAiming) RotateToMouse();
        }
    }

    // 處理旋轉的核心邏輯
    void HandleRotation(bool isAiming)
    {
        // 情況 A: 正在瞄準 -> 強制看滑鼠 (戰鬥姿態)
        if (isAiming)
        {
            RotateToMouse();
        }
        // 情況 B: 普通移動 -> 看著移動方向 (自然轉彎)
        else
        {
            if (moveInput.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveInput);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }
        }
    }

    // 轉向滑鼠的工具函式
    void RotateToMouse()
    {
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