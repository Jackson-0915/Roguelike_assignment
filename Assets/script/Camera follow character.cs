using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 10f, -8f);
    public float smoothSpeed = 5f;

    void Start() // ★ 新增這個 Start
    {
        if (target != null)
        {
            // 遊戲一開始，直接把攝影機瞬移到目標位置，不要平滑移動
            Vector3 desiredPosition = target.position + offset;
            transform.position = desiredPosition;
            transform.LookAt(target);
        }
    }
    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;

        transform.LookAt(target);
    }
}
