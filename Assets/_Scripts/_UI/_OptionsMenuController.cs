using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class _OptionsMenuController : MonoBehaviour
{
    [SerializeField] private string mainMenuSceneName = "Main";
    [SerializeField] private Slider musicSlider, sfxSlider;
    private _GameAudio audioSettings;
    private bool isClosing;

    private void OnEnable()
    {
        audioSettings = _GameAudio.Instance;
        if (!audioSettings) return;
        musicSlider.SetValueWithoutNotify(audioSettings.MusicVolume);
        sfxSlider.SetValueWithoutNotify(audioSettings.SfxVolume);
        musicSlider.onValueChanged.AddListener(audioSettings.SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(audioSettings.SetSfxVolume);
    }

    private void OnDisable()
    {
        if (!audioSettings) return;
        musicSlider.onValueChanged.RemoveListener(audioSettings.SetMusicVolume);
        sfxSlider.onValueChanged.RemoveListener(audioSettings.SetSfxVolume);
        audioSettings.SaveVolumes();
    }

    public void Back()
    {
        if (isClosing || !Application.CanStreamedLevelBeLoaded(mainMenuSceneName)) return;
        isClosing = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
