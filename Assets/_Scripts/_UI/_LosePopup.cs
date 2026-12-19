using FMODUnity;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class _LosePopup : MonoBehaviour
{
    [SerializeField] private TMP_Text goldTotal, heartTotal, goldAward;
    [SerializeField] private TMP_Text newHighScore;
    [SerializeField] private GameObject rewardRow;
    [SerializeField] private Button tryAgain;
    [Header("Audio")]
    [SerializeField] private EventReference highScoreEvent;
    [SerializeField] private EventReference receiveCoinEvent;
    private float nextHeartRefresh;

    public void Show(int beforeReward, int afterReward, bool hasNewHighScore)
    {
        gameObject.SetActive(true);
        rewardRow.SetActive(false);
        goldTotal.text = beforeReward.ToString();
        goldAward.text = "+" + Mathf.Max(0, afterReward - beforeReward);
        if (newHighScore != null) newHighScore.gameObject.SetActive(hasNewHighScore);
        if (hasNewHighScore) _GameAudio.Instance?.PlayOneShot(highScoreEvent);
        RefreshHearts();
        StartCoroutine(RevealReward(beforeReward, afterReward));
    }

    private IEnumerator RevealReward(int before, int after)
    {
        yield return new WaitForSecondsRealtime(0.18f);
        rewardRow.SetActive(true);
        if (after > before) _GameAudio.Instance?.PlayOneShot(receiveCoinEvent);
        yield return new WaitForSecondsRealtime(0.3f);
        const float duration = 0.55f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            double progress = t / duration;
            goldTotal.text = (before + (long)((after - (long)before) * progress)).ToString();
            yield return null;
        }
        goldTotal.text = after.ToString();
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextHeartRefresh) RefreshHearts();
    }

    private void RefreshHearts()
    {
        nextHeartRefresh = Time.unscaledTime + 0.25f;
        heartTotal.text = _PlayerResources.ReadHearts(out _).ToString();
        tryAgain.interactable = _PlayerResources.CanStartRun;
    }
}
