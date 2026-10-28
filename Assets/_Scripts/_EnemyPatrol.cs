using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class _EnemyPatrol : _DamageableTarget
{
    [Header("Reward")]
    [SerializeField] private int defeatedBonus = 75;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.8f;
    [SerializeField] private float leftLimit = -1.65f;
    [SerializeField] private float rightLimit = 1.65f;

    [Header("Cleanup")]
    [SerializeField] private float destroyBelowCamera = 2f;

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Camera gameplayCamera;
    private _WorldScroller worldScroller;
    private float direction = 1f;
    private _PlayerWallJump pendingBodyCollision;
    private bool isDefeated;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        gameplayCamera = Camera.main;
        worldScroller = _WorldScroller.Instance;

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
    }

    private void FixedUpdate()
    {
        float scrollSpeed = worldScroller != null ? worldScroller.CurrentSpeed : 0f;
        Vector2 velocity = new(direction * moveSpeed, -scrollSpeed);
        Vector2 nextPosition = body.position + velocity * Time.fixedDeltaTime;

        if (nextPosition.x >= rightLimit)
        {
            nextPosition.x = rightLimit;
            SetDirection(-1f);
        }
        else if (nextPosition.x <= leftLimit)
        {
            nextPosition.x = leftLimit;
            SetDirection(1f);
        }

        body.MovePosition(nextPosition);
    }

    private void Update()
    {
        if (gameplayCamera == null)
        {
            return;
        }

        float cameraBottom = gameplayCamera.transform.position.y - gameplayCamera.orthographicSize;
        if (transform.position.y < cameraBottom - destroyBelowCamera)
        {
            Destroy(gameObject);
        }
    }

    public void Initialize(bool movesRight)
    {
        SetDirection(movesRight ? 1f : -1f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDefeated || !other.TryGetComponent(out _PlayerWallJump player) || !player.IsAlive)
        {
            return;
        }

        // Hoãn sát thương thân đến LateUpdate để hitbox kiếm trong cùng
        // physics step luôn được ưu tiên xử lý trước.
        pendingBodyCollision = player;
    }

    private void LateUpdate()
    {
        if (isDefeated || pendingBodyCollision == null)
        {
            return;
        }

        if (pendingBodyCollision.IsAlive && _GameManager.Instance != null)
        {
            _GameManager.Instance.TriggerGameOver();
        }

        pendingBodyCollision = null;
    }

    public override bool ReceiveHit()
    {
        if (isDefeated)
        {
            return false;
        }

        isDefeated = true;

        if (_GameManager.Instance != null)
        {
            _GameManager.Instance.EnemyDefeated(defeatedBonus);
        }

        Destroy(gameObject);
        return true;
    }

    private void SetDirection(float newDirection)
    {
        direction = Mathf.Sign(newDirection);

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = direction < 0f;
        }
    }
}
