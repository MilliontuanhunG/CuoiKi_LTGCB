using UnityEngine;

public class _WorldScroller : MonoBehaviour
{
    public static _WorldScroller Instance { get; private set; }

    [Header("Configuration")]
    [SerializeField] private _GameplayConfig gameplayConfig;

    [Header("Runtime State (Read Only While Playing)")]
    [SerializeField] private float distanceWorldUnits;
    [SerializeField] private float heightMeters;
    [SerializeField] private float currentSpeed;

    public _GameplayConfig Config => gameplayConfig;
    public float DistanceWorldUnits => distanceWorldUnits;
    public float HeightMeters => heightMeters;
    public float CurrentSpeed => currentSpeed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (gameplayConfig == null)
        {
            Debug.LogError("World Scroller chưa được gán Gameplay Config.", this);
            enabled = false;
            return;
        }

        ResetProgress();
    }

    private void FixedUpdate()
    {
        float distanceThisStep = currentSpeed * Time.fixedDeltaTime;
        distanceWorldUnits += distanceThisStep;
        heightMeters = distanceWorldUnits / gameplayConfig.WorldUnitsPerMeter;

        float speedMultiplier = Mathf.Pow(
            1f + gameplayConfig.SpeedIncreasePer100Meters,
            heightMeters / 100f
        );

        currentSpeed = Mathf.Min(
            gameplayConfig.StartingScrollSpeed * speedMultiplier,
            gameplayConfig.MaximumScrollSpeed
        );
    }

    public void ResetProgress()
    {
        distanceWorldUnits = 0f;
        heightMeters = 0f;
        currentSpeed = gameplayConfig != null
            ? gameplayConfig.StartingScrollSpeed
            : 0f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
