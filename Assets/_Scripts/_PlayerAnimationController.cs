using UnityEngine;

[RequireComponent(typeof(Animator))]
public class _PlayerAnimationController : MonoBehaviour
{
    private static readonly int IsJumpingHash = Animator.StringToHash("IsJumping");

    [SerializeField] private _PlayerWallJump playerMovement;

    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();

        if (playerMovement == null)
        {
            playerMovement = GetComponent<_PlayerWallJump>();
        }

        if (playerMovement == null)
        {
            Debug.LogError("Player Animation Controller chưa được gán Player Movement.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        bool isJumping = playerMovement.IsAlive && !playerMovement.IsAttachedToWall;
        animator.SetBool(IsJumpingHash, isJumping);
    }
}
