using UnityEngine;

[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class _FigmaHomeLayout : MonoBehaviour
{
    public const float DesignWidth = 1260f;
    [SerializeField] private RectTransform header;
    [SerializeField] private RectTransform footer;

    private RectTransform root;
    private Vector2 previousSize;
    private Rect previousSafeArea;
    private Vector2Int previousScreen;

    public void SetSections(RectTransform top, RectTransform bottom)
    {
        header = top;
        footer = bottom;
        RefreshLayout();
    }

    private void OnEnable() => RefreshLayout();

    private void LateUpdate()
    {
        if (root == null || root.rect.size != previousSize ||
            Screen.safeArea != previousSafeArea ||
            previousScreen != new Vector2Int(Screen.width, Screen.height))
        {
            RefreshLayout();
        }
    }

    private void RefreshLayout()
    {
        if (root == null) root = (RectTransform)transform;
        previousSize = root.rect.size;
        previousSafeArea = Screen.safeArea;
        previousScreen = new Vector2Int(Screen.width, Screen.height);
        if (header == null || footer == null || previousSize.x <= 0 || previousSize.y <= 0 ||
            previousScreen.x <= 0 || previousScreen.y <= 0)
        {
            return;
        }

        // The scaler changes the Canvas units, not the usable fraction of the screen.
        Rect safe = previousSafeArea;
        if (safe.width <= 0f || safe.height <= 0f)
            safe = new Rect(0f, 0f, previousScreen.x, previousScreen.y);

        float pixelToCanvasX = previousSize.x / previousScreen.x;
        float pixelToCanvasY = previousSize.y / previousScreen.y;
        float scale = Mathf.Min(safe.width * pixelToCanvasX / DesignWidth,
            safe.height * pixelToCanvasY / 1550f);
        float x = (safe.center.x - previousScreen.x / 2f) * pixelToCanvasX;

        header.anchoredPosition = new Vector2(x, (safe.yMax - previousScreen.y) * pixelToCanvasY);
        footer.anchoredPosition = new Vector2(x, safe.yMin * pixelToCanvasY);
        header.localScale = footer.localScale = new Vector3(scale, scale, 1f);
    }
}
