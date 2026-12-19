using System;
using static _SpawnPatternSet;

// Roll the tier first. Adding another pattern to a tier must not increase its share.
public sealed class _PatternPicker
{
    private readonly _SpawnPatternSet set;
    private readonly Random random;
    private readonly int[] totals = new int[Enum.GetValues(typeof(Tier)).Length];
    private string previous;
    private int completed, sinceSentinel, untilRest;

    public _PatternPicker(_SpawnPatternSet set, int seed)
    {
        this.set = set;
        random = new Random(seed);
        sinceSentinel = set.sentinelSpacing;
        untilRest = random.Next(2, 4);
    }

    public Pattern Pick(float meters, float minGap)
    {
        var band = completed < set.easyOpeners ? new Band(0, 1, 0, 0, 0) : set.BandAt(meters);
        Array.Clear(totals, 0, totals.Length);
        bool Eligible(Pattern p) => p != null && p.id != previous && p.IsPlayable(minGap) &&
            (p.tier != Tier.Sentinel || sinceSentinel >= set.sentinelSpacing);

        foreach (var pattern in set.patterns)
            if (Eligible(pattern)) totals[(int)pattern.tier] += pattern.weight;

        int sum = 0;
        for (int i = 0; i < totals.Length; i++)
            if (totals[i] > 0) sum += band.Weight((Tier)i);
        if (sum <= 0)
        {
            // A single enabled pattern may play again only after a rest.
            previous = null;
            return null;
        }

        int ticket = random.Next(sum);
        for (int i = 0; i < totals.Length; i++)
        {
            if (totals[i] == 0 || (ticket -= band.Weight((Tier)i)) >= 0) continue;
            int item = random.Next(totals[i]);
            foreach (var pattern in set.patterns)
                if (pattern != null && (int)pattern.tier == i && Eligible(pattern) &&
                    (item -= pattern.weight) < 0) return pattern;
        }
        return null;
    }

    public _LabType Lab() => (_LabType)random.Next(3);
    public float Rest() => set.minimumRest +
        (float)random.NextDouble() * Math.Max(0f, set.maximumRest - set.minimumRest);

    public float Finish(Pattern pattern)
    {
        previous = pattern.id;
        completed++;
        sinceSentinel = pattern.tier == Tier.Sentinel ? 0 : sinceSentinel + 1;
        if (--untilRest > 0 && pattern.tier != Tier.Sentinel) return 0f;
        untilRest = random.Next(2, 4);
        return Rest();
    }
}
