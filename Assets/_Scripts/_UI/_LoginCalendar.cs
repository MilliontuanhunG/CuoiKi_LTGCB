using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class _LoginCalendar : MonoBehaviour
{
    [SerializeField] private TMP_Text monthLabel, streakLabel;
    [SerializeField] private ScrollRect weeks;
    [SerializeField] private TMP_Text[] dayLabels;
    [SerializeField] private Image[] dayPlates;
    private static readonly Color32 Attended = new(60, 164, 75, 255);
    private static readonly Color32 Missed = new(202, 54, 4, 255);
    // Figma's 35% black composited over white. Use solid sRGB so the digits
    // don't wash out when the Canvas blends text in linear color space.
    private static readonly Color32 OtherMonth = new(166, 166, 166, 255);
    private bool leaving;

    private void OnEnable()
    {
        Refresh(_LoginHistory.ObserveToday());
        _LoginHistory.DayChanged += Refresh;
    }
    private void OnDisable() => _LoginHistory.DayChanged -= Refresh;

    // Preserve five visible weeks even when a month spills into a sixth.
    public static DateTime FirstCell(DateTime month, out int rows)
    {
        var first = new DateTime(month.Year, month.Month, 1);
        int offset = (int)first.DayOfWeek;
        rows = Mathf.Max(5, (offset + DateTime.DaysInMonth(first.Year, first.Month) + 6) / 7);
        return first.AddDays(-offset);
    }

    private void Refresh(DateTime today)
    {
        var start = FirstCell(today, out int rows);
        monthLabel.text = today.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        streakLabel.text = $"Login streak: <color=#3CA44B>{_LoginHistory.StreakEndingOn(today, _LoginHistory.Contains)}</color>";
        for (int i = 0; i < dayLabels.Length; i++)
        {
            bool visible = i < rows * 7;
            dayPlates[i].gameObject.SetActive(visible);
            if (!visible) continue;
            var date = start.AddDays(i);
            bool adjacent = date.Month != today.Month;
            bool logged = _LoginHistory.Contains(date);
            dayLabels[i].text = date.Day.ToString(CultureInfo.InvariantCulture);
            dayLabels[i].color = adjacent ? (Color)OtherMonth : date < today && !logged ? (Color)Missed : Color.black;
            dayPlates[i].color = logged ? (Color)Attended : Color.white;
        }
        float rowHeight = weeks.viewport.rect.height / 5f;
        weeks.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rowHeight * rows);
        weeks.vertical = rows > 5;
        weeks.StopMovement();
        weeks.content.anchoredPosition = new Vector2(0, (today - start).Days >= 35 ? rowHeight : 0);
    }

    public void ReturnToMain()
    {
        if (leaving) return;
        leaving = true;
        SceneManager.LoadScene("Main");
    }
}
