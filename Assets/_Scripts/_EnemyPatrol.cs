using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
public class _EnemyPatrol : _DamageableTarget
{
    private enum FlightState
    {
        Swooping,
        Waiting,
        Diving
    }

    [Header("Reward")]
    [SerializeField] private int defeatedBonus = 75;

    [Header("Swoop And Wait")]
    [SerializeField, Min(0.05f)] private float swoopDuration = 0.5f;
    [SerializeField, Min(0f)] private float waitDuration = 0.75f;
    [SerializeField, Min(0f)] private float waitingSideX = 1.35f;
    [SerializeField, Range(0.5f, 1f)] private float waitingViewportY = 0.78f;
    [SerializeField, Min(0f)] private float spawnOutsidePadding = 0.35f;

    [Header("Diagonal Dive")]
    [SerializeField, Min(0f)] private float crossingInsetFromWall = 0f;
    [SerializeField, Min(0.1f)] private float diveSpeed = 6f;
    [SerializeField, Min(0f)] private float exitPadding = 0.25f;

    [Header("Runtime State (Read Only While Playing)")]
    [SerializeField] private FlightState currentState;
    [SerializeField] private bool chosenRightWall;
    [SerializeField] private float stateElapsedTime;

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Camera gameplayCamera;
    private Vector2 swoopStartPosition;
    private Vector2 waitingPosition;
    private Vector2 diveDirection;
    private bool wasInitialized;
    private _PlayerWallJump pendingBodyCollision;
    private bool isDefeated;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        gameplayCamera = Camera.main;

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private void Start()
    {
        if (gameplayCamera == null)
        {
            Debug.LogError("Bird thieu Main Camera.", this);
            enabled = false;
            return;
        }

        if (!wasInitialized)
        {
            Initialize(Random.value >= 0.5f);
        }

        PrepareSwoop();
    }

    private void FixedUpdate()
    {
        switch (currentState)
        {
            case FlightState.Swooping:
                UpdateSwoop();
                break;

            case FlightState.Waiting:
                UpdateWaiting();
                break;

            case FlightState.Diving:
                UpdateDive();
                break;
        }
    }

    private void Update()
    {
        if (currentState == FlightState.Diving && IsOutsideCamera())
        {
            Destroy(gameObject);
        }
    }

    public void Initialize(bool choosesRightWall)
    {
        chosenRightWall = choosesRightWall;
        wasInitialized = true;
        FaceTowardCenter();
    }

    private void PrepareSwoop()
    {
        float depthFromCamera = Mathf.Abs(transform.position.z - gameplayCamera.transform.position.z);
        float outsideViewportX = chosenRightWall ? 1f : 0f;
        float outsideEdgeX = gameplayCamera.ViewportToWorldPoint(new Vector3(
            outsideViewportX,
            waitingViewportY,
            depthFromCamera)).x;

        swoopStartPosition = body.position;
        swoopStartPosition.x = outsideEdgeX +
            (chosenRightWall ? spawnOutsidePadding : -spawnOutsidePadding);

        float waitingY = gameplayCamera.ViewportToWorldPoint(new Vector3(
            0.5f,
            waitingViewportY,
            depthFromCamera)).y;

        waitingPosition = new Vector2(
            chosenRightWall ? waitingSideX : -waitingSideX,
            waitingY);

        body.position = swoopStartPosition;
        stateElapsedTime = 0f;
        currentState = FlightState.Swooping;
        FaceTowardCenter();
    }

    private void UpdateSwoop()
    {
        stateElapsedTime += Time.fixedDeltaTime;
        float normalizedTime = Mathf.Clamp01(stateElapsedTime / swoopDuration);
        float smoothTime = Mathf.SmoothStep(0f, 1f, normalizedTime);
        body.MovePosition(Vector2.Lerp(swoopStartPosition, waitingPosition, smoothTime));

        if (normalizedTime >= 1f)
        {
            body.position = waitingPosition;
            stateElapsedTime = 0f;
            currentState = FlightState.Waiting;
        }
    }

    private void UpdateWaiting()
    {
        body.MovePosition(waitingPosition);
        stateElapsedTime += Time.fixedDeltaTime;

        if (stateElapsedTime >= waitDuration)
        {
            BeginDive();
        }
    }

    private void BeginDive()
    {
        _PlayerWallJump player = FindAnyObjectByType<_PlayerWallJump>();
        float crossingY = player != null
            ? player.WallRunY
            : gameplayCamera.transform.position.y;
        float leftLandingX = player != null ? player.Config.LeftWallAnchorX : -1.65f;
        float rightLandingX = player != null ? player.Config.RightWallAnchorX : 1.65f;
        float crossingX = chosenRightWall
            ? leftLandingX + crossingInsetFromWall
            : rightLandingX - crossingInsetFromWall;
        Vector2 crossingPoint = new(crossingX, crossingY);

        diveDirection = (crossingPoint - waitingPosition).normalized;
        if (diveDirection.sqrMagnitude <= 0f)
        {
            diveDirection = Vector2.down;
        }

        stateElapsedTime = 0f;
        currentState = FlightState.Diving;
        SetFacingDirection(diveDirection.x);
    }

    private void UpdateDive()
    {
        Vector2 nextPosition = body.position +
            diveDirection * (diveSpeed * Time.fixedDeltaTime);
        body.MovePosition(nextPosition);
    }

    private bool IsOutsideCamera()
    {
        Bounds bounds = spriteRenderer.bounds;
        float depthFromCamera = Mathf.Abs(transform.position.z - gameplayCamera.transform.position.z);
        Vector3 bottomLeft = gameplayCamera.ViewportToWorldPoint(
            new Vector3(0f, 0f, depthFromCamera));
        Vector3 topRight = gameplayCamera.ViewportToWorldPoint(
            new Vector3(1f, 1f, depthFromCamera));

        return bounds.max.x < bottomLeft.x - exitPadding ||
               bounds.min.x > topRight.x + exitPadding ||
               bounds.max.y < bottomLeft.y - exitPadding ||
               bounds.min.y > topRight.y + exitPadding;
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
            _GameAudio.Instance?.PlayBirdHit();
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
        _GameAudio.Instance?.PlayBirdHit();

        if (_GameManager.Instance != null)
        {
            _GameManager.Instance.EnemyDefeated(defeatedBonus);
        }

        Destroy(gameObject);
        return true;
    }

    private void FaceTowardCenter()
    {
        SetFacingDirection(chosenRightWall ? -1f : 1f);
    }

    private void SetFacingDirection(float horizontalDirection)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = horizontalDirection < 0f;
        }
    }

    private void OnValidate()
    {
        swoopDuration = Mathf.Max(0.05f, swoopDuration);
        waitDuration = Mathf.Max(0f, waitDuration);
        waitingSideX = Mathf.Max(0f, waitingSideX);
        spawnOutsidePadding = Mathf.Max(0f, spawnOutsidePadding);
        crossingInsetFromWall = Mathf.Max(0f, crossingInsetFromWall);
        diveSpeed = Mathf.Max(0.1f, diveSpeed);
        exitPadding = Mathf.Max(0f, exitPadding);
    }
}
