using UnityEngine;

[CreateAssetMenu(
    fileName = "GameplayConfig",
    menuName = "Neon Ascent/Gameplay Config"
)]
public class _GameplayConfig : ScriptableObject
{
    [Header("Player Movement")]
    [SerializeField, Min(0.1f)] private float jumpDuration = 0.42f;
    [SerializeField, Min(0f)] private float jumpArcHeight = 0.9f;
    [SerializeField] private float leftWallAnchorX = -1.75f;
    [SerializeField] private float rightWallAnchorX = 1.75f;
    [SerializeField, Range(0.25f, 0.5f)] private float playerViewportHeight = 0.375f;

    [Header("Player Combat")]
    [SerializeField, Range(0f, 1f)] private float attackWindowStart = 0.2f;
    [SerializeField, Range(0f, 1f)] private float attackWindowEnd = 0.75f;

    [Header("Three-kill boost")]
    [SerializeField, Min(0.1f)] private float boostSeconds = 5f;
    [SerializeField, Min(1f)] private float boostMultiplier = 2f;
    public float BoostSeconds => Mathf.Max(.1f, boostSeconds);
    public float BoostMultiplier => Mathf.Max(1f, boostMultiplier);

    [Header("World Scroll")]
    [SerializeField, Min(0f)] private float startingScrollSpeed = 3f;
    [SerializeField, Min(0f)] private float maximumScrollSpeed = 5f;
    [SerializeField, Min(0f)] private float speedIncreasePer100Meters = 0.03f;

    [Header("Obstacle schedule (read on run start)")]
    [SerializeField] private bool useSpawnPatterns;
    [SerializeField] private _SpawnPatternSet spawnPatterns;
    public _SpawnPatternSet SpawnPatterns => useSpawnPatterns ? spawnPatterns : null;

    [Header("Parallax (world units per second of play)")]
    [SerializeField, Min(0f)] private float foregroundFallSpeed = 0.009f;
    [SerializeField, Min(0f)] private float backgroundFallSpeed = 0.006f;

    public float ForegroundFallSpeed => foregroundFallSpeed;
    public float BackgroundFallSpeed => backgroundFallSpeed;

    [Header("Lab balcony drops - shield break only (%)")]
    [SerializeField, Range(0,100)] private float prismGoldChance = 35;
    [SerializeField, Min(1)] private int prismGoldAmount = 10;
    [SerializeField, Range(0,100)] private float cryoHeartChance = 20;
    [SerializeField, Range(0,100)] private float observationSkinChance = 5;
    public float LabChance(_LabType type) => type switch {
        _LabType.Prism => prismGoldChance, _LabType.Cryo => cryoHeartChance,
        _LabType.Observation => observationSkinChance, _ => 0 };
    public int PrismGoldAmount => Mathf.Max(1, prismGoldAmount);

    [Header("Scoring And Timing")]
    [SerializeField, Min(0.01f)] private float worldUnitsPerMeter = 1f;
    [SerializeField, Min(0)] private int heightPointsPerMeter = 1;
    [Tooltip("Credits deducted from this run only, per shield broken on a wall.")]
    [SerializeField, Min(0)] private int shieldBreakCreditPenalty = 1;
    public int ShieldBreakCreditPenalty => Mathf.Max(0, shieldBreakCreditPenalty);
    [SerializeField, Min(0f)] private float perfectJumpWindow = 0.15f;
    [Tooltip("Maximum distance between the ninja and the crawler outlines at takeoff, in world units.")]
    [SerializeField, Min(0f)] private float perfectMaxGap = 0.60f;
    [SerializeField, Range(0f, 1f)] private float minimumPerfectThreatVisibleFraction = 0.5f;

    public float JumpDuration => jumpDuration;
    public float JumpArcHeight => jumpArcHeight;
    public float LeftWallAnchorX => leftWallAnchorX;
    public float RightWallAnchorX => rightWallAnchorX;
    public float PlayerViewportHeight => playerViewportHeight;
    public float AttackWindowStart => attackWindowStart;
    public float AttackWindowEnd => attackWindowEnd;
    public float StartingScrollSpeed => startingScrollSpeed;
    public float MaximumScrollSpeed => maximumScrollSpeed;
    public float SpeedIncreasePer100Meters => speedIncreasePer100Meters;
    public float WorldUnitsPerMeter => worldUnitsPerMeter;
    public int HeightPointsPerMeter => heightPointsPerMeter;
    public float PerfectJumpWindow => perfectJumpWindow;
    public float PerfectMaxGap => Mathf.Max(0f, perfectMaxGap);
    public float MinimumPerfectThreatVisibleFraction => minimumPerfectThreatVisibleFraction;

    private void OnValidate()
    {
        jumpDuration = Mathf.Max(0.1f, jumpDuration);
        rightWallAnchorX = Mathf.Max(leftWallAnchorX + 0.1f, rightWallAnchorX);
        attackWindowEnd = Mathf.Max(attackWindowStart, attackWindowEnd);
        maximumScrollSpeed = Mathf.Max(startingScrollSpeed, maximumScrollSpeed);
        worldUnitsPerMeter = Mathf.Max(0.01f, worldUnitsPerMeter);
    }
}
