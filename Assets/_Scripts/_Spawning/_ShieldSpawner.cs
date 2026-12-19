using UnityEngine;

public sealed class _ShieldSpawner : MonoBehaviour
{
    [SerializeField] private _ShieldPickup pickupPrefab;
    [SerializeField] private _WorldScroller world;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField, Min(0f)] private float firstSpawnMeters = 15f;
    [SerializeField, Min(1f)] private float minimumGapMeters = 45f;
    [SerializeField, Min(1f)] private float maximumGapMeters = 75f;
    private float nextSpawnMeters;

    private void Start() => nextSpawnMeters = firstSpawnMeters;

    private void Update()
    {
        if (!world.isActiveAndEnabled || Time.timeScale == 0f || world.HeightMeters < nextSpawnMeters) return;
        float y = gameplayCamera.transform.position.y + gameplayCamera.orthographicSize + 0.6f;
        bool right = Random.value >= 0.5f;
        if (_HazardSpawner.IsPreparingHazard || (!TrySpawn(right, y) && !TrySpawn(!right, y)))
        {
            nextSpawnMeters = world.HeightMeters + 1.5f;
            return;
        }
        nextSpawnMeters = world.HeightMeters + Random.Range(minimumGapMeters, Mathf.Max(minimumGapMeters, maximumGapMeters));
    }

    private bool TrySpawn(bool right, float y)
    {
        if (!_SpawnSafety.CanSpawnWallThreat(right, y, 2f, 0f, 1.5f)) return false;
        float x = right ? world.Config.RightWallAnchorX : world.Config.LeftWallAnchorX;
        Instantiate(pickupPrefab, new Vector3(x, y, 0), Quaternion.identity).Initialize(world, gameplayCamera);
        return true;
    }
}
