using TMPro;
using UnityEngine;

public class _ScoreManager : MonoBehaviour
{
    private const string HighScoreKey = "HighScore";

    [Header("References")]
    [SerializeField] private _WorldScroller worldScroller;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text highScoreText;

    private int heightScore;
    private int bonusScore;
    private int currentScore;
    private int highScore;
    private bool isScoring = true;

    public int CurrentScore => currentScore;
    public int HighScore => highScore;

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
        isScoring = false;
        SaveHighScore();
    }

    public void ResetScore()
    {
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
            scoreText.text = $"SCORE: {currentScore}";
        }

        if (highScoreText != null)
        {
            highScoreText.text = $"BEST: {highScore}";
        }
    }

    private void SaveHighScore()
    {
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
