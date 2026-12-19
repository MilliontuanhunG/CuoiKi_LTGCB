using System.Collections.Generic;
using UnityEngine;

// One compound body: the animated bones move the fixtures, not the player's root.
internal sealed class _RigBodyGeometry
{
    private readonly List<PolygonCollider2D> parts = new();
    public bool HasParts => parts.Count != 0;

    public _RigBodyGeometry(Animator rig)
    {
        var points = new List<Vector2>();
        foreach (var part in rig.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!part.sprite || part.name == "EnergyKatana" || part.name == "Scarf") continue;
            int paths = part.sprite.GetPhysicsShapeCount();
            if (paths == 0) continue;
            var hit = part.gameObject.AddComponent<PolygonCollider2D>();
            hit.isTrigger = true;
            hit.pathCount = paths;
            for (int i = 0; i < paths; i++)
            {
                part.sprite.GetPhysicsShape(i, points);
                hit.SetPath(i, points);
            }
            parts.Add(hit);
        }
    }

    public bool Owns(Collider2D hit) => hit is PolygonCollider2D polygon && parts.Contains(polygon);

    public bool WithinDistance(Collider2D target, float limit)
    {
        foreach (var part in parts)
        {
            var gap = part.Distance(target);
            if (gap.isValid && gap.distance <= limit) return true;
        }
        return false;
    }

    public Bounds Bounds
    {
        get
        {
            var result = parts[0].bounds;
            for (int i = 1; i < parts.Count; i++) result.Encapsulate(parts[i].bounds);
            return result;
        }
    }
}
