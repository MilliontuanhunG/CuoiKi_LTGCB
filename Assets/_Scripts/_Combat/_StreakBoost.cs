using FMODUnity;
using System;
using UnityEngine;
using Threat = _SpawnPatternSet.Threat;

// Expire after deferred body and laser contacts, never between physics and LateUpdate.
[DefaultExecutionOrder(50)]
[RequireComponent(typeof(_PlayerWallJump)), DisallowMultipleComponent]
public sealed class _StreakBoost : MonoBehaviour
{
    public const int Required = 3;
    [Header("Audio")]
    [SerializeField] private EventReference streakBoostEvent;
    private readonly Sprite[] icons = new Sprite[Required];
    private _PlayerWallJump player;
    public Threat Kind { get; private set; }
    private int startedFrame;
    public int Count { get; private set; }
    public bool Armed => Count == Required && !Active;
    public bool Active => SecondsLeft > 0f;
    public float SecondsLeft { get; private set; }
    public float RemainingFraction => Active ? SecondsLeft / player.Config.BoostSeconds : 0f;
    public event Action Changed;
    public Sprite Icon(int slot) => slot < Count ? icons[slot] : null;

    private void Awake() => player = GetComponent<_PlayerWallJump>();

    // A kill is a gameplay type, not a particular drone paint job or animation frame.
    public void RecordKill(Threat defeated, Sprite sprite)
    {
        if (!isActiveAndEnabled || !player.IsAlive || Active || Armed) return;
        if (Kind != defeated)
        {
            Count = 0;
            Kind = defeated;
        }
        icons[Count++] = sprite;
        if (Armed && player.IsAttachedToWall) OnLanded();
        else Changed?.Invoke();
    }

    public void OnLanded()
    {
        if (!Armed || !player.IsAttachedToWall) return;
        SecondsLeft = player.Config.BoostSeconds;
        startedFrame = Time.frameCount;
        _WorldScroller.Instance.SetBoost(true);
        _GameAudio.Instance?.PlayOneShot(streakBoostEvent);
        Changed?.Invoke();
    }

    private void LateUpdate()
    {
        if (!Active || Time.timeScale <= 0f || Time.frameCount == startedFrame ||
            player.CurrentState == _PlayerWallJump.MovementState.Paused) return;
        if (SecondsLeft <= Time.unscaledDeltaTime) Clear();
        else SecondsLeft -= Time.unscaledDeltaTime;
    }

    public void Clear()
    {
        if (Count == 0) return;
        if (Active && _WorldScroller.Instance) _WorldScroller.Instance.SetBoost(false);
        Count = 0;
        SecondsLeft = 0f;
        Array.Clear(icons, 0, icons.Length);
        Changed?.Invoke();
    }

    private void OnDisable() => Clear();
}
