using UnityEngine;

public sealed class _BoostHud : MonoBehaviour
{
    [SerializeField] private _StreakBoost boost;
    [SerializeField] private UnityEngine.UI.Image[] icons;
    [SerializeField] private UnityEngine.UI.Image[] borders;
    [SerializeField] private UnityEngine.UI.Image timeLeft;
    private static readonly Color32 Empty = new(160, 80, 217, 178);
    private static readonly Color32 Filled = new(203, 83, 230, 255);
    private static readonly Color32 Running = new(110, 226, 255, 255);

    private void OnEnable()
    {
        if (!boost) return;
        boost.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (boost) boost.Changed -= Refresh;
    }

    private void Refresh()
    {
        for (int i = 0; i < icons.Length; i++)
        {
            var sprite = boost.Icon(i);
            icons[i].sprite = sprite;
            icons[i].enabled = sprite != null;
            // Drone frames have extra transparent space behind the thrusters.
            bool drone = sprite && boost.Kind == _SpawnPatternSet.Threat.Drone;
            var rect = icons[i].rectTransform;
            rect.localScale = drone ? Vector3.one * 1.2f : Vector3.one;
            rect.anchoredPosition = drone ? Vector2.right * (rect.rect.width * .08f) : Vector2.zero;
            borders[i].color = boost.Active ? Running : sprite ? Filled : Empty;
        }
        timeLeft.enabled = boost.Active;
        timeLeft.fillAmount = 1f;
        timeLeft.color = Running;
    }

    private void LateUpdate()
    {
        if (boost && boost.Active)
            timeLeft.fillAmount = boost.RemainingFraction;
    }
}
