using UnityEngine;
using UnityEngine.SceneManagement;

public class _MainMenuController : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private string optionsSceneName = "Options";

    private void Awake()
    {
        // Dam bao menu hoat dong neu quay lai tu mot scene dang Pause.
        Time.timeScale = 1f;
    }

    public void PlayGame()
    {
        LoadSceneIfAvailable(gameSceneName);
    }

    public void OpenOptions()
    {
        LoadSceneIfAvailable(optionsSceneName);
    }

    private void LoadSceneIfAvailable(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("Main Menu chua duoc dat ten Scene.", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning(
                $"Scene '{sceneName}' chua ton tai hoac chua duoc them vao Build Settings.",
                this);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
