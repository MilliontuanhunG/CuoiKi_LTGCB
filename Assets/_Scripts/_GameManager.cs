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
    [SerializeField] private _LosePopup losePopup;

    private bool isGameOver;
    private bool isCountdownActive;
    private bool leavingScene;
    private int goldBeforeReward;

    public bool IsGameOver => isGameOver;
    public bool IsCountdownActive => isCountdownActive;
    internal _TutorialDirector Training { get; private set; }

    internal void StartTraining(_TutorialDirector tutorial)
    {
        Training = tutorial;
        scoreManager.BeginPractice();
    }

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

    // Applies even when starting the app (or Play Mode) in a menu scene.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureFrameRate()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    private void Awake()
    {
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

    public void EnemyDefeated(int bonusPoints, _SpawnPatternSet.Threat kind, Sprite icon)
    {
        if (isGameOver || player.IsBoosting || scoreManager == null) return;
        if (Training) Training.OnDefeat(kind);
        if (kind == _SpawnPatternSet.Threat.Crawler || kind == _SpawnPatternSet.Threat.Sentinel)
            scoreManager.RecordPerfect();
        scoreManager.RecordSwordKill();
        scoreManager.AddPoints(bonusPoints);
        if (player.Boost) player.Boost.RecordKill(kind, icon);
    }

    public void ShieldBroken()
    {
        if (!isGameOver && scoreManager != null) scoreManager.RecordShieldBreak();
    }

    public void TriggerGameOver()
    {
        // A flying threat has no wall of its own: use the side occupied at impact.
        bool left = player == null || player.Config == null || player.transform.position.x <
            (player.Config.LeftWallAnchorX + player.Config.RightWallAnchorX) * 0.5f;
        TriggerGameOverAtWall(left);
    }

    public void TriggerGameOverAtWall(bool impactOnLeft)
    {
        if (Training)
        {
            Training.OnMiss();
            return;
        }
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

        goldBeforeReward = _PlayerResources.Gold;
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
            !playerDeathSequence.BeginDeathSequence(CompleteGameOver, impactOnLeft))
        {
            CompleteGameOver();
        }
    }

    private void CompleteGameOver()
    {
        Time.timeScale = 0f;
        if (losePopup != null) losePopup.Show(goldBeforeReward, _PlayerResources.Gold,
            scoreManager != null && scoreManager.HasNewHighScore);
        else if (gameOverPanel != null) gameOverPanel.SetActive(true);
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
        if (Training && !leavingScene)
        {
            leavingScene = true;
            Time.timeScale = 1f;
            _StoryLaunch.AfterStory();
            return;
        }
        if (leavingScene || !_PlayerResources.CanStartRun) return;
        leavingScene = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    public void ReturnToMainMenu()
    {
        if (leavingScene) return;
        leavingScene = true;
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
