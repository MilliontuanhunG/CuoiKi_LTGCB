using UnityEngine;

// Separate from the height/combo scoreboard. Only a finished run pays the wallet.
public sealed class _RunCredits
{
    public static int Balance => _PlayerResources.Gold;
    public int PerfectJumps { get; private set; }
    public int SwordKills { get; private set; }
    public int ShieldBreaks { get; private set; }
    public void RecordPerfect() => PerfectJumps++;
    public void RecordKill() => SwordKills++;
    public void RecordBreak() => ShieldBreaks++;

    public int Reward(float heightMeters, int breakPenalty)
    {
        long credits = Mathf.FloorToInt(heightMeters / 20f) + 5L * PerfectJumps
            + 2L * SwordKills - (long)ShieldBreaks * breakPenalty;
        return (int)System.Math.Clamp(credits, 0L, int.MaxValue);
    }

    public void Deposit(float heightMeters, int breakPenalty)
    {
        int earned = Reward(heightMeters, breakPenalty);
        _PlayerResources.AddGold(earned);
    }
}
