using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using CookingSystem.Core;
using HarmonyDialogueSystem;
using System;

public class CustomerNPCScript : MonoBehaviour, IInteractable
{
    [Header("NPC Components")]
    [SerializeField] private NavMeshAgent navAgent;
    [SerializeField] private Animator animator;

    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 1.5f;
    [SerializeField] private float stoppingDistance = 0.5f;

    [Header("Restaurant Waypoints")]
    [SerializeField] private Transform entranceDoor;
    [SerializeField] private Transform orderCounter;
    [SerializeField] private Transform assignedTable;
    [SerializeField] private Transform assignedTrayPlacementPoint;

    [Header("NPC Behavior")]
    [SerializeField] private float waitTimeAtTable = 30f;
    [SerializeField] private float leaveAfterServeDelay = 5f;
    [SerializeField] private float maxWaitForOrderBeforeLeave = 45f;
    [SerializeField] private float maxWaitForFoodBeforeLeave = 45f;
    [SerializeField] private float angryReactionDurationBeforeLeave = 1.2f;
    [SerializeField] private float navMeshRecoverRadius = 2f;
    [SerializeField] private bool instantSit = true;
    [SerializeField] private bool alignHipsToSeatPoint = true;
    [SerializeField] private float seatHeightOffset = 0f;
    [SerializeField] private string seatedIdleStateName = "Base Layer.Sitting Idle";

    [Header("NPC Dialogue")]
    [SerializeField] private TextAsset sharedDialogueAsset;
    [SerializeField] private FileTypeUsed sharedDialogueFileType = FileTypeUsed.Ink;
    [SerializeField] private string anomalyTriggerCommand = "ANOMALY_ATTACK_TRIGGER";
    [SerializeField] private string anomalyQuestionAskedCommand = "ANOMALY_QUESTION_ASKED";
    [SerializeField]
    private List<string> anomalyQuestionTriggerCommands = new List<string>
    {
        "ANOMALY_Q_WEIRD_FOOD",
        "ANOMALY_Q_BODY",
        "ANOMALY_Q_SOUND",
        "ANOMALY_Q_FEELING"
    };
    [SerializeField] private string anomalyTriggerInkBoolVariable = "anomaly_attack_triggered";
    [SerializeField] private string inkIsAnomalyVariable = "is_anomaly_customer";
    [SerializeField] private string inkAnomalyQuestionCountVariable = "anomaly_question_count";
    [SerializeField] private string inkAnomalyReactionStageVariable = "anomaly_reaction_stage";
    [SerializeField] private string inkAnomalyFoodSignVariable = "anomaly_sign_food";
    [SerializeField] private string inkAnomalySoundSignVariable = "anomaly_sign_sound";
    [SerializeField] private string inkAnomalyBodySignVariable = "anomaly_sign_body";
    [SerializeField] private string inkAnomalyEntranceSignVariable = "anomaly_sign_entrance";
    [SerializeField] private bool normalNpcLeaveOnRepeatedQuestion = true;
    [SerializeField, Min(1)] private int normalNpcLeaveAfterQuestionCount = 3;

    // Animator parameters
    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");
    private static readonly int IsSittingHash = Animator.StringToHash("isSitting");
    private static readonly int SitTriggerHash = Animator.StringToHash("Sit");
    private static readonly int StandTriggerHash = Animator.StringToHash("Stand");
    private static readonly int AngryTriggerHash = Animator.StringToHash("Angry");
    private static readonly int HappyTriggerHash = Animator.StringToHash("Happy");

    // NPC State
    private enum NPCState
    {
        WalkingToEntrance,
        WalkingToCounter,
        WaitingForOrder,
        WalkingToTable,
        Seated,
        Eating,
        WalkingToExit,
        Exiting
    }

    private NPCState currentState;
    private float stateTimer;
    private bool orderConfirmed = false;
    private bool hasReceivedCorrectTray = false;
    private TrayScript servedTray;
    private Plate servedPlate;
    private System.Action<Transform> onTableFreed;
    private List<ProductData> expectedOrderItems = new List<ProductData>();
    private int seatedIdleStateHash;
    private bool longWaitLeaveNotified;
    private bool isProcessingLongWaitLeave;
    private DialogueManager activeDialogueManager;
    private bool ownsActiveDialogueSession;
    private bool triggerQuestionDetectedInDialogue;
    private bool forceReactionAfterDialogue;
    private bool behaviorOverrideActive;
    private int normalTriggeredQuestionCount;
    private bool isLeavingFromDialogueReaction;
    private bool dialogueInteractionLocked;

