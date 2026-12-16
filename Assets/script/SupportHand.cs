using UnityEngine;

// Offsets are measured from the shared right-hand grip in Soldier units.
public class SupportHand : MonoBehaviour
{
    internal Transform grip;
    internal Vector3 offset;
    private Animator animator;

    void Awake() => animator = GetComponent<Animator>();

    void OnAnimatorIK(int layerIndex)
    {
        if (grip == null || offset == Vector3.zero || GameManager.isGameOver) return;
        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
        animator.SetIKPosition(AvatarIKGoal.LeftHand, grip.TransformPoint(offset));
    }
}
