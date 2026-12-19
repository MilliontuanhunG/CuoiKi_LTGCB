using UnityEngine;

// One trip past the skyline, not an endlessly repeating background.
public sealed class _CityParallax : MonoBehaviour
{
    [SerializeField] private _WorldScroller world;
    [SerializeField] private SpriteRenderer foreground;
    [SerializeField] private SpriteRenderer background;
    [SerializeField] private Camera gameplayCamera;

    private void Update()
    {
        if (!world.isActiveAndEnabled || Time.deltaTime <= 0f) return;
        float bottom = gameplayCamera.transform.position.y - gameplayCamera.orthographicSize;
        Slide(foreground, world.Config.ForegroundFallSpeed, bottom);
        Slide(background, world.Config.BackgroundFallSpeed, bottom);
    }

    private static void Slide(SpriteRenderer layer, float speed, float bottom)
    {
        if (!layer.enabled || speed <= 0f) return;
        layer.transform.position += Vector3.down * (speed * Time.deltaTime);
        if (layer.bounds.max.y < bottom) layer.enabled = false;
    }
}
