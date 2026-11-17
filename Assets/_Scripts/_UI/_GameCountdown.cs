using System.Collections;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class _GameCountdown : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private _GameManager gameManager;
    [SerializeField] private _WorldScroller worldScroller;
    [SerializeField] private _EnemySpawner enemySpawner;
    [SerializeField] private _HazardSpawner hazardSpawner;

    [Header("Timing")]
    [SerializeField, Min(1)] private int countdownSeconds = 3;
    [SerializeField, Min(0f)] private float goDisplayDuration = 0.6f;

    private bool hasFinished;

    private void Awake()
    {
        FindMissingReferences();

        Time.timeScale = 0f;
        gameManager?.SetCountdownActive(true);
        SetGameplaySystemsEnabled(false);

        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true);
        }
    }

    private void Start()
    {
        if (countdownText == null || gameManager == null || worldScroller == null)
        {
            Debug.LogError(
                "Game Countdown thieu Countdown Text, Game Manager hoac World Scroller.",
                this);
            FinishCountdown();
            enabled = false;
            return;
        }

        StartCoroutine(RunCountdown());
    }

    private IEnumerator RunCountdown()
    {
        for (int number = countdownSeconds; number > 0; number--)
        {
            countdownText.text = number.ToString();
            yield return new WaitForSecondsRealtime(1f);
        }

        countdownText.text = "GO!";
        yield return new WaitForSecondsRealtime(goDisplayDuration);
        FinishCountdown();
    }

    private void FinishCountdown()
    {
        if (hasFinished)
        {
            return;
        }

        hasFinished = true;
        gameManager?.SetCountdownActive(false);
        SetGameplaySystemsEnabled(true);
        Time.timeScale = 1f;

        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(false);
        }
    }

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

    private void OnValidate()
    {
        countdownSeconds = Mathf.Max(1, countdownSeconds);
        goDisplayDuration = Mathf.Max(0f, goDisplayDuration);
    }
}
