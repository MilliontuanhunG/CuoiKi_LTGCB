using UnityEngine;

[ExecuteAlways]
public sealed class _GamePopupLayout : MonoBehaviour
{
    [System.Serializable]
    private struct Position
    {
        public RectTransform target;
        public float narrowX, wideX;
    }

    [SerializeField] private RectTransform design;
    [SerializeField] private RectTransform fullWidthBand;
    [SerializeField] private Position[] horizontalPositions;

    private void OnEnable() => Refit();
    private void OnRectTransformDimensionsChange() => Refit();

    public void Refit()
    {
        if (!design || transform is not RectTransform root) return;
        Vector2 size = root.rect.size;
        if (size.x <= 0 || size.y <= 0) return;

        // Both Figma variants use 2800 design units vertically. Fit the
        // 1200-wide layout on narrower screens; interpolate the content only.
        float scale = Mathf.Min(size.y / 2800f, size.x / 1200f);
        design.localScale = Vector3.one * scale;
        if (fullWidthBand) fullWidthBand.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x / scale);
        if (horizontalPositions == null) return;

        float blend = Mathf.InverseLerp(9f / 21f, 3f / 4f, size.x / size.y);
        foreach (Position item in horizontalPositions)
        {
            if (!item.target) continue;
            Vector2 offset = item.target.anchoredPosition;
            offset.x = Mathf.Lerp(item.narrowX, item.wideX, blend);
            item.target.anchoredPosition = offset;
        }
    }
}
