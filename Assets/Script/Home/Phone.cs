using UnityEngine;
using HarmonyDialogueSystem;
using TMPro;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider))]
public class Phone : MonoBehaviour
{
    private enum NamePromptMode
    {
        None,
        BeforeDialogue,
        DuringDialogue
    }

    [Header("Interaction")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private bool testInteractAnywhere = true;

    [Header("Opening Flow")]
    [SerializeField] private bool startLocked = true;
    [SerializeField] private bool unlockAfterOpeningDialogueEnds = false;
    [SerializeField] private bool playRingWhenUnlocked = true;
    [SerializeField] private float delayBeforeRingAfterIntro = 5f;
    [SerializeField] private AudioSource ringAudioSource;
    [SerializeField] private bool stopRingOnInteract = true;
    [SerializeField] private bool onlyInteractWhileRinging = true;

    [Header("Dialogue")]
    [SerializeField] private FileTypeUsed fileTypeUsed = FileTypeUsed.TXT;
    [SerializeField] private TextAsset inkJSON;
    [SerializeField] private TextAsset txtFile;

    [Header("Day Dialogue")]
    [SerializeField] private bool useDayDialogueDatabase = false;
    [SerializeField] private DayDialogueDatabase dayDialogueDatabase;
    [SerializeField] private bool unlockWhenTodayIntroDone = true;

    [Header("Player Name Input")]
    [SerializeField] private bool askPlayerNameBeforeDialogue = true;
    [SerializeField] private string inkPlayerNameVariable = "player_name";
    [SerializeField] private string defaultPlayerName = "Player";
    [SerializeField] private GameObject nameInputPanel;
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private KeyCode confirmNameKey = KeyCode.Return;
    [SerializeField] private bool rememberPlayerName = true;
    [SerializeField] private bool askNameDuringDialogueCommand = true;
    [SerializeField] private string askNameCommand = "ASK_NAME";

    private bool playerInRange;
    private bool waitingForName;
    private bool hasPromptedNameForCurrentDialogue;
    private bool interactionUnlocked;
    private bool waitingForOpeningDialogueToEnd;
    private bool unlockSequenceRunning;
    private int activeDialogueDay;
    private NamePromptMode currentPromptMode;
    private DialogueManager dialogueManager;
    private Coroutine delayedUnlockRoutine;

    private const string PlayerNamePrefsKey = "DGD1_PlayerName";

    public KeyCode InteractKey => interactKey;
    public bool IsWaitingForName => waitingForName;

    public bool CanShowInteractPrompt()
    {
        if (!interactionUnlocked || waitingForName)
        {
            return false;
        }

        if (DialogueManager.instance != null && DialogueManager.instance.dialogueIsPlaying)
        {
            return false;
        }

        // Only allow interaction while ringing (if enabled)
        if (onlyInteractWhileRinging && !IsRinging())
        {
            return false;
        }

        return true;
    }

    public bool CanShowInteractPromptForRaycast()
    {
        // Used by raycast-based detection (Player.cs)
        // Doesn't check playerInRange since raycast already confirmed line of sight
        if (!interactionUnlocked)
        {
            return false;
        }

        if (waitingForName)
        {
            return false;
        }

        if (DialogueManager.instance != null && DialogueManager.instance.dialogueIsPlaying)
        {
            return false;
        }

        // Only allow interaction while ringing (if enabled)
        if (onlyInteractWhileRinging && !IsRinging())
        {
            return false;
        }

        return true;
    }

    private void Awake()
    {
        playerInRange = false;
        waitingForName = false;
        hasPromptedNameForCurrentDialogue = false;
        
        // Determine initial lock state
        if (startLocked)
        {
            interactionUnlocked = false;
            waitingForOpeningDialogueToEnd = unlockAfterOpeningDialogueEnds;
        }
        else
        {
            interactionUnlocked = true;
            waitingForOpeningDialogueToEnd = false;
        }
        
        unlockSequenceRunning = false;
        activeDialogueDay = 1;
        currentPromptMode = NamePromptMode.None;

        Debug.Log($"<color=cyan>[Phone] Awake on {gameObject.name}. startLocked={startLocked}, unlockAfterOpeningDialogueEnds={unlockAfterOpeningDialogueEnds}, interactionUnlocked={interactionUnlocked}, waitingForOpeningDialogueToEnd={waitingForOpeningDialogueToEnd}</color>");

        if (nameInputPanel != null)
        {
            nameInputPanel.SetActive(false);
        }

        TryBindDialogueManager();
        RefreshUnlockStateFromProgress();
    }

    private void Reset()
    {
        Collider c = GetComponent<Collider>();
        if (c != null)
        {
            c.isTrigger = true;
        }
    }

    private void Update()
    {
        if (dialogueManager == null)
        {
            TryBindDialogueManager();
        }

        if (waitingForName)
        {
            // Debug: Check if input is being received
            if (Input.anyKeyDown)
            {
                Debug.Log($"[Phone] Key pressed while waiting for name. Confirm key ({confirmNameKey}) pressed: {Input.GetKeyDown(confirmNameKey)}");
            }

            if (Input.GetKeyDown(confirmNameKey) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                ConfirmNameAndStartDialogue();
            }

            return;
        }

        if (!Input.GetKeyDown(interactKey))
        {
            return;
        }

        if (!interactionUnlocked)
        {
            return;
        }

        // Only allow interaction while ringing (if enabled)
        if (onlyInteractWhileRinging && !IsRinging())
        {
            return;
        }

        if (!testInteractAnywhere && !playerInRange)
        {
            return;
        }

        if (ShouldAskName())
        {
            ShowNameInput(NamePromptMode.BeforeDialogue);
        }
        else
        {
            StartPhoneDialogue(GetStoredOrDefaultName());
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInRange = false;
        }
    }

    private void StartPhoneDialogue()
    {
        StartPhoneDialogue(GetStoredOrDefaultName());
    }

    private void StartPhoneDialogue(string playerName)
    {
        hasPromptedNameForCurrentDialogue = false;

        if (stopRingOnInteract)
        {
            StopRinging();
        }

        if (DialogueManager.instance == null)
        {
            Debug.LogError("DialogueManager is missing in the scene.");
            return;
        }

        if (DialogueManager.instance.dialogueIsPlaying)
        {
            return;
        }

        FileTypeUsed resolvedType = ResolveFileType();
        TextAsset dialogueAsset = ResolveDialogueAsset(resolvedType);

        if (dialogueAsset == null)
        {
            Debug.LogWarning("Phone has no dialogue file assigned for the selected type.");
            return;
        }

        if (resolvedType == FileTypeUsed.Ink)
        {
            DialogueManager.instance.SetPendingInkVariable(inkPlayerNameVariable, playerName);
        }

        DialogueManager.instance.EnterDialogueMode(dialogueAsset, resolvedType);
    }

    private bool ShouldAskName()
    {
        return askPlayerNameBeforeDialogue && fileTypeUsed == FileTypeUsed.Ink;
    }

    private void ShowNameInput(NamePromptMode promptMode)
    {
        if (nameInputPanel == null || nameInputField == null)
        {
            if (promptMode == NamePromptMode.BeforeDialogue)
            {
                StartPhoneDialogue(GetStoredOrDefaultName());
            }
            else if (promptMode == NamePromptMode.DuringDialogue && DialogueManager.instance != null)
            {
                DialogueManager.instance.SetPendingInkVariable(inkPlayerNameVariable, GetStoredOrDefaultName());
                DialogueManager.instance.ResumeAfterExternalInput();
            }

            return;
        }

        currentPromptMode = promptMode;
        waitingForName = true;
        hasPromptedNameForCurrentDialogue = true;
        nameInputPanel.SetActive(true);

        // Unlock and show cursor for input (Confined keeps cursor in game window)
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;

        // Ensure input field is properly focused
        if (nameInputField != null)
        {
            nameInputField.text = GetStoredOrDefaultName();

            // Use Invoke to delay focus slightly to ensure UI is ready
            StartCoroutine(FocusInputFieldDelayed());
        }
    }

    public void ConfirmNameAndStartDialogue()
    {
        Debug.Log("[Phone] ConfirmNameAndStartDialogue called");

        if (!waitingForName)
        {
            Debug.LogWarning("[Phone] ConfirmNameAndStartDialogue called but not waiting for name!");
            return;
        }

        string rawName = nameInputField != null ? nameInputField.text : string.Empty;
        string finalName = string.IsNullOrWhiteSpace(rawName) ? defaultPlayerName : rawName.Trim();

        if (rememberPlayerName)
        {
            PlayerPrefs.SetString(PlayerNamePrefsKey, finalName);
            PlayerPrefs.Save();
        }

        waitingForName = false;

        if (nameInputPanel != null)
        {
            nameInputPanel.SetActive(false);
        }

        // Keep cursor unlocked and visible for dialogue choices
        // Cursor will be locked when dialogue ends (in OnAnyDialogueEnded)
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;

        if (currentPromptMode == NamePromptMode.DuringDialogue)
        {
            if (DialogueManager.instance != null)
            {
                DialogueManager.instance.SetPendingInkVariable(inkPlayerNameVariable, finalName);
                DialogueManager.instance.ResumeAfterExternalInput();
            }
        }
        else
        {
            StartPhoneDialogue(finalName);
        }

        currentPromptMode = NamePromptMode.None;
    }

    public void CancelNameInput()
    {
        waitingForName = false;

        if (nameInputPanel != null)
        {
            nameInputPanel.SetActive(false);
        }

        // Re-lock cursor after cancel (since dialogue won't start)
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (currentPromptMode == NamePromptMode.DuringDialogue && DialogueManager.instance != null)
        {
            DialogueManager.instance.ResumeAfterExternalInput();
        }

        currentPromptMode = NamePromptMode.None;
    }

    private string GetStoredOrDefaultName()
    {
        if (rememberPlayerName && PlayerPrefs.HasKey(PlayerNamePrefsKey))
        {
            string storedName = PlayerPrefs.GetString(PlayerNamePrefsKey);
            if (!string.IsNullOrWhiteSpace(storedName))
            {
                return storedName;
            }
        }

        return defaultPlayerName;
    }

    private FileTypeUsed ResolveFileType()
    {
        if (TryGetTodayDayEntry(out DayDialogueEntry entry))
        {
            return entry.phoneFileType;
        }

#if USE_INK
        return fileTypeUsed;
#else
        if (fileTypeUsed == FileTypeUsed.Ink)
        {
            Debug.LogWarning("USE_INK is disabled. Falling back to TXT dialogue on Phone.");
            return FileTypeUsed.TXT;
        }

        return fileTypeUsed;
#endif
    }

    private TextAsset ResolveDialogueAsset(FileTypeUsed resolvedType)
    {
        if (TryGetTodayDayEntry(out DayDialogueEntry entry))
        {
            return entry.phoneDialogue;
        }

        if (resolvedType == FileTypeUsed.Ink)
        {
            return inkJSON;
        }

        return txtFile;
    }

    private void TryBindDialogueManager()
    {
        if (dialogueManager != null || DialogueManager.instance == null)
        {
            return;
        }

        dialogueManager = DialogueManager.instance;
        dialogueManager.dialogueCommandEvent += OnDialogueCommand;
        dialogueManager.dialogueSystemOnEvent += OnAnyDialogueStarted;
        dialogueManager.dialogueSystemOffEvent += OnAnyDialogueEnded;

        if (unlockAfterOpeningDialogueEnds && dialogueManager.dialogueIsPlaying)
        {
            waitingForOpeningDialogueToEnd = true;
        }
    }

    private void OnAnyDialogueStarted()
    {
        // DialogueManager now handles cursor unlocking
    }

    private void OnAnyDialogueEnded()
    {
        // DialogueManager now handles cursor locking
        Debug.Log($"<color=cyan>[Phone] OnAnyDialogueEnded. waitingForOpeningDialogueToEnd={waitingForOpeningDialogueToEnd}</color>");

        if (!waitingForOpeningDialogueToEnd)
        {
            return;
        }

        GameDayProgress progress = GameDayProgress.Instance;
        if (progress != null)
        {
            progress.MarkIntroDone(progress.CurrentDay);
        }

        BeginUnlockSequenceAfterIntro();
    }

    public void UnlockPhoneInteraction()
    {
        BeginUnlockSequenceAfterIntro();
    }

    public void LockPhoneInteraction()
    {
        waitingForOpeningDialogueToEnd = false;
        unlockSequenceRunning = false;

        if (delayedUnlockRoutine != null)
        {
            StopCoroutine(delayedUnlockRoutine);
            delayedUnlockRoutine = null;
        }

        interactionUnlocked = false;
        StopRinging();
    }

    public void TriggerInteraction()
    {
        if (!interactionUnlocked)
        {
            return;
        }

        // Only allow interaction while ringing (if enabled)
        if (onlyInteractWhileRinging && !IsRinging())
        {
            return;
        }

        if (ShouldAskName())
        {
            ShowNameInput(NamePromptMode.BeforeDialogue);
        }
        else
        {
            StartPhoneDialogue(GetStoredOrDefaultName());
        }
    }

    private void RefreshUnlockStateFromProgress()
    {
        if (!unlockWhenTodayIntroDone)
        {
            return;
        }

        GameDayProgress progress = GameDayProgress.Instance;
        if (progress == null)
        {
            return;
        }

        if (progress.IsIntroDone(progress.CurrentDay))
        {
            if (DialogueManager.instance != null && DialogueManager.instance.dialogueIsPlaying)
            {
                waitingForOpeningDialogueToEnd = true;
                return;
            }

            BeginUnlockSequenceAfterIntro();
        }
    }

    private void BeginUnlockSequenceAfterIntro()
    {
        Debug.Log($"<color=cyan>[Phone] BeginUnlockSequenceAfterIntro called. interactionUnlocked={interactionUnlocked}, unlockSequenceRunning={unlockSequenceRunning}</color>");

        waitingForOpeningDialogueToEnd = false;

        if (interactionUnlocked || unlockSequenceRunning)
        {
            Debug.LogWarning($"<color=yellow>[Phone] Already unlocked or running! Skipping.</color>");
            return;
        }

        if (delayedUnlockRoutine != null)
        {
            StopCoroutine(delayedUnlockRoutine);
        }

        Debug.Log($"<color=green>[Phone] Starting delayed unlock routine with {delayBeforeRingAfterIntro}s delay</color>");
        delayedUnlockRoutine = StartCoroutine(DelayedUnlockRoutine());
    }

    private System.Collections.IEnumerator DelayedUnlockRoutine()
    {
        unlockSequenceRunning = true;
        Debug.Log($"<color=cyan>[Phone] DelayedUnlockRoutine started. Waiting {delayBeforeRingAfterIntro}s...</color>");

        float delay = Mathf.Max(0f, delayBeforeRingAfterIntro);
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        interactionUnlocked = true;
        unlockSequenceRunning = false;
        delayedUnlockRoutine = null;

        Debug.Log($"<color=green>[Phone] Phone interaction UNLOCKED! playRingWhenUnlocked={playRingWhenUnlocked}</color>");

        if (playRingWhenUnlocked)
        {
            StartRinging();
        }
    }

    private bool TryGetTodayDayEntry(out DayDialogueEntry entry)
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

        activeDialogueDay = progress.CurrentDay;
        return dayDialogueDatabase.TryGetEntry(activeDialogueDay, out entry) && entry.phoneDialogue != null;
    }

