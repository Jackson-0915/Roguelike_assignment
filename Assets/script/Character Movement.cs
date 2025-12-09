using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    [Range(0.01f, 1f)] public float rotationSmooth = 0.15f;
    public float gravity = 20f;
    public float stickToGroundForce = 10f;

    private CharacterController controller;
    private Vector3 moveInput = Vector3.zero;
    private Vector3 lastMoveDirection = Vector3.forward;  // 新增：记住最后一次移动方向
    private Vector3 velocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");
        moveInput = new Vector3(moveX, 0f, moveZ);

        // 关键修复：只要有输入就更新 lastMoveDirection，松手时保持最后方向
        if (moveInput.sqrMagnitude > 0.01f)
        {
            moveInput.Normalize();
            lastMoveDirection = moveInput;  // 记住最后一次有效方向
        }
        // 松手时 moveInput 保持为 zero，但 lastMoveDirection 不变！
    }

    void FixedUpdate()
    {
        // 移动
        Vector3 motion = moveInput * moveSpeed;

        // 转向：永远面向最后一次移动的方向（松手也不乱转！）
        if (moveInput.sqrMagnitude > 0.01f)  // 只有在移动时才实时转向
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveInput);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSmooth);
        }
        // 松手时什么都不做，角色保持最后面向的方向！！！

        // 重力贴地
        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -stickToGroundForce;
        else
            velocity.y -= gravity * Time.fixedDeltaTime;

        motion.y = velocity.y;
        controller.Move(motion * Time.fixedDeltaTime);
    }
}