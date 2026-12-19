using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class _StoreController : MonoBehaviour
{
    [SerializeField] private TMP_Text heartCount, goldCount, clock;
    [SerializeField] private _RefillArrow arrow;
    [Header("Audio")]
    [SerializeField] private EventReference receiveCoinEvent;
    private long lastSecond;
    private bool leaving;

    private void OnEnable() => Refresh();
    private void Update()
    {
        if (System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() != lastSecond) Refresh();
    }

    private void Refresh()
    {
        lastSecond = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        int hearts = _PlayerResources.ReadHearts(out int remaining);
        heartCount.SetText(hearts.ToString());
        goldCount.SetText(_PlayerResources.Gold.ToString());
        clock.gameObject.SetActive(remaining > 0);
        arrow.gameObject.SetActive(remaining > 0);
        if (remaining <= 0) return;
        clock.SetText($"{remaining / 60:00}:{remaining % 60:00}");
        var tint = !Application.isEditor && Application.platform == RuntimePlatform.Android && hearts <= 0
            ? new Color32(239, 32, 40, 255) : new Color32(255, 255, 255, 128);
        clock.color = arrow.color = tint;
        var digitRect = heartCount.rectTransform;
        float right = digitRect.anchoredPosition.x + digitRect.rect.width - heartCount.preferredWidth;
        var a = arrow.rectTransform;
        a.anchoredPosition = new Vector2(right - 8 - a.rect.width, a.anchoredPosition.y);
        var c = clock.rectTransform;
        c.anchoredPosition = new Vector2(a.anchoredPosition.x - 3 - c.rect.width, c.anchoredPosition.y);
    }

    public void ClaimAstronautPack()
    {
        if (leaving) return;
        int goldBefore = _PlayerResources.Gold;
        _PlayerResources.GrantAstronautPack();
        if (_PlayerResources.Gold > goldBefore)
            _GameAudio.Instance?.PlayOneShot(receiveCoinEvent);
        Refresh();
    }

    public void ReturnToMain()
    {
        if (leaving) return;
        leaving = true;
        SceneManager.LoadScene("Main");
    }
}
