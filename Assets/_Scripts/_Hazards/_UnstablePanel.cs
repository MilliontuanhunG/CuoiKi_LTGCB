using FMODUnity;
using UnityEngine;

public enum _LabType { Prism, Cryo, Observation }

[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(PolygonCollider2D))]
public class _UnstablePanel : MonoBehaviour
{
    [System.Serializable] private struct LabVisual
    {
        public Sprite sprite;
    }
    [Header("Laboratory variants (left-mounted artwork)")]
    [SerializeField] private LabVisual prism, cryo, observation;
    [Header("Audio")]
    [SerializeField] private EventReference destroyedEvent;
    [Header("VFX")]
    [SerializeField] private GameObject burstPrefab;
    [SerializeField] private AnimationClip burstClip;
    public _LabType Kind { get; private set; }
    private bool rolled;
    public static event System.Action<string> RewardGranted;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private PolygonCollider2D dangerCollider;
    private Camera gameplayCamera;
    private _WorldScroller worldScroller;
    private bool isOnRightWall;
    private _PlayerWallJump runner;
    private Rigidbody2D runnerBody;
    private Vector2 previousSeparation;
    private readonly System.Collections.Generic.List<RaycastHit2D> contacts = new(20);

    public bool IsOnRightWall => isOnRightWall;

    private LabVisual VisualFor(_LabType kind) =>
        kind == _LabType.Prism ? prism : kind == _LabType.Cryo ? cryo : observation;

    // Measured from the mount pivot, not from the centre of the texture.
    public float DepthBelowSpawnPivot(_LabType kind)
    {
        LabVisual style = VisualFor(kind);
        return style.sprite ? Mathf.Max(0f, -style.sprite.bounds.min.y) * Mathf.Abs(transform.localScale.y) : 0f;
    }

    public void Initialize(bool isOnRightWall, _LabType kind)
    {
        this.isOnRightWall = isOnRightWall;
        Kind = kind;
        LabVisual style = VisualFor(kind);
        spriteRenderer.sprite = style.sprite;
        spriteRenderer.flipX = isOnRightWall;
        GetComponent<_SpriteHurtbox>().Refresh();
    }

    // Called once for a shield impact, including during a jump.
    public void OnShieldBreak()
    {
        if (rolled || !worldScroller || !worldScroller.Config) return;
        rolled = true;
        var config = worldScroller.Config;
        float chance = config.LabChance(Kind);
        if (chance <= 0 || (chance < 100 && Random.value * 100 >= chance)) return;
        switch (Kind)
        {
            case _LabType.Prism:
                _PlayerResources.AddGold(config.PrismGoldAmount);
                RewardGranted?.Invoke($"+{config.PrismGoldAmount} GOLD");
                break;
            case _LabType.Cryo:
                _PlayerResources.GrantHeart();
                RewardGranted?.Invoke("+1 HEART");
                break;
            case _LabType.Observation:
                if (_PlayerResources.TryGrantNewSkin(out var skin))
                    RewardGranted?.Invoke(_PlayerResources.ItemName(skin));
                break;
        }
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        dangerCollider = GetComponent<PolygonCollider2D>();
        gameplayCamera = Camera.main;

        // The panel spawns above the camera. Its physical outline must be live
        // before the first physics step, independent of render frames and speed.
        dangerCollider.isTrigger = true;
        dangerCollider.enabled = true;

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private void Start()
    {
        worldScroller = _WorldScroller.Instance;
        runner = FindAnyObjectByType<_PlayerWallJump>();
        if (runner)
        {
            runnerBody = runner.GetComponent<Rigidbody2D>();
            previousSeparation = runnerBody.position - body.position;
        }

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

        // Triggers sample discrete poses. Sweep the lab back over the last completed
        // relative step as well, so a flip past a corner cannot skip the whole trigger.
        if (runnerBody && runner.IsAlive)
        {
            Vector2 separation = runnerBody.position - body.position;
            Vector2 travel = separation - previousSeparation;
            previousSeparation = separation;
            if ((runner.IsJumping || runner.CurrentState == _PlayerWallJump.MovementState.Landing) &&
                travel.sqrMagnitude > 0f)
            {
                var filter = new ContactFilter2D { useTriggers = true };
                int count = dangerCollider.Cast(travel.normalized, filter, contacts, travel.magnitude);
                for (int i = 0; i < count; i++)
                {
                    if (!_PlayerWallJump.TryGetBodyOwner(contacts[i].collider, out var player)) continue;
                    ResolveContact(player);
                    return;
                }
            }
        }

        Vector2 nextPosition = body.position + Vector2.down *
            (worldScroller.SimulationSpeed * Time.fixedDeltaTime);
        body.MovePosition(nextPosition);
    }

    private void Update()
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
        if (!isActiveAndEnabled || !_PlayerWallJump.TryGetBodyOwner(other, out var player) ||
            !player.IsAlive)
        {
            return;
        }

        ResolveContact(player);
    }

    private void ResolveContact(_PlayerWallJump player)
    {
        // A lab is solid even during a slash. Only the ninja's body can trigger it.
        if (_GameManager.Instance != null)
        {
            if (!_PlayerShield.Blocks(player, dangerCollider, consumeOnContact: true))
                _GameManager.Instance.TriggerGameOverAtWall(!isOnRightWall);
            else if (!gameObject.activeInHierarchy)
            {
                EmitBurst();
                _GameAudio.Instance?.PlayOneShot(destroyedEvent);
            }
        }
    }

    private void EmitBurst()
    {
        if (!burstPrefab) return;
        Vector3 position = dangerCollider ? dangerCollider.bounds.center : transform.position;
        var fx = Instantiate(burstPrefab, position, Quaternion.identity);
        Destroy(fx, burstClip ? burstClip.length : 1f);
    }

    private void OnTriggerStay2D(Collider2D other) => OnTriggerEnter2D(other);
}
