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

    public event Action<int, int, float> PerfectConfirmed;
    internal bool PracticeWindow { get; set; }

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
    }

    private void OnDisable()
    {
        if (playerMovement == null)
        {
            return;
        }

        playerMovement.JumpStarted -= EvaluateJump;
    }

    private void EvaluateJump()
    {
        var game = _GameManager.Instance;
        if (game == null || game.IsGameOver || !playerMovement.IsJumping) return;
        _CrawlerEnemy target = null;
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

            float extraGap = PracticeWindow ? .35f : 0f;
            if (timeToImpact <= playerMovement.Config.PerfectJumpWindow + (PracticeWindow ? .15f : 0f) &&
                playerMovement.BodyWithinDistance(crawler.Hull, playerMovement.Config.PerfectMaxGap + extraGap) &&
                timeToImpact < candidateTimeToImpact)
            {
                target = crawler;
                candidateTimeToImpact = timeToImpact;
            }
        }

        if (target == null)
        {
            if (hasApproachingCrawler) perfectCombo = 0;
            candidateTimeToImpact = 0f;
            return;
        }

        var kind = target.Kind;
        var icon = target.CurrentSprite;
        if (!target.TryDefeatByTakeoffSlash() || playerMovement.IsBoosting)
        {
            candidateTimeToImpact = 0f;
            return;
        }

        perfectCombo++;
        int bonusPoints = perfectCombo switch
        {
            1 => 100,
            2 => 150,
            _ => 200
        };

        game.EnemyDefeated(bonusPoints, kind, icon);
        Debug.Log($"PERFECT! +{bonusPoints} | Combo {perfectCombo} | Timing {candidateTimeToImpact:F3}s", this);
        PerfectConfirmed?.Invoke(bonusPoints, perfectCombo, candidateTimeToImpact);
        candidateTimeToImpact = 0f;
    }
}
