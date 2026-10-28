using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class _PerfectFeedbackUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private _PerfectJumpSystem perfectJumpSystem;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Animation")]
    [SerializeField, Min(0.1f)] private float displayDuration = 0.75f;
    [SerializeField, Min(0f)] private float riseDistance = 45f;
    [SerializeField] private Color perfectColor = new(0.2f, 1f, 1f, 1f);

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Vector2 startPosition;
    private Coroutine feedbackRoutine;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = transform as RectTransform;

        if (feedbackText == null)
        {
            feedbackText = GetComponent<TMP_Text>();
        }

        if (perfectJumpSystem == null)
        {
            perfectJumpSystem = FindAnyObjectByType<_PerfectJumpSystem>();
        }

        if (perfectJumpSystem == null || feedbackText == null || rectTransform == null)
        {
            Debug.LogError("Perfect Feedback UI thieu Perfect Jump System, TMP Text hoac RectTransform.", this);
            enabled = false;
            return;
        }

        startPosition = rectTransform.anchoredPosition;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void OnEnable()
    {
        if (perfectJumpSystem != null)
        {
            perfectJumpSystem.PerfectConfirmed += ShowPerfect;
        }
    }

    private void OnDisable()
    {
        if (perfectJumpSystem != null)
        {
            perfectJumpSystem.PerfectConfirmed -= ShowPerfect;
        }

        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
            feedbackRoutine = null;
        }
    }

    private void ShowPerfect(int bonusPoints, int combo, float timing)
    {
        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
        }

        feedbackText.text = combo > 1
            ? $"PERFECT!  +{bonusPoints}\nCOMBO x{combo}"
            : $"PERFECT!  +{bonusPoints}";
        feedbackText.color = perfectColor;
        feedbackRoutine = StartCoroutine(AnimateFeedback());
    }

    private IEnumerator AnimateFeedback()
    {
        float elapsed = 0f;
        rectTransform.anchoredPosition = startPosition;
        rectTransform.localScale = Vector3.one * 0.75f;
        canvasGroup.alpha = 1f;

        while (elapsed < displayDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / displayDuration);

            rectTransform.anchoredPosition = startPosition + Vector2.up * (riseDistance * progress);
            rectTransform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1f, Mathf.Min(1f, progress * 4f));
            canvasGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, progress);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        rectTransform.anchoredPosition = startPosition;
        rectTransform.localScale = Vector3.one;
        feedbackRoutine = null;
    }
}
