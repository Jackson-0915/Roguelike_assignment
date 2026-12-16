using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float walkSpeed = 4.2f;
    public float runSpeed = 6.6f;
    public float gravity = 20f;

    [Header("Movement Feel")]
    [Min(0.01f)] public float accelerationTime = 0.14f;
    [Min(0.01f)] public float brakingTime = 0.09f;
    [Min(0.01f)] public float turnSmoothTime = 0.055f;
    [Range(0.1f, 1f)] public float strafeSpeedMultiplier = 0.84f;
    [Range(0.1f, 1f)] public float backwardSpeedMultiplier = 0.72f;
    public Animator soldierAnimator;

    private CharacterController controller;
    private Vector3 horizontalMotion;
    private float verticalSpeed;
    private float turnVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void OnDisable()
    {
        horizontalMotion = Vector3.zero;
        turnVelocity = 0f;
    }

    void Update()
    {
        if (GameManager.IsGameplayBlocked) return;

        Vector2 axes = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        Vector2 input = Vector2.ClampMagnitude(axes, 1f);
        float speed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
        if (TryGetAimPoint(transform.position.y, out Vector3 aimPoint))
            RotateToward(aimPoint, Time.deltaTime);
        MoveCharacter(input, speed, Time.deltaTime);
    }

    public void RestorePosition(Vector3 position, float yaw)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        controller.enabled = true;
        horizontalMotion = Vector3.zero;
        verticalSpeed = 0f;
        turnVelocity = 0f;
    }

    public static bool TryGetAimPoint(float height, out Vector3 point)
    {
        point = Vector3.zero;
        Camera camera = Camera.main;
        if (camera == null) return false;

        Ray ray = camera.ScreenPointToRay(UICrosshair.AimScreenPosition);
        Plane plane = new Plane(Vector3.up, new Vector3(0f, height, 0f));
        if (!plane.Raycast(ray, out float distance)) return false;

        point = ray.GetPoint(distance);
        return true;
    }

    void RotateToward(Vector3 aimPoint, float deltaTime)
    {
        Vector3 direction = aimPoint - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.12f) return;

        float targetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw,
            ref turnVelocity, turnSmoothTime, 1600f, deltaTime);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    internal void MoveCharacter(Vector2 input, float desiredSpeed, float deltaTime)
    {
        // Keep acceleration in the player's frame so a held key turns with the avatar.
        Vector3 localInput = new Vector3(input.x, 0f, input.y);
        float forwardMultiplier = localInput.z < 0f ? backwardSpeedMultiplier : 1f;
        float speedLimit = desiredSpeed * Mathf.Lerp(forwardMultiplier, strafeSpeedMultiplier,
            localInput.normalized.x * localInput.normalized.x);
        Vector3 targetMotion = localInput * speedLimit;
        float responseTime = input.sqrMagnitude > 0f ? accelerationTime : brakingTime;
        float maxSpeed = Mathf.Max(walkSpeed, runSpeed);
        horizontalMotion = Vector3.MoveTowards(horizontalMotion, targetMotion, maxSpeed / responseTime * deltaTime);

        verticalSpeed = controller.isGrounded && verticalSpeed < 0f ? -2f : verticalSpeed - gravity * deltaTime;
        Vector3 previous = transform.position;
        // Split long frames so even upgraded sprint speeds resolve narrow
        // obstacles before reaching their far side. Keep contacts across steps.
        Vector3 displacement = (transform.TransformDirection(horizontalMotion) + Vector3.up * verticalSpeed) * deltaTime;
        int steps = Mathf.Max(1, Mathf.CeilToInt(horizontalMotion.magnitude * deltaTime / (controller.radius * 0.5f)));
        CollisionFlags contacts = CollisionFlags.None;
        for (int i = 0; i < steps; i++)
            contacts |= controller.Move(displacement / steps);

        if (deltaTime <= 0f) return;
        Vector3 actualVelocity = (transform.position - previous) / deltaTime;
        Vector3 horizontalVelocity = actualVelocity;
        horizontalVelocity.y = 0f;
        // Discard momentum into walls so releasing or turning cannot cause a lurch.
        if ((contacts & CollisionFlags.Sides) != 0 &&
            horizontalVelocity.sqrMagnitude < horizontalMotion.sqrMagnitude)
            horizontalMotion = transform.InverseTransformDirection(horizontalVelocity);

        if (soldierAnimator == null) return;
        // Match stride length to the surface distance on inclines, excluding falls.
        if (controller.isGrounded && horizontalVelocity.sqrMagnitude > 0.01f)
            horizontalVelocity = horizontalVelocity.normalized *
                Mathf.Min(actualVelocity.magnitude, horizontalVelocity.magnitude * 1.4142f);
        Vector3 localVelocity = transform.InverseTransformDirection(horizontalVelocity);
        Vector3 blend = Vector3.ClampMagnitude(localVelocity / Mathf.Max(speedLimit, 0.01f), 1f);
        float damping = horizontalVelocity.sqrMagnitude < 0.01f ? 0f : 0.06f;
        soldierAnimator.SetFloat("InputX", blend.x, damping, deltaTime);
        soldierAnimator.SetFloat("InputZ", blend.z, damping, deltaTime);

        // Ground-relative stride speeds measured on this avatar in the four locomotion clips at 1x.
        Vector3 direction = localVelocity.normalized;
        float straightStride = direction.z < 0f ? 2.4f : 3.9f;
        float strideSpeed = Mathf.Lerp(straightStride, 2.9f, direction.x * direction.x);
        float strideRate = Mathf.Clamp(localVelocity.magnitude / strideSpeed, 0.65f, 3f);
        float playbackSpeed = Mathf.Lerp(1f, strideRate, blend.magnitude);
        soldierAnimator.SetFloat("LocomotionSpeed", playbackSpeed, 0.1f, deltaTime);
    }
}
