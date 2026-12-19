using TMPro;
using UnityEngine;

public class _ScoreManager : MonoBehaviour
{
    private const string HighScoreKey = "HighScore";
    private static readonly Color32 RecordColor = new(0x3C, 0xA4, 0x4B, 0xFF);

    [Header("References")]
    [SerializeField] private _WorldScroller worldScroller;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text highScoreText;

    private int heightScore;
    private int bonusScore;
    private int currentScore;
    private int highScore;
    private int bestBeforeRun;
    private Color normalScoreColor;
    private bool isScoring = true;
    private bool practice;
    internal void BeginPractice()
    {
        practice = true;
        isScoring = false;
    }
    private _RunCredits credits = new();

    public int CurrentScore => currentScore;
    public int HighScore => highScore;
    public bool HasNewHighScore => currentScore > bestBeforeRun;

    public void RecordShieldBreak() { if (isScoring) credits.RecordBreak(); }
    public void RecordPerfect() { if (isScoring) credits.RecordPerfect(); }
    public void RecordSwordKill() { if (isScoring) credits.RecordKill(); }

    private void Awake()
    {
        if (scoreText != null) normalScoreColor = scoreText.color;
    }

    private void Start()
    {
        if (worldScroller == null)
        {
            worldScroller = _WorldScroller.Instance;
        }

        if (worldScroller == null || worldScroller.Config == null)
        {
            Debug.LogError("Score Manager chưa tìm thấy World Scroller hợp lệ.", this);
            enabled = false;
            return;
        }

        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        bestBeforeRun = highScore;
        RefreshUI();
    }

    private void Update()
    {
        if (!isScoring)
        {
            return;
        }

        int heightMeters = Mathf.FloorToInt(worldScroller.HeightMeters);
        int newHeightScore = heightMeters * worldScroller.Config.HeightPointsPerMeter;

        if (newHeightScore == heightScore)
        {
            return;
        }

        heightScore = newHeightScore;
        currentScore = heightScore + bonusScore;
        highScore = Mathf.Max(highScore, currentScore);
        RefreshUI();
    }

    public void AddPoints(int amount)
    {
        if (!isScoring || amount <= 0)
        {
            return;
        }

        bonusScore += amount;
        currentScore = heightScore + bonusScore;
        highScore = Mathf.Max(highScore, currentScore);
        RefreshUI();
    }

    public void StopScoring()
    {
        if (!isScoring) return;
        isScoring = false;
        if (worldScroller != null && worldScroller.Config != null)
            credits.Deposit(worldScroller.HeightMeters, worldScroller.Config.ShieldBreakCreditPenalty);
        SaveHighScore();
    }

    public void ResetScore()
    {
        credits = new _RunCredits();
        bestBeforeRun = highScore;
        heightScore = 0;
        bonusScore = 0;
        currentScore = 0;
        isScoring = true;
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (scoreText != null)
        {
            scoreText.text = currentScore.ToString();
            scoreText.color = HasNewHighScore ? (Color)RecordColor : normalScoreColor;
        }

        if (highScoreText != null)
        {
            highScoreText.text = bestBeforeRun.ToString();
        }
    }

    private void SaveHighScore()
    {
        if (practice) return;
        PlayerPrefs.SetInt(HighScoreKey, highScore);
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
        {
            SaveHighScore();
        }
    }

    private void OnApplicationQuit()
    {
        SaveHighScore();
    }
}
