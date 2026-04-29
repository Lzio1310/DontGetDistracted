using UnityEngine;
using HarmonyDialogueSystem;

public class TV : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField] private bool useDayDialogueDatabase = true;
    [SerializeField] private DayDialogueDatabase dayDialogueDatabase;

    [Header("Settings")]
    [SerializeField] private bool requireDialogueToInteract = true;

    private DialogueManager dialogueManager;

    private void Start()
    {
        TryBindDialogueManager();
    }

    private void Update()
    {
        if (dialogueManager == null)
        {
            TryBindDialogueManager();
        }
    }

    public void Interact()
    {
        if (DialogueManager.instance == null)
        {
            Debug.LogError("[TV] DialogueManager is missing in the scene.");
            return;
        }

        if (DialogueManager.instance.dialogueIsPlaying)
        {
            Debug.LogWarning("[TV] Dialogue is already playing.");
            return;
        }

        if (!TryGetTodayTVEntry(out DayDialogueEntry entry))
        {
            if (requireDialogueToInteract)
            {
                Debug.LogWarning("[TV] No day dialogue configured for TV.");
                return;
            }

            Debug.Log("<color=cyan>[TV] TV interaction - no day dialogue configured.</color>");
            return;
        }

        FileTypeUsed resolvedType = entry.tvFileType;
        TextAsset dialogueAsset = entry.tvDialogue;

        if (dialogueAsset == null)
        {
            if (requireDialogueToInteract)
            {
                Debug.LogWarning("[TV] No dialogue configured for TV.");
                return;
            }
            else
            {
                Debug.Log("<color=cyan>[TV] TV interaction - no dialogue configured.</color>");
                return;
            }
        }

#if !USE_INK
        if (resolvedType == FileTypeUsed.Ink)
        {
            Debug.LogWarning("[TV] USE_INK is disabled. TV day dialogue must use TXT.");
            return;
        }
#endif

        Debug.Log($"<color=green>[TV] Starting TV dialogue for Day {GetCurrentDay()}</color>");
        DialogueManager.instance.EnterDialogueMode(dialogueAsset, resolvedType);
    }

    private bool TryGetTodayTVEntry(out DayDialogueEntry entry)
    {
        entry = null;

        if (!useDayDialogueDatabase || dayDialogueDatabase == null)
        {
            return false;
        }

        GameDayProgress progress = GameDayProgress.Instance;
        if (progress == null)
        {
            return false;
        }

        int currentDay = progress.CurrentDay;
        return dayDialogueDatabase.TryGetEntry(currentDay, out entry) && entry.tvDialogue != null;
    }

    private int GetCurrentDay()
    {
        GameDayProgress progress = GameDayProgress.Instance;
        return progress != null ? progress.CurrentDay : 1;
    }

    private void TryBindDialogueManager()
    {
        if (dialogueManager != null || DialogueManager.instance == null)
        {
            return;
        }

        dialogueManager = DialogueManager.instance;
    }
}
