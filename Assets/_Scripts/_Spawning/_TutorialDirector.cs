using System.Collections;
using UnityEngine;
using Threat = _SpawnPatternSet.Threat;

// The authored lessons use the same movement, collisions, spawners and boost as Endless.
// A single tap unlocks exactly one jump. The world waits at a safe take-off pose.
public sealed class _TutorialDirector : MonoBehaviour
{
    [SerializeField] private _PlayerWallJump player;
    [SerializeField] private _ShieldSpawner pickups;
    [SerializeField] private _TutorialCard card;
    private _EnemySpawner enemies;
    private _HazardSpawner labs;
    private _PlayerShield shield;
    private _GameManager game;
    private _PerfectJumpSystem perfect;
    private bool missed;
    private Threat? defeated;
    private bool landed;
    public bool AwaitingTap { get; private set; }

    internal void Begin(_GameManager manager, _EnemySpawner spawner, _HazardSpawner hazards)
    {
        game = manager;
        game.StartTraining(this);
        enemies = spawner;
        labs = hazards;
        enemies.Scripted = true;
        labs.PatternControlled = true;
        pickups.enabled = false;
        shield = player.GetComponent<_PlayerShield>();
        shield.Practice = true;
        perfect = player.GetComponent<_PerfectJumpSystem>();
        player.JumpLocked = true;
        player.JumpStarted += TakeOff;
        player.JumpCompleted += Land;
        StartCoroutine(Lessons());
    }

    private void TakeOff()
    {
        if (!AwaitingTap) return;
        AwaitingTap = false;
        player.JumpLocked = true;
        Time.timeScale = _WorldScroller.Instance.GameplayRate;
    }

    private void Land() => landed = true;
    internal void OnDefeat(Threat kind) => defeated = kind;
    internal void OnMiss() => missed = true;

    private IEnumerator Jump(string title, string instruction)
    {
        landed = false;
        card.Show(title, instruction, true);
        Time.timeScale = 0f;
        AwaitingTap = true;
        player.JumpLocked = false;
        while (!landed) yield return null;
    }

    private IEnumerator Lessons()
    {
        yield return null;
        yield return Jump("01 / 06    WALL RUN", "Tap to jump to the other wall.");
        yield return Drone(false);
        yield return Drone(true);
        yield return Wall("02 / 06    CRAWLER", "Jump early to avoid the crawler.", Threat.Crawler, false);
        yield return Wall("02 / 06    SENTINEL", "A red crawler fires a laser.\nJump close to cut it off.", Threat.Sentinel, true);
        yield return Wall("03 / 06    WATCH THE WALL", "Labs block your path.\nJump across before contact.", Threat.Lab, false);
        yield return Wall("04 / 06    PERFECT", "Jump just before impact\nto slash the crawler.", Threat.Crawler, true);
        yield return ShieldTrial();

        player.Boost.Clear();
        while (!player.IsBoosting)
            yield return Wall("06 / 06    BOOST", $"Slash 3 crawlers in a row.\n{player.Boost.Count} / {_StreakBoost.Required} defeated", Threat.Crawler, true);

        card.Show("BOOST    x2", "Run through obstacles.\nNo damage for 5 seconds!");
        while (player.IsBoosting)
        {
            if (player.Boost.SecondsLeft > 2f && !labs.LastPanel)
                labs.TryPatternLab(!player.IsOnLeftWall, _LabType.Observation);
            yield return null;
        }

        card.Show("TRAINING COMPLETE", "Ready for the ascent!");
        yield return new WaitForSeconds(1.25f);
        _StoryLaunch.FinishTraining();
        game.ReturnToMainMenu();
    }

    private IEnumerator Drone(bool explosive)
    {
        string title = explosive ? "02 / 06    RED DRONE" : "02 / 06    DRONE";
        do
        {
            missed = false;
            defeated = null;
            card.Show(title, explosive ? "Red light means danger.\nDodge instead of slashing." :
                "Your jump slashes automatically.\nWait for the drone to dive.");
            var kind = explosive ? Threat.ExplosiveDrone : Threat.Drone;
            while (!enemies.TryPatternEnemy(kind, !player.IsOnLeftWall)) yield return null;
            var drone = enemies.ActiveDrone;
            while (drone && !missed && !(explosive ? drone.Hovering :
                drone.Diving && drone.transform.position.y - player.WallRunY <= 1.5f))
                yield return null;
            if (drone && !missed)
            {
                yield return Jump(title, explosive ? "Jump away before it dives." : "Jump into the drone to slash it.");
                card.Show(title, explosive ? "Stay here. Let it pass." : "Checking the hit...");
                while (drone) yield return null;
                if (!missed && (explosive || defeated == Threat.Drone)) break;
            }
            if (drone) Destroy(drone.gameObject);
            card.Show(title, "Try again. Wait for the cue.");
            yield return new WaitForSeconds(.8f);
        } while (true);
        card.Show(title, explosive ? "DODGED" : "DRONE DOWN");
        yield return new WaitForSeconds(.75f);
    }

    private IEnumerator Wall(string title, string instruction, Threat kind, bool slash)
    {
        bool lab = kind == Threat.Lab;
        perfect.PracticeWindow = slash;
        while (true)
        {
            missed = false;
            defeated = null;
            card.Show(title, lab ? "Warning: lab on the " + (player.IsOnLeftWall ? "left" : "right") + " wall!\nWatch for the jump cue." : instruction);
            bool right = !player.IsOnLeftWall;
            while (!(lab ? labs.TryPatternLab(right, _LabType.Prism) : enemies.TryPatternEnemy(kind, right)))
                yield return null;

            Collider2D target = lab ? labs.LastPanel.GetComponent<Collider2D>() : enemies.ActiveCrawler.Hull;
            // Hold at the real hitbox, independent of frame rate and the phone aspect.
            while (target && !missed)
            {
                if (Time.timeScale > 0f && (slash
                    ? player.BodyWithinDistance(target, player.Config.PerfectMaxGap + .15f)
                    : target.bounds.min.y - player.BodyBounds.max.y <= 2.5f)) break;
                yield return null;
            }

            if (target && !missed)
            {
                yield return Jump(title, slash ? "Jump now to land a perfect hit!" : lab ? instruction : "Jump to the clear wall.");
                while (target && !missed && target.bounds.max.y >= player.BodyBounds.min.y)
                    yield return null;
                if (!missed && (!slash || defeated == kind)) break;
            }

            if (target) Destroy(target.gameObject);
            card.Show(title, "Try again. Watch for the cue.");
            yield return new WaitForSeconds(.75f);
        }
        perfect.PracticeWindow = false;
        card.Show(title, slash ? "PERFECT!" : "CLEAR");
        yield return new WaitForSeconds(.7f);
    }

    private IEnumerator ShieldTrial()
    {
        const string title = "05 / 06    SHIELD";
        card.Show(title, "Free shield equipped.\nIt blocks one hit automatically.");
        while (!shield.Collect()) yield return null;
        yield return new WaitForSeconds(1f);
        while (shield.Equipped)
        {
            if (!labs.LastPanel) labs.TryPatternLab(!player.IsOnLeftWall, _LabType.Cryo);
            yield return null;
        }
        card.Show(title, "Hit blocked! Your shield broke.");
        yield return new WaitForSeconds(1.25f);
    }

    private void OnDestroy()
    {
        if (!player) return;
        player.JumpStarted -= TakeOff;
        player.JumpCompleted -= Land;
    }
}
