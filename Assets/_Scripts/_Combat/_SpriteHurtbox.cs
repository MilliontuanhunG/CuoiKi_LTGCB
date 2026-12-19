using System.Collections.Generic;
using UnityEngine;

// SpriteRenderer.flipX is visual only. Mirror the imported physics outline as well.
[RequireComponent(typeof(PolygonCollider2D), typeof(SpriteRenderer))]
public sealed class _SpriteHurtbox : MonoBehaviour
{
    [SerializeField] private bool excludeWallMount;
    [SerializeField, Min(0f)] private float mountEdge;
    private SpriteRenderer art;
    private PolygonCollider2D shape;
    private Sprite last;
    private bool flipped;
    private readonly List<Vector2> outline = new(), clipped = new();

    private void Awake() => Refresh();

    private void FixedUpdate() => Refresh();
    private void LateUpdate() => Refresh();

    public void Refresh()
    {
        if (!art) art = GetComponent<SpriteRenderer>();
        if (!shape) shape = GetComponent<PolygonCollider2D>();
        if (!art.sprite || (last == art.sprite && flipped == art.flipX)) return;
        last = art.sprite;
        flipped = art.flipX;
        int count = last.GetPhysicsShapeCount(), kept = 0;
        shape.pathCount = count;
        for (int i = 0; i < count; i++)
        {
            last.GetPhysicsShape(i, outline);
            var points = outline;
            if (excludeWallMount)
            {
                ClipMount(outline, clipped, mountEdge);
                points = clipped;
            }
            if (points.Count < 3) continue;
            if (flipped)
                for (int j = 0; j < points.Count; j++) points[j] = new Vector2(-points[j].x, points[j].y);
            shape.SetPath(kept++, points);
        }
        if (kept != count) shape.pathCount = kept;
    }

    // Keep the projecting laboratory, not its vertical decorative rail.
    private static void ClipMount(List<Vector2> input, List<Vector2> output, float edge)
    {
        output.Clear();
        if (input.Count == 0) return;
        var previous = input[input.Count - 1];
        foreach (var point in input)
        {
            if ((previous.x < edge) != (point.x < edge))
                output.Add(Vector2.Lerp(previous, point, (edge - previous.x) / (point.x - previous.x)));
            if (point.x >= edge) output.Add(point);
            previous = point;
        }
    }
}
