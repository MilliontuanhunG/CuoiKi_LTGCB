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
    // Keep the slot through swoop, hover and dive. Unity clears the object reference
    // on destruction, including off-screen exit and shield impacts.
    private _EnemyPatrol activeDrone;
    private _CrawlerEnemy activeCrawler;
    internal _EnemyPatrol ActiveDrone => activeDrone;
    internal _CrawlerEnemy ActiveCrawler => activeCrawler;
    internal bool Scripted { get; set; }
    private _PlayerWallJump player;
    private _SpawnPatternDirector director;
    [Header("Pattern preview (read only while playing)")]
    [SerializeField] private string currentPattern;
    [SerializeField] private int patternSeed;
    public string CurrentPattern => currentPattern;
    public int PatternSeed => patternSeed;
    private float SpawnY => gameplayCamera.transform.position.y + gameplayCamera.orthographicSize + spawnAboveScreen;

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

        player = FindAnyObjectByType<_PlayerWallJump>();
        nextSpawnAtMeters = 2f;
        var set = worldScroller.Config.SpawnPatterns;
        var labs = FindAnyObjectByType<_HazardSpawner>();
        if (!Scripted && set && set.patterns != null && set.patterns.Length > 0 && labs && player && crawlerPrefab)
        {
            director = new _SpawnPatternDirector(set, this, labs, player, worldScroller);
            patternSeed = director.Seed;
            labs.PatternControlled = true;
        }
    }

    private void Update()
    {
        if (Scripted) return;
        if (director != null)
        {
            director.Tick();
            currentPattern = director.CurrentId;
            return;
        }

        if (_CrawlerEnemy.HasActiveSentinel || worldScroller.HeightMeters < nextSpawnAtMeters)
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
        float spawnY = SpawnY;

        if (!activeCrawler && crawlerPrefab != null && Random.value < crawlerSpawnChance)
        {
            if (Random.value < crawlerPrefab.LaserCrawlerChance)
            {
                // Wait for a definite wall side rather than sending a Sentinel
                // to the opposite wall or guessing while the player is in flight.
                return player && player.IsAlive && player.IsAttachedToWall &&
                    TrySpawnCrawler(!player.IsOnLeftWall, spawnY, true);
            }

            bool preferredRightWall = Random.value >= 0.5f;
            if (TrySpawnCrawler(preferredRightWall, spawnY) ||
                TrySpawnCrawler(!preferredRightWall, spawnY))
            {
                return true;
            }
        }

        return TrySpawnDrone(spawnY, null, null);
    }

    internal float LeadSeconds(_SpawnPatternSet.Threat type, bool targetRight, float playerTop)
    {
        if (type == _SpawnPatternSet.Threat.Drone || type == _SpawnPatternSet.Threat.ExplosiveDrone)
            return enemyPrefab.SecondsToCrossing(gameplayCamera, player, targetRight);

        var sprite = crawlerPrefab.GetComponent<SpriteRenderer>().sprite;
        float bottom = SpawnY + sprite.bounds.min.y * Mathf.Abs(crawlerPrefab.transform.localScale.y);
        return (bottom - playerTop) / (worldScroller.SimulationSpeed + crawlerPrefab.CrawlSpeed);
    }

    internal bool TryPatternEnemy(_SpawnPatternSet.Threat type, bool targetRight)
    {
        if (_CrawlerEnemy.HasActiveSentinel) return false;
        if (type == _SpawnPatternSet.Threat.Drone || type == _SpawnPatternSet.Threat.ExplosiveDrone)
            return TrySpawnDrone(SpawnY, !targetRight, type == _SpawnPatternSet.Threat.ExplosiveDrone);

        bool sentinel = type == _SpawnPatternSet.Threat.Sentinel;
        if (sentinel && (!player.IsAttachedToWall || player.IsOnLeftWall == targetRight ||
            activeDrone || FindAnyObjectByType<_UnstablePanel>())) return false;
        return TrySpawnCrawler(targetRight, SpawnY, sentinel);
    }

    private bool TrySpawnDrone(float spawnY, bool? right, bool? explosive)
    {
        if (activeDrone || !_SpawnSafety.CanSpawnAirThreat(spawnY, airThreatClearance))
        {
            return false;
        }

        bool choosesRightWall = right ?? (Random.value >= 0.5f);
        float spawnX = choosesRightWall ? maximumX : minimumX;
        activeDrone = Instantiate(enemyPrefab, new Vector3(spawnX, spawnY, 0f), Quaternion.identity);
        activeDrone.Initialize(choosesRightWall, explosive);
        return true;
    }

    private bool TrySpawnCrawler(bool isOnRightWall, float spawnY, bool isSentinel = false)
    {
        if (activeCrawler || !_SpawnSafety.CanSpawnWallThreat(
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
        crawler.Initialize(isOnRightWall, isSentinel);
        activeCrawler = crawler;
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
