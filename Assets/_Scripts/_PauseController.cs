using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class _PauseController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private _GameManager gameManager;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private string optionsSceneName = "Options";

    private bool isPaused;
    private bool isOptionsOpen;
    private GameObject hiddenCamera;
    private GameObject hiddenCanvas;
    private GameObject hiddenEventSystem;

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
        if (isOptionsOpen ||
            (gameManager != null &&
             (gameManager.IsGameOver || gameManager.IsCountdownActive)))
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
        if (!isPaused || isOptionsOpen || (gameManager != null && gameManager.IsGameOver))
        {
            return;
        }

        isPaused = false;
        gameManager?.SetPlayerPaused(false);

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        Time.timeScale = 1f;
    }

    public void OpenOptions()
    {
        if (!isPaused || isOptionsOpen)
        {
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(optionsSceneName))
        {
            Debug.LogWarning($"Scene '{optionsSceneName}' is not enabled in the build.", this);
            return;
        }

        isOptionsOpen = true;
        SceneManager.sceneUnloaded += OnOptionsSceneUnloaded;

        // Keep the run paused and loaded, but let Options own rendering and UI input.
        hiddenCamera = HideSourceObject(Camera.main);
        hiddenEventSystem = HideSourceObject(EventSystem.current);
        Canvas canvas = pausePanel != null ? pausePanel.GetComponentInParent<Canvas>() : null;
        hiddenCanvas = HideSourceObject(canvas != null ? canvas.rootCanvas : null);

        if (SceneManager.LoadSceneAsync(optionsSceneName, LoadSceneMode.Additive) == null)
        {
            RestorePauseScreen();
        }
    }

    private GameObject HideSourceObject(Component source)
    {
        if (source == null || source.gameObject.scene != gameObject.scene)
        {
            return null;
        }

        source.gameObject.SetActive(false);
        return source.gameObject;
    }

    private void OnOptionsSceneUnloaded(Scene scene)
    {
        if (scene.name == optionsSceneName)
        {
            RestorePauseScreen();
        }
    }

    private void RestorePauseScreen()
    {
        SceneManager.sceneUnloaded -= OnOptionsSceneUnloaded;

        if (hiddenCamera != null) hiddenCamera.SetActive(true);
        if (hiddenCanvas != null) hiddenCanvas.SetActive(true);
        if (hiddenEventSystem != null) hiddenEventSystem.SetActive(true);

        isOptionsOpen = false;
    }

    private void OnDestroy()
    {
        SceneManager.sceneUnloaded -= OnOptionsSceneUnloaded;
    }
}
