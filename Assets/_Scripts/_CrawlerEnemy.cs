using FMODUnity;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class _CrawlerEnemy : _DamageableTarget
{
    [Header("Movement")]
    [SerializeField] private float crawlSpeed = 1.2f;

    [Header("Cleanup")]
    [SerializeField] private float destroyBelowCamera = 2f;

    [Header("Crawler variants")]
    [SerializeField, Range(0f, 1f)] private float laserCrawlerChance = 0.10f;
    [SerializeField, Min(0.01f)] private float laserWidth = 0.045f;
    private _CrawlerLaser laser;

    [Header("Audio")]
    [SerializeField] private EventReference destroyedEvent;
    [SerializeField] private EventReference sentinelLaserEvent;
    [SerializeField, Min(0.5f)] private float laserMaxHearingDistance = 12f;

    [Header("VFX")]
    [SerializeField] private GameObject burstPrefab;
    [SerializeField] private AnimationClip burstClip;

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Camera gameplayCamera;
    private _WorldScroller worldScroller;
    private _PlayerWallJump pendingBodyCollision;
    private bool pendingWallContact;
    private bool isOnRightWall;
    private bool perfectClaimed;
    private static _CrawlerEnemy activeSentinel;

    public static bool HasActiveSentinel => activeSentinel != null;
    public float LaserCrawlerChance => laserCrawlerChance;
    public Collider2D Hull => bodyCollider;
    public float CrawlSpeed => crawlSpeed;
    public Sprite CurrentSprite => spriteRenderer.sprite;
    public _SpawnPatternSet.Threat Kind => laser ? _SpawnPatternSet.Threat.Sentinel
                                                : _SpawnPatternSet.Threat.Crawler;

    public bool IsOnLeftWall => !isOnRightWall;
    public bool IsOnRightWall => isOnRightWall;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        gameplayCamera = Camera.main;
        worldScroller = _WorldScroller.Instance;

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
    }

    private void FixedUpdate()
    {
        float scrollSpeed = worldScroller != null ? worldScroller.SimulationSpeed : 0f;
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

    public void Initialize(bool isOnRightWall, bool armed)
    {
        this.isOnRightWall = isOnRightWall;

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = isOnRightWall;
        }

        var animator = GetComponent<Animator>();
        animator.Play(armed ? "Base Layer.CrawlerSentinel" : "Base Layer.CrawlerRoller", 0, 0f);
        animator.Update(0f);
        GetComponent<_SpriteHurtbox>().Refresh();
        if (armed)
        {
            activeSentinel = this;
            laser = gameObject.AddComponent<_CrawlerLaser>();
            laser.Initialize(bodyCollider, spriteRenderer, isOnRightWall, laserWidth, sentinelLaserEvent, laserMaxHearingDistance);
        }
    }

    private void OnDestroy()
    {
        if (activeSentinel == this) activeSentinel = null;
    }

    private void OnDisable()
    {
        if (laser) laser.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_PlayerWallJump.TryGetBodyOwner(other, out var player) || !player.IsAlive)
        {
            return;
        }

        // Cho hitbox Katana trong cùng physics step được xử lý trước va chạm thân.
        pendingBodyCollision = player;
        pendingWallContact = player.IsAttachedToWall;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (_PlayerWallJump.TryGetBodyOwner(other, out var player) && player.IsAttachedToWall &&
            player.TryGetComponent(out _PlayerShield shield) && shield.Equipped)
            OnTriggerEnter2D(other);
    }

    private void LateUpdate()
    {
        ResolveBodyContact();
        // All JumpStarted listeners (including the Perfect take-off slash) ran in Update.
        // Resolve an actual body impact first; it can remove the crawler and its beam.
        if (isActiveAndEnabled && laser) laser.ResolveContact();
    }

    private void ResolveBodyContact()
    {
        if (pendingBodyCollision == null)
        {
            return;
        }

        bool isJumpingAwayFromCrawlerWall =
            pendingBodyCollision.IsJumping &&
            pendingBodyCollision.IsOnLeftWall == IsOnLeftWall;

        if (isJumpingAwayFromCrawlerWall && !pendingBodyCollision.IsBoosting)
        {
            pendingBodyCollision = null;
            return;
        }

        if (pendingBodyCollision.IsAlive && _GameManager.Instance != null &&
            (pendingBodyCollision.IsBoosting || !(laser && laser.AbsorbedThisContact)))
        {

            bool blocked = _PlayerShield.Blocks(pendingBodyCollision, bodyCollider, pendingWallContact);
            if (!blocked)
                _GameManager.Instance.TriggerGameOverAtWall(IsOnLeftWall);
            else if (!gameObject.activeInHierarchy)
            {
                EmitBurst();
                _GameAudio.Instance?.PlayOneShot(destroyedEvent);
            }
        }

        pendingBodyCollision = null;
    }

    public override bool ReceiveHit(_PlayerWallJump attacker)
    {
        // An ordinary midair swing cannot kill a crawler on the destination wall.
        return attacker && attacker.IsBoosting && TryDefeatByTakeoffSlash();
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
        var playerBounds = player.BodyBounds;
        if (bodyCollider.bounds.center.y <= playerBounds.center.y)
        {
            return false;
        }

        float verticalGap = bodyCollider.bounds.min.y - playerBounds.max.y;

        // PerfectJumpWindow is measured in game seconds, just like the movement above.
        float scrollSpeed = worldScroller != null ? worldScroller.SimulationSpeed : 0f;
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

    public bool TryDefeatByTakeoffSlash()
    {
        if (perfectClaimed || !isActiveAndEnabled)
        {
            return false;
        }

        perfectClaimed = true;
        pendingBodyCollision = null;
        EmitBurst();
        _GameAudio.Instance?.PlayOneShot(destroyedEvent);
        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }

    public void EmitBurst()
    {
        if (!burstPrefab) return;
        Vector3 position = bodyCollider ? bodyCollider.bounds.center : transform.position;
        var fx = Instantiate(burstPrefab, position, Quaternion.identity);
        Destroy(fx, burstClip ? burstClip.length : 1f);
    }
}
