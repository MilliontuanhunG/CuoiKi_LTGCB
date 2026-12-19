using FMODUnity;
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

    [Header("Drone")]
    [SerializeField, Range(0f, 1f)] private float explosiveChance = 0.35f;
    public bool IsExplosive { get; private set; }
    internal bool Diving => currentState == FlightState.Diving;
    internal bool Hovering => currentState == FlightState.Waiting;
    private _DroneVisuals visuals;

    [Header("Audio")]
    [SerializeField] private EventReference destroyedEvent;

    [Header("Swoop And Wait")]
    [SerializeField, Min(0.05f)] private float swoopDuration = 0.5f;
    [SerializeField, Min(0f)] private float waitDuration = 2f;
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
    private bool pendingWallContact;
    private Collider2D bodyTrigger;
    private bool isDefeated;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyTrigger = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        visuals = GetComponent<_DroneVisuals>();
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
            Debug.LogError("Drone thieu Main Camera.", this);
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

    public float SecondsToCrossing(Camera view, _PlayerWallJump runner, bool targetRight)
    {
        float hoverY = view.ViewportToWorldPoint(new Vector3(.5f, waitingViewportY,
            Mathf.Abs(view.transform.position.z))).y;
        float landingX = targetRight ? runner.Config.RightWallAnchorX - crossingInsetFromWall
                                     : runner.Config.LeftWallAnchorX + crossingInsetFromWall;
        var hover = new Vector2(targetRight ? -waitingSideX : waitingSideX, hoverY);
        return swoopDuration + waitDuration +
               Vector2.Distance(hover, new Vector2(landingX, runner.WallRunY)) / diveSpeed;
    }

    public void Initialize(bool choosesRightWall, bool? explosive = null)
    {
        if (wasInitialized) return;
        chosenRightWall = choosesRightWall;
        wasInitialized = true;
        IsExplosive = explosive ?? (explosiveChance >= 1f || Random.value < explosiveChance);
        visuals.PlayFlight(IsExplosive);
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
        if (!isActiveAndEnabled || isDefeated || !_PlayerWallJump.TryGetBodyOwner(other, out var player) || !player.IsAlive)
        {
            return;
        }

        // Hoãn sát thương thân đến LateUpdate để hitbox kiếm trong cùng
        // physics step luôn được ưu tiên xử lý trước.
        pendingBodyCollision = player;
        pendingWallContact = player.IsAttachedToWall;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        // An airborne player can land while still inside the same trigger.
        if (_PlayerWallJump.TryGetBodyOwner(other, out var player) && player.IsAttachedToWall &&
            player.TryGetComponent(out _PlayerShield shield) && shield.Equipped)
            OnTriggerEnter2D(other);
    }

    private void LateUpdate()
    {
        if (isDefeated || pendingBodyCollision == null)
        {
            return;
        }

        if (pendingBodyCollision.IsAlive && _GameManager.Instance != null)
        {
            if (IsExplosive) Detonate(pendingBodyCollision);
            else
            {
                bool blocked = _PlayerShield.Blocks(pendingBodyCollision, bodyTrigger, pendingWallContact);
                if (!blocked)
                    _GameManager.Instance.TriggerGameOver();
                else if (!gameObject.activeInHierarchy)
                {
                    visuals.EmitBurst();
                    _GameAudio.Instance?.PlayOneShot(destroyedEvent);
                }
            }
        }

        pendingBodyCollision = null;
    }

    public override bool ReceiveHit(_PlayerWallJump attacker)
    {
        if (isDefeated || !isActiveAndEnabled || !attacker || !attacker.IsAlive)
        {
            return false;
        }

        if (IsExplosive)
        {
            Detonate(attacker);
            return false;
        }

        isDefeated = true;
        visuals.EmitBurst();
        _GameAudio.Instance?.PlayOneShot(destroyedEvent);

        if (_GameManager.Instance != null)
        {
            _GameManager.Instance.EnemyDefeated(defeatedBonus, _SpawnPatternSet.Threat.Drone,
                spriteRenderer.sprite);
        }

        Destroy(gameObject);
        return true;
    }

    private void Detonate(_PlayerWallJump victim)
    {
        if (isDefeated) return;
        isDefeated = true;
        bodyTrigger.enabled = false;
        pendingBodyCollision = null;
        visuals.EmitBurst();
        _GameAudio.Instance?.PlayOneShot(destroyedEvent);
        gameObject.SetActive(false);
        Destroy(gameObject);
        if (victim.IsBoosting) return;
        if (!victim.TryGetComponent(out _PlayerShield shield) || !shield.TryConsumeEquipped())
            _GameManager.Instance?.TriggerGameOver();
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
            GetComponent<_SpriteHurtbox>().Refresh();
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
