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
    // CurrentSpeed is the target wall speed in real seconds (also used by FMOD).
    // Unity already scales deltaTime and the frequency of FixedUpdate during a run.
    private bool boosted;
    public float CurrentSpeed => boosted ? currentSpeed * gameplayConfig.BoostMultiplier : currentSpeed;
    public float SimulationSpeed => gameplayConfig != null ? gameplayConfig.StartingScrollSpeed : 0f;
    public float GameplayRate => SimulationSpeed > 0f ? CurrentSpeed / SimulationSpeed : 1f;

    public void SetBoost(bool active)
    {
        boosted = active;
        if (isActiveAndEnabled && Time.timeScale > 0f) Time.timeScale = GameplayRate;
    }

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
        float distanceThisStep = SimulationSpeed * Time.fixedDeltaTime;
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

        // Keep fixedDeltaTime constant: more steps per real second, same distance per step.
        // Intro, pause and the lose popup own the stopped clock.
        if (Time.timeScale > 0f && Time.timeScale != GameplayRate)
        {
            Time.timeScale = GameplayRate;
        }
    }

    public void ResetProgress()
    {
        boosted = false;
        distanceWorldUnits = 0f;
        heightMeters = 0f;
        currentSpeed = gameplayConfig != null
            ? gameplayConfig.StartingScrollSpeed
            : 0f;
    }

    private void OnDisable()
    {
        if (Instance == this && Time.timeScale > 0f)
        {
            Time.timeScale = 1f;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
