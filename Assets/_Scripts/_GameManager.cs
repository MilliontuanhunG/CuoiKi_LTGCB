using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class _GameManager : MonoBehaviour
{
    public static _GameManager Instance { get; private set; }

    [Header("Gameplay")]
    [SerializeField] private _PlayerWallJump player;
    [SerializeField] private _ScoreManager scoreManager;
    [SerializeField] private _EnemySpawner enemySpawner;

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text finalScoreText;

    private bool isGameOver;

    public bool IsGameOver => isGameOver;

    public void SetPlayerPaused(bool isPaused)
    {
        if (!isGameOver && player != null)
        {
            player.SetPaused(isPaused);
        }
    }

    private void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    public void EnemyDefeated(int bonusPoints)
    {
        AddBonusPoints(bonusPoints);
    }

    public void AddBonusPoints(int bonusPoints)
    {
        if (!isGameOver && scoreManager != null)
        {
            scoreManager.AddPoints(bonusPoints);
        }
    }

    public void TriggerGameOver()
    {
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;

        if (player != null)
        {
            player.Die();
        }

        if (scoreManager != null)
        {
            scoreManager.StopScoring();
        }

        if (enemySpawner != null)
        {
            enemySpawner.enabled = false;
        }

        if (finalScoreText != null && scoreManager != null)
        {
            finalScoreText.text = $"SCORE: {scoreManager.CurrentScore}";
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
