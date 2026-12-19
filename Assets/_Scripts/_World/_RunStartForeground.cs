using UnityEngine;

[DefaultExecutionOrder(110)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class _RunStartForeground : MonoBehaviour
{
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private _WorldScroller worldScroller;
    [SerializeField, Range(0f, 1f)] private float topOfArtworkFromBottom;
    // A little taller than the viewport keeps the taller left roof above the
    // ninja's spawn at 37.5% height, without exposing the texture's bottom.
    [SerializeField, Min(1f)] private float heightInViewports = 1.1f;

    private Vector2 spriteSize;
    private float scrolledDown;
    private bool released;

    public void BeginScroll() => released = true;

    private void Awake()
    {
        spriteSize = GetComponent<SpriteRenderer>().sprite.bounds.size;
        PositionOverViewport();
    }

    // Tick after _InfiniteWallScroller.Update, in the same frame phase.
    private void Update()
    {
        if (_GameManager.Instance != null && _GameManager.Instance.IsGameOver)
        {
            Destroy(gameObject);
            return;
        }

        if (released && worldScroller.isActiveAndEnabled)
            scrolledDown += worldScroller.SimulationSpeed * Time.deltaTime;
        PositionOverViewport();

        float artHeight = gameplayCamera.orthographicSize * 2f * heightInViewports;
        if (scrolledDown > artHeight * topOfArtworkFromBottom)
            Destroy(gameObject);
    }

    private void PositionOverViewport()
    {
        float height = 2f * gameplayCamera.orthographicSize;
        float artHeight = height * heightInViewports;
        var center = gameplayCamera.transform.position;
        transform.localScale = new Vector3(height * gameplayCamera.aspect / spriteSize.x, artHeight / spriteSize.y, 1f);
        transform.position = new Vector3(center.x, center.y - height * .5f + artHeight * .5f - scrolledDown,
            transform.position.z);
    }
}
