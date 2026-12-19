using System.Collections.Generic;
using UnityEngine;

// Sample the attack window after _PlayerWallJump advances, once per physics step.
[DefaultExecutionOrder(10)]
public class _PlayerCombat : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private _PlayerWallJump playerMovement;
    [SerializeField] private _PlayerAttackHitbox attackHitbox;

    [Header("Runtime State (Read Only While Playing)")]
    [SerializeField] private bool isAttackActive;

    private readonly HashSet<_DamageableTarget> targetsHitThisJump = new();
    private bool wasJumping;

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = GetComponent<_PlayerWallJump>();
        }

        if (playerMovement == null || playerMovement.Config == null || attackHitbox == null)
        {
            Debug.LogError("Player Combat thiếu Player Movement, Gameplay Config hoặc Attack Hitbox.", this);
            enabled = false;
            return;
        }

        attackHitbox.Initialize(this);
        SetAttackActive(false);
    }

    private void FixedUpdate()
    {
        bool isJumping = playerMovement.IsJumping;

        if (isJumping && !wasJumping)
        {
            targetsHitThisJump.Clear();
        }

        bool isInsideAttackWindow =
            isJumping &&
            playerMovement.JumpNormalizedTime >= playerMovement.Config.AttackWindowStart &&
            playerMovement.JumpNormalizedTime <= playerMovement.Config.AttackWindowEnd;

        SetAttackActive(isInsideAttackWindow);
        wasJumping = isJumping;
    }

    public void TryHit(Collider2D other)
    {
        if (!isAttackActive)
        {
            return;
        }

        _DamageableTarget target = other.GetComponentInParent<_DamageableTarget>();
        if (target == null || !targetsHitThisJump.Add(target))
        {
            return;
        }

        target.ReceiveHit(playerMovement);
    }

    private void SetAttackActive(bool shouldBeActive)
    {
        if (isAttackActive == shouldBeActive && attackHitbox != null)
        {
            return;
        }

        isAttackActive = shouldBeActive;
        attackHitbox.SetActive(isAttackActive, playerMovement.JumpDirection);
    }

    private void OnDisable()
    {
        if (attackHitbox != null)
        {
            attackHitbox.SetActive(false, 1f);
        }
    }
}
