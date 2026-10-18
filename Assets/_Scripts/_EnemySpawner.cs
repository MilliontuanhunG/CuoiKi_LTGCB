using UnityEngine;

public class _EnemySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private _EnemyPatrol enemyPrefab;
    [SerializeField] private Camera gameplayCamera;

    [Header("Spawn Area")]
    [SerializeField] private float minimumX = -1.5f;
    [SerializeField] private float maximumX = 1.5f;
    [SerializeField] private float firstSpawnAboveScreen = 2f;
    [SerializeField] private float spawnAheadDistance = 2f;

    [Header("Difficulty")]
    [SerializeField] private float minimumVerticalGap = 3f;
    [SerializeField] private float maximumVerticalGap = 5f;

    private float nextSpawnHeight;

    private void Start()
    {
        if (enemyPrefab == null || gameplayCamera == null)
        {
            Debug.LogError("Enemy Spawner chưa được gán Enemy Prefab hoặc Gameplay Camera.", this);
            enabled = false;
            return;
        }

        float cameraTop = gameplayCamera.transform.position.y + gameplayCamera.orthographicSize;
        nextSpawnHeight = cameraTop + firstSpawnAboveScreen;
    }

    private void Update()
    {
        float cameraTop = gameplayCamera.transform.position.y + gameplayCamera.orthographicSize;

        // Dùng while để vẫn sinh đủ quái nếu camera tiến lên rất nhanh.
        while (cameraTop + spawnAheadDistance >= nextSpawnHeight)
        {
            SpawnEnemy(nextSpawnHeight);
            nextSpawnHeight += Random.Range(minimumVerticalGap, maximumVerticalGap);
        }
    }

    private void SpawnEnemy(float spawnY)
    {
        float spawnX = Random.Range(minimumX, maximumX);
        _EnemyPatrol enemy = Instantiate(enemyPrefab, new Vector3(spawnX, spawnY, 0f), Quaternion.identity);
        enemy.Initialize(Random.value >= 0.5f);
    }

    private void OnValidate()
    {
        maximumX = Mathf.Max(minimumX, maximumX);
        minimumVerticalGap = Mathf.Max(0.5f, minimumVerticalGap);
        maximumVerticalGap = Mathf.Max(minimumVerticalGap, maximumVerticalGap);
    }
}
