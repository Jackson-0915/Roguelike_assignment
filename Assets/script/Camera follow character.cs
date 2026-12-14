using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 10f, -8f);
    [Min(0f)] public float smoothSpeed = 5f;

    void Start()
    {
        if (target == null) return;
        transform.position = target.position + offset;
        SetViewAngle();
    }

    void LateUpdate()
    {
        if (target == null) return;
        float blend = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, target.position + offset, blend);
        SetViewAngle();
    }

    void SetViewAngle()
    {
        // Keep the view steady while the camera catches up to the player.
        if (offset.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(-offset);
    }
}
