using UnityEngine;

public static class _SpawnSafety
{
    public static bool CanSpawnWallThreat(
        bool spawnOnRightWall,
        float spawnY,
        float sameWallClearance,
        float oppositeWallClearance,
        float airEnemyClearance)
    {
        foreach (var pickup in Object.FindObjectsByType<_ShieldPickup>())
            if (pickup.OnRight == spawnOnRightWall && GetVerticalClearance(spawnY, pickup) < 2f)
                return false;
        _CrawlerEnemy[] crawlers = Object.FindObjectsByType<_CrawlerEnemy>();

        foreach (_CrawlerEnemy crawler in crawlers)
        {
            float requiredClearance = crawler.IsOnRightWall == spawnOnRightWall
                ? sameWallClearance
                : oppositeWallClearance;

            if (GetVerticalClearance(spawnY, crawler) < requiredClearance)
            {
                return false;
            }
        }

        _UnstablePanel[] panels = Object.FindObjectsByType<_UnstablePanel>();

        foreach (_UnstablePanel panel in panels)
        {
            float requiredClearance = panel.IsOnRightWall == spawnOnRightWall
                ? sameWallClearance
                : oppositeWallClearance;

            if (GetVerticalClearance(spawnY, panel) < requiredClearance)
            {
                return false;
            }
        }

        _EnemyPatrol[] airEnemies = Object.FindObjectsByType<_EnemyPatrol>();

        foreach (_EnemyPatrol airEnemy in airEnemies)
        {
            if (GetVerticalClearance(spawnY, airEnemy) < airEnemyClearance)
            {
                return false;
            }
        }

        return true;
    }

    public static bool CanSpawnAirThreat(float spawnY, float minimumClearance)
    {
        if (HasThreatTooClose(Object.FindObjectsByType<_ShieldPickup>(), spawnY, 1.5f))
            return false;
        if (HasThreatTooClose(
                Object.FindObjectsByType<_CrawlerEnemy>(),
                spawnY,
                minimumClearance))
        {
            return false;
        }

        if (HasThreatTooClose(
                Object.FindObjectsByType<_UnstablePanel>(),
                spawnY,
                minimumClearance))
        {
            return false;
        }

        return !HasThreatTooClose(
            Object.FindObjectsByType<_EnemyPatrol>(),
            spawnY,
            minimumClearance);
    }

    private static bool HasThreatTooClose<T>(
        T[] threats,
        float spawnY,
        float minimumClearance) where T : Component
    {
        foreach (T threat in threats)
        {
            if (GetVerticalClearance(spawnY, threat) < minimumClearance)
            {
                return true;
            }
        }

        return false;
    }

    private static float GetVerticalClearance(float spawnY, Component threat)
    {
        Collider2D threatCollider = threat.GetComponent<Collider2D>();
        if (threatCollider != null && threatCollider.enabled)
        {
            return DistanceFromBounds(spawnY, threatCollider.bounds);
        }

        Renderer threatRenderer = threat.GetComponent<Renderer>();
        if (threatRenderer != null)
        {
            return DistanceFromBounds(spawnY, threatRenderer.bounds);
        }

        return Mathf.Abs(spawnY - threat.transform.position.y);
    }

    private static float DistanceFromBounds(float y, Bounds bounds)
    {
        if (y > bounds.max.y)
        {
            return y - bounds.max.y;
        }

        if (y < bounds.min.y)
        {
            return bounds.min.y - y;
        }

        return 0f;
    }
}
