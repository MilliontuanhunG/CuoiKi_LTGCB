using UnityEngine;

// Figma uses the same 2800-high playfield in both frames. The narrow frame
// is a horizontal crop, so scale the plate and gear with height, not width.
[ExecuteAlways]
public sealed class _GameHudScale : MonoBehaviour
{
    [SerializeField] private RectTransform design;
    private void OnEnable() => Fit();
    private void OnRectTransformDimensionsChange() => Fit();
    private void Fit()
    {
        if (design != null && transform is RectTransform root && root.rect.height > 0f)
            design.localScale = Vector3.one * (root.rect.height / 2800f);
    }
}
