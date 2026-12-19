using System.Collections;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using STOP_MODE = FMOD.Studio.STOP_MODE;

public sealed class _GameAudio : MonoBehaviour
{
    private const string MusicVolumeKey = "Audio.MusicVolume";
    private const string LegacyMusicKey = "Audio.MusicEnabled";
    private const string LegacySoundKey = "Audio.SoundEnabled";
    private const string SfxVolumeKey = "Audio.SfxVolume";
    private const string MasterKey = "Audio.MasterEnabled";
    private const string MainMusicEvent = "event:/Background_Main_Music";
    private const string GameMusicEvent = "event:/Background_Gameplay_Music";
    private const string RunIntensityParameter = "RunIntensity";
    private const float MaxGameplayMusicRate = 1.15f;
    private const float FadeOutSeconds = 0.15f;
    private const float FadeInSeconds = 0.20f;
    private const string ButtonOnEvent = "event:/button_ON";
    private const string ButtonOffEvent = "event:/button_OFF";
    private const string FootstepsEvent = "event:/Ninja_Run";
    private Bus masterBus;
    private Bus musicBus;
    private Bus soundBus;
    private bool busesReady;
    private readonly List<EventInstance> activeOneShots = new();
    private EventInstance music;
    private Coroutine musicTransition;
    private float musicVolume;
    private bool isGameMusic;
    private bool wantsGameMusic;
    private bool intensityUnavailable;
    private float lastIntensity = -1f;
    private EventInstance soundOffFeedback;
    private float soundOffDeadline;
    private _PlayerWallJump activePlayer;
    private EventInstance footsteps;
    private bool footstepsPlaying;
    private bool footstepsUnavailable;

