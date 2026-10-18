using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class _EnemyPatrol : MonoBehaviour
{
    [Header("Reward")]
    [SerializeField] private int defeatedBonus = 100;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.8f;
    [SerializeField] private float leftLimit = -1.65f;
    [SerializeField] private float rightLimit = 1.65f;

    [Header("Cleanup")]
    [SerializeField] private float destroyBelowCamera = 2f;

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Camera gameplayCamera;
    private float direction = 1f;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        gameplayCamera = Camera.main;

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
    }

    private void FixedUpdate()
    {
        Vector2 nextPosition = body.position + Vector2.right * (direction * moveSpeed * Time.fixedDeltaTime);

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
        if (!other.TryGetComponent(out _PlayerWallJump player) || !player.IsAlive)
        {
            return;
        }

        if (_GameManager.Instance == null)
        {
            Debug.LogError("Không tìm thấy _GameManager trong scene.", this);
            return;
        }

        if (player.IsAttachedToWall)
        {
            _GameManager.Instance.TriggerGameOver();
            return;
        }

        _GameManager.Instance.EnemyDefeated(defeatedBonus);
        Destroy(gameObject);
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
