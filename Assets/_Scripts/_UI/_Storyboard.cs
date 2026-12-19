using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class _Storyboard : MonoBehaviour
{
    [SerializeField] private Texture2D[] panels;
    [SerializeField] private RawImage illustration;
    [SerializeField] private Button advance;
    [SerializeField] private TMP_Text caption;
    private int page;
    private bool leaving;

    private void Awake()
    {
        page = Mathf.Min(_StoryLaunch.Progress, panels.Length - 1);
        ShowPage();
        advance.onClick.AddListener(Next);
    }

    private void ShowPage()
    {
        illustration.texture = panels[page];
        caption.SetText(page == panels.Length - 1 ? "Exit" : "Next");
    }

    private void Next()
    {
        if (leaving) return;
        if (page == panels.Length - 1)
        {
            leaving = true;
            advance.interactable = false;
            _StoryLaunch.SaveProgress(_StoryLaunch.PanelCount);
            _StoryLaunch.AfterStory();
            return;
        }
        page++;
        ShowPage();
        _StoryLaunch.SaveProgress(page);
    }
}
