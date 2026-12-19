using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using STOP_MODE = FMOD.Studio.STOP_MODE;

// This is a moving, horizontal hazard, not a katana target. Use the same segment
// for graphics and damage; a child trigger would also receive sword/body callbacks.
public sealed class _CrawlerLaser : MonoBehaviour
{
    private LineRenderer beam;
    private Collider2D source;
    private _PlayerWallJump player;
    private bool onRight, sampled;
    private float width, previousSeparation;
    private EventInstance laserInstance;
    private float maxHearingDistance = 12f;
    private bool laserStarted;
    public bool AbsorbedThisContact { get; private set; }

    public void Initialize(Collider2D collider, SpriteRenderer hull, bool right, float thickness,
        EventReference laserEvent, float hearingDistance)
    {
        source = collider;
        player = FindAnyObjectByType<_PlayerWallJump>();
        onRight = right;
        width = thickness;
        maxHearingDistance = Mathf.Max(0.5f, hearingDistance);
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

        if (!laserEvent.IsNull)
        {
            laserInstance = RuntimeManager.CreateInstance(laserEvent);
            if (laserInstance.isValid())
            {
                laserInstance.setVolume(0f);
                laserInstance.start();
                laserStarted = true;
            }
        }
    }

    private void UpdateLaserAudio()
    {
        if (!laserStarted || !laserInstance.isValid() || !player) return;

        bool canHear = _GameAudio.Instance != null && _GameAudio.Instance.SoundEnabled &&
            Time.timeScale > 0f && player.IsAlive;
        if (!canHear)
        {
            laserInstance.setVolume(0f);
            return;
        }

        float distance = Mathf.Abs(transform.position.y - player.transform.position.y);
        float proximity = 1f - Mathf.Clamp01(distance / maxHearingDistance);
        laserInstance.setVolume(proximity * proximity);
        laserInstance.setParameterByName("LaserProximity", proximity);
    }

    private void StopLaserAudio()
    {
        if (!laserInstance.isValid()) return;
        laserInstance.stop(STOP_MODE.IMMEDIATE);
        laserInstance.release();
        laserInstance = default;
        laserStarted = false;
    }

    public void ResolveContact()
    {
        var game = _GameManager.Instance;
        if (!beam || !player || !player.IsAlive || !game || game.IsGameOver ||
            game.IsCountdownActive || Time.timeScale <= 0f ||
            player.CurrentState == _PlayerWallJump.MovementState.Paused)
        {
            if (laserInstance.isValid()) laserInstance.setVolume(0f);
            return;
        }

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
        UpdateLaserAudio();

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
            if (source && !source.gameObject.activeInHierarchy)
                source.GetComponent<_CrawlerEnemy>()?.EmitBurst();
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
        StopLaserAudio();
    }

    private void OnDestroy() => StopLaserAudio();
}
