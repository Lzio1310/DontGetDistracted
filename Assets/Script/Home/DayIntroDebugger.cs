using UnityEngine;

public class DayIntroDebugger : MonoBehaviour
{
    [Header("Debug Controls")]
    [SerializeField] private KeyCode resetIntroKey = KeyCode.F1;
    [SerializeField] private KeyCode resetAllProgressKey = KeyCode.F2;
    [SerializeField] private KeyCode forceRestartIntroKey = KeyCode.F3;

    [Header("References")]
    [SerializeField] private DayIntroDialogueStarter introStarter;

    private void Update()
    {
        if (Input.GetKeyDown(resetIntroKey))
        {
            ResetTodayIntro();
        }

        if (Input.GetKeyDown(resetAllProgressKey))
        {
            ResetAllProgress();
        }

        if (Input.GetKeyDown(forceRestartIntroKey))
        {
            ForceRestartIntro();
        }
    }

    [ContextMenu("Reset Today's Intro")]
    public void ResetTodayIntro()
    {
        GameDayProgress progress = FindProgress();
        if (progress != null)
        {
            progress.ResetIntroForDay(progress.CurrentDay);
            Debug.Log($"<color=green>Reset intro for Day {progress.CurrentDay}</color>");
        }
    }

    [ContextMenu("Reset All Progress")]
    public void ResetAllProgress()
    {
        GameDayProgress progress = FindProgress();
        if (progress != null)
        {
            progress.ResetAllProgress();
            Debug.Log("<color=green>Reset all progress! Back to Day 1</color>");
        }
    }

    [ContextMenu("Force Restart Intro")]
    public void ForceRestartIntro()
    {
        ResetTodayIntro();

        if (introStarter == null)
        {
            introStarter = FindFirstObjectByType<DayIntroDialogueStarter>();
        }

        if (introStarter != null)
        {
            introStarter.TryStartTodayIntro();
            Debug.Log("<color=green>Forced intro restart!</color>");
        }
        else
        {
            Debug.LogError("No DayIntroDialogueStarter found!");
        }
    }

    [ContextMenu("Show Current Status")]
    public void ShowStatus()
    {
        GameDayProgress progress = FindProgress();
        if (progress != null)
        {
            Debug.Log($"<color=cyan>=== Day Intro Status ===</color>");
            Debug.Log($"Current Day: {progress.CurrentDay}");
            Debug.Log($"Day {progress.CurrentDay} Intro Done: {progress.IsIntroDone(progress.CurrentDay)}");

            for (int i = 1; i <= 7; i++)
            {
                bool done = progress.IsIntroDone(i);
                Debug.Log($"Day {i}: {(done ? "<color=green>Done</color>" : "<color=yellow>Not Done</color>")}");
            }
        }
    }

    private GameDayProgress FindProgress()
    {
        if (GameDayProgress.Instance != null)
        {
            return GameDayProgress.Instance;
        }

        return FindFirstObjectByType<GameDayProgress>();
    }
}
