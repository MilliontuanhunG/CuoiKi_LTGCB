using UnityEngine;

// Both Figma frames share their vertical coordinates; narrow screens crop the header.
[ExecuteAlways, RequireComponent(typeof(RectTransform))]
public sealed class _StoreLayout : MonoBehaviour
{
    [SerializeField] private RectTransform design, offerList;
    private RectTransform Root => (RectTransform)transform;
    private Rect lastSafe;
    private Vector2 lastSize;
    private Vector2Int lastScreen;

    private void OnEnable() => Fit();
    private void OnRectTransformDimensionsChange() => Fit();
    private void LateUpdate()
    {
        if (lastSize != Root.rect.size || lastSafe != Screen.safeArea ||
            lastScreen.x != Screen.width || lastScreen.y != Screen.height) Fit();
    }

    private void Fit()
    {
        if (!design || !offerList || Screen.width <= 0 || Screen.height <= 0) return;
        lastScreen = new Vector2Int(Screen.width, Screen.height);
        lastSize = Root.rect.size;
        lastSafe = Screen.safeArea;
        if (lastSize.x <= 0 || lastSize.y <= 0) return;
        var safe = lastSafe.width > 0 && lastSafe.height > 0 ? lastSafe : new Rect(0, 0, Screen.width, Screen.height);
        var units = new Vector2(lastSize.x / Screen.width, lastSize.y / Screen.height);
        var size = Vector2.Scale(safe.size, units);
        design.localScale = Vector3.one * Mathf.Min(size.y / 2800f, size.x / 1200f);
        design.anchoredPosition = Vector2.Scale(safe.center, units) - lastSize * .5f;
        float t = Mathf.InverseLerp(9f / 21f, 3f / 4f, size.x / size.y);
        offerList.anchoredPosition = new Vector2(Mathf.Lerp(461, 500, t), -755);
    }
}
