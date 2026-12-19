using UnityEngine;

[RequireComponent(typeof(CircleCollider2D), typeof(Rigidbody2D))]
public sealed class _ShieldPickup : MonoBehaviour
{
    [SerializeField, Min(0f)] private float spinDegreesPerSecond = 120f;
    private Rigidbody2D body;
    private _WorldScroller world;
    private Camera gameplayCamera;
    private bool collected;
    public bool OnRight => transform.position.x > 0f;

    private void Awake() => body = GetComponent<Rigidbody2D>();
    public void Initialize(_WorldScroller scroll, Camera camera)
    {
        world = scroll;
        gameplayCamera = camera;
    }

    private void FixedUpdate()
    {
        if (world == null || !world.isActiveAndEnabled) return;
        body.MovePosition(body.position + Vector2.down * (world.SimulationSpeed * Time.fixedDeltaTime));
        body.MoveRotation(body.rotation + (OnRight ? -1f : 1f) * spinDegreesPerSecond * Time.fixedDeltaTime);
        if (body.position.y < gameplayCamera.transform.position.y - gameplayCamera.orthographicSize - 1f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !_PlayerWallJump.TryGetBodyOwner(other, out var player) ||
            !player.TryGetComponent(out _PlayerShield shield) ||
            !shield.Collect()) return;
        collected = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
