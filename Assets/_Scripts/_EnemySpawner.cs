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
        while (worldScroller.HeightMeters >= nextSpawnAtMeters)
        {
            SpawnEnemy();
            nextSpawnAtMeters += Random.Range(minimumVerticalGap, maximumVerticalGap);
        }
    }

    private void SpawnEnemy()
    {
        float spawnY = gameplayCamera.transform.position.y + gameplayCamera.orthographicSize + spawnAboveScreen;

        if (crawlerPrefab != null && Random.value < crawlerSpawnChance)
        {
            bool isOnRightWall = Random.value >= 0.5f;
            float crawlerX = isOnRightWall ? wallX : -wallX;
            _CrawlerEnemy crawler = Instantiate(
                crawlerPrefab,
                new Vector3(crawlerX, spawnY, 0f),
                Quaternion.identity);
            crawler.Initialize(isOnRightWall);
            return;
        }

        float spawnX = Random.Range(minimumX, maximumX);
        _EnemyPatrol enemy = Instantiate(enemyPrefab, new Vector3(spawnX, spawnY, 0f), Quaternion.identity);
        enemy.Initialize(Random.value >= 0.5f);
    }

    private void OnValidate()
    {
        maximumX = Mathf.Max(minimumX, maximumX);
        wallX = Mathf.Max(0f, wallX);
        minimumVerticalGap = Mathf.Max(0.5f, minimumVerticalGap);
        maximumVerticalGap = Mathf.Max(minimumVerticalGap, maximumVerticalGap);
    }
}