    public event System.Action<CustomerNPCScript> WrongTrayServedEvent;
    public event System.Action<CustomerNPCScript> CorrectTrayServedEvent;
    public event System.Action<CustomerNPCScript> LongWaitLeaveEvent;

    void Start()
    {
        InitializeNPC();
    }

    void Update()
    {
        UpdateNPCBehavior();
        UpdateAnimationParameters();
    }

    private void InitializeNPC()
    {
        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        if (navAgent != null)
        {
            navAgent.speed = walkSpeed;
            navAgent.stoppingDistance = stoppingDistance;
        }

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        seatedIdleStateHash = Animator.StringToHash(seatedIdleStateName);

        if (animator != null)
            animator.applyRootMotion = false;

        currentState = NPCState.WalkingToEntrance;

        if (entranceDoor != null)
        {
            MoveToTarget(entranceDoor.position);
        }
    }

    private void UpdateAnimationParameters()
    {
        if (animator == null) return;

        bool isWalking = false;

        if (navAgent != null && navAgent.enabled)
        {
            float speed = navAgent.velocity.magnitude;
            isWalking = speed > 0.1f;
        }

        animator.SetBool(IsWalkingHash, isWalking);
        animator.SetBool(IsSittingHash, currentState == NPCState.Seated || currentState == NPCState.Eating);
    }

    private void UpdateNPCBehavior()
    {
        if (behaviorOverrideActive)
        {
            return;
        }

        stateTimer += Time.deltaTime;

        switch (currentState)
        {
            case NPCState.WalkingToEntrance:
                if (HasReachedDestination())
                {
                    TransitionToState(NPCState.WalkingToCounter);
                }
                break;

            case NPCState.WalkingToCounter:
                if (HasReachedDestination())
                {
                    TransitionToState(NPCState.WaitingForOrder);
                }
                break;

            case NPCState.WaitingForOrder:
                if (orderConfirmed && assignedTable != null)
                {
                    TransitionToState(NPCState.WalkingToTable);
                }
                else if (stateTimer >= maxWaitForOrderBeforeLeave)
                {
                    TriggerLongWaitLeave();
                }
                break;

            case NPCState.WalkingToTable:
                if (HasReachedDestination())
                {
                    TransitionToState(NPCState.Seated);
                }
                break;

            case NPCState.Seated:
                if (hasReceivedCorrectTray && stateTimer > leaveAfterServeDelay)
                {
                    TransitionToState(NPCState.WalkingToExit);
                }
                else if (!hasReceivedCorrectTray && stateTimer >= maxWaitForFoodBeforeLeave)
                {
                    TriggerLongWaitLeave();
                }
                break;

            case NPCState.Eating:
                if (stateTimer > waitTimeAtTable)
                {
                    TransitionToState(NPCState.WalkingToExit);
                }
                break;

            case NPCState.WalkingToExit:
                if (HasReachedDestination())
                {
                    TransitionToState(NPCState.Exiting);
                }
                break;

            case NPCState.Exiting:
                FreeAssignedTable();
                Destroy(gameObject, 1f);
                break;
        }
    }

    private void TransitionToState(NPCState newState)
    {
        currentState = newState;
        stateTimer = 0f;

        switch (newState)
        {
            case NPCState.WalkingToCounter:

                MoveToTarget(orderCounter.position);

                break;

            case NPCState.WaitingForOrder:
                longWaitLeaveNotified = false;
                isProcessingLongWaitLeave = false;

                if (navAgent != null)
                    navAgent.isStopped = true;

                break;

            case NPCState.WalkingToTable:

                if (navAgent != null)
                {
                    navAgent.isStopped = false;
                    MoveToTarget(assignedTable.position);
                }

                break;

            case NPCState.Seated:

                if (navAgent != null && navAgent.enabled)
                {
                    navAgent.isStopped = true;
                    navAgent.ResetPath();
                    navAgent.velocity = Vector3.zero;

                    SnapToAssignedSeat();

                    // 🔴 TẮT NavMeshAgent để tránh Obstacle Avoidance
                    navAgent.enabled = false;
                }
                else
                {
                    SnapToAssignedSeat();
                }

                HandleSitAnimation();

                break;

            case NPCState.WalkingToExit:
                RemoveServedFoodFromTray();

                // 🔴 BẬT LẠI NavMeshAgent
                if (navAgent != null)
                {
                    navAgent.enabled = true;
                    EnsureAgentOnNavMesh();
                    navAgent.isStopped = false;
                }

                if (animator != null)
                    animator.SetTrigger(StandTriggerHash);

                MoveToTarget(entranceDoor.position);

                break;
        }
    }

