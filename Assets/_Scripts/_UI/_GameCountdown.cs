using System.Collections;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class _GameCountdown : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private _RunStartForeground openingForeground;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private _GameManager gameManager;
    [SerializeField] private _WorldScroller worldScroller;
    [SerializeField] private _EnemySpawner enemySpawner;
    [SerializeField] private _HazardSpawner hazardSpawner;
    [SerializeField] private _TutorialDirector tutorial;

    private const float IntroSeconds = 2f;
    public static bool PlayingIntroFootsteps { get; private set; }

    private void Awake()
    {
        FindMissingReferences();

        // Single admission point for Main, replay, and opening Game directly.
        // Pause/resume never starts a new run or replays the intro.
        if (_StoryLaunch.TrainingRequested)
        {
            _StoryLaunch.EnterGame();
            if (openingForeground) openingForeground.gameObject.SetActive(false);
            if (countdownText) countdownText.gameObject.SetActive(false);
            tutorial.Begin(gameManager, enemySpawner, hazardSpawner);
            enabled = false;
            return;
        }
        if (!_PlayerResources.TryStartRun())
        {
            enabled = false;
            SetGameplaySystemsEnabled(false);
            if (countdownText != null) countdownText.gameObject.SetActive(false);
            UnityEngine.SceneManagement.SceneManager.LoadScene("Main");
            return;
        }
        Time.timeScale = 0f;
        gameManager?.SetCountdownActive(true);
        SetGameplaySystemsEnabled(false);
        if (countdownText != null) countdownText.gameObject.SetActive(false);
    }

    private IEnumerator Start()
    {
        PlayingIntroFootsteps = true;
        yield return new WaitForSecondsRealtime(IntroSeconds);
        PlayingIntroFootsteps = false;
        if (gameManager != null && gameManager.IsGameOver) yield break;
        if (openingForeground != null) openingForeground.BeginScroll();
        gameManager?.SetCountdownActive(false);
        SetGameplaySystemsEnabled(true);
        Time.timeScale = 1f;
    }

    private void OnDestroy() => PlayingIntroFootsteps = false;

    private void FindMissingReferences()
    {
        if (gameManager == null)
        {
            gameManager = FindAnyObjectByType<_GameManager>();
        }

        if (worldScroller == null)
        {
            worldScroller = _WorldScroller.Instance;
        }

        if (enemySpawner == null)
        {
            enemySpawner = FindAnyObjectByType<_EnemySpawner>();
        }

        if (hazardSpawner == null)
        {
            hazardSpawner = FindAnyObjectByType<_HazardSpawner>();
        }
    }

    private void SetGameplaySystemsEnabled(bool shouldEnable)
    {
        if (worldScroller != null)
        {
            worldScroller.enabled = shouldEnable;
        }

        if (enemySpawner != null)
        {
            enemySpawner.enabled = shouldEnable;
        }

        if (hazardSpawner != null)
        {
            hazardSpawner.enabled = shouldEnable;
        }
    }
}
