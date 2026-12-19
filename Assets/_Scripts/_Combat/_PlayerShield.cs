using FMODUnity;
using System;
using UnityEngine;

[RequireComponent(typeof(_PlayerWallJump))]
public sealed class _PlayerShield : MonoBehaviour
{
    [SerializeField] private SpriteRenderer aura;
    [SerializeField, Min(0f)] private float spinDegreesPerSecond = 120f;
    [Header("Audio")]
    [SerializeField] private EventReference shieldEquipEvent;
    [SerializeField] private EventReference shieldStoreEvent;
    [SerializeField] private EventReference shieldBreakEvent;
    private _PlayerWallJump player;
    public bool Equipped { get; private set; }
    private int runReserve;
    internal bool Practice { get; set; }
    public int Reserve => Practice ? 0 : (int)Math.Min(int.MaxValue, (long)runReserve + _PlayerResources.StoredShields);
    public event Action Changed;

    private void Awake()
    {
        player = GetComponent<_PlayerWallJump>();
        aura.enabled = false;
    }

    private bool CanUse => player.IsAlive && Time.timeScale > 0f &&
        player.CurrentState != _PlayerWallJump.MovementState.Paused;

    public bool Collect()
    {
        if (!CanUse) return false;
        if (Equipped)
        {
            runReserve++;
            _GameAudio.Instance?.PlayOneShot(shieldStoreEvent);
        }
        else
        {
            Equipped = true;
            _GameAudio.Instance?.PlayOneShot(shieldEquipEvent);
        }
        Refresh();
        return true;
    }

    public void UseReserve()
    {
        if (!CanUse || Equipped || Reserve == 0) return;
        if (runReserve > 0) runReserve--;
        else if (!_PlayerResources.TryUseStoredShield()) return;
        Equipped = true;
        _GameAudio.Instance?.PlayOneShot(shieldEquipEvent);
        Refresh();
    }

    // Only a lethal BODY contact gets here; a successful sword hit never does.
    public static bool Blocks(_PlayerWallJump victim, Collider2D hazard, bool consumeOnContact)
    {
        // A second body callback may already be queued for the obstacle removed below.
        if (!hazard || !hazard.gameObject.activeInHierarchy) return true;
        var obstacle = hazard.attachedRigidbody != null ? hazard.attachedRigidbody.gameObject : hazard.gameObject;
        // Boost takes priority, including airborne impacts. No shield break or lab roll.
        if (victim.IsBoosting)
        {
            obstacle.SetActive(false);
            Destroy(obstacle);
            return true;
        }
        if (!victim.TryGetComponent(out _PlayerShield shield) || !shield.Equipped)
            return false;
        if (consumeOnContact)
        {
            if (!shield.Practice && obstacle.TryGetComponent(out _UnstablePanel lab)) lab.OnShieldBreak();
            obstacle.SetActive(false);
            Destroy(obstacle); // Shield impact is not a sword kill.
            shield.TryConsumeEquipped();
        }
        return true;
    }

    // An explosion consumes only the equipped shield, including mid-jump.
    // It never draws from the reserve or counts as a sword kill.
    public bool TryConsumeEquipped()
    {
        if (!Equipped) return false;
        Equipped = false;
        _GameAudio.Instance?.PlayOneShot(shieldBreakEvent);
        _GameManager.Instance?.ShieldBroken();
        Refresh();
        return true;
    }

    private void Refresh()
    {
        aura.enabled = Equipped;
        Changed?.Invoke();
    }

    private void LateUpdate()
    {
        if (Equipped)
        {
            aura.enabled = player.IsAlive;
            if (!player.IsAlive || Time.timeScale <= 0f) return;
            Vector3 centre = player.BodyBounds.center;
            aura.transform.position = new Vector3(centre.x, centre.y, aura.transform.position.z);
            float midpoint = (player.Config.LeftWallAnchorX + player.Config.RightWallAnchorX) * 0.5f;
            aura.transform.Rotate(0f, 0f, (player.transform.position.x <= midpoint ? 1f : -1f)
                                  * spinDegreesPerSecond * Time.deltaTime, Space.World);
        }
    }
}
