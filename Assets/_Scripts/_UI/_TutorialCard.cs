using TMPro;
using UnityEngine;

public sealed class _TutorialCard : MonoBehaviour
{
    [SerializeField] private TMP_Text heading, message, cue;
    [SerializeField] private UnityEngine.UI.Image accent;
    private static readonly Color32 Cyan = new(103, 224, 255, 255);
    private static readonly Color32 Mint = new(110, 254, 184, 255);

    public void ShowMenuHelp()
    {
        Show("NEON ASCENT", "Play to climb. Shop for gear.\nCheck your streak or adjust sound.");
        Invoke(nameof(Hide), 6f);
    }

    private void Hide() => gameObject.SetActive(false);

    public void Show(string title, string description, bool tap = false)
    {
        gameObject.SetActive(true);
        heading.text = title;
        message.text = description;
        heading.color = accent.color = tap ? Mint : Cyan;
        cue.text = tap ? "TAP NOW" : "";
        cue.color = Mint;
    }
}