    private void SnapToAssignedSeat()
    {
        if (assignedTable == null)
            return;

        Vector3 seatPosition = assignedTable.position + assignedTable.up * seatHeightOffset;

        // Keep NavMeshAgent and Transform synced to avoid one-frame floating before sit animation.
        if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
        {
            navAgent.Warp(seatPosition);
        }

        transform.position = seatPosition;

        Vector3 lookDir = assignedTable.forward;
        lookDir.y = 0f;

        if (lookDir.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }

    private void HandleSitAnimation()
    {
        if (animator == null)
            return;

        animator.ResetTrigger(SitTriggerHash);
        animator.ResetTrigger(StandTriggerHash);
        animator.ResetTrigger(AngryTriggerHash);
        animator.ResetTrigger(HappyTriggerHash);

        bool playedInstantSit = false;

        if (instantSit && seatedIdleStateHash != 0 && animator.HasState(0, seatedIdleStateHash))
        {
            animator.Play(seatedIdleStateHash, 0, 0f);
            animator.Update(0f);
            playedInstantSit = true;
        }

        if (playedInstantSit)
        {
            if (alignHipsToSeatPoint)
            {
                AlignRootToSeatPoint();
            }
            return;
        }

        animator.SetTrigger(SitTriggerHash);
    }

    private void AlignRootToSeatPoint()
    {
        if (assignedTable == null || animator == null)
            return;

        Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        if (hips == null)
            return;

        Vector3 hipsTargetPosition = assignedTable.position + assignedTable.up * seatHeightOffset;
        Vector3 rootOffsetFromHips = transform.position - hips.position;
        Vector3 alignedRootPosition = hipsTargetPosition + rootOffsetFromHips;

        if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
        {
            navAgent.Warp(alignedRootPosition);
        }

        transform.position = alignedRootPosition;
    }

    private void EnsureAgentOnNavMesh()
    {
        if (navAgent == null || !navAgent.enabled || navAgent.isOnNavMesh)
            return;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, navMeshRecoverRadius, NavMesh.AllAreas))
        {
            navAgent.Warp(navHit.position);
        }
    }

    private void MoveToTarget(Vector3 targetPosition)
    {
        if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = false;
            navAgent.SetDestination(targetPosition);
        }
    }

    private bool HasReachedDestination()
    {
        if (navAgent == null || !navAgent.enabled || !navAgent.isOnNavMesh)
            return false;

        return !navAgent.pathPending &&
               navAgent.remainingDistance <= navAgent.stoppingDistance &&
               (!navAgent.hasPath || navAgent.velocity.sqrMagnitude == 0f);
    }

    public void ConfirmOrder(Transform table)
    {
        ConfirmOrder(table, null);
    }

    public void ConfirmOrder(Transform table, Transform trayPlacementPoint)
    {
        if (currentState == NPCState.WaitingForOrder)
        {
            orderConfirmed = true;
            assignedTable = table;
            assignedTrayPlacementPoint = trayPlacementPoint;
        }
    }

    public void RegisterTableReturnCallback(System.Action<Transform> callback)
    {
        onTableFreed = callback;
    }

    private void FreeAssignedTable()
    {
        if (assignedTable == null)
            return;

        onTableFreed?.Invoke(assignedTable);
        assignedTable = null;
        assignedTrayPlacementPoint = null;
        onTableFreed = null;
    }

    public void AssignTable(Transform table)
    {
        assignedTable = table;
        assignedTrayPlacementPoint = null;
    }

    public bool TryGetTrayPlacementPose(out Vector3 position, out Quaternion rotation)
    {
        if (assignedTrayPlacementPoint != null)
        {
            position = assignedTrayPlacementPoint.position;
            rotation = assignedTrayPlacementPoint.rotation;
            return true;
        }

        position = Vector3.zero;
        rotation = Quaternion.identity;
        return false;
    }

    public void SetExpectedOrder(List<ProductData> orderItems)
    {
        expectedOrderItems.Clear();
        hasReceivedCorrectTray = false;

        if (orderItems == null || orderItems.Count == 0)
        {
            Debug.LogWarning($"[Customer:{name}] Assigned order is empty.");
            return;
        }

        foreach (ProductData item in orderItems)
        {
            if (item == null)
                continue;

            expectedOrderItems.Add(new ProductData
            {
                id = item.id,
                productName = item.productName,
                price = item.price
            });
        }

        if (expectedOrderItems.Count == 0)
        {
            Debug.LogWarning($"[Customer:{name}] Assigned order has no valid items.");
            return;
        }

        Debug.Log($"[Customer:{name}] Ordered: {BuildOrderSummary(expectedOrderItems)}");
    }

    public bool TryReceiveTray(TrayScript tray)
    {
        if (tray == null)
        {
            Debug.LogWarning($"[Customer:{name}] Received null tray.");
            return false;
        }

        if (expectedOrderItems.Count == 0)
        {
            Debug.LogWarning($"[Customer:{name}] No expected order set before tray handoff.");
            return false;
        }

        if (currentState != NPCState.Seated)
        {
            Debug.LogWarning($"[Customer:{name}] Cannot receive tray while in state {currentState}.");
            return false;
        }

        string expectedSummary = BuildOrderSummary(expectedOrderItems);
        string traySummary = BuildOrderSummary(tray.GetTrayItems());
        Debug.Log($"[Customer:{name}] Checking tray. Expected: {expectedSummary} | Tray: {traySummary}");

        bool isMatch = tray.MatchesOrder(expectedOrderItems, out string mismatchReason);

        if (isMatch)
        {
            hasReceivedCorrectTray = true;
            servedTray = tray;
            servedPlate = tray.GetComponent<Plate>();
            stateTimer = 0f;

            TransitionToState(NPCState.Eating); // 🔥 QUAN TRỌNG

            PlayReactionAnimation(true);
            CorrectTrayServedEvent?.Invoke(this);
        }
        else
        {
            PlayReactionAnimation(false);
            WrongTrayServedEvent?.Invoke(this);
            Debug.LogWarning($"[Customer:{name}] Wrong tray: {mismatchReason}");
        }

        return isMatch;
    }

    private void RemoveServedFoodFromTray()
    {
        if (servedTray == null)
            return;

        List<GameObject> foodObjectsToRemove = new List<GameObject>();
        Transform trayRoot = servedTray.transform;

        for (int i = 0; i < trayRoot.childCount; i++)
        {
            Transform child = trayRoot.GetChild(i);
            if (child == null)
                continue;

            if (child.GetComponent<FoodItem>() != null)
                foodObjectsToRemove.Add(child.gameObject);
        }

        for (int i = 0; i < foodObjectsToRemove.Count; i++)
        {
            Destroy(foodObjectsToRemove[i]);
        }

        servedTray.ClearTray();
        servedTray = null;

        if (servedPlate != null)
        {
            servedPlate.SetServed(false);
            servedPlate = null;
        }
    }

    private string BuildOrderSummary(IReadOnlyList<ProductData> items)
    {
        if (items == null || items.Count == 0)
            return "(empty)";

        Dictionary<string, int> counts = new Dictionary<string, int>();
        Dictionary<string, string> displayNames = new Dictionary<string, string>();

        for (int i = 0; i < items.Count; i++)
        {
            ProductData item = items[i];
            if (item == null)
                continue;

            string key = string.IsNullOrWhiteSpace(item.id) ? item.productName : item.id;
            if (string.IsNullOrWhiteSpace(key))
                continue;

            if (!counts.ContainsKey(key))
            {
                counts[key] = 0;
                displayNames[key] = string.IsNullOrWhiteSpace(item.productName) ? key : item.productName;
            }

            counts[key]++;
        }

        if (counts.Count == 0)
            return "(empty)";

        List<string> parts = new List<string>(counts.Count);
        foreach (var pair in counts)
        {
            string displayName = displayNames.TryGetValue(pair.Key, out string nameText) ? nameText : pair.Key;
            parts.Add($"{pair.Value}x {displayName}");
        }

        return string.Join(", ", parts);
    }

    private void PlayReactionAnimation(bool isHappy)
    {
        if (animator == null)
            return;

        animator.ResetTrigger(AngryTriggerHash);
        animator.ResetTrigger(HappyTriggerHash);

        animator.SetTrigger(isHappy ? HappyTriggerHash : AngryTriggerHash);
    }

    public bool CanStartSharedDialogue()
    {
        if (sharedDialogueAsset == null)
            return false;

        if (DialogueManager.instance == null || DialogueManager.instance.dialogueIsPlaying)
            return false;

        if (dialogueInteractionLocked || behaviorOverrideActive || isLeavingFromDialogueReaction || isProcessingLongWaitLeave)
            return false;

        return IsSeated();
    }

    public bool TryStartSharedDialogue()
    {
        if (!CanStartSharedDialogue())
            return false;

        activeDialogueManager = DialogueManager.instance;
        if (activeDialogueManager == null)
            return false;

        triggerQuestionDetectedInDialogue = false;
        forceReactionAfterDialogue = false;
        PushDialogueRuntimeVariables(resetTriggerState: true);

        activeDialogueManager.dialogueCommandEvent += OnDialogueCommandReceived;
        activeDialogueManager.dialogueSystemOffEvent += OnDialogueEnded;
        ownsActiveDialogueSession = true;

        activeDialogueManager.EnterDialogueMode(sharedDialogueAsset, sharedDialogueFileType);
        return true;
    }

    public void SetSharedDialogue(TextAsset dialogueAsset, FileTypeUsed fileTypeUsed)
    {
        sharedDialogueAsset = dialogueAsset;
        sharedDialogueFileType = fileTypeUsed;
    }

    protected virtual bool ShouldReactToTriggeredQuestion => normalNpcLeaveOnRepeatedQuestion;

    protected virtual void OnTriggeredQuestionAfterDialogue()
    {
        if (!normalNpcLeaveOnRepeatedQuestion)
            return;

        int leaveThreshold = Mathf.Max(1, normalNpcLeaveAfterQuestionCount);
        if (normalTriggeredQuestionCount < leaveThreshold || isLeavingFromDialogueReaction)
            return;

        if (currentState == NPCState.WalkingToExit || currentState == NPCState.Exiting)
            return;

        LockDialogueInteraction();
        StartCoroutine(LeaveAfterDialogueReactionRoutine());
    }

    protected virtual bool IsAnomalyCustomer => false;
    protected virtual bool SupportsForceReactionCommand => false;

    protected virtual bool HasAnomalyFoodSign => false;
    protected virtual bool HasAnomalySoundSign => false;
    protected virtual bool HasAnomalyBodySign => false;
    protected virtual bool HasAnomalyEntranceSign => false;

    public virtual bool ShouldUseAbnormalFoodOrder() => false;

    protected virtual int RegisterTriggeredQuestion()
    {
        normalTriggeredQuestionCount++;
        return normalTriggeredQuestionCount;
    }

    protected virtual int GetTriggeredQuestionCount()
    {
        return normalTriggeredQuestionCount;
    }

    protected virtual int GetDialogueReactionStage(int triggeredQuestionCount)
    {
        if (triggeredQuestionCount <= 0)
            return 0;

        int leaveThreshold = Mathf.Max(1, normalNpcLeaveAfterQuestionCount);
        if (triggeredQuestionCount >= leaveThreshold)
            return 3;

        return triggeredQuestionCount == 1 ? 1 : 2;
    }

    protected void SetBehaviorOverrideActive(bool active)
    {
        behaviorOverrideActive = active;
    }

    protected bool HasForcedDialogueReaction()
    {
        return forceReactionAfterDialogue;
    }

    protected void LockDialogueInteraction()
    {
        dialogueInteractionLocked = true;
    }

    public void SetWaypoints(Transform entrance, Transform counter)
    {
        entranceDoor = entrance;
        orderCounter = counter;
    }

    public bool IsSeated()
    {
        return currentState == NPCState.Seated || currentState == NPCState.Eating;
    }

    public bool CanReceiveFood()
    {
        return currentState == NPCState.Seated && !hasReceivedCorrectTray;
    }

    public bool CanInteract => CanReceiveFood();

    public void Interact(CookingSystem.Core.PlayerInteract player)
    {
        if (player == null || !player.IsHoldingItem) return;
        if (!CanReceiveFood()) return;
        Plate plate = player.HeldItem as Plate;
        if (plate == null) return;
        if (plate.ItemCount == 0) return;

        TrayScript tray = plate.GetComponent<TrayScript>();
        if (tray == null)
            tray = plate.gameObject.AddComponent<TrayScript>();

        tray.ClearTray();

        bool addedAny = false;

        foreach (BaseItem item in plate.GetItems())
        {
            if (item == null) continue;
            if (tray.RegisterItemFromObject(item.gameObject))
                addedAny = true;
        }

        if (!addedAny)
        {
            Debug.Log("[CustomerNPC] Plate không có đồ ăn hợp lệ.");
            return;
        }

        if (TryReceiveTray(tray))
        {
            plate.SetServed(true);
            servedPlate = plate;

            if (TryGetAcceptedTrayPose(out Vector3 position, out Quaternion rotation))
            {
                plate.OnPutDown(position, rotation);
            }
            else
            {
                plate.OnPutDown(plate.transform.position, plate.transform.rotation);
            }

            player.ReleaseItem();
            Debug.Log("[CustomerNPC] NPC đã nhận đồ ăn.");
        }
        else
        {
            Debug.Log("[CustomerNPC] NPC từ chối tray.");
        }
    }

    private bool TryGetAcceptedTrayPose(out Vector3 position, out Quaternion rotation)
    {
        if (TryGetTrayPlacementPose(out position, out rotation))
            return true;

        if (assignedTable != null)
        {
            position = assignedTable.position + assignedTable.up * 0.8f;
            rotation = assignedTable.rotation;
            return true;
        }

        position = transform.position + transform.forward * 0.5f;
        rotation = transform.rotation;
        return false;
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void LeaveRestaurant()
    {
        LockDialogueInteraction();

        if (currentState != NPCState.WalkingToExit && currentState != NPCState.Exiting)
        {
            TransitionToState(NPCState.WalkingToExit);
        }
    }

    public bool IsWaitingForOrder()
    {
        return currentState == NPCState.WaitingForOrder;
    }

    public bool IsWaitingForFoodAtTable()
    {
        return currentState == NPCState.Seated && !hasReceivedCorrectTray;
    }

    public string GetCurrentState()
    {
        return currentState.ToString();
    }

    private void NotifyLongWaitLeave()
    {
        if (longWaitLeaveNotified)
        {
            return;
        }

        longWaitLeaveNotified = true;
        LongWaitLeaveEvent?.Invoke(this);
    }

    private void TriggerLongWaitLeave()
    {
        if (isProcessingLongWaitLeave)
        {
            return;
        }

        LockDialogueInteraction();
        StartCoroutine(LongWaitLeaveRoutine());
    }

    private System.Collections.IEnumerator LongWaitLeaveRoutine()
    {
        isProcessingLongWaitLeave = true;

        NotifyLongWaitLeave();
        PlayReactionAnimation(false);

        float waitDuration = Mathf.Max(0f, angryReactionDurationBeforeLeave);
        if (waitDuration > 0f)
        {
            yield return new WaitForSeconds(waitDuration);
        }

        if (currentState == NPCState.WaitingForOrder || currentState == NPCState.Seated)
        {
            TransitionToState(NPCState.WalkingToExit);
        }

        isProcessingLongWaitLeave = false;
    }

    private void OnDialogueCommandReceived(string command)
    {
        if (!ownsActiveDialogueSession || activeDialogueManager == null)
            return;

        if (IsForceReactionCommand(command))
        {
            forceReactionAfterDialogue = true;
            triggerQuestionDetectedInDialogue = true;
            SetDialogueInkVariable(anomalyTriggerInkBoolVariable, true);
        }
        else if (IsQuestionTriggerCommand(command))
        {
            triggerQuestionDetectedInDialogue = true;
            int questionCount = RegisterTriggeredQuestion();
            int stage = GetDialogueReactionStage(questionCount);

            SetDialogueInkVariable(anomalyTriggerInkBoolVariable, true);
            SetDialogueInkVariable(inkAnomalyQuestionCountVariable, questionCount);
            SetDialogueInkVariable(inkAnomalyReactionStageVariable, stage);
        }

        if (activeDialogueManager.waitingForExternalInput)
        {
            activeDialogueManager.ResumeAfterExternalInput();
        }
    }

    private void OnDialogueEnded()
    {
        if (!ownsActiveDialogueSession)
            return;

        bool shouldReact = ShouldReactToTriggeredQuestion && (forceReactionAfterDialogue || WasTriggerQuestionAsked());
        CleanupDialogueBindings();

        if (shouldReact)
        {
            OnTriggeredQuestionAfterDialogue();
        }
    }

    private bool IsForceReactionCommand(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
            return false;

        return SupportsForceReactionCommand &&
               !string.IsNullOrWhiteSpace(anomalyTriggerCommand) &&
               string.Equals(command, anomalyTriggerCommand, StringComparison.OrdinalIgnoreCase);
    }

    private System.Collections.IEnumerator LeaveAfterDialogueReactionRoutine()
    {
        isLeavingFromDialogueReaction = true;

        PlayReactionAnimation(false);

        float waitDuration = Mathf.Max(0f, angryReactionDurationBeforeLeave);
        if (waitDuration > 0f)
        {
            yield return new WaitForSeconds(waitDuration);
        }

        LeaveRestaurant();
        isLeavingFromDialogueReaction = false;
    }

    private bool IsQuestionTriggerCommand(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
            return false;

        if (!string.IsNullOrWhiteSpace(anomalyQuestionAskedCommand) &&
            string.Equals(command, anomalyQuestionAskedCommand, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        for (int i = 0; i < anomalyQuestionTriggerCommands.Count; i++)
        {
            string configuredCommand = anomalyQuestionTriggerCommands[i];
            if (string.IsNullOrWhiteSpace(configuredCommand))
                continue;

            if (string.Equals(command, configuredCommand, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private bool WasTriggerQuestionAsked()
    {
        if (triggerQuestionDetectedInDialogue)
            return true;

        if (activeDialogueManager == null || string.IsNullOrWhiteSpace(anomalyTriggerInkBoolVariable))
            return false;

        if (!activeDialogueManager.TryGetCurrentInkVariable(anomalyTriggerInkBoolVariable, out object value))
            return false;

        return ConvertInkValueToBool(value);
    }

    private bool ConvertInkValueToBool(object value)
    {
        if (value == null)
            return false;

        if (value is bool boolValue)
            return boolValue;

        if (value is int intValue)
            return intValue != 0;

        if (value is float floatValue)
            return Mathf.Abs(floatValue) > Mathf.Epsilon;

        if (value is string stringValue)
        {
            if (bool.TryParse(stringValue, out bool parsedBool))
                return parsedBool;

            if (int.TryParse(stringValue, out int parsedInt))
                return parsedInt != 0;
        }

        return false;
    }

    private void CleanupDialogueBindings()
    {
        if (activeDialogueManager != null)
        {
            activeDialogueManager.dialogueCommandEvent -= OnDialogueCommandReceived;
            activeDialogueManager.dialogueSystemOffEvent -= OnDialogueEnded;
        }

        activeDialogueManager = null;
        ownsActiveDialogueSession = false;
        triggerQuestionDetectedInDialogue = false;
        forceReactionAfterDialogue = false;
    }

    private void PushDialogueRuntimeVariables(bool resetTriggerState)
    {
        SetDialogueInkVariable(inkIsAnomalyVariable, IsAnomalyCustomer);
        SetDialogueInkVariable(inkAnomalyQuestionCountVariable, GetTriggeredQuestionCount());
        SetDialogueInkVariable(inkAnomalyReactionStageVariable, GetDialogueReactionStage(GetTriggeredQuestionCount()));
        SetDialogueInkVariable(inkAnomalyFoodSignVariable, HasAnomalyFoodSign);
        SetDialogueInkVariable(inkAnomalySoundSignVariable, HasAnomalySoundSign);
        SetDialogueInkVariable(inkAnomalyBodySignVariable, HasAnomalyBodySign);
        SetDialogueInkVariable(inkAnomalyEntranceSignVariable, HasAnomalyEntranceSign);
        SetDialogueInkVariable(anomalyTriggerInkBoolVariable, !resetTriggerState && triggerQuestionDetectedInDialogue);
    }

    private void SetDialogueInkVariable(string variableName, object value)
    {
        if (activeDialogueManager == null || string.IsNullOrWhiteSpace(variableName))
            return;

        activeDialogueManager.SetPendingInkVariable(variableName, value);
        activeDialogueManager.TrySetInkVariable(variableName, value);
    }

    private void OnDisable()
    {
        CleanupDialogueBindings();
    }
}
