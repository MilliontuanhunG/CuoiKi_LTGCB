using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public sealed class _DroneVisuals : MonoBehaviour
{
    [System.Serializable] private struct Hull
    {
        public AnimationClip normal, armed;
    }
    [SerializeField] private Hull[] hulls;
    [SerializeField] private GameObject burstPrefab;
    [SerializeField] private AnimationClip burstClip;

    public void PlayFlight(bool armed)
    {
        var hull = hulls[Random.Range(0, hulls.Length)];
        var clip = armed ? hull.armed : hull.normal;
        var animator = GetComponent<Animator>();
        animator.Play(Animator.StringToHash("Base Layer." + clip.name), 0, 0f);
        animator.Update(0f);
    }

    public void EmitBurst()
    {
        // Separate from the drone: Game Over freezes threats, not the impact effect.
        var fx = Instantiate(burstPrefab, transform.position, Quaternion.identity);
        Destroy(fx, burstClip.length);
    }
}
