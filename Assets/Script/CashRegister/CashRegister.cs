using UnityEngine;
using UnityEngine.InputSystem;
using GinjaGaming.FinalCharacterController;

public class CashRegister : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private Animator drawerAnimator;

    [Header("Interaction")]
    [SerializeField] private CashRegisterUI cashRegisterUI;
    [SerializeField] private bool alwaysShowUI = true;
    [SerializeField] private Transform player;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float interactionDistance = 2f;
    [SerializeField] private bool requireDistanceToOpenUI = true;

    [Header("Focus Requirement")]
    [SerializeField] private bool requireLookAtToOpenUI = true;
    [SerializeField] private float focusRayDistance = 3f;
    [SerializeField] private LayerMask focusRayMask = ~0;
    [SerializeField] private bool ignoreTriggerForFocusRay = true;

    [Header("Interaction Fallback")]
    [SerializeField] private bool allowLookAngleFallback = true;
    [SerializeField, Range(5f, 60f)] private float lookAngleFallback = 20f;

    [Header("Workspace Camera")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float workspaceZoomFov = 45f;
    [SerializeField] private float zoomLerpSpeed = 10f;
    [SerializeField] private bool unlockCursorWhenUsingUI = true;

    [Header("Player Lock")]
    [SerializeField] private PlayerController playerController;

    [Header("Money Blocks (5)")]
    [SerializeField] private GameObject[] moneyBlocks = new GameObject[5];

    private static readonly int OpenTriggerHash = Animator.StringToHash("open");
    private static readonly int CloseTriggerHash = Animator.StringToHash("close");

    private bool isDrawerOpen;
    private bool isUsingRegister;
    private float defaultCameraFov;
    private bool hasDefaultCameraFov;
    private bool isPlayerLocked;
    private bool wasPlayerControllerEnabled;
    private bool wasLocomotionMapEnabled;
    private bool wasThirdPersonMapEnabled;
    private bool wasActionsMapEnabled;

    void Start()
    {
        if (drawerAnimator == null)
            drawerAnimator = GetComponentInChildren<Animator>();

        ResolvePlayerReferences();

        if (playerCamera == null)
        {
            if (playerController != null)
                playerCamera = playerController.GetComponentInChildren<Camera>();

            if (playerCamera == null && player != null)
                playerCamera = player.GetComponentInChildren<Camera>();

            if (playerCamera == null)
                playerCamera = Camera.main;
        }

        if (playerCamera != null)
        {
            defaultCameraFov = playerCamera.fieldOfView;
            hasDefaultCameraFov = true;
        }

        if (cashRegisterUI != null)
        {
            cashRegisterUI.SetVisible(alwaysShowUI);
            cashRegisterUI.SetPointerInteractionEnabled(isUsingRegister);
        }
    }

    void Update()
    {
        UpdateWorkspaceZoom();

        if (WasInteractKeyPressed() && (isUsingRegister || CanInteract()))
            ToggleRegisterUI();

        if (WasDrawerKeyPressed() && isUsingRegister)
            ToggleDrawer();
    }

    private bool WasInteractKeyPressed()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            return true;

        // Fallback for projects that still route keyboard through legacy input.
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }

    private bool WasDrawerKeyPressed()
    {
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            return true;

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.F);
#else
        return false;
