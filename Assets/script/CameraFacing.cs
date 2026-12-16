using UnityEngine;

public class CameraFacing : MonoBehaviour
{
    private Transform view;

    void LateUpdate()
    {
        if (view == null)
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            view = camera.transform;
        }
        transform.rotation = view.rotation;
    }
}
