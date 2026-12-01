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
    [SerializeField] private _HazardSpawner hazardSpawner;
    [SerializeField] private _PlayerDeathSequence playerDeathSequence;

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text finalScoreText;

    private bool isGameOver;
    private bool isCountdownActive;

    public bool IsGameOver => isGameOver;
    public bool IsCountdownActive => isCountdownActive;

    public void SetPlayerPaused(bool isPaused)
    {
        if (!isGameOver && player != null)
        {
            player.SetPaused(isPaused);
        }
    }

    public void SetCountdownActive(bool isActive)
    {
        if (isGameOver)
        {
            return;
        }

        isCountdownActive = isActive;
        SetPlayerPaused(isActive);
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

        if (playerDeathSequence == null && player != null)
        {
            playerDeathSequence = player.GetComponent<_PlayerDeathSequence>();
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
        _GameAudio.Instance?.PlayFall();
        isCountdownActive = false;
        Time.timeScale = 1f;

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

        if (hazardSpawner != null)
        {
            hazardSpawner.enabled = false;
        }

        FreezeWorldAndThreats();

        if (finalScoreText != null && scoreManager != null)
        {
            finalScoreText.text = $"SCORE: {scoreManager.CurrentScore}";
        }

        if (playerDeathSequence == null ||
            !playerDeathSequence.BeginDeathSequence(CompleteGameOver))
        {
            CompleteGameOver();
        }
    }

    private void CompleteGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        Time.timeScale = 0f;
    }

    private static void FreezeWorldAndThreats()
    {
        if (_WorldScroller.Instance != null)
        {
            _WorldScroller.Instance.enabled = false;
        }

        foreach (_EnemyPatrol enemy in FindObjectsByType<_EnemyPatrol>())
        {
            FreezeThreat(enemy);
        }

        foreach (_CrawlerEnemy crawler in FindObjectsByType<_CrawlerEnemy>())
        {
            FreezeThreat(crawler);
        }

        foreach (_UnstablePanel panel in FindObjectsByType<_UnstablePanel>())
        {
            FreezeThreat(panel);
        }
    }

    private static void FreezeThreat(Behaviour threat)
    {
        threat.enabled = false;

        Animator threatAnimator = threat.GetComponent<Animator>();
        if (threatAnimator != null)
        {
            threatAnimator.speed = 0f;
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Main");
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
