using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class _OptionsMenuController : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string mainMenuSceneName = "Main";

    [Header("Audio Settings")]
    [SerializeField] private Toggle soundToggle;
    [SerializeField] private Slider musicSlider;

    private bool isClosing;

    private void OnEnable()
    {
        _GameAudio audio = _GameAudio.Instance;
        if (audio == null) return;

        if (soundToggle != null)
        {
            soundToggle.SetIsOnWithoutNotify(audio.SoundEnabled);
            soundToggle.onValueChanged.AddListener(SetSound);
        }

        if (musicSlider == null) musicSlider = FindMusicSlider();

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(
                Mathf.Lerp(musicSlider.minValue, musicSlider.maxValue, audio.MusicVolume));
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
        }
    }

    private void OnDisable()
    {
        if (soundToggle != null) soundToggle.onValueChanged.RemoveListener(SetSound);
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(SetMusicVolume);
        if (_GameAudio.Instance != null) _GameAudio.Instance.SaveMusicVolume();
    }

    private Slider FindMusicSlider()
    {
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (Slider slider in root.GetComponentsInChildren<Slider>(true))
            {
                if (slider.gameObject.name == "MusicSlider") return slider;
            }
        }

        return null;
    }

    private void SetSound(bool enabled)
    {
        _GameAudio audio = _GameAudio.Instance;
        if (audio == null) return;

        audio.SetSoundEnabled(enabled);
    }

    private void SetMusicVolume(float value)
    {
        _GameAudio audio = _GameAudio.Instance;
        if (audio == null) return;

        audio.SetMusicVolume(Mathf.InverseLerp(musicSlider.minValue, musicSlider.maxValue, value));
    }

    public void Back()
    {
        if (isClosing)
        {
            return;
        }

        Scene optionsScene = gameObject.scene;
        if (optionsScene != SceneManager.GetActiveScene())
        {
            // Game stays the active scene when it opens Options additively.
            isClosing = SceneManager.UnloadSceneAsync(optionsScene) != null;
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogWarning(
                $"Scene '{mainMenuSceneName}' chua duoc them vao Build Settings.",
                this);
            return;
        }

        isClosing = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
