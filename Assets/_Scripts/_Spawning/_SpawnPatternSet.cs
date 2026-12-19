using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SpawnPatterns", menuName = "Neon Ascent/Spawn Patterns")]
public sealed class _SpawnPatternSet : ScriptableObject
{
    // Keep Sentinel at 3: pattern assets store the numeric value.
    public enum Tier { A = 0, B = 1, C = 2, Sentinel = 3, D = 4, E = 5 }
    public enum Threat { Lab, Crawler, Drone, ExplosiveDrone, Sentinel }
    public enum Wall { A, B }

    [Serializable]
    public struct Beat
    {
        public Threat threat;
        [Tooltip("A = starting side, B = opposite. For a drone this is the target, not the hover side.")]
        public Wall wall;
        [Min(0f), Tooltip("Real seconds from the first encounter, not the spawn time.")]
        public float at;

        public Beat(Threat threat, Wall wall = Wall.A, float at = 0f)
        {
            this.threat = threat;
            this.wall = wall;
            this.at = at;
        }
    }

    [Serializable]
    public class Pattern
    {
        public string id;
        public Tier tier;
        [Min(0)] public int weight = 1;
        public Beat[] beats;

        public Pattern(string id, Tier tier, params Beat[] beats)
        {
            this.id = id;
            this.tier = tier;
            this.beats = beats;
        }

        // Preserve a clear landing lane. No chained lasers or mid-pattern drone windups.
        public bool IsPlayable(float minimumInterval)
        {
            if (string.IsNullOrWhiteSpace(id) || beats == null || beats.Length == 0 ||
                beats[0].at != 0f || weight <= 0) return false;

            if (tier == Tier.Sentinel || beats[0].threat == Threat.Sentinel)
                return tier == Tier.Sentinel && beats.Length == 1 &&
                       beats[0].threat == Threat.Sentinel && beats[0].wall == Wall.A;

            for (int i = 1; i < beats.Length; i++)
            {
                if (beats[i].threat != Threat.Lab && beats[i].threat != Threat.Crawler) return false;
                if (beats[i].at - beats[i-1].at < minimumInterval) return false;
            }
            return true;
        }
    }

    [Serializable]
    public struct Band
    {
        [Min(0)] public int fromMeters;
        [Min(0)] public int a, b, c, d, e, sentinel;
        public Band(int meters, int a, int b, int c, int sentinel, int d = 0, int e = 0)
        {
            fromMeters = meters;
            this.a = a;
            this.b = b;
            this.c = c;
            this.d = d;
            this.e = e;
            this.sentinel = sentinel;
        }

        public int Weight(Tier tier) => tier switch
        {
            Tier.A => a, Tier.B => b, Tier.C => c, Tier.D => d,
            Tier.E => e, Tier.Sentinel => sentinel, _ => 0
        };
    }

    [Tooltip("0 = new sequence every run. Non-zero = repeatable pattern picks for the same gameplay.")]
    public int seed;
    [Min(0)] public float firstSpawnMeters = 2f;
    [Min(0)] public int easyOpeners = 2;
    [Min(0)] public int sentinelSpacing = 8;
    [Min(0.25f)] public float minimumEncounterGap = 1f;
    [Min(0.1f)] public float recoverySeconds = 0.45f;
    [Header("R0 - rest after 2 or 3 patterns and after every Sentinel")]
    [Min(0)] public float minimumRest = 1.5f;
    [Min(0)] public float maximumRest = 2f;
    public Band[] bands = {
        new(0,100,0,0,0), new(100,65,35,0,0), new(300,35,50,15,0),
        new(600, 20, 37, 25, sentinel: 3, d: 15),
        new(963, 12, 28, 30, sentinel: 5, d: 25),
        new(1200, 10, 20, 25, sentinel: 5, d: 28, e: 12),
        new(1800, 5, 15, 20, sentinel: 5, d: 30, e: 25)
    };
    public Pattern[] patterns = {
        new("A1",Tier.A, new Beat(Threat.Lab)),
        new("A2",Tier.A, new Beat(Threat.Crawler,Wall.B), new Beat(Threat.Lab,Wall.A,1.5f)),
        new("B1",Tier.B, new Beat(Threat.Lab), new Beat(Threat.Lab,Wall.B,1.2f)),
        new("B2",Tier.B, new Beat(Threat.Crawler), new Beat(Threat.Lab,Wall.B,1.35f)),
        new("B3",Tier.B, new Beat(Threat.Drone)),
        new("C1",Tier.C, new Beat(Threat.ExplosiveDrone), new Beat(Threat.Lab,Wall.B,1.25f)),
        new("C2",Tier.C, new Beat(Threat.Lab), new Beat(Threat.Crawler,Wall.B,1.1f),
            new Beat(Threat.Lab,Wall.A,2.2f)),
        new("S1",Tier.Sentinel, new Beat(Threat.Sentinel)),
        new("C3", Tier.C, new Beat(Threat.Drone),
            new Beat(Threat.Crawler, Wall.B, 1.25f), new Beat(Threat.Lab, Wall.A, 2.5f)),
        new("C4", Tier.C, new Beat(Threat.Crawler),
            new Beat(Threat.Lab, Wall.B, 1.25f), new Beat(Threat.Lab, Wall.A, 2.5f)),
        new("D1", Tier.D, new Beat(Threat.Drone),
            new Beat(Threat.Lab, Wall.B, 1.1f), new Beat(Threat.Crawler, Wall.A, 2.2f),
            new Beat(Threat.Lab, Wall.B, 3.3f)),
        new("D2", Tier.D, new Beat(Threat.ExplosiveDrone),
            new Beat(Threat.Crawler, Wall.B, 1.2f), new Beat(Threat.Lab, Wall.A, 2.3f),
            new Beat(Threat.Lab, Wall.B, 3.4f)),
        new("D3", Tier.D, new Beat(Threat.Lab),
            new Beat(Threat.Lab, Wall.B, 1.1f), new Beat(Threat.Lab, Wall.A, 2.2f),
            new Beat(Threat.Crawler, Wall.B, 3.3f)),
        new("E1", Tier.E, new Beat(Threat.ExplosiveDrone),
            new Beat(Threat.Lab, Wall.B, 1f), new Beat(Threat.Crawler, Wall.A, 2f),
            new Beat(Threat.Lab, Wall.B, 3f), new Beat(Threat.Lab, Wall.A, 4f)),
        new("E2", Tier.E, new Beat(Threat.Drone),
            new Beat(Threat.Crawler, Wall.B, 1f), new Beat(Threat.Lab, Wall.A, 2f),
            new Beat(Threat.Lab, Wall.B, 3f), new Beat(Threat.Crawler, Wall.A, 4f)),
        new("E3", Tier.E, new Beat(Threat.Crawler),
            new Beat(Threat.Lab, Wall.B, 1f), new Beat(Threat.Lab, Wall.A, 2f),
            new Beat(Threat.Crawler, Wall.B, 3f), new Beat(Threat.Lab, Wall.A, 4f))
    };

    public Band BandAt(float meters)
    {
        var result = new Band(0,100,0,0,0);
        foreach (var band in bands)
            if (band.fromMeters <= meters && band.fromMeters >= result.fromMeters)
                result = band;
        return result;
    }
}
