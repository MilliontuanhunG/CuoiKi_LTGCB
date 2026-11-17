using UnityEngine;
using UnityEngine.SceneManagement;

public class _OptionsMenuController : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string mainMenuSceneName = "Main";

    private void Awake()
    {
        Time.timeScale = 1f;
    }

    public void BackToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogWarning(
                $"Scene '{mainMenuSceneName}' chua duoc them vao Build Settings.",
                this);
            return;
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }
}
