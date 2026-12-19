using FMODUnity;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class _PlayerWallJump : MonoBehaviour
{
    public enum MovementState
    {
        WallRunning,
        Jumping,
        Landing,
        Paused,
        Dead
    }

    [Header("Configuration")]
    [SerializeField] private _GameplayConfig gameplayConfig;

    [Header("Starting Side")]
    [SerializeField] private bool startsOnLeftWall = true;

    [Header("Audio")]
    [SerializeField] private EventReference landEvent;

    private readonly List<RaycastResult> uiRaycastResults = new();

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Vector2 bodyColliderBaseOffset;
    private _RigBodyGeometry rigBody;

    [Header("Runtime State (Read Only While Playing)")]
    [SerializeField] private MovementState currentState;

    private MovementState stateBeforePause;
    private bool isOnLeftWall;
    private Vector2 jumpStartPosition;
    private Vector2 jumpTargetPosition;
    private float jumpElapsedTime;
    private float fixedVerticalPosition;

    public bool IsAttachedToWall =>
        currentState == MovementState.WallRunning ||
        currentState == MovementState.Landing;

    public bool IsAlive => currentState != MovementState.Dead;
    public _StreakBoost Boost { get; private set; }
    public bool IsBoosting => Boost && Boost.Active;
    public bool IsJumping => currentState == MovementState.Jumping;
    public bool IsOnLeftWall => isOnLeftWall;
    public float WallRunY => fixedVerticalPosition;
    public MovementState CurrentState => currentState;
    public _GameplayConfig Config => gameplayConfig;
    public Collider2D BodyCollider => bodyCollider;
    public Bounds BodyBounds => rigBody != null && rigBody.HasParts ? rigBody.Bounds : bodyCollider.bounds;
    public bool BodyWithinDistance(Collider2D target, float limit)
    {
        if (rigBody != null && rigBody.HasParts) return rigBody.WithinDistance(target, limit);
        var gap = bodyCollider.Distance(target);
        return gap.isValid && gap.distance <= limit;
    }

    // A sword and a hurtbox can share a Rigidbody2D. Only the latter can take damage.
    public static bool TryGetBodyOwner(Collider2D hit, out _PlayerWallJump player)
    {
        player = null;
        var rb = hit.attachedRigidbody;
        return rb && rb.TryGetComponent(out player) &&
               (hit == player.bodyCollider || (player.rigBody != null && player.rigBody.Owns(hit)));
    }
    public float JumpNormalizedTime => gameplayConfig == null
        ? 0f
        : Mathf.Clamp01(jumpElapsedTime / gameplayConfig.JumpDuration);
    public float JumpDirection => isOnLeftWall ? 1f : -1f;

    public event Action JumpStarted;
    public event Action JumpCompleted;
    internal bool JumpLocked { get; set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        Boost = GetComponent<_StreakBoost>();
        bodyCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (bodyCollider != null)
        {
            bodyColliderBaseOffset = bodyCollider.offset;
            var visuals = GetComponent<_PlayerAnimationController>();
            if (visuals && visuals.GameplayRig)
            {
                rigBody = new _RigBodyGeometry(visuals.GameplayRig);
                // Keep the authored offset as the visual wall anchor and legacy fallback.
                if (rigBody.HasParts) bodyCollider.enabled = false;
            }
        }

        if (gameplayConfig == null)
        {
            Debug.LogError("Player Wall Jump chưa được gán Gameplay Config.", this);
            enabled = false;
            return;
        }

        body.freezeRotation = true;
        body.gravityScale = 0f;
        body.linearVelocity = Vector2.zero;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        isOnLeftWall = startsOnLeftWall;
        AlignVerticalPositionToViewport();
        AlignWithCurrentWall();
        ChangeState(MovementState.WallRunning);
    }

    private void Update()
    {
        if (!JumpLocked && currentState == MovementState.WallRunning && JumpWasPressed())
        {
            BeginJump();
        }
    }

    private void FixedUpdate()
    {
        switch (currentState)
        {
            case MovementState.WallRunning:
                HoldWallPosition();
                break;

            case MovementState.Jumping:
                UpdateJump();
                break;

            case MovementState.Landing:
                FinishLanding();
                break;
        }
    }

    private bool JumpWasPressed()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            return !IsPointerOverInteractiveUI(Mouse.current.position.ReadValue());
        }

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            Vector2 touchPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            return !IsPointerOverInteractiveUI(touchPosition);
        }

        return false;
    }

    private bool IsPointerOverInteractiveUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        PointerEventData pointerData = new(EventSystem.current)
        {
            position = screenPosition
        };

        uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, uiRaycastResults);

        foreach (RaycastResult result in uiRaycastResults)
        {
            if (result.gameObject.GetComponentInParent<Selectable>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private void BeginJump()
    {
        jumpElapsedTime = 0f;
        jumpStartPosition = body.position;

        // Sprite nhay nam quanh tam Player, nen collider than cung phai o chinh giua.
        // Offset theo phia tuong chi phu hop khi ninja dang bam tuong.
        CenterBodyColliderForJump();

        float targetX = isOnLeftWall
            ? gameplayConfig.RightWallAnchorX
            : gameplayConfig.LeftWallAnchorX;

        jumpTargetPosition = new Vector2(targetX, fixedVerticalPosition);

        body.linearVelocity = Vector2.zero;
        ChangeState(MovementState.Jumping);
        JumpStarted?.Invoke();
    }

    private void HoldWallPosition()
    {
        Vector2 heldPosition = body.position;
        heldPosition.y = fixedVerticalPosition;
        body.MovePosition(heldPosition);
    }

    private void UpdateJump()
    {
        jumpElapsedTime += Time.fixedDeltaTime;
        float normalizedTime = Mathf.Clamp01(jumpElapsedTime / gameplayConfig.JumpDuration);
        float horizontalProgress = Mathf.SmoothStep(0f, 1f, normalizedTime);

        Vector2 nextPosition = Vector2.Lerp(jumpStartPosition, jumpTargetPosition, horizontalProgress);
        float arcOffset = 4f * gameplayConfig.JumpArcHeight * normalizedTime * (1f - normalizedTime);
        nextPosition.y += arcOffset;
        body.MovePosition(nextPosition);

        if (normalizedTime >= 1f)
        {
            body.position = jumpTargetPosition;
            isOnLeftWall = !isOnLeftWall;
            ChangeState(MovementState.Landing);
            _GameAudio.Instance?.PlayOneShot(landEvent);
            // Protect the landing physics step itself, before JumpCompleted.
            if (Boost) Boost.OnLanded();
        }
    }

    private void FinishLanding()
    {
        AlignWithCurrentWall();
        ChangeState(MovementState.WallRunning);
        JumpCompleted?.Invoke();
    }

    private void AlignWithCurrentWall()
    {
        Vector2 alignedPosition = body.position;
        alignedPosition.x = isOnLeftWall
            ? gameplayConfig.LeftWallAnchorX
            : gameplayConfig.RightWallAnchorX;
        body.position = alignedPosition;

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = !isOnLeftWall;
        }

        if (bodyCollider != null)
        {
            Vector2 offset = bodyColliderBaseOffset;
            offset.x = Mathf.Abs(offset.x) * (isOnLeftWall ? -1f : 1f);
            bodyCollider.offset = offset;
        }
    }

    private void CenterBodyColliderForJump()
    {
        if (bodyCollider == null)
        {
            return;
        }

        Vector2 offset = bodyColliderBaseOffset;
        offset.x = 0f;
        bodyCollider.offset = offset;
    }

    private void AlignVerticalPositionToViewport()
    {
        Camera gameplayCamera = Camera.main;
        if (gameplayCamera == null)
        {
            fixedVerticalPosition = body.position.y;
            return;
        }

        float depthFromCamera = Mathf.Abs(transform.position.z - gameplayCamera.transform.position.z);
        Vector3 viewportPoint = new(
            0.5f,
            gameplayConfig.PlayerViewportHeight,
            depthFromCamera
        );

        fixedVerticalPosition = gameplayCamera.ViewportToWorldPoint(viewportPoint).y;
        body.position = new Vector2(body.position.x, fixedVerticalPosition);
    }

    private void ChangeState(MovementState newState)
    {
        currentState = newState;
    }

    public void SetPaused(bool shouldPause)
    {
        if (currentState == MovementState.Dead)
        {
            return;
        }

        if (shouldPause && currentState != MovementState.Paused)
        {
            stateBeforePause = currentState;
            ChangeState(MovementState.Paused);
        }
        else if (!shouldPause && currentState == MovementState.Paused)
        {
            ChangeState(stateBeforePause);
        }
    }

    public void Die()
    {
        ChangeState(MovementState.Dead);
        if (Boost) Boost.Clear();
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
    }
}
