using UnityEngine;

[ExecuteAlways, RequireComponent(typeof(RectTransform))]
public sealed class _OptionsResponsiveLayout : MonoBehaviour
{
    [SerializeField] private RectTransform design, panel, content, sliders;
    private Vector2 lastSize;
    private Rect lastSafe;
    private Vector2Int lastScreen;

    private void OnEnable() => Refresh();
    private void OnRectTransformDimensionsChange() => Refresh();
    private void LateUpdate()
    {
        if (lastSize != ((RectTransform)transform).rect.size || lastSafe != Screen.safeArea ||
            lastScreen.x != Screen.width || lastScreen.y != Screen.height) Refresh();
    }

    private void Refresh()
    {
        if (!design || !panel || !content || !sliders) return;
        lastSize = ((RectTransform)transform).rect.size;
        lastSafe = Screen.safeArea;
        lastScreen = new Vector2Int(Screen.width, Screen.height);
        if (lastScreen.x <= 0 || lastScreen.y <= 0 || lastSize.x <= 0 || lastSize.y <= 0) return;
        var safe = lastSafe;
        if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, lastScreen.x, lastScreen.y);
        float sx = lastSize.x / lastScreen.x, sy = lastSize.y / lastScreen.y;
        float w = safe.width * sx, h = safe.height * sy;
        float unit = Mathf.Min(h / 2800f, w / 1200f);
        float t = Mathf.InverseLerp(9f / 21f, 3f / 4f, w / h);
        design.anchoredPosition = new Vector2(safe.center.x * sx - lastSize.x / 2f, safe.yMax * sy - lastSize.y);
        design.localScale = Vector3.one * unit;
        design.sizeDelta = new Vector2(w / unit, h / unit);
        panel.sizeDelta = new Vector2(design.sizeDelta.x - Mathf.Lerp(107, 305, t), 2456);
        panel.anchoredPosition = new Vector2(Mathf.Lerp(-3.5f, .5f, t), -Mathf.Lerp(239, 243, t));
        content.anchoredPosition = new Vector2(Mathf.Lerp(-3, 0, t), Mathf.Lerp(4, 0, t));
        sliders.anchoredPosition = new Vector2(Mathf.Lerp(21, 0, t), 0);
    }
}
