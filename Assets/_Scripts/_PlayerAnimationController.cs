using UnityEngine;

[RequireComponent(typeof(Animator))]
[DefaultExecutionOrder(5)]
public class _PlayerAnimationController : MonoBehaviour
{
    private static readonly int IsJumpingHash = Animator.StringToHash("IsJumping");

    [SerializeField] private _PlayerWallJump playerMovement;
    [SerializeField] private Animator rig;
    public Animator GameplayRig => rig;
    [Tooltip("Optional shared material for the in-game ninja; does not tint the shield or enemies.")]
    [SerializeField] private Material rigMaterial;
    private static readonly int Climb = Animator.StringToHash("Base Layer.ClimbPreview");
    private static readonly int Jump = Animator.StringToHash("Base Layer.WallJumpPreview");
    private static readonly int Fall = Animator.StringToHash("Base Layer.Fall");
    private SpriteRenderer[] rigParts;
    private bool samplingJump;

    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (rig != null)
        {
            rigParts = rig.GetComponentsInChildren<SpriteRenderer>(true);
            if (rigMaterial != null)
                foreach (var part in rigParts) part.sharedMaterial = rigMaterial;
            // Prototype cosmetic palettes use the same art, skeleton and colliders.
            var ninjaSkin = _PlayerResources.Equipped(false);
            var swordSkin = _PlayerResources.Equipped(true);
            foreach (var part in rigParts)
            {
                var skin = part.name == "EnergyKatana" ? swordSkin : ninjaSkin;
                if (skin.HasValue) part.color *= skin.Value switch
                {
                    _ShopItem.NinjaNeon => new Color(.65f, 1f, .85f),
                    _ShopItem.NinjaStealth => new Color(.82f, .73f, .94f),
                    _ShopItem.PlasmaKatana => new Color(1f, .65f, 1f),
                    _ShopItem.CrimsonKatana => new Color(1f, .40f, .45f),
                    _ => Color.white
                };
            }
            animator.enabled = false;
            GetComponent<SpriteRenderer>().enabled = false;
        }

        if (playerMovement == null)
        {
            playerMovement = GetComponent<_PlayerWallJump>();
        }

        if (playerMovement == null)
        {
            Debug.LogError("Player Animation Controller chưa được gán Player Movement.", this);
            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        // The rig also owns the body colliders. Sample every jump step even when
        // several simulation ticks run between two rendered frames.
        if (!rig || !playerMovement.IsJumping) return;
        AlignRig();
        rig.speed = 0f;
        rig.Play(Jump, 0, playerMovement.JumpNormalizedTime);
        rig.Update(0f);
        samplingJump = true;
    }

    private void AlignRig()
    {
        var visual = rig.transform;
        var scale = visual.localScale;
        scale.x = Mathf.Abs(scale.x) * (playerMovement.IsOnLeftWall ? 1f : -1f);
        visual.localScale = scale;
        var position = visual.localPosition;
        position.x = playerMovement.IsJumping ? 0f : playerMovement.BodyCollider.offset.x;
        visual.localPosition = position;
    }

    private void Update()
    {
        if (rig != null)
        {
            if (!playerMovement.IsAlive) return; // The Fall state owns the rig until scene reload.
            if (playerMovement.CurrentState == _PlayerWallJump.MovementState.Paused) return;
            if (playerMovement.IsJumping) return;
            AlignRig();
            if (samplingJump)
            {
                rig.speed = 1f;
                rig.Play(Climb, 0, 0f);
                samplingJump = false;
            }
            return;
        }
        bool isJumping = playerMovement.IsAlive && !playerMovement.IsAttachedToWall;
        animator.SetBool(IsJumpingHash, isJumping);
    }

    public void PlayFall(bool impactOnLeft)
    {
        if (rig == null) return;
        var visual = rig.transform;
        var scale = visual.localScale;
        scale.x = Mathf.Abs(scale.x) * (impactOnLeft ? 1f : -1f);
        visual.localScale = scale;
        rig.speed = 1f; // An airborne death can interrupt a manually sampled flip.
        rig.Play(Fall, 0, 0f);
        rig.Update(0f);
    }

    public float VisibleTopY()
    {
        float top = float.NegativeInfinity;
        if (rigParts != null)
            foreach (var part in rigParts)
                if (part && part.enabled && part.gameObject.activeInHierarchy && part.sprite)
                    top = Mathf.Max(top, part.bounds.max.y);
        return float.IsNegativeInfinity(top) ? transform.position.y : top;
    }
}
