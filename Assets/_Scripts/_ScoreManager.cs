using TMPro;
using UnityEngine;

public class _ScoreManager : MonoBehaviour
{
    private const string HighScoreKey = "HighScore";

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text highScoreText;

    [Header("Scoring")]
    [SerializeField] private float pointsPerWorldUnit = 10f;

    private float startingHeight;
    private float highestHeight;
    private int heightScore;
    private int bonusScore;
    private int currentScore;
    private int highScore;
    private bool isScoring = true;

    public int CurrentScore => currentScore;
    public int HighScore => highScore;

    private void Start()
    {
        if (player == null)
        {
            Debug.LogError("Score Manager chưa được gán Player.", this);
            enabled = false;
            return;
        }

        startingHeight = player.position.y;
        highestHeight = startingHeight;
        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        RefreshUI();
    }

    private void Update()
    {
        if (!isScoring)
        {
            return;
        }

        highestHeight = Mathf.Max(highestHeight, player.position.y);
        int newHeightScore = Mathf.FloorToInt((highestHeight - startingHeight) * pointsPerWorldUnit);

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
        startingHeight = player.position.y;
        highestHeight = startingHeight;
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
