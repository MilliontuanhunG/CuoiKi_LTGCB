using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

// A login means the game was open on this local calendar date, not a visit to the page.
public sealed class _LoginHistory : MonoBehaviour
{
    public static event Action<DateTime> DayChanged;
    private static DateTime observed;
    private bool paused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() { observed = default; DayChanged = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BeginSession()
    {
        var clock = new GameObject("LoginDayClock");
        DontDestroyOnLoad(clock);
        clock.AddComponent<_LoginHistory>();
        ObserveToday();
    }

    private IEnumerator Start()
    {
        var tick = new WaitForSecondsRealtime(1f);
        while (true)
        {
            if (!paused && Application.isFocused) ObserveToday();
            yield return tick;
        }
    }

    private void OnApplicationFocus(bool focused) { if (focused && !paused) ObserveToday(); }
    private void OnApplicationPause(bool isPaused) { paused = isPaused; if (!paused) ObserveToday(); }

    private static string Key(DateTime date) =>
        "NeonAscent.Login.v1." + date.ToString("yyyyMM", CultureInfo.InvariantCulture);
    private static int Bit(DateTime date) => 1 << (date.Day - 1);
    public static bool Contains(DateTime date) => (PlayerPrefs.GetInt(Key(date), 0) & Bit(date)) != 0;

    public static DateTime ObserveToday()
    {
        DateTime today = DateTime.Today;
        if (observed == today) return today;
        string key = Key(today);
        int days = PlayerPrefs.GetInt(key, 0), updated = days | Bit(today);
        if (updated != days)
        {
            PlayerPrefs.SetInt(key, updated);
            PlayerPrefs.Save();
        }
        observed = today;
        DayChanged?.Invoke(today);
        return today;
    }

    public static int StreakEndingOn(DateTime day, Func<DateTime, bool> contains)
    {
        int count = 0;
        for (var d = day.Date; contains(d); d = d.AddDays(-1))
        {
            count++;
            if (d == DateTime.MinValue) break;
        }
        return count;
    }
}
