using System;
using UnityEngine;

[RequireComponent(typeof(_PlayerWallJump))]
public class _PerfectJumpSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private _PlayerWallJump playerMovement;

    [Header("Runtime State (Read Only While Playing)")]
    [SerializeField] private int perfectCombo;
    [SerializeField] private float candidateTimeToImpact;

    private _CrawlerEnemy pendingCrawler;
    private bool hasPendingPerfect;
    private bool missedPerfectOpportunity;

    public event Action<int, int, float> PerfectConfirmed;

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = GetComponent<_PlayerWallJump>();
        }

        if (playerMovement == null || playerMovement.Config == null)
        {
            Debug.LogError("Perfect Jump System thieu Player Movement hoac Gameplay Config.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (playerMovement == null)
        {
            return;
        }

        playerMovement.JumpStarted += EvaluateJump;
        playerMovement.JumpCompleted += ConfirmSuccessfulDodge;
    }

    private void OnDisable()
    {
        if (playerMovement == null)
        {
            return;
        }

        playerMovement.JumpStarted -= EvaluateJump;
        playerMovement.JumpCompleted -= ConfirmSuccessfulDodge;
    }

    private void EvaluateJump()
    {
        pendingCrawler = null;
        hasPendingPerfect = false;
        missedPerfectOpportunity = false;
        candidateTimeToImpact = float.MaxValue;
        bool hasApproachingCrawler = false;

        _CrawlerEnemy[] crawlers = FindObjectsByType<_CrawlerEnemy>();
        foreach (_CrawlerEnemy crawler in crawlers)
        {
            if (!crawler.TryGetTimeToImpact(playerMovement, out float timeToImpact))
            {
                continue;
            }

            hasApproachingCrawler = true;

            if (timeToImpact <= playerMovement.Config.PerfectJumpWindow &&
                timeToImpact < candidateTimeToImpact)
            {
                pendingCrawler = crawler;
                candidateTimeToImpact = timeToImpact;
            }
        }

        if (pendingCrawler == null)
        {
            missedPerfectOpportunity = hasApproachingCrawler;
            candidateTimeToImpact = 0f;
            return;
        }

        hasPendingPerfect = pendingCrawler.TryClaimPerfect();
        if (!hasPendingPerfect)
        {
            pendingCrawler = null;
            missedPerfectOpportunity = true;
            candidateTimeToImpact = 0f;
            return;
        }

    }

    private void ConfirmSuccessfulDodge()
    {
        if (!hasPendingPerfect)
        {
            pendingCrawler = null;

            if (missedPerfectOpportunity)
            {
                perfectCombo = 0;
            }

            missedPerfectOpportunity = false;
            return;
        }

        perfectCombo++;
        int bonusPoints = perfectCombo switch
        {
            1 => 100,
            2 => 150,
            _ => 200
        };

        if (_GameManager.Instance != null && !_GameManager.Instance.IsGameOver)
        {
            _GameManager.Instance.AddBonusPoints(bonusPoints);
            Debug.Log(
                $"PERFECT! +{bonusPoints} | Combo {perfectCombo} | Timing {candidateTimeToImpact:F3}s",
                this);
            PerfectConfirmed?.Invoke(bonusPoints, perfectCombo, candidateTimeToImpact);
        }

        pendingCrawler = null;
        hasPendingPerfect = false;
        missedPerfectOpportunity = false;
        candidateTimeToImpact = 0f;
    }
}
