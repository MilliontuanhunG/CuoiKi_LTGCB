using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class _CrawlerEnemy : _DamageableTarget
{
    [Header("Movement")]
    [SerializeField] private float crawlSpeed = 1.2f;

    [Header("Cleanup")]
    [SerializeField] private float destroyBelowCamera = 2f;

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Camera gameplayCamera;
    private _WorldScroller worldScroller;
    private _PlayerWallJump pendingBodyCollision;
    private bool isOnRightWall;
    private bool perfectClaimed;

    public bool IsOnLeftWall => !isOnRightWall;
    public bool IsOnRightWall => isOnRightWall;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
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
        Vector2 velocity = Vector2.down * (scrollSpeed + crawlSpeed);
        body.MovePosition(body.position + velocity * Time.fixedDeltaTime);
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

    public void Initialize(bool isOnRightWall)
    {
        this.isOnRightWall = isOnRightWall;

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = isOnRightWall;
        }

        if (bodyCollider != null)
        {
            Vector2 offset = bodyCollider.offset;
            offset.x = Mathf.Abs(offset.x) * (isOnRightWall ? 1f : -1f);
            bodyCollider.offset = offset;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out _PlayerWallJump player) || !player.IsAlive)
        {
            return;
        }

        // Cho hitbox Katana trong cùng physics step được xử lý trước va chạm thân.
        pendingBodyCollision = player;
    }

    private void LateUpdate()
    {
        if (pendingBodyCollision == null)
        {
            return;
        }

        bool isJumpingAwayFromCrawlerWall =
            pendingBodyCollision.IsJumping &&
            pendingBodyCollision.IsOnLeftWall == IsOnLeftWall;

        if (isJumpingAwayFromCrawlerWall)
        {
            pendingBodyCollision = null;
            return;
        }

        if (pendingBodyCollision.IsAlive && _GameManager.Instance != null)
        {
            _GameAudio.Instance?.PlayCrawlerHit();
            _GameManager.Instance.TriggerGameOver();
        }

        pendingBodyCollision = null;
    }

    public override bool ReceiveHit()
    {
        // Crawler khong bi Katana tieu diet. Chi collider than Player cham vao
        // OnTriggerEnter2D moi gay Game Over.
        return false;
    }

    public bool TryGetTimeToImpact(_PlayerWallJump player, out float timeToImpact)
    {
        timeToImpact = 0f;

        if (perfectClaimed || player == null || player.BodyCollider == null || bodyCollider == null)
        {
            return false;
        }

        if (!IsVisibleEnoughForPerfect(player.Config.MinimumPerfectThreatVisibleFraction))
        {
            return false;
        }

        if (player.IsOnLeftWall != IsOnLeftWall)
        {
            return false;
        }

        // Neu tam Crawler da thap hon tam Player, moi nguy hiem nay da di qua
        // va khong con duoc dung de tinh Perfect.
        if (bodyCollider.bounds.center.y <= player.BodyCollider.bounds.center.y)
        {
            return false;
        }

        float verticalGap = bodyCollider.bounds.min.y - player.BodyCollider.bounds.max.y;

        float scrollSpeed = worldScroller != null ? worldScroller.CurrentSpeed : 0f;
        float approachSpeed = scrollSpeed + crawlSpeed;
        if (approachSpeed <= 0f)
        {
            return false;
        }

        timeToImpact = Mathf.Max(0f, verticalGap) / approachSpeed;
        return true;
    }

    private bool IsVisibleEnoughForPerfect(float requiredVisibleFraction)
    {
        if (gameplayCamera == null || spriteRenderer == null)
        {
            return false;
        }

        Bounds spriteBounds = spriteRenderer.bounds;
        if (spriteBounds.size.y <= 0f)
        {
            return false;
        }

        float cameraBottom = gameplayCamera.transform.position.y - gameplayCamera.orthographicSize;
        float cameraTop = gameplayCamera.transform.position.y + gameplayCamera.orthographicSize;
        float visibleBottom = Mathf.Max(spriteBounds.min.y, cameraBottom);
        float visibleTop = Mathf.Min(spriteBounds.max.y, cameraTop);
        float visibleHeight = Mathf.Max(0f, visibleTop - visibleBottom);
        float visibleFraction = visibleHeight / spriteBounds.size.y;

        return visibleFraction >= requiredVisibleFraction;
    }

    public bool TryClaimPerfect()
    {
        if (perfectClaimed)
        {
            return false;
        }

        perfectClaimed = true;
        return true;
    }
}
