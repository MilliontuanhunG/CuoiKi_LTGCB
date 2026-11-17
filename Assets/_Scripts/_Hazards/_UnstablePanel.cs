using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class _UnstablePanel : MonoBehaviour
{
    private enum PanelState
    {
        WaitingToBeSeen,
        Warning,
        Dangerous
    }

    [Header("Visibility")]
    [SerializeField, Range(0f, 1f)] private float warningStartsAtVisibleFraction = 0.5f;

    [Header("Runtime State (Read Only While Playing)")]
    [SerializeField] private PanelState currentState;
    [SerializeField] private float stateElapsedTime;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private BoxCollider2D dangerCollider;
    private Camera gameplayCamera;
    private _WorldScroller worldScroller;
    private bool isOnRightWall;

    public bool IsOnRightWall => isOnRightWall;

    public void Initialize(bool isOnRightWall)
    {
        this.isOnRightWall = isOnRightWall;

        // Sprite goc dung cho tuong trai; lat ngang khi sinh o tuong phai.
        spriteRenderer.flipX = isOnRightWall;

        Vector2 offset = dangerCollider.offset;
        offset.x = Mathf.Abs(offset.x) * (isOnRightWall ? 1f : -1f);
        dangerCollider.offset = offset;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        dangerCollider = GetComponent<BoxCollider2D>();
        gameplayCamera = Camera.main;

        currentState = PanelState.WaitingToBeSeen;
        dangerCollider.isTrigger = true;
        dangerCollider.enabled = false;

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private void Start()
    {
        worldScroller = _WorldScroller.Instance;

        if (worldScroller == null || worldScroller.Config == null || gameplayCamera == null)
        {
            Debug.LogError("Unstable Panel thieu World Scroller, Gameplay Config hoac Main Camera.", this);
            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        if (worldScroller == null)
        {
            return;
        }

        Vector2 nextPosition = body.position + Vector2.down *
            (worldScroller.CurrentSpeed * Time.fixedDeltaTime);
        body.MovePosition(nextPosition);
    }

    private void Update()
    {
        switch (currentState)
        {
            case PanelState.WaitingToBeSeen:
                if (GetVisibleFraction() >= warningStartsAtVisibleFraction)
                {
                    BeginWarning();
                }
                break;

            case PanelState.Warning:
                UpdateWarning();
                break;

        }

        DestroyWhenBelowCamera();
    }

    private void BeginWarning()
    {
        currentState = PanelState.Warning;
        stateElapsedTime = 0f;
    }

    private void UpdateWarning()
    {
        stateElapsedTime += Time.deltaTime;

        if (stateElapsedTime >= worldScroller.Config.MinimumWarningTime)
        {
            currentState = PanelState.Dangerous;
            stateElapsedTime = 0f;
            dangerCollider.enabled = true;
        }
    }

    private float GetVisibleFraction()
    {
        Bounds bounds = spriteRenderer.bounds;
        if (bounds.size.y <= 0f || gameplayCamera == null)
        {
            return 0f;
        }

        float cameraBottom = gameplayCamera.transform.position.y - gameplayCamera.orthographicSize;
        float cameraTop = gameplayCamera.transform.position.y + gameplayCamera.orthographicSize;
        float visibleBottom = Mathf.Max(bounds.min.y, cameraBottom);
        float visibleTop = Mathf.Min(bounds.max.y, cameraTop);
        float visibleHeight = Mathf.Max(0f, visibleTop - visibleBottom);
        return visibleHeight / bounds.size.y;
    }

    private void DestroyWhenBelowCamera()
    {
        if (gameplayCamera == null)
        {
            return;
        }

        float cameraBottom = gameplayCamera.transform.position.y - gameplayCamera.orthographicSize;
        // Chi huy khi toan bo sprite da ra khoi man hinh.
        if (spriteRenderer.bounds.max.y < cameraBottom)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (currentState != PanelState.Dangerous ||
            !other.TryGetComponent(out _PlayerWallJump player) ||
            !player.IsAlive)
        {
            return;
        }

        if (_GameManager.Instance != null)
        {
            _GameManager.Instance.TriggerGameOver();
        }
    }
}
