using UnityEngine;

public abstract class _DamageableTarget : MonoBehaviour
{
    public abstract bool ReceiveHit(_PlayerWallJump attacker);
}
