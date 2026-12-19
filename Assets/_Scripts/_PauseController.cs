using UnityEngine;
using UnityEngine.InputSystem;

public class _PauseController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private _GameManager gameManager;
    [SerializeField] private GameObject pausePanel;

    private bool isPaused;

    public bool IsPaused => isPaused;

    private void Awake()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        if (gameManager != null && (gameManager.IsGameOver || gameManager.IsCountdownActive))
        {
            return;
        }

        if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isPaused ||
            (gameManager != null &&
             (gameManager.IsGameOver || gameManager.IsCountdownActive)))
        {
            return;
        }

        isPaused = true;
        gameManager?.SetPlayerPaused(true);

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }

        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        if (!isPaused || (gameManager != null && gameManager.IsGameOver))
        {
            return;
        }

        isPaused = false;
        gameManager?.SetPlayerPaused(false);

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        var world = _WorldScroller.Instance;
        if (gameManager && gameManager.Training && gameManager.Training.AwaitingTap)
            Time.timeScale = 0f;
        else
            Time.timeScale = world != null && world.isActiveAndEnabled ? world.GameplayRate : 1f;
    }
}
