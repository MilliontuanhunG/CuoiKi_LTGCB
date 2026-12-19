using UnityEngine;

[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class _MainMenuResponsiveLayout : MonoBehaviour
{
    private const float DesignHeight = 2800f;
    private const float MinAspect = 3f / 7f;
    private const float MaxAspect = 3f / 4f;
    [SerializeField] private RectTransform background, hud, settings, footerBase, stripes, actions;
    private RectTransform root;
    private Vector2 lastSize;
    private Rect lastSafe;

    private void OnEnable() => Refresh();
    private void OnRectTransformDimensionsChange() => Refresh();

    private void LateUpdate()
    {
        if (root == null || root.rect.size != lastSize || GetSafeArea() != lastSafe)
            Refresh();
    }

    private static Rect GetSafeArea()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return new Rect(0, 0, 1, 1);
        Rect s = Screen.safeArea;
        if (s.width <= 0 || s.height <= 0) return new Rect(0, 0, 1, 1);
        return Rect.MinMaxRect(s.xMin / Screen.width, s.yMin / Screen.height,
            s.xMax / Screen.width, s.yMax / Screen.height);
    }

    private void Refresh()
    {
        root ??= (RectTransform)transform;
        lastSize = root.rect.size;
        lastSafe = GetSafeArea();
        ApplyLayout(lastSize, lastSafe);
    }

    public void ApplyLayout(Vector2 size, Rect safe)
    {
        if (size.x <= 0 || size.y <= 0 || background == null || hud == null || settings == null ||
            footerBase == null || stripes == null || actions == null) return;

        const float hudWidth = 971f, gearWidth = 122f;
        const float fixedRowWidth = 2f * (314f + 47f); // Two square buttons and the two gaps.
        float unit = size.y / DesignHeight;
        float aspect = size.x / size.y;
        float t = Mathf.InverseLerp(MinAspect, MaxAspect, aspect);
        float left = safe.xMin * size.x, right = (1f - safe.xMax) * size.x;
        float top = (1f - safe.yMax) * size.y, bottom = safe.yMin * size.y;
        float safeWidth = size.x - left - right;
        float hudLeft = Mathf.Lerp(35f, 81f, t) * unit;
        float gearRight = Mathf.Lerp(35f, 59f, t) * unit;
        float headerScale = Mathf.Min(unit, Mathf.Max(0, safeWidth - hudLeft - gearRight - 24f * unit) / (hudWidth + gearWidth));
        float rowAspect = Mathf.InverseLerp(MinAspect, MaxAspect, safeWidth / size.y);
        float rowWidth = fixedRowWidth + Mathf.Lerp(444f, 978f, rowAspect);
        float rowScale = Mathf.Min(unit, safeWidth / (rowWidth + 34f));
        float artworkHeight = Mathf.Max(size.y, size.x / MaxAspect);

        background.sizeDelta = new Vector2(artworkHeight * MaxAspect, artworkHeight);
        hud.anchoredPosition = new Vector2(left + hudLeft, -top - Mathf.Lerp(170f, 216f, t) * unit);
        hud.localScale = Vector3.one * headerScale;
        settings.anchoredPosition = new Vector2(-right - gearRight, -top - Mathf.Lerp(172f, 219f, t) * unit);
        settings.localScale = Vector3.one * headerScale;
        footerBase.sizeDelta = new Vector2(0, 414f * unit + bottom);
        stripes.sizeDelta = new Vector2(Mathf.Max(size.x, 2104f * unit), 78f * unit);
        stripes.anchoredPosition = new Vector2(-.42f * unit, 414f * unit + bottom);
        // The outer buttons anchor to opposite ends; only PLAY stretches between them.
        actions.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rowWidth);
        actions.localScale = Vector3.one * rowScale;
        actions.anchoredPosition = new Vector2((left - right) * .5f, bottom + Mathf.Lerp(43f, 46.5f, t) * unit);
    }
}
