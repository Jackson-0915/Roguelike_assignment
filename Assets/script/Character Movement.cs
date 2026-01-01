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
    private Vector3 moveInput;       // 世界空間的移動輸入 (WASD)
    private Vector3 velocity;
    private float currentSpeed;
    public Camera mainCamera; 
    [Header("转向设置")]
    public LayerMask groundLayer; // 在 Inspector 里新建一个 Layer 叫 "Ground"，并分配给地板
    void Awake()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;
    }

    void Update()
    {
        // 1. 旋轉 (永遠看滑鼠)
        RotateToMouse();

        // 2. 移動輸入
        HandleMovementInput();

        // 3. 處理動畫 (★這裡改最多★)
        // HandleAnimation();
        RotatePlayerToMouse();
    }

    void RotatePlayerToMouse()
    {
        // 1. 发射射线
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        // 2. 这里的 groundLayer 确保射线只撞击地面，不会撞到玩家自己或 UI
        if (Physics.Raycast(ray, out hit, 100f, groundLayer))
        {
            Vector3 targetPoint = hit.point;
            Vector3 lookDir = targetPoint - transform.position;
            lookDir.y = 0; // 锁定水平旋转

            if (lookDir != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(lookDir);
            }
        }
    }
    void HandleMovementInput()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        moveInput = new Vector3(h, 0f, v).normalized; // 這是世界座標的移動
        bool isSprinting = Input.GetKey(KeyCode.LeftShift);
        currentSpeed = isSprinting ? runSpeed : walkSpeed;
    }

    //void HandleAnimation()
    //{
        // --- ★ 關鍵數學轉換 ★ ---
        // 我們要算出：移動方向 (moveInput) 相對於 角色面朝方向 (transform) 到底是哪邊？
        // 例如：我向左走(World Left)，但我臉朝右(Face Right)，這對我來說就是「後退」。
        //Vector3 localMove = transform.InverseTransformDirection(moveInput);

        // localMove.z 代表 前後 (正=前, 負=後)
        // localMove.x 代表 左右 (正=右, 負=左)

        // 把數值傳給 Animator (你要去 Animator 設定這兩個浮點數參數)
       // soldierAnimator.SetFloat("InputX", localMove.x, 0.1f, Time.deltaTime);
        //soldierAnimator.SetFloat("InputZ", localMove.z, 0.1f, Time.deltaTime);
    //}

    void RotateToMouse()
    {
        // 增加空值保护，防止相机丢失导致整个脚本崩溃
        if (Camera.main == null)
        {
            Debug.LogWarning("找不到主相机！请检查主相机的 Tag 是否为 MainCamera");
            return;
        }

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