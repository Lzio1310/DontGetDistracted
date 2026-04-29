using UnityEngine;
using HarmonyDialogueSystem;
using TMPro;

public class Player : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform head;

    [Header("Look")]
    [SerializeField] private float mouseSensitivity = 120f;
    [SerializeField, Range(10f, 179f)] private float maxYawAngle = 80f;
    [SerializeField, Range(5f, 89f)] private float maxPitchAngle = 45f;
    [SerializeField, Min(0f)] private float lockLookAtStartSeconds = 6f;
    [SerializeField] private Vector3 cameraOffset = new Vector3(0f, 0.08f, 0.04f);

    [Header("Interaction Prompt")]
    [SerializeField] private TextMeshProUGUI interactPromptText;
    [SerializeField] private float interactRayDistance = 3f;
    [SerializeField] private string interactPromptTemplate = "Nhan {0} de tuong tac";

    [Header("Interaction Debug")]
    [SerializeField] private bool showInteractionDebug = false;
    [SerializeField] private TextMeshProUGUI interactionDebugText;

    [Header("Interaction Keys")]
    [SerializeField] private KeyCode phoneInteractKey = KeyCode.E;
    [SerializeField] private KeyCode doorInteractKey = KeyCode.E;
    [SerializeField] private KeyCode tvInteractKey = KeyCode.E;
    [SerializeField] private KeyCode taxiInteractKey = KeyCode.E;

    [Header("Always Lying")]
    [SerializeField] private bool keepCharacterLying = true;

    private float yaw;
    private float pitch;
    private Quaternion initialBodyRotation;
    private Quaternion initialHeadLocalRotation;
    private DialogueManager dialogueManager;
    private bool dialogueActive;
    private float lookUnlockTime;
    private bool showInteractPrompt;
    private string currentPromptMessage;
    private string currentDebugMessage;
    private GameObject currentInteractable;
    private string currentInteractableTag;
    private Phone phoneReference;

    private void Start()
    {
        if (head == null)
        {
            head = transform;
        }

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        initialBodyRotation = transform.rotation;

        if (keepCharacterLying)
        {
            transform.rotation = initialBodyRotation;
        }

        if (head != null)
        {
            initialHeadLocalRotation = head.localRotation;
        }

        lookUnlockTime = Time.time + Mathf.Max(0f, lockLookAtStartSeconds);

        TryBindDialogueManager();

        // Find phone reference in scene
        phoneReference = FindObjectOfType<Phone>();
    }

    private void Update()
    {
        if (dialogueManager == null)
        {
            TryBindDialogueManager();
        }

        bool startupLookLocked = Time.time < lookUnlockTime;
        bool nameInputActive = phoneReference != null && phoneReference.IsWaitingForName;

        if (!dialogueActive && !startupLookLocked && !nameInputActive)
        {
            UpdateLook();
        }

        if (!dialogueActive && !nameInputActive)
        {
            HandleInteraction();
        }

        if (keepCharacterLying)
        {
            transform.rotation = initialBodyRotation;
        }

        UpdateInteractionPrompt();
    }

    private void LateUpdate()
    {
        UpdateCameraTransform();
    }

    private void UpdateLook()
    {
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        yaw += mouseX * mouseSensitivity * Time.deltaTime;
        yaw = Mathf.Clamp(yaw, -maxYawAngle, maxYawAngle);

        pitch -= mouseY * mouseSensitivity * Time.deltaTime;
        pitch = Mathf.Clamp(pitch, -maxPitchAngle, maxPitchAngle);

        if (head != null)
        {
            Quaternion yawRotation = Quaternion.AngleAxis(yaw, Vector3.up);
            Quaternion pitchRotation = Quaternion.AngleAxis(pitch, Vector3.right);
            head.localRotation = initialHeadLocalRotation * yawRotation * pitchRotation;
        }
    }

    private void UpdateCameraTransform()
    {
        if (playerCamera == null || head == null)
        {
            return;
        }

        playerCamera.transform.position = head.position + head.TransformVector(cameraOffset);
        playerCamera.transform.rotation = head.rotation;
    }

    private void TryBindDialogueManager()
    {
        if (dialogueManager != null || DialogueManager.instance == null)
        {
            return;
        }

        dialogueManager = DialogueManager.instance;
        dialogueManager.dialogueSystemOnEvent += OnDialogueStarted;
        dialogueManager.dialogueSystemOffEvent += OnDialogueEnded;
        dialogueActive = dialogueManager.dialogueIsPlaying;
    }

    private void OnDialogueStarted()
    {
        dialogueActive = true;
    }

    private void OnDialogueEnded()
    {
        dialogueActive = false;
    }

    private void UpdateInteractionPrompt()
    {
        showInteractPrompt = false;
        currentInteractable = null;
        currentInteractableTag = null;
        currentDebugMessage = "No hit";

        bool nameInputActive = phoneReference != null && phoneReference.IsWaitingForName;
        if (dialogueActive || nameInputActive || playerCamera == null)
        {
            if (dialogueActive)
            {
                currentDebugMessage = "Blocked: dialogue active";
            }
            else if (nameInputActive)
            {
                currentDebugMessage = "Blocked: name input active";
            }
            else
            {
                currentDebugMessage = "Blocked: playerCamera is null";
            }

            RefreshPromptVisual();
            RefreshInteractionDebugVisual();
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hitInfo, interactRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            GameObject hitObject = hitInfo.collider.gameObject;
            currentDebugMessage = $"Hit: {hitObject.name} | Tag: {hitObject.tag}";
            TaxiDay taxiByComponent = hitObject.GetComponentInParent<TaxiDay>();

            // Check for Phone tag
            if (hitObject.CompareTag("Phone"))
            {
                Phone phone = hitObject.GetComponentInParent<Phone>();
                if (phone != null && phone.CanShowInteractPromptForRaycast())
                {
                    currentInteractable = hitObject;
                    currentInteractableTag = "Phone";
                    currentPromptMessage = string.Format(interactPromptTemplate, phoneInteractKey.ToString().ToUpperInvariant());
                    showInteractPrompt = true;
                    currentDebugMessage += " | Phone: interactable";
                }
                else
                {
                    currentDebugMessage += " | Phone: missing component or locked";
                }
            }
            // Check for Door tag
            else if (hitObject.CompareTag("Door"))
            {
                currentInteractable = hitObject;
                currentInteractableTag = "Door";
                currentPromptMessage = string.Format(interactPromptTemplate, doorInteractKey.ToString().ToUpperInvariant());
                showInteractPrompt = true;
                currentDebugMessage += " | Door: interactable";
            }
            // Check for TV tag
            else if (hitObject.CompareTag("TV"))
            {
                currentInteractable = hitObject;
                currentInteractableTag = "TV";
                currentPromptMessage = string.Format(interactPromptTemplate, tvInteractKey.ToString().ToUpperInvariant());
                showInteractPrompt = true;
                currentDebugMessage += " | TV: interactable";
            }
            // Check for Taxi component (works even when tag is missing on child collider)
            else if (taxiByComponent != null)
            {
                if (taxiByComponent.CanShowInteractPromptForRaycast())
                {
                    currentInteractable = hitObject;
                    currentInteractableTag = "Taxi";
                    currentPromptMessage = string.Format(interactPromptTemplate, taxiInteractKey.ToString().ToUpperInvariant());
                    showInteractPrompt = true;
                    currentDebugMessage += " | Taxi: interactable";
                }
                else
                {
                    currentDebugMessage += " | Taxi: missing TaxiDay or canInteract=false";
                }
            }
            else
            {
                currentDebugMessage += " | Unsupported tag";
            }
        }

        RefreshPromptVisual();
        RefreshInteractionDebugVisual();
    }

    private void HandleInteraction()
    {
        if (currentInteractable == null || currentInteractableTag == null)
        {
            return;
        }

        bool interactPressed = false;

        if (currentInteractableTag == "Phone" && Input.GetKeyDown(phoneInteractKey))
        {
            interactPressed = true;
        }
        else if (currentInteractableTag == "Door" && Input.GetKeyDown(doorInteractKey))
        {
            interactPressed = true;
        }
        else if (currentInteractableTag == "TV" && Input.GetKeyDown(tvInteractKey))
        {
            interactPressed = true;
        }
        else if (currentInteractableTag == "Taxi" && Input.GetKeyDown(taxiInteractKey))
        {
            interactPressed = true;
        }

        if (!interactPressed)
        {
            return;
        }

        // Handle interaction based on tag
        if (currentInteractableTag == "Phone")
        {
            Phone phone = currentInteractable.GetComponentInParent<Phone>();
            if (phone != null)
            {
                phone.TriggerInteraction();
            }
        }
        else if (currentInteractableTag == "Door")
        {
            Door door = currentInteractable.GetComponentInParent<Door>();
            if (door != null)
            {
                door.Interact();
            }
            else
            {
                Debug.LogWarning("<color=yellow>[Player] Door object found but no Door component attached!</color>");
            }
        }
        else if (currentInteractableTag == "TV")
        {
            TV tv = currentInteractable.GetComponentInParent<TV>();
            if (tv != null)
            {
                tv.Interact();
            }
            else
            {
                Debug.LogWarning("<color=yellow>[Player] TV object found but no TV component attached!</color>");
            }
        }
        else if (currentInteractableTag == "Taxi")
        {
            TaxiDay taxi = currentInteractable.GetComponentInParent<TaxiDay>();
            if (taxi != null)
            {
                taxi.Interact();
            }
            else
            {
                Debug.LogWarning("<color=yellow>[Player] Taxi object found but no TaxiDay component attached!</color>");
            }
        }
    }

    private void RefreshPromptVisual()
    {
        if (interactPromptText == null)
        {
            return;
        }

        interactPromptText.gameObject.SetActive(showInteractPrompt);
        if (showInteractPrompt)
        {
            interactPromptText.text = currentPromptMessage;
        }
    }

    private void RefreshInteractionDebugVisual()
    {
        if (interactionDebugText == null)
        {
            return;
        }

        interactionDebugText.gameObject.SetActive(showInteractionDebug);
        if (showInteractionDebug)
        {
            interactionDebugText.text = currentDebugMessage;
        }
    }

    private void OnDisable()
    {
        if (dialogueManager != null)
        {
            dialogueManager.dialogueSystemOnEvent -= OnDialogueStarted;
            dialogueManager.dialogueSystemOffEvent -= OnDialogueEnded;
        }
    }
}
