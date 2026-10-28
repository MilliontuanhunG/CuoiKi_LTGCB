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

    [Header("World Scroll")]
    [SerializeField, Min(0f)] private float startingScrollSpeed = 3f;
    [SerializeField, Min(0f)] private float maximumScrollSpeed = 5f;
    [SerializeField, Min(0f)] private float speedIncreasePer100Meters = 0.03f;

    [Header("Scoring And Timing")]
    [SerializeField, Min(0.01f)] private float worldUnitsPerMeter = 1f;
    [SerializeField, Min(0)] private int heightPointsPerMeter = 10;
    [SerializeField, Min(0f)] private float perfectJumpWindow = 0.15f;
    [SerializeField, Range(0f, 1f)] private float minimumPerfectThreatVisibleFraction = 0.5f;
    [SerializeField, Min(0f)] private float minimumWarningTime = 0.85f;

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
    public float MinimumPerfectThreatVisibleFraction => minimumPerfectThreatVisibleFraction;
    public float MinimumWarningTime => minimumWarningTime;

    private void OnValidate()
    {
        jumpDuration = Mathf.Max(0.1f, jumpDuration);
        rightWallAnchorX = Mathf.Max(leftWallAnchorX + 0.1f, rightWallAnchorX);
        attackWindowEnd = Mathf.Max(attackWindowStart, attackWindowEnd);
        maximumScrollSpeed = Mathf.Max(startingScrollSpeed, maximumScrollSpeed);
        worldUnitsPerMeter = Mathf.Max(0.01f, worldUnitsPerMeter);
    }
}