    private void StartRinging()
    {
        if (ringAudioSource != null && !ringAudioSource.isPlaying)
        {
            Debug.Log("<color=green>[Phone] Starting phone ring!</color>");
            ringAudioSource.loop = true; // Ensure it loops
            ringAudioSource.Play();
        }
        else if (ringAudioSource == null)
        {
            Debug.LogWarning("<color=red>[Phone] ringAudioSource is NULL! Cannot play ring sound.</color>");
        }
        else
        {
            Debug.LogWarning("<color=yellow>[Phone] Ring already playing.</color>");
        }
    }

    private void StopRinging()
    {
        if (ringAudioSource != null && ringAudioSource.isPlaying)
        {
            Debug.Log("<color=yellow>[Phone] Stopping phone ring.</color>");
            ringAudioSource.Stop();
        }
    }

    private bool IsRinging()
    {
        return ringAudioSource != null && ringAudioSource.isPlaying;
    }

    private System.Collections.IEnumerator FocusInputFieldDelayed()
    {
        // Wait one frame for UI to be ready
        yield return null;

        if (nameInputField != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(nameInputField.gameObject);
            nameInputField.ActivateInputField();
            nameInputField.Select();
        }
    }

    private void OnDialogueCommand(string command)
    {
        if (!askNameDuringDialogueCommand)
        {
            return;
        }

        if (!string.Equals(command, askNameCommand, System.StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (hasPromptedNameForCurrentDialogue)
        {
            if (DialogueManager.instance != null)
            {
                DialogueManager.instance.SetPendingInkVariable(inkPlayerNameVariable, GetStoredOrDefaultName());
                DialogueManager.instance.ResumeAfterExternalInput();
            }

            return;
        }

        ShowNameInput(NamePromptMode.DuringDialogue);
    }

    private void OnDisable()
    {
        if (delayedUnlockRoutine != null)
        {
            StopCoroutine(delayedUnlockRoutine);
            delayedUnlockRoutine = null;
        }

        if (dialogueManager != null)
        {
            dialogueManager.dialogueCommandEvent -= OnDialogueCommand;
            dialogueManager.dialogueSystemOnEvent -= OnAnyDialogueStarted;
            dialogueManager.dialogueSystemOffEvent -= OnAnyDialogueEnded;
        }
    }
}
