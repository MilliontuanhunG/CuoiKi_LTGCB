using UnityEngine;

// This is a moving, horizontal hazard, not a katana target. Use the same segment
// for graphics and damage; a child trigger would also receive sword/body callbacks.
public sealed class _CrawlerLaser : MonoBehaviour
{
    private LineRenderer beam;
    private Collider2D source;
    private _PlayerWallJump player;
    private bool onRight, sampled;
    private float width, previousSeparation;
    public bool AbsorbedThisContact { get; private set; }

    public void Initialize(Collider2D collider, SpriteRenderer hull, bool right, float thickness)
    {
        source = collider;
        player = FindAnyObjectByType<_PlayerWallJump>();
        onRight = right;
        width = thickness;
        var visual = new GameObject("Laser");
        visual.transform.SetParent(transform, false);
        beam = visual.AddComponent<LineRenderer>();
        beam.sharedMaterial = hull.sharedMaterial;
        beam.sortingLayerID = hull.sortingLayerID;
        beam.sortingOrder = hull.sortingOrder - 1;
        beam.startColor = beam.endColor = new Color32(255, 52, 77, 255);
        beam.startWidth = beam.endWidth = width;
        beam.useWorldSpace = true;
        beam.positionCount = 2;
        beam.enabled = false;
    }

    public void ResolveContact()
    {
        var game = _GameManager.Instance;
        if (!beam || !player || !player.IsAlive || !game || game.IsGameOver ||
            game.IsCountdownActive || Time.timeScale <= 0f ||
            player.CurrentState == _PlayerWallJump.MovementState.Paused) return;

        var hull = source.bounds;
        var victim = player.BodyBounds;
        // Start inside the hull so the beam emerges from its outward-facing lens.
        float start = hull.center.x;
        float centreSum = player.Config.LeftWallAnchorX + player.Config.RightWallAnchorX;
        float end = centreSum - (onRight ? hull.max.x : hull.min.x);
        float y = hull.center.y;
        beam.SetPosition(0, new Vector3(start, y, transform.position.z));
        beam.SetPosition(1, new Vector3(end, y, transform.position.z));
        beam.enabled = true;

        float separation = y - victim.center.y;
        bool crosses = sampled && previousSeparation * separation < 0f;
        previousSeparation = separation;
        sampled = true;
        bool touches = victim.max.x >= Mathf.Min(start, end) && victim.min.x <= Mathf.Max(start, end)
            && (Mathf.Abs(separation) <= victim.extents.y + width * 0.5f || crosses);
        if (!touches)
        {
            if (!hull.Intersects(victim)) AbsorbedThisContact = false;
            return;
        }
        if (player.IsBoosting)
        {
            // Shatter the emitter as well as its beam.
            _PlayerShield.Blocks(player, source, consumeOnContact: false);
            return;
        }
        if (AbsorbedThisContact) return;
        if (player.TryGetComponent(out _PlayerShield shield) && shield.TryConsumeEquipped())
            AbsorbedThisContact = true;
        else
            game.TriggerGameOver();
    }

    private void OnDisable()
    {
        if (beam) beam.enabled = false;
    }
}