#endif
    }

    private void LateUpdate()
    {
        // Keep cursor unlocked while in workspace mode in case another script re-locks it.
        if (!isUsingRegister || !unlockCursorWhenUsingUI)
            return;

        if (!Cursor.visible || Cursor.lockState != CursorLockMode.None)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private bool CanInteract()
    {
        if (player == null || playerController == null)
            ResolvePlayerReferences();

        if (requireDistanceToOpenUI && player != null)
        {
            if (Vector3.Distance(player.position, transform.position) > interactionDistance)
                return false;
        }

        if (requireLookAtToOpenUI && !IsPlayerLookingAtRegister())
            return false;

        return true;
    }

    private bool IsPlayerLookingAtRegister()
    {
        if (playerCamera == null)
            return true;

        float maxDistance = requireDistanceToOpenUI ? Mathf.Max(interactionDistance, focusRayDistance) : focusRayDistance;
        QueryTriggerInteraction queryTrigger = ignoreTriggerForFocusRay ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide;

        Ray centerRay = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(centerRay, out RaycastHit hit, maxDistance, focusRayMask, queryTrigger))
        {
            Transform hitTransform = hit.transform;

            if (hitTransform == transform || hitTransform.IsChildOf(transform))
                return true;

            CashRegister hitRegister = hitTransform.GetComponentInParent<CashRegister>();
            if (hitRegister == this)
                return true;
        }

        if (!allowLookAngleFallback)
            return false;

        Vector3 toRegister = transform.position - playerCamera.transform.position;
        float sqrDistance = toRegister.sqrMagnitude;

        if (requireDistanceToOpenUI && sqrDistance > interactionDistance * interactionDistance)
            return false;

        if (sqrDistance < 0.0001f)
            return true;

        float angle = Vector3.Angle(playerCamera.transform.forward, toRegister.normalized);
        return angle <= lookAngleFallback;
    }

    private void ToggleRegisterUI()
    {
        isUsingRegister = !isUsingRegister;

        if (cashRegisterUI != null)
        {
            cashRegisterUI.SetVisible(alwaysShowUI || isUsingRegister);
            cashRegisterUI.SetPointerInteractionEnabled(isUsingRegister);
        }

        if (isUsingRegister)
            EnterWorkspaceMode();
        else
            ExitWorkspaceMode();

        if (!isUsingRegister && isDrawerOpen)
            CloseDrawer();
    }

    private void EnterWorkspaceMode()
    {
        LockPlayerControls(true);
        SetCursorForWorkspace(true);
    }

    private void ExitWorkspaceMode()
    {
        LockPlayerControls(false);
        SetCursorForWorkspace(false);
    }

    private void UpdateWorkspaceZoom()
    {
        if (playerCamera == null)
            return;

        if (!hasDefaultCameraFov)
        {
            defaultCameraFov = playerCamera.fieldOfView;
            hasDefaultCameraFov = true;
        }

        float targetFov = isUsingRegister ? workspaceZoomFov : defaultCameraFov;
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, Time.deltaTime * zoomLerpSpeed);

        if (Mathf.Abs(playerCamera.fieldOfView - targetFov) < 0.01f)
            playerCamera.fieldOfView = targetFov;
    }

    private void LockPlayerControls(bool lockControls)
    {
        if (lockControls == isPlayerLocked)
            return;

        if (playerController == null || player == null)
            ResolvePlayerReferences();

        if (lockControls)
        {
            if (playerController != null)
            {
                wasPlayerControllerEnabled = playerController.enabled;
                playerController.enabled = false;
            }

            var controls = GinjaGaming.FinalCharacterController.PlayerInputManager.Instance?.PlayerControls;
            if (controls != null)
            {
                wasLocomotionMapEnabled = controls.PlayerLocomotionMap.enabled;
                wasThirdPersonMapEnabled = controls.ThirdPersonMap.enabled;
                wasActionsMapEnabled = controls.PlayerActionsMap.enabled;

                controls.PlayerLocomotionMap.Disable();
                controls.ThirdPersonMap.Disable();
                controls.PlayerActionsMap.Disable();
            }
        }
        else
        {
            if (playerController != null && wasPlayerControllerEnabled)
                playerController.enabled = true;

            var controls = GinjaGaming.FinalCharacterController.PlayerInputManager.Instance?.PlayerControls;
            if (controls != null)
            {
                if (wasLocomotionMapEnabled)
                    controls.PlayerLocomotionMap.Enable();

                if (wasThirdPersonMapEnabled)
                    controls.ThirdPersonMap.Enable();

                if (wasActionsMapEnabled)
                    controls.PlayerActionsMap.Enable();
            }
        }

        isPlayerLocked = lockControls;
    }

    private void ResolvePlayerReferences()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (playerController == null && player != null)
        {
            playerController = player.GetComponent<PlayerController>();

            if (playerController == null)
                playerController = player.GetComponentInChildren<PlayerController>(true);

            if (playerController == null)
                playerController = player.GetComponentInParent<PlayerController>();
        }

        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        if (player == null && playerController != null)
            player = playerController.transform;
    }

    private void SetCursorForWorkspace(bool workspaceActive)
    {
        if (!unlockCursorWhenUsingUI)
            return;

        Cursor.visible = workspaceActive;
        Cursor.lockState = workspaceActive ? CursorLockMode.None : CursorLockMode.Locked;
    }

    public void ToggleDrawer()
    {
        if (isDrawerOpen)
            CloseDrawer();
        else
            OpenDrawer();
    }

    public void OpenDrawer()
    {
        if (drawerAnimator != null)
        {
            drawerAnimator.ResetTrigger(CloseTriggerHash);
            drawerAnimator.SetTrigger(OpenTriggerHash);
            isDrawerOpen = true;
        }
    }

    public void CloseDrawer()
    {
        if (drawerAnimator != null)
        {
            drawerAnimator.ResetTrigger(OpenTriggerHash);
            drawerAnimator.SetTrigger(CloseTriggerHash);
            isDrawerOpen = false;
        }
    }

    public int GetMoneyBlockCount()
    {
        int count = 0;

        foreach (GameObject moneyBlock in moneyBlocks)
        {
            if (moneyBlock != null && moneyBlock.activeSelf)
                count++;
        }

        return count;
    }

    public bool IsUsingRegister => isUsingRegister;
    public bool IsDrawerOpen => isDrawerOpen;

    private void OnDisable()
    {
        if (isUsingRegister)
        {
            isUsingRegister = false;

            if (cashRegisterUI != null && !alwaysShowUI)
                cashRegisterUI.SetVisible(false);

            if (cashRegisterUI != null)
                cashRegisterUI.SetPointerInteractionEnabled(false);

            if (isDrawerOpen)
                CloseDrawer();

            ExitWorkspaceMode();
        }
        else if (isPlayerLocked)
        {
            ExitWorkspaceMode();
        }
    }
}
