using UnityEngine;

public class CameraFacing : MonoBehaviour
{
    void LateUpdate()
    {
        // 讓這個物件的旋轉角度，永遠跟「主攝影機」一樣
        // 這樣血條就會永遠正對著螢幕，不會歪掉
        transform.rotation = Camera.main.transform.rotation;
    }
}