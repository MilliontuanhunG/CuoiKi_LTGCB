using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class _MasterSoundButton : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Sprite onIcon, offIcon;
    private _GameAudio settings;

    private void OnEnable()
    {
        settings = _GameAudio.Instance;
        if (!settings) return;
        Refresh(settings.SoundEnabled);
        settings.MasterChanged += Refresh;
        GetComponent<Button>().onClick.AddListener(ToggleMaster);
    }

    private void OnDisable()
    {
        GetComponent<Button>().onClick.RemoveListener(ToggleMaster);
        if (settings) settings.MasterChanged -= Refresh;
    }

    private void ToggleMaster() => settings.SetSoundEnabled(!settings.SoundEnabled);
    private void Refresh(bool enabled) => icon.sprite = enabled ? onIcon : offIcon;
}
