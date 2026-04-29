using HarmonyDialogueSystem;
using TMPro;
using UnityEngine;

public class DayIntroDialogueStarter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DayDialogueDatabase dayDialogueDatabase;
    [SerializeField] private WakeUpEffect wakeUpEffect;
    [SerializeField] private CanvasGroup dayTextGroup;
    [SerializeField] private TextMeshProUGUI dayText;
    [SerializeField] private Player player;

    [Header("Behavior")]
    [SerializeField] private bool autoStartOnSceneLoad = true;
    [SerializeField] private bool stopAnyExistingDialogueBeforeFlow = true;
    [SerializeField] private bool unlockPhonesAfterIntro = true;

    [Header("Testing/Debug")]
    [SerializeField] private bool alwaysPlayIntro = true; // Default TRUE for testing
    [SerializeField] private bool resetIntroOnSceneLoad = false;
    [SerializeField] private string dayTextFormat = "DAY {0}";

    [Header("Day Text Timing")]
    [SerializeField] private float dayTextFadeInDuration = 0.5f;
    [SerializeField] private float dayTextHoldDuration = 1.5f;
    [SerializeField] private float dayTextFadeOutDuration = 0.5f;
    [SerializeField] private float delayAfterWakeUpBeforeDialogue = 0.5f; // Increased default

    private bool startedIntroThisSession;
    private bool introFlowStarted;
    private int startedDay;

    private void Start()
    {
        Debug.Log($"<color=cyan>[DayIntro] Start() called. autoStartOnSceneLoad = {autoStartOnSceneLoad}</color>");

        if (resetIntroOnSceneLoad)
        {
            GameDayProgress progress = ResolveProgress();
            progress.ResetIntroForDay(progress.CurrentDay);
            Debug.Log($"<color=green>[DayIntro] Reset intro for Day {progress.CurrentDay}</color>");
        }

        InitializeDayTextState();

        if (autoStartOnSceneLoad)
        {
            TryStartTodayIntro();
        }
        else
        {
            Debug.LogWarning("<color=yellow>[DayIntro] Auto-start is DISABLED!</color>");
        }
    }

    public void TryStartTodayIntro()
    {
        if (introFlowStarted)
        {
            return;
        }

        introFlowStarted = true;
        StartCoroutine(TryStartTodayIntroFlow());
    }

    private System.Collections.IEnumerator TryStartTodayIntroFlow()
    {
        Debug.Log("<color=cyan>[DayIntro] Starting intro flow...</color>");

        while (DialogueManager.instance == null)
        {
            yield return null;
        }
        Debug.Log("<color=cyan>[DayIntro] DialogueManager found</color>");

        if (dayDialogueDatabase == null)
        {
            Debug.LogError("<color=red>[DayIntro] STOPPED: dayDialogueDatabase is NULL!</color>");
            introFlowStarted = false;
            yield break;
        }

        if (stopAnyExistingDialogueBeforeFlow && DialogueManager.instance.dialogueIsPlaying)
        {
            DialogueManager.instance.StopDialogue();
            yield return null;
        }

        GameDayProgress progress = ResolveProgress();
        int day = progress.CurrentDay;
        Debug.Log($"<color=cyan>[DayIntro] Current day: {day}</color>");

        if (!alwaysPlayIntro && progress.IsIntroDone(day))
        {
            Debug.LogWarning($"<color=yellow>[DayIntro] STOPPED: Day {day} intro already done! Press F1 to reset or enable 'Always Play Intro' for testing.</color>");
            introFlowStarted = false;
            yield break;
        }

        if (alwaysPlayIntro)
        {
            Debug.Log("<color=cyan>[DayIntro] Testing mode: Always Play Intro is enabled</color>");
        }

        if (!dayDialogueDatabase.TryGetEntry(day, out DayDialogueEntry entry) || entry.introDialogue == null)
        {
            Debug.LogWarning($"<color=red>[DayIntro] STOPPED: No intro dialogue configured for day {day}.</color>");
            introFlowStarted = false;
            yield break;
        }

        Debug.Log($"<color=green>[DayIntro] Starting intro sequence for Day {day}!</color>");

        // Disable player control during intro
        if (player != null)
        {
            player.enabled = false;
            Debug.Log("<color=cyan>[DayIntro] Player disabled</color>");
        }

        // Step 1: Show day text on black screen (WakeUpEffect's black screen is already visible)
        yield return PlayDayTextSequence(day);

        // Step 2: After day text fades out, fade the black screen away (wake up effect)
        if (wakeUpEffect != null)
        {
            yield return wakeUpEffect.PlayAndWait();

            // Wait an extra frame to ensure the wake up effect is fully complete
            yield return null;
        }

        // Step 3: Small delay to ensure screen is fully visible before dialogue starts
        if (delayAfterWakeUpBeforeDialogue > 0f)
        {
            yield return new WaitForSeconds(delayAfterWakeUpBeforeDialogue);
        }

        // Step 4: Start dialogue (screen should be fully visible now)

        DialogueManager.instance.dialogueSystemOffEvent -= OnDialogueEnded;
        DialogueManager.instance.dialogueSystemOffEvent += OnDialogueEnded;

        startedIntroThisSession = true;
        startedDay = day;

        DialogueManager.instance.EnterDialogueMode(entry.introDialogue, entry.introFileType);
    }

    private void OnDialogueEnded()
    {
        if (!startedIntroThisSession)
        {
            return;
        }

        startedIntroThisSession = false;
        ResolveProgress().MarkIntroDone(startedDay);

        // Re-enable player control
        if (player != null)
        {
            player.enabled = true;
            Debug.Log("<color=cyan>[DayIntro] Player enabled</color>");
        }

        if (unlockPhonesAfterIntro)
        {
            Phone[] phones = FindObjectsByType<Phone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < phones.Length; i++)
            {
                phones[i].UnlockPhoneInteraction();
            }
        }

        introFlowStarted = false;
    }

    private GameDayProgress ResolveProgress()
    {
        if (GameDayProgress.Instance != null)
        {
            return GameDayProgress.Instance;
        }

        GameObject progressObject = new GameObject("GameDayProgress");
        return progressObject.AddComponent<GameDayProgress>();
    }

    private void OnDisable()
    {
        if (DialogueManager.instance != null)
        {
            DialogueManager.instance.dialogueSystemOffEvent -= OnDialogueEnded;
        }
    }

    private void InitializeDayTextState()
    {
        if (dayTextGroup == null)
        {
            return;
        }

        dayTextGroup.alpha = 0f;
        dayTextGroup.gameObject.SetActive(false);
    }

    private System.Collections.IEnumerator PlayDayTextSequence(int day)
    {
        if (dayTextGroup == null)
        {
            yield break;
        }

        if (dayText != null)
        {
            dayText.text = string.Format(dayTextFormat, day);
        }

        dayTextGroup.gameObject.SetActive(true);
        yield return FadeCanvasGroup(dayTextGroup, 0f, 1f, dayTextFadeInDuration);

        if (dayTextHoldDuration > 0f)
        {
            yield return new WaitForSeconds(dayTextHoldDuration);
        }

        yield return FadeCanvasGroup(dayTextGroup, 1f, 0f, dayTextFadeOutDuration);
        dayTextGroup.gameObject.SetActive(false);
    }

    private static System.Collections.IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null)
        {
            yield break;
        }

        if (duration <= 0f)
        {
            group.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            group.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }

        group.alpha = to;
    }
}
