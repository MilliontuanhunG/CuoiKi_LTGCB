using UnityEngine;
using UnityEngine.UI;

// One mesh behind the HUD. Deterministic offsets never touch the spawn RNG.
[DefaultExecutionOrder(60), RequireComponent(typeof(CanvasRenderer))]
public sealed class _BoostWind : MaskableGraphic
{
    [SerializeField] private _StreakBoost boost;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private SpriteRenderer chest;
    private float elapsed;
    private bool showing;

    private void LateUpdate()
    {
        bool active = boost && boost.Active;
        if (active == showing && (!active || Time.timeScale <= 0f)) return;
        showing = active;
        elapsed = active ? elapsed + Time.unscaledDeltaTime : 0f;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!showing || !chest || !gameplayCamera) return;
        // GameCanvas is Screen Space Overlay. Follow the visible rig, not its wall anchor.
        var screen = gameplayCamera.WorldToScreenPoint(chest.bounds.center);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen,
                null, out var runner)) return;

        var view = rectTransform.rect;
        float h = view.height;
        float fade = Mathf.Clamp01(Mathf.Min(elapsed, boost.SecondsLeft) * 6f);
        for (int i = 0; i < 34; i++)
        {
            bool near = i >= 22;
            float side = (i & 1) == 0 ? 1f : -1f;
            float offset = Mathf.Repeat(i * .618034f + .17f, 1f);
            float phase = Mathf.Repeat(i * .381966f + elapsed *
                (near ? 4.8f + offset : 1.4f + offset), 1f);
            float x = near ? runner.x + side * h * (.027f + .047f * offset)
                           : view.center.x + side * view.width * (.18f + .31f * offset);
            float y = near ? runner.y + h * (.10f - phase * .26f) : view.yMax - phase * h * 1.2f;
            float length = h * (near ? .065f : .12f) * (.65f + offset);
            float width = h * (near ? .0016f : .0011f);
            float opacity = fade * (near ? .95f : .52f) * Mathf.Sin(phase * Mathf.PI);
            var tint = i % 3 == 0 ? new Color(.95f,.95f,1f,opacity) : new Color(.36f,.9f,1f,opacity);
            int v = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x-width, y+length*.22f), tint, Vector2.zero);
            tint.a = 0;
            mesh.AddVert(new Vector3(x, y+length), tint, Vector2.zero);
            tint.a = opacity;
            mesh.AddVert(new Vector3(x+width, y+length*.22f), tint, Vector2.zero);
            mesh.AddTriangle(v,v+1,v+2);
            mesh.AddTriangle(v,v+2,v+3);
        }
    }
}
