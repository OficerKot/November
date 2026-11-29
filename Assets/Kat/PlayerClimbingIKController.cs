
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class PlayerClimbingIKController : MonoBehaviour
{
    [Header("Hands")]
    [SerializeField] private Hand leftHand;
    [SerializeField] private Hand rightHand;

    [Header("IK Constraints")]
    [SerializeField] private TwoBoneIKConstraint leftArmIK;
    [SerializeField] private TwoBoneIKConstraint rightArmIK;

    [Header("Settings")]
    [SerializeField] private float blendSpeed = 5f;

    private void Awake()
    {
        // В начале игры IK выключен
        leftArmIK.weight = 0f;
        rightArmIK.weight = 0f;
    }

    private void Update()
    {
        UpdateHandIK(leftHand, leftArmIK);
        UpdateHandIK(rightHand, rightArmIK);
    }

    private void UpdateHandIK(Hand hand, TwoBoneIKConstraint ik)
    {
        float targetWeight = hand.IsHooking ? 1f : 0f;

        ik.weight = Mathf.MoveTowards(
            ik.weight,
            targetWeight,
            blendSpeed * Time.deltaTime
        );
    }
}
