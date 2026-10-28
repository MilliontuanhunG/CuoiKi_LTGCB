using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class _PlayerAttackHitbox : MonoBehaviour
{
    private Collider2D hitboxCollider;
    private _PlayerCombat owner;
    private float horizontalOffset;

    private void Awake()
    {
        hitboxCollider = GetComponent<Collider2D>();
        hitboxCollider.isTrigger = true;
        horizontalOffset = Mathf.Abs(transform.localPosition.x);
        hitboxCollider.enabled = false;
    }

    public void Initialize(_PlayerCombat combatOwner)
    {
        owner = combatOwner;
    }

    public void SetActive(bool isActive, float direction)
    {
        Vector3 localPosition = transform.localPosition;
        localPosition.x = horizontalOffset * Mathf.Sign(direction);
        transform.localPosition = localPosition;
        hitboxCollider.enabled = isActive;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (owner != null)
        {
            owner.TryHit(other);
        }
    }
}
