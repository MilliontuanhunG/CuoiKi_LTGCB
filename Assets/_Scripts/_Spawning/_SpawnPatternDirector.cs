using UnityEngine;
using static _SpawnPatternSet;

// One run, one clock (scaled simulation seconds). No coroutine survives a scene reload.
internal sealed class _SpawnPatternDirector
{
    private readonly _SpawnPatternSet set;
    private readonly _PatternPicker picker;
    private readonly _EnemySpawner enemies;
    private readonly _HazardSpawner labs;
    private readonly _PlayerWallJump runner;
    private readonly _WorldScroller world;
    private Pattern current;
    private bool rightA;
    private int index;
    private float playerTop, due, lead, recoveryUntil;
    private _LabType variant;
    public int Seed { get; }
    private string lastId;
    public string CurrentId => current?.id ??
        (Time.fixedTime < recoveryUntil || _CrawlerEnemy.HasActiveSentinel ? lastId : "R0");

    public _SpawnPatternDirector(_SpawnPatternSet set, _EnemySpawner enemies, _HazardSpawner labs,
        _PlayerWallJump runner, _WorldScroller world)
    {
        this.set = set;
        this.enemies = enemies;
        this.labs = labs;
        this.runner = runner;
        this.world = world;
        Seed = set.seed != 0 ? set.seed : Random.Range(1, int.MaxValue);
        picker = new _PatternPicker(set, Seed);
    }

    public void Tick()
    {
        if (!world.isActiveAndEnabled || !labs.isActiveAndEnabled || !runner.IsAlive ||
            Time.timeScale <= 0f || world.SimulationSpeed <= 0 || _CrawlerEnemy.HasActiveSentinel ||
            world.HeightMeters < set.firstSpawnMeters) return;

        float now = Time.fixedTime;
        if (now < due) return;
        if (current == null)
        {
            if (!runner.IsAttachedToWall) return;
            float minGap = Mathf.Max(set.minimumEncounterGap, runner.Config.JumpDuration + .25f);
            current = picker.Pick(world.HeightMeters, minGap);
            if (current == null)
            {
                due = now + ToSimulationSeconds(picker.Rest());
                return;
            }
            rightA = !runner.IsOnLeftWall;
            playerTop = runner.BodyBounds.max.y;
            index = 0;
            PrepareBeat();
        }

        var beat = current.beats[index];
        bool right = TargetRight(beat);
        if (beat.threat == Threat.Sentinel)
        {
            // First beat only: resolve A at actual spawn, never while in flight.
            if (!runner.IsAttachedToWall) return;
            right = !runner.IsOnLeftWall;
        }

        bool spawned = beat.threat == Threat.Lab
            ? labs.TryPatternLab(right, variant)
            : enemies.TryPatternEnemy(beat.threat, right);
        if (!spawned)
        {
            // Keep the same type, wall and variant. Never catch up with a burst.
            due = now + .1f;
            return;
        }

        float encounter = now + lead;
        index++;
        if (index < current.beats.Length)
        {
            float gap = current.beats[index].at - beat.at;
            PrepareBeat();
            // Scheduling from actual spawn absorbs delays caused by pickups or safety checks.
            due = Mathf.Max(now + Time.fixedDeltaTime,
                encounter + ToSimulationSeconds(gap, encounter - now) - lead);
            return;
        }

        lastId = current.id;
        float rest = picker.Finish(current);
        recoveryUntil = encounter + ToSimulationSeconds(set.recoverySeconds, lead);
        due = recoveryUntil + ToSimulationSeconds(rest, recoveryUntil - now);
        current = null;
    }

    private bool TargetRight(Beat beat) => beat.wall == Wall.A ? rightA : !rightA;

    private void PrepareBeat()
    {
        var beat = current.beats[index];
        if (beat.threat == Threat.Lab)
        {
            variant = picker.Lab();
            lead = (labs.SpawnBottom - playerTop) / world.SimulationSpeed;
        }
        else lead = enemies.LeadSeconds(beat.threat, TargetRight(beat), playerTop);
    }

    // Height increases linearly in simulation time. Integrate the rate at small
    // real-time intervals so the authored rhythm survives speed changes and the cap.
    private float ToSimulationSeconds(float realSeconds, float ahead = 0f)
    {
        var config = world.Config;
        float simulation = 0f;
        int steps = Mathf.Clamp(Mathf.CeilToInt(realSeconds / .1f), 1, 100);
        float step = realSeconds / steps;
        for (int i = 0; i < steps; i++)
        {
            float meters = world.HeightMeters + (ahead + simulation) *
                           world.SimulationSpeed / config.WorldUnitsPerMeter;
            float rate = Mathf.Min(config.MaximumScrollSpeed / world.SimulationSpeed,
                Mathf.Pow(1f + config.SpeedIncreasePer100Meters, meters / 100f));
            simulation += step * rate;
        }
        return simulation;
    }
}
