using UnityEngine;

public class _HazardSpawner : MonoBehaviour
{
    public static bool IsPreparingHazard { get; private set; }
    internal bool PatternControlled { get; set; }
    internal _UnstablePanel LastPanel { get; private set; }
    // SpawnPanel offsets the pivot so every variant has the same lower edge.
    internal float SpawnBottom => gameplayCamera.transform.position.y +
        gameplayCamera.orthographicSize + spawnAboveScreen;

    [Header("References")]
    [SerializeField] private _UnstablePanel unstablePanelPrefab;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private _WorldScroller worldScroller;

    [Header("Spawn Position")]
    [SerializeField, Min(0f)] private float wallX = 2f;
    [SerializeField, Min(0f)] private float spawnAboveScreen = 0.5f;

    [Header("Spacing")]
    [SerializeField, Min(0f)] private float firstSpawnAtMeters = 10f;
    [SerializeField, Min(1f)] private float minimumGapMeters = 8f;
    [SerializeField, Min(1f)] private float maximumGapMeters = 12f;
    [SerializeField, Min(1f)] private float spawnGapMultiplier = 1.75f;
    [SerializeField, Min(0f)] private float preparationDistanceMeters = 4f;
    [SerializeField, Min(0.25f)] private float blockedRetryMeters = 1.5f;

    [Header("Spawn Safety")]
    [SerializeField, Min(0f)] private float sameWallClearance = 3f;
    [SerializeField, Min(0f)] private float oppositeWallClearance = 6f;
    [SerializeField, Min(0f)] private float airThreatClearance = 4f;

    [Header("Runtime State (Read Only While Playing)")]
    [SerializeField] private float nextSpawnAtMeters;
    [SerializeField] private bool nextPanelOnRightWall;

    private void Start()
    {
        if (worldScroller == null)
        {
            worldScroller = _WorldScroller.Instance;
        }

        if (unstablePanelPrefab == null || gameplayCamera == null || worldScroller == null)
        {
            Debug.LogError("Hazard Spawner thieu Unstable Panel Prefab, Gameplay Camera hoac World Scroller.", this);
            enabled = false;
            return;
        }

        nextSpawnAtMeters = firstSpawnAtMeters;
        nextPanelOnRightWall = Random.value >= 0.5f;
        IsPreparingHazard = false;
    }

    private void Update()
    {
        if (PatternControlled) return;
        if (_CrawlerEnemy.HasActiveSentinel)
        {
            IsPreparingHazard = false;
            return;
        }

        IsPreparingHazard = worldScroller.HeightMeters >=
            nextSpawnAtMeters - preparationDistanceMeters;

        if (worldScroller.HeightMeters < nextSpawnAtMeters)
        {
            return;
        }

        var kind = (_LabType)Random.Range(0, 3);
        float spawnY = SpawnBottom + unstablePanelPrefab.DepthBelowSpawnPivot(kind);

        bool spawnOnRightWall = GetSafeSpawnSide(spawnY);
        if (!CanUseSpawnSide(spawnOnRightWall, spawnY))
        {
            nextSpawnAtMeters = worldScroller.HeightMeters + blockedRetryMeters;
            return;
        }

        SpawnPanel(spawnOnRightWall, spawnY, kind);
        IsPreparingHazard = false;
        nextSpawnAtMeters = worldScroller.HeightMeters +
            Random.Range(minimumGapMeters, maximumGapMeters) * spawnGapMultiplier;
    }

    internal bool TryPatternLab(bool right, _LabType kind)
    {
        if (!isActiveAndEnabled || _CrawlerEnemy.HasActiveSentinel) return false;
        float y = SpawnBottom + unstablePanelPrefab.DepthBelowSpawnPivot(kind);
        if (!CanUseSpawnSide(right, y)) return false;
        SpawnPanel(right, y, kind);
        return true;
    }

    private bool GetSafeSpawnSide(float spawnY)
    {
        if (CanUseSpawnSide(nextPanelOnRightWall, spawnY))
        {
            return nextPanelOnRightWall;
        }

        return !nextPanelOnRightWall;
    }

    private bool CanUseSpawnSide(bool isOnRightWall, float spawnY)
    {
        return _SpawnSafety.CanSpawnWallThreat(
            isOnRightWall,
            spawnY,
            sameWallClearance,
            oppositeWallClearance,
            airThreatClearance);
    }

    private void SpawnPanel(bool isOnRightWall, float spawnY, _LabType kind)
    {
        float spawnX = isOnRightWall ? wallX : -wallX;

        _UnstablePanel panel = Instantiate(
            unstablePanelPrefab,
            new Vector3(spawnX, spawnY, 0f),
            Quaternion.identity);
        panel.Initialize(isOnRightWall, kind);
        LastPanel = panel;

        if (!PatternControlled) nextPanelOnRightWall = Random.value >= 0.5f;
    }

    private void OnValidate()
    {
        wallX = Mathf.Max(0f, wallX);
        maximumGapMeters = Mathf.Max(minimumGapMeters, maximumGapMeters);
        spawnGapMultiplier = Mathf.Max(1f, spawnGapMultiplier);
        blockedRetryMeters = Mathf.Max(0.25f, blockedRetryMeters);
        sameWallClearance = Mathf.Max(0f, sameWallClearance);
        oppositeWallClearance = Mathf.Max(sameWallClearance, oppositeWallClearance);
        airThreatClearance = Mathf.Max(0f, airThreatClearance);
    }

    private void OnDisable()
    {
        IsPreparingHazard = false;
    }
}
