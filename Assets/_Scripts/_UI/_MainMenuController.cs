using UnityEngine;
using UnityEngine.SceneManagement;

public class _MainMenuController : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private string optionsSceneName = "Options";
    [SerializeField] private TMPro.TMP_Text coinCount;
    [SerializeField] private TMPro.TMP_Text heartCount, refillClock;
    [SerializeField] private GameObject refillArrow;
    [SerializeField] private UnityEngine.UI.Button playButton;
    [SerializeField] private TMPro.TMP_Text playLabel;
    [SerializeField] private _TutorialCard homeGuide;
    private _RefillArrow arrowGraphic;
    private Color normalClockColor, normalArrowColor;
    private static readonly Color32 EmptyHeartColor = new Color32(239, 32, 40, 255);
    private long lastSecond;
    private bool loading;

    private void OnEnable()
    {
        RefreshResources();
    }

    private void Start()
    {
        if (homeGuide && _StoryLaunch.ShowHomeGuide)
        {
            _StoryLaunch.DismissGuide();
            homeGuide.ShowMenuHelp();
        }
    }

    private void Update()
    {
        if (lastSecond != System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()) RefreshResources();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused && isActiveAndEnabled) RefreshResources();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused && isActiveAndEnabled) RefreshResources();
    }

    private void RefreshResources()
    {
        lastSecond = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        int hearts = _PlayerResources.ReadHearts(out int remaining);
        if (coinCount) coinCount.text = _PlayerResources.Gold.ToString();
        if (heartCount) heartCount.text = hearts.ToString();
        if (refillClock)
        {
            refillClock.gameObject.SetActive(remaining > 0);
            if (remaining > 0) refillClock.text = $"{remaining / 60:00}:{remaining % 60:00}";
        }
        if (refillArrow) refillArrow.SetActive(remaining > 0);
        ShowHeartAvailability(hearts, !Application.isEditor && Application.platform == RuntimePlatform.Android);
        if (remaining > 0 && heartCount && refillArrow && refillClock)
        {
            // Right-aligned digits stay next to the heart. The timer follows the first digit.
            var hr = heartCount.rectTransform;
            float digitsLeft = hr.anchoredPosition.x + hr.rect.width - heartCount.preferredWidth;
            var arrow = (RectTransform)refillArrow.transform;
            float arrowX = digitsLeft - 8f - arrow.rect.width;
            arrow.anchoredPosition = new Vector2(arrowX, arrow.anchoredPosition.y);
            var clock = refillClock.rectTransform;
            clock.anchoredPosition = new Vector2(arrowX - 3f - clock.rect.width, clock.anchoredPosition.y);
        }
        if (playButton) playButton.interactable = !loading && (_StoryLaunch.NeedsTraining || _PlayerResources.CanStartRun);
    }

    private void Awake()
    {
        if (refillArrow) arrowGraphic = refillArrow.GetComponent<_RefillArrow>();
        if (arrowGraphic) normalArrowColor = arrowGraphic.color;
        if (refillClock) normalClockColor = refillClock.color;
        // Dam bao menu hoat dong neu quay lai tu mot scene dang Pause.
        Time.timeScale = 1f;
    }

    private void ShowHeartAvailability(int hearts, bool androidPlayer)
    {
        bool wait = androidPlayer && hearts <= 0 && !_StoryLaunch.NeedsTraining;
        if (playLabel) playLabel.text = wait ? "WAIT" : "PLAY";
        if (refillClock) refillClock.color = wait ? (Color)EmptyHeartColor : normalClockColor;
        if (arrowGraphic) arrowGraphic.color = wait ? (Color)EmptyHeartColor : normalArrowColor;
    }

    public void PlayGame()
    {
        if (!loading && _StoryLaunch.NeedsTraining)
        {
            loading = true;
            _StoryLaunch.AfterStory();
            return;
        }
        if (!_PlayerResources.CanStartRun) { RefreshResources(); return; }
        LoadSceneIfAvailable(gameSceneName);
    }

    public void OpenOptions()
    {
        LoadSceneIfAvailable(optionsSceneName);
    }

    public void OpenStore() => LoadSceneIfAvailable("Store");
    public void OpenLogin() => LoadSceneIfAvailable("Login");

    private void LoadSceneIfAvailable(string sceneName)
    {
        if (loading) return;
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

        loading = true;
        SceneManager.LoadScene(sceneName);
    }
}
