using UnityEngine;

[ExecuteAlways, RequireComponent(typeof(RectTransform))]
public sealed class _StoryButtonLayout : MonoBehaviour
{
    [SerializeField] private RectTransform advance;
    private Rect lastSafe;
    private Vector2Int lastScreen;

    private void OnEnable() => Fit();
    private void OnRectTransformDimensionsChange() => Fit();
    private void LateUpdate()
    {
        if (Screen.safeArea != lastSafe || Screen.width != lastScreen.x || Screen.height != lastScreen.y)
            Fit();
    }

    private void Fit()
    {
        if (!advance || Screen.width <= 0 || Screen.height <= 0) return;
        var size = ((RectTransform)transform).rect.size;
        var safe = Screen.safeArea;
        if (size.x <= 0 || size.y <= 0 || safe.width <= 0 || safe.height <= 0) return;
        lastSafe = safe;
        lastScreen = new Vector2Int(Screen.width, Screen.height);
        var unit = new Vector2(size.x / Screen.width, size.y / Screen.height);
        var usable = Vector2.Scale(safe.size, unit);
        float scale = Mathf.Min(usable.y / 2800f, usable.x / 1200f);
        float wide = Mathf.InverseLerp(9f / 21f, 3f / 4f, usable.x / usable.y);
        // Both Figma frames: 363 x 191, right inset 51. Bottom inset: 99 narrow, 97 wide.
        advance.localScale = Vector3.one * scale;
        advance.anchoredPosition = new Vector2((safe.xMax - Screen.width) * unit.x - 51f * scale,
            safe.yMin * unit.y + Mathf.Lerp(99f, 97f, wide) * scale);
    }
}