    public static _GameAudio Instance { get; private set; }
    public float MusicVolume { get; private set; }
    public float SfxVolume { get; private set; }
    public bool SoundEnabled { get; private set; }
    public event System.Action<bool> MasterChanged;
    private bool volumesDirty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (Instance == null)
        {
            new GameObject("GameAudio").AddComponent<_GameAudio>();
        }
    }

    private void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);
        float legacyVolume = PlayerPrefs.GetInt(LegacyMusicKey, 1) != 0 ? 1f : 0f;
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, legacyVolume));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey,
            PlayerPrefs.GetInt(LegacySoundKey, 1) != 0 ? 1f : 0f));
        SoundEnabled = PlayerPrefs.GetInt(MasterKey, 1) != 0;
        SceneManager.sceneLoaded += BindSceneAudio;
    }

    private void Start()
    {
        if (!EnsureBuses()) return;

        if (!music.isValid() && musicTransition == null)
        {
            wantsGameMusic = SceneManager.GetActiveScene().name == "Game";
            StartMusic(wantsGameMusic, 1f);
        }
    }

    private bool EnsureBuses()
    {
        if (busesReady && soundBus.isValid() && musicBus.isValid()) return true;

        try
        {
            masterBus = RuntimeManager.GetBus("bus:/");
            musicBus = RuntimeManager.GetBus("bus:/BG");
            soundBus = RuntimeManager.GetBus("bus:/SoundFX");
            musicBus.setVolume(MusicVolume);
            musicBus.setMute(!SoundEnabled);
            soundBus.setVolume(SfxVolume);
            bool muteSfx = !SoundEnabled && !soundOffFeedback.isValid();
            soundBus.setMute(muteSfx);
            if (masterBus.isValid()) masterBus.setMute(muteSfx);
            busesReady = true;
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"FMOD audio setup failed. Check the built banks: {exception.Message}", this);
            return false;
        }
    }

    private void BindSceneAudio(Scene scene, LoadSceneMode mode)
    {
        if (musicBus.isValid() && mode == LoadSceneMode.Single &&
            (scene.name == "Main" || scene.name == "Game"))
        {
            bool toGame = scene.name == "Game";
            // Main and standalone Options share the same music session.
            // A new Game load still starts a fresh gameplay track.
            if (toGame || wantsGameMusic || !music.isValid())
            {
                wantsGameMusic = toGame;
                if (musicTransition != null) StopCoroutine(musicTransition);
                musicTransition = StartCoroutine(TransitionMusic(toGame));
            }
        }

        // Bind only the newly loaded scene, including inactive Pause/Game Over buttons.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (!button.TryGetComponent<_MasterSoundButton>(out _))
                    button.onClick.AddListener(PlayButton);
            }

            foreach (_PlayerWallJump player in root.GetComponentsInChildren<_PlayerWallJump>(true))
            {
                activePlayer = player;
                player.JumpStarted += PlayJump;
            }

            foreach (_PerfectJumpSystem perfectJump in root.GetComponentsInChildren<_PerfectJumpSystem>(true))
            {
                perfectJump.PerfectConfirmed += PlayPerfectDodge;
            }
        }
    }

    public void SetMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        if (volume == MusicVolume) return;

        MusicVolume = volume;
        if (EnsureBuses() && musicBus.isValid()) musicBus.setVolume(volume);
        PlayerPrefs.SetFloat(MusicVolumeKey, volume);
        volumesDirty = true;
    }

    public void SetSfxVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        if (volume == SfxVolume) return;
        SfxVolume = volume;
        if (EnsureBuses() && soundBus.isValid()) soundBus.setVolume(volume);
        PlayerPrefs.SetFloat(SfxVolumeKey, volume);
        volumesDirty = true;
    }

    public void SaveVolumes()
    {
        if (!volumesDirty) return;

        PlayerPrefs.Save();
        volumesDirty = false;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveVolumes();
    }

    public void SetSoundEnabled(bool enabled)
    {
        if (SoundEnabled == enabled) return;

        ReleaseSoundOffFeedback();
        SoundEnabled = enabled;
        if (!enabled)
        {
            StopFootsteps();
            StopActiveOneShots();
        }
        SaveSetting(MasterKey, enabled);
        EnsureBuses();
        if (musicBus.isValid()) musicBus.setMute(!enabled);
        MasterChanged?.Invoke(enabled);
        if (!soundBus.isValid()) return;

        if (enabled)
        {
            if (masterBus.isValid()) masterBus.setMute(false);
            soundBus.setMute(false);
            PlayToggle(true);
            return;
        }

        // Block new SFX now, but let the off confirmation finish before muting its bus.
        if (SfxVolume > 0f)
        {
            try
            {
                soundOffFeedback = RuntimeManager.CreateInstance(ButtonOffEvent);
                if (soundOffFeedback.start() == FMOD.RESULT.OK)
                {
                    soundOffDeadline = Time.unscaledTime + 3f;
                    return;
                }
            }
            catch (EventNotFoundException)
            {
                Debug.LogWarning($"FMOD event not found: {ButtonOffEvent}", this);
            }
        }

        ReleaseSoundOffFeedback();
        soundBus.setMute(true);
        if (masterBus.isValid()) masterBus.setMute(true);
    }

    private void Update()
    {
        UpdateRunIntensity();
        UpdateFootsteps();
        if (!soundOffFeedback.isValid()) return;
        if (Time.unscaledTime < soundOffDeadline &&
            soundOffFeedback.getPlaybackState(out PLAYBACK_STATE state) == FMOD.RESULT.OK &&
            state != PLAYBACK_STATE.STOPPED)
        {
            return;
        }

        ReleaseSoundOffFeedback();
        if (soundBus.isValid()) soundBus.setMute(!SoundEnabled);
        if (masterBus.isValid()) masterBus.setMute(!SoundEnabled);
    }

    private IEnumerator TransitionMusic(bool toGame)
    {
        // Pause uses timeScale = 0; the music transition must still progress.
        if (music.isValid())
        {
            yield return FadeMusic(0f, FadeOutSeconds);
            ReleaseMusic();
        }

        if (StartMusic(toGame, 0f))
        {
            yield return FadeMusic(1f, FadeInSeconds);
        }

        musicTransition = null;
    }

    private IEnumerator FadeMusic(float target, float duration)
    {
        float from = musicVolume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            musicVolume = Mathf.Lerp(from, target, elapsed / duration);
            music.setVolume(musicVolume);
        }
    }

    private bool StartMusic(bool forGame, float volume)
    {
        string eventPath = forGame ? GameMusicEvent : MainMusicEvent;
        try
        {
            music = RuntimeManager.CreateInstance(eventPath);
        }
        catch (EventNotFoundException)
        {
            Debug.LogWarning($"FMOD event not found: {eventPath}. Check the built banks.", this);
            return false;
        }

        isGameMusic = forGame;
        intensityUnavailable = false;
        lastIntensity = -1f;
        musicVolume = volume;
        music.setVolume(volume);
        FMOD.RESULT result = music.start();
        if (result == FMOD.RESULT.OK) return true;

        Debug.LogWarning($"FMOD could not start {eventPath}: {result}", this);
        ReleaseMusic();
        return false;
    }

    private void UpdateRunIntensity()
    {
        if (!isGameMusic || !music.isValid()) return;
        _WorldScroller world = _WorldScroller.Instance;
        if (world == null || world.Config == null) return;

        float intensity = Mathf.InverseLerp(
            world.Config.StartingScrollSpeed,
            world.Config.MaximumScrollSpeed,
            world.CurrentSpeed);
        if (Mathf.Abs(intensity - lastIntensity) < 0.002f && intensity < 1f) return;
        if (intensity == lastIntensity) return;

        lastIntensity = intensity;
        music.setPitch(Mathf.Lerp(1f, MaxGameplayMusicRate, intensity));

        if (!intensityUnavailable)
        {
            FMOD.RESULT result = music.setParameterByName(RunIntensityParameter, intensity);
            if (result != FMOD.RESULT.OK)
            {
                intensityUnavailable = true;
                Debug.LogWarning(
                    $"FMOD {GameMusicEvent}/{RunIntensityParameter}: {result}. Check the parameter and rebuild the bank.",
                    this);
            }
        }
    }

    private void ReleaseMusic()
    {
        if (!music.isValid()) return;
        music.stop(STOP_MODE.IMMEDIATE);
        music.release();
        music = default;
    }

    private void ReleaseSoundOffFeedback()
    {
        if (!soundOffFeedback.isValid()) return;
        soundOffFeedback.stop(STOP_MODE.IMMEDIATE);
        soundOffFeedback.release();
        soundOffFeedback = default;
    }

    public void PlayButton() => PlaySound(ButtonOnEvent);

    public void PlayToggle(bool enabled) => PlaySound(enabled ? ButtonOnEvent : ButtonOffEvent);

    private void PlayJump()
    {
        StopFootsteps();
        PlaySound("event:/Ninja_Jump");
    }

    public void PlayOneShot(EventReference eventReference)
    {
        if (eventReference.IsNull || !SoundEnabled || !EnsureBuses() || !soundBus.isValid()) return;

        try
        {
            StartTrackedOneShot(RuntimeManager.CreateInstance(eventReference));
        }
        catch (EventNotFoundException)
        {
            Debug.LogWarning($"FMOD event not found: {eventReference}", this);
        }
    }



    private void PlayPerfectDodge(int bonusPoints, int combo, float timing) =>
        PlaySound("event:/dodgeSFX");

    public void PlayFall()
    {
        StopFootsteps();
        PlaySound("event:/fall");
    }

    private void UpdateFootsteps()
    {
        _GameManager game = _GameManager.Instance;
        // The opening overlay hides a stationary ninja; play the same loop
        // during the hold so the transition to wall running does not restart it.
        bool shouldPlay = SoundEnabled && soundBus.isValid() && game != null &&
            !game.IsGameOver && activePlayer != null && activePlayer.isActiveAndEnabled &&
            (_GameCountdown.PlayingIntroFootsteps || (Time.timeScale > 0f && !game.IsCountdownActive &&
                activePlayer.CurrentState == _PlayerWallJump.MovementState.WallRunning));

        if (!shouldPlay)
        {
            StopFootsteps();
            return;
        }

        if (footstepsPlaying || footstepsUnavailable) return;

        try
        {
            if (!footsteps.isValid()) footsteps = RuntimeManager.CreateInstance(FootstepsEvent);
            FMOD.RESULT result = footsteps.start();
            footstepsPlaying = result == FMOD.RESULT.OK;
            if (footstepsPlaying) return;

            Debug.LogWarning($"FMOD could not start {FootstepsEvent}: {result}", this);
        }
        catch (EventNotFoundException)
        {
            Debug.LogWarning($"FMOD event not found: {FootstepsEvent}", this);
        }

        footstepsUnavailable = true;
    }

    private void StopFootsteps()
    {
        if (!footstepsPlaying) return;

        if (footsteps.isValid()) footsteps.stop(STOP_MODE.IMMEDIATE);
        footstepsPlaying = false;
    }

    private void PlaySound(string eventPath)
    {
        if (!SoundEnabled || !EnsureBuses() || !soundBus.isValid()) return;

        try
        {
            StartTrackedOneShot(RuntimeManager.CreateInstance(eventPath));
        }
        catch (EventNotFoundException)
        {
            Debug.LogWarning($"FMOD event not found: {eventPath}", this);
        }
    }

    private void StartTrackedOneShot(EventInstance instance)
    {
        if (!instance.isValid()) return;

        for (int i = activeOneShots.Count - 1; i >= 0; i--)
        {
            EventInstance existing = activeOneShots[i];
            if (!existing.isValid() ||
                existing.getPlaybackState(out PLAYBACK_STATE state) != FMOD.RESULT.OK ||
                state == PLAYBACK_STATE.STOPPED)
            {
                activeOneShots.RemoveAt(i);
            }
        }

        if (instance.start() == FMOD.RESULT.OK)
        {
            activeOneShots.Add(instance);
        }
        instance.release();
    }

    private void StopActiveOneShots()
    {
        for (int i = 0; i < activeOneShots.Count; i++)
        {
            EventInstance instance = activeOneShots[i];
            if (instance.isValid())
            {
                instance.stop(STOP_MODE.IMMEDIATE);
            }
        }
        activeOneShots.Clear();
    }

    private static void SaveSetting(string key, bool enabled)
    {
        PlayerPrefs.SetInt(key, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= BindSceneAudio;
        ReleaseSoundOffFeedback();
        StopActiveOneShots();
        StopFootsteps();
        if (footsteps.isValid()) footsteps.release();
        ReleaseMusic();

        if (Instance == this) Instance = null;
    }
}
