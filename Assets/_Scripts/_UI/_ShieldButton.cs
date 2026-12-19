using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class _ShieldButton : MonoBehaviour
{
    [SerializeField] private _PlayerShield shield;
    [SerializeField] private TMP_Text count;
    private Button button;

    private void Awake() => button = GetComponent<Button>();
    private void OnEnable()
    {
        button.onClick.AddListener(shield.UseReserve);
        shield.Changed += Refresh;
        Refresh();
    }
    private void OnDisable()
    {
        button.onClick.RemoveListener(shield.UseReserve);
        shield.Changed -= Refresh;
    }
    private void Refresh()
    {
        count.text = shield.Reserve.ToString();
        button.interactable = shield.Reserve > 0 && !shield.Equipped;
    }
}
