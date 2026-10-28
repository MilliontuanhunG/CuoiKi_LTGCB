using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class _PlayerWallJump : MonoBehaviour
{
    [Header("Climbing")]
    [SerializeField] private float climbSpeed = 3.5f;
    [SerializeField] private bool startsOnLeftWall = true;

    [Header("Jump")]
    [SerializeField] private float horizontalJumpSpeed = 9f;
    [SerializeField] private float verticalJumpSpeed = 8f;
    [SerializeField] private float jumpingGravity = 4f;
    [SerializeField] private float jumpCooldown = 0.12f;

    private Rigidbody2D body;
    private Collider2D playerCollider;
    private SpriteRenderer spriteRenderer;
    private bool isAttachedToWall;
    private bool isOnLeftWall;
    private bool isAlive = true;
    private float nextAllowedJumpTime;
    private float nextAllowedWallAttachTime;
    private Collider2D attachedWall;

    private const float WallReattachDelay = 0.06f;
    private const float WallSkin = 0.005f;
    private readonly RaycastHit2D[] wallCastHits = new RaycastHit2D[8];

    private readonly List<RaycastResult> uiRaycastResults = new();

    public bool IsAttachedToWall => isAttachedToWall;
    public bool IsAlive => isAlive;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        isOnLeftWall = startsOnLeftWall;
        AttachToWall();
    }

    private void Update()
    {
        if (!isAlive)
        {
            return;
        }

        if (isAttachedToWall && JumpWasPressed() && Time.time >= nextAllowedJumpTime)
        {
            JumpToOppositeWall();
        }
    }

    private void FixedUpdate()
    {
        if (!isAlive)
        {
            return;
        }

        if (!isAttachedToWall)
        {
            ProbeForWallBeforePhysicsStep();
        }

        if (isAttachedToWall)
        {
            SnapToAttachedWall();
            body.linearVelocity = Vector2.up * climbSpeed;
        }
    }

    private bool JumpWasPressed()
    {
        bool keyboardPressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        if (keyboardPressed)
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

    private void JumpToOppositeWall()
    {
        isAttachedToWall = false;
        body.gravityScale = jumpingGravity;

        float direction = isOnLeftWall ? 1f : -1f;
        body.linearVelocity = new Vector2(direction * horizontalJumpSpeed, verticalJumpSpeed);
        nextAllowedJumpTime = Time.time + jumpCooldown;
        nextAllowedWallAttachTime = Time.time + WallReattachDelay;
        attachedWall = null;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryAttachFromCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!isAttachedToWall)
        {
            TryAttachFromCollision(collision);
        }
    }

    private void TryAttachFromCollision(Collision2D collision)
    {
        if (!isAlive || Time.time < nextAllowedWallAttachTime ||
            !collision.gameObject.CompareTag("Wall"))
        {
            return;
        }

        ContactPoint2D contact = collision.GetContact(0);
        if (Mathf.Abs(contact.normal.x) < 0.5f)
        {
            return;
        }

        attachedWall = collision.collider;
        isOnLeftWall = contact.normal.x > 0f;
        AttachToWall();
    }

    private void ProbeForWallBeforePhysicsStep()
    {
        float horizontalSpeed = body.linearVelocity.x;
        if (Time.time < nextAllowedWallAttachTime || Mathf.Abs(horizontalSpeed) < 0.01f)
        {
            return;
        }

        Vector2 direction = horizontalSpeed > 0f ? Vector2.right : Vector2.left;
        float distance = Mathf.Abs(horizontalSpeed) * Time.fixedDeltaTime + WallSkin;
        int hitCount = playerCollider.Cast(direction, wallCastHits, distance, true);

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = wallCastHits[i];
            if (hit.collider == null || hit.collider.isTrigger || !hit.collider.CompareTag("Wall"))
            {
                continue;
            }

            attachedWall = hit.collider;
            isOnLeftWall = direction.x < 0f;
            body.position = hit.centroid;
            AttachToWall();
            return;
        }
    }

    private void AttachToWall()
    {
        isAttachedToWall = true;
        body.gravityScale = 0f;
        body.linearVelocity = Vector2.up * climbSpeed;

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = !isOnLeftWall;
        }
    }

    private void SnapToAttachedWall()
    {
        if (attachedWall == null || playerCollider == null)
        {
            return;
        }

        Bounds wallBounds = attachedWall.bounds;
        float playerHalfWidth = playerCollider.bounds.extents.x;
        float targetX = isOnLeftWall
            ? wallBounds.max.x + playerHalfWidth + WallSkin
            : wallBounds.min.x - playerHalfWidth - WallSkin;

        body.position = new Vector2(targetX, body.position.y);
    }

    public void Die()
    {
        isAlive = false;
        isAttachedToWall = false;
        attachedWall = null;
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
    }
}
