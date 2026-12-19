using UnityEngine;
using UnityEngine.SceneManagement;

// This small first scene lets returning players enter Main without loading the comic textures.
public sealed class _StoryLaunch : MonoBehaviour
{
    private const string ProgressKey = "NeonAscent.Story.v1.NextPanel";
    internal const int PanelCount = 6;
    internal const string HomeScene = "Main";
    private const string TutorialKey = "NeonAscent.Tutorial.v1.Completed";
    internal static bool NeedsTraining => Progress == PanelCount && PlayerPrefs.GetInt(TutorialKey) != 1;
    internal static bool TrainingRequested { get; private set; }
    internal static bool ShowHomeGuide { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => TrainingRequested = ShowHomeGuide = false;

    internal static void AfterStory()
    {
        TrainingRequested = NeedsTraining;
        SceneManager.LoadSceneAsync(TrainingRequested ? "Game" : HomeScene);
    }

    internal static void FinishTraining()
    {
        PlayerPrefs.SetInt(TutorialKey, 1);
        PlayerPrefs.Save();
        ShowHomeGuide = true;
    }

    internal static void EnterGame() => TrainingRequested = false;
    internal static void DismissGuide() => ShowHomeGuide = false;

    // 0..5 is the page to resume; 6 means the player pressed Exit on the last page.
    internal static int Progress => Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey, 0), 0, PanelCount);

    internal static void SaveProgress(int nextPanel)
    {
        PlayerPrefs.SetInt(ProgressKey, nextPanel);
        PlayerPrefs.Save();
    }

    private void Start()
    {
        if (Progress < PanelCount) SceneManager.LoadSceneAsync("Storyboard");
        else AfterStory();
    }
}
