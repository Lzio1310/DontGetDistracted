using UnityEngine;
using System.Collections.Generic;

public class GameDayProgress : MonoBehaviour
{
    private const string CurrentDayKey = "DGD1_CurrentDay";
    private const string IntroDonePrefix = "DGD1_DayIntroDone_";
    private const string FailedDayPrefix = "DGD1_DayFailed_";
    private const string FailedDayCountKey = "DGD1_FailedDayCount";

    public static GameDayProgress Instance { get; private set; }

    [SerializeField, Min(1)] private int defaultDay = 1;
    [SerializeField, Min(0)] private int defaultCustomersPerDay = 8;
    [SerializeField, Min(0)] private int defaultMaxLongWaitLeavesPerDay = 2;
    [SerializeField] private List<DayProgressRule> dayProgressRules = new List<DayProgressRule>();

    public int CurrentDay { get; private set; }
    public int FailedDayCount { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        CurrentDay = Mathf.Max(1, PlayerPrefs.GetInt(CurrentDayKey, defaultDay));
        FailedDayCount = Mathf.Max(0, PlayerPrefs.GetInt(FailedDayCountKey, 0));
    }

    public void SetCurrentDay(int day)
    {
        CurrentDay = Mathf.Max(1, day);
        PlayerPrefs.SetInt(CurrentDayKey, CurrentDay);
        PlayerPrefs.Save();
    }

    public void AdvanceToNextDay()
    {
        SetCurrentDay(CurrentDay + 1);
    }

    public bool TryGetRuleForDay(int day, out DayProgressRule rule)
    {
        int normalizedDay = Mathf.Max(1, day);

        for (int i = 0; i < dayProgressRules.Count; i++)
        {
            DayProgressRule candidate = dayProgressRules[i];
            if (candidate == null)
            {
                continue;
            }

            if (candidate.day == normalizedDay)
            {
                rule = candidate;
                return true;
            }
        }

        rule = null;
        return false;
    }

    public int GetCustomersTargetForDay(int day)
    {
        if (TryGetRuleForDay(day, out DayProgressRule rule))
        {
            return Mathf.Max(0, rule.customersTarget);
        }

        return Mathf.Max(0, defaultCustomersPerDay);
    }

    public int GetMaxLongWaitLeavesForDay(int day)
    {
        if (TryGetRuleForDay(day, out DayProgressRule rule))
        {
            return Mathf.Max(0, rule.maxLongWaitLeavesBeforeDayFail);
        }

        return Mathf.Max(0, defaultMaxLongWaitLeavesPerDay);
    }

    public bool IsDayFailed(int day)
    {
        int d = Mathf.Max(1, day);
        return PlayerPrefs.GetInt(FailedDayPrefix + d, 0) == 1;
    }

    public void MarkDayFailed(int day)
    {
        int d = Mathf.Max(1, day);
        if (IsDayFailed(d))
        {
            return;
        }

        PlayerPrefs.SetInt(FailedDayPrefix + d, 1);
        FailedDayCount = Mathf.Max(0, FailedDayCount) + 1;
        PlayerPrefs.SetInt(FailedDayCountKey, FailedDayCount);
        PlayerPrefs.Save();
    }

    public bool IsIntroDone(int day)
    {
        int d = Mathf.Max(1, day);
        return PlayerPrefs.GetInt(IntroDonePrefix + d, 0) == 1;
    }

    public void MarkIntroDone(int day)
    {
        int d = Mathf.Max(1, day);
        PlayerPrefs.SetInt(IntroDonePrefix + d, 1);
        PlayerPrefs.Save();
    }

    public void ResetAllProgress()
    {
        PlayerPrefs.DeleteKey(CurrentDayKey);
        PlayerPrefs.DeleteKey(FailedDayCountKey);

        // Reset all intro done flags
        for (int i = 1; i <= 365; i++)
        {
            PlayerPrefs.DeleteKey(IntroDonePrefix + i);
            PlayerPrefs.DeleteKey(FailedDayPrefix + i);
        }

        PlayerPrefs.Save();
        CurrentDay = defaultDay;
        FailedDayCount = 0;
    }

    public void ResetIntroForDay(int day)
    {
        PlayerPrefs.DeleteKey(IntroDonePrefix + day);
        PlayerPrefs.Save();
    }
}

[System.Serializable]
public class DayProgressRule
{
    [Min(1)] public int day = 1;
    [Min(0)] public int customersTarget = 8;
    [Min(0)] public int maxLongWaitLeavesBeforeDayFail = 2;
}
