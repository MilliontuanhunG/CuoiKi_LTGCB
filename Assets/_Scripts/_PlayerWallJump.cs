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
    private SpriteRenderer spriteRenderer;
    private bool isAttachedToWall;
    private bool isOnLeftWall;
    private bool isAlive = true;
    private float nextAllowedJumpTime;

    private readonly List<RaycastResult> uiRaycastResults = new();

    public bool IsAttachedToWall => isAttachedToWall;
    public bool IsAlive => isAlive;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        body.freezeRotation = true;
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
        if (isAlive && isAttachedToWall)
        {
            // Khi bám tường, ninja tự động leo lên.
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
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isAlive || !collision.gameObject.CompareTag("Wall"))
        {
            return;
        }

        // Tường có tọa độ X nhỏ hơn nhân vật là tường trái.
        isOnLeftWall = collision.transform.position.x < transform.position.x;
        AttachToWall();
    }

    private void AttachToWall()
    {
        isAttachedToWall = true;
        body.gravityScale = 0f;
        body.linearVelocity = Vector2.up * climbSpeed;

        // Có thể cần đảo giá trị này tùy hướng gốc của sprite bạn chọn.
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = !isOnLeftWall;
        }
    }

    public void Die()
    {
        isAlive = false;
        isAttachedToWall = false;
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
    }
}
