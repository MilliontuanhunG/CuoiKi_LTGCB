using UnityEngine;

public class _EnemySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private _EnemyPatrol enemyPrefab;
    [SerializeField] private _CrawlerEnemy crawlerPrefab;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private _WorldScroller worldScroller;

    [Header("Spawn Area")]
    [SerializeField] private float minimumX = -1.5f;
    [SerializeField] private float maximumX = 1.5f;
    [SerializeField] private float spawnAboveScreen = 1f;
    [SerializeField] private float wallX = 1.65f;

    [Header("Difficulty")]
    [SerializeField] private float minimumVerticalGap = 3f;
    [SerializeField] private float maximumVerticalGap = 5f;
    [Range(0f, 1f)]
    [SerializeField] private float crawlerSpawnChance = 0.35f;

    [Header("Spawn Safety")]
    [SerializeField, Min(0.25f)] private float blockedRetryMeters = 1.5f;
    [SerializeField, Min(0f)] private float sameWallClearance = 3f;
    [SerializeField, Min(0f)] private float oppositeWallClearance = 6f;
    [SerializeField, Min(0f)] private float airThreatClearance = 3f;

    private float nextSpawnAtMeters;

    private void Start()
    {
        if (worldScroller == null)
        {
            worldScroller = _WorldScroller.Instance;
        }

        if (enemyPrefab == null || gameplayCamera == null || worldScroller == null)
        {
            Debug.LogError("Enemy Spawner thiếu Enemy Prefab, Gameplay Camera hoặc World Scroller.", this);
            enabled = false;
            return;
        }

        nextSpawnAtMeters = 2f;
    }

    private void Update()
    {
        if (worldScroller.HeightMeters < nextSpawnAtMeters)
        {
            return;
        }

        if (_HazardSpawner.IsPreparingHazard || !TrySpawnEnemy())
        {
            nextSpawnAtMeters = worldScroller.HeightMeters + blockedRetryMeters;
            return;
        }

        // Dat lich tu vi tri hien tai de khong sinh don nhieu quai trong mot frame.
        nextSpawnAtMeters = worldScroller.HeightMeters +
            Random.Range(minimumVerticalGap, maximumVerticalGap);
    }

    private bool TrySpawnEnemy()
    {
        float spawnY = gameplayCamera.transform.position.y + gameplayCamera.orthographicSize + spawnAboveScreen;

        if (crawlerPrefab != null && Random.value < crawlerSpawnChance)
        {
            bool preferredRightWall = Random.value >= 0.5f;
            if (TrySpawnCrawler(preferredRightWall, spawnY) ||
                TrySpawnCrawler(!preferredRightWall, spawnY))
            {
                return true;
            }
        }

        if (!_SpawnSafety.CanSpawnAirThreat(spawnY, airThreatClearance))
        {
            return false;
        }

        bool choosesRightWall = Random.value >= 0.5f;
        float spawnX = choosesRightWall ? maximumX : minimumX;
        _EnemyPatrol enemy = Instantiate(enemyPrefab, new Vector3(spawnX, spawnY, 0f), Quaternion.identity);
        enemy.Initialize(choosesRightWall);
        return true;
    }

    private bool TrySpawnCrawler(bool isOnRightWall, float spawnY)
    {
        if (!_SpawnSafety.CanSpawnWallThreat(
                isOnRightWall,
                spawnY,
                sameWallClearance,
                oppositeWallClearance,
                airThreatClearance))
        {
            return false;
        }

        float crawlerX = isOnRightWall ? wallX : -wallX;
        _CrawlerEnemy crawler = Instantiate(
            crawlerPrefab,
            new Vector3(crawlerX, spawnY, 0f),
            Quaternion.identity);
        crawler.Initialize(isOnRightWall);
        return true;
    }

    private void OnValidate()
    {
        maximumX = Mathf.Max(minimumX, maximumX);
        wallX = Mathf.Max(0f, wallX);
        minimumVerticalGap = Mathf.Max(0.5f, minimumVerticalGap);
        maximumVerticalGap = Mathf.Max(minimumVerticalGap, maximumVerticalGap);
        blockedRetryMeters = Mathf.Max(0.25f, blockedRetryMeters);
        sameWallClearance = Mathf.Max(0f, sameWallClearance);
        oppositeWallClearance = Mathf.Max(sameWallClearance, oppositeWallClearance);
        airThreatClearance = Mathf.Max(0f, airThreatClearance);
    }
}
