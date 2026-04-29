using System.Collections;
using CookingSystem.Core;
using UnityEngine;
using UnityEngine.Serialization;

public class RefrigeratorDoor : MonoBehaviour, IInteractable
{
    private enum RotationAxis
    {
        X,
        Y,
        Z
    }

    [Header("Door References")]
    [SerializeField] private Transform leftDoor;
    [SerializeField] private Transform rightDoor;

    [Header("Open Rotation")]
    [SerializeField] private RotationAxis leftDoorAxis = RotationAxis.Z;
    [SerializeField] private RotationAxis rightDoorAxis = RotationAxis.Z;
    [FormerlySerializedAs("leftDoorOpenZ")]
    [SerializeField] private float leftDoorOpenAngle = 90f;
    [FormerlySerializedAs("rightDoorOpenZ")]
    [SerializeField] private float rightDoorOpenAngle = -90f;
    [SerializeField] private float openDuration = 0.35f;
    [SerializeField] private bool closeOnSecondInteract = true;

    [Header("Auto Find")]
    [SerializeField] private string leftDoorName = "Refrigerator_Door";
    [SerializeField] private string rightDoorName = "Refrigerator_Door_01";

[Header("Audio")]
[SerializeField] private AudioSource ambientSource; // 🔁 chạy liên tục
[SerializeField] private AudioSource sfxSource;     // 🔊 mở/đóng

[SerializeField] private AudioClip openSound;
[SerializeField] private AudioClip closeSound;

    private Quaternion leftClosedRotation;
    private Quaternion rightClosedRotation;
    private Quaternion leftOpenRotation;
    private Quaternion rightOpenRotation;
    private Coroutine doorRoutine;
    private bool isOpen;

    public bool CanInteract => true;
    private void Start()
{
    if (ambientSource != null && !ambientSource.isPlaying)
    {
        ambientSource.loop = true;
        ambientSource.Play();
    }
}

    private void Awake()
    {
        AutoFindDoors();
        CacheRotations();
    }

public void Interact(PlayerInteract player)
{
    if (leftDoor == null)
    {
        Debug.LogWarning("[RefrigeratorDoor] Missing main door reference.");
        return;
    }

    bool targetOpen = closeOnSecondInteract ? !AreDoorsOpen() : true;

    // 🔊 play sound
    PlayDoorSound(targetOpen);

    AnimateDoors(targetOpen);
}

    public void OnHoverEnter()
    {
    }

    public void OnHoverExit()
    {
    }

    private void AutoFindDoors()
    {
        if (leftDoor == null)
            leftDoor = FindChildByName(leftDoorName);

        if (rightDoor == null)
            rightDoor = FindChildByName(rightDoorName);

        Transform searchRoot = transform.parent != null ? transform.parent : transform;

        foreach (Transform child in searchRoot.GetComponentsInChildren<Transform>(true))
        {
            string childName = child.name.ToLowerInvariant();

            if (leftDoor == null && childName.Contains("door") && childName.Contains("left"))
                leftDoor = child;

            if (rightDoor == null && childName.Contains("door") && childName.Contains("right"))
                rightDoor = child;
        }
    }

    private Transform FindChildByName(string targetName)
    {
        if (string.IsNullOrEmpty(targetName)) return null;

        Transform searchRoot = transform.parent != null ? transform.parent : transform;

        foreach (Transform child in searchRoot.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == targetName)
                return child;
        }

        return null;
    }

    private void CacheRotations()
    {
        if (leftDoor != null)
        {
            leftClosedRotation = leftDoor.localRotation;
            leftOpenRotation = BuildOpenRotation(leftDoor, leftDoorAxis, leftDoorOpenAngle);
        }

        if (rightDoor != null)
        {
            rightClosedRotation = rightDoor.localRotation;
            rightOpenRotation = BuildOpenRotation(rightDoor, rightDoorAxis, rightDoorOpenAngle);
        }
    }

    private Quaternion BuildOpenRotation(Transform targetDoor, RotationAxis axis, float openAngle)
    {
        Vector3 euler = targetDoor.localEulerAngles;

        switch (axis)
        {
            case RotationAxis.X:
                euler.x = openAngle;
                break;
            case RotationAxis.Y:
                euler.y = openAngle;
                break;
            default:
                euler.z = openAngle;
                break;
        }

        return Quaternion.Euler(euler);
    }

    private void AnimateDoors(bool open)
    {
        if (doorRoutine != null)
            StopCoroutine(doorRoutine);

        doorRoutine = StartCoroutine(AnimateDoorsRoutine(open));
    }

    private bool AreDoorsOpen()
    {
        if (leftDoor == null) return isOpen;

        float leftAngle = Quaternion.Angle(leftDoor.localRotation, leftOpenRotation);

        if (rightDoor == null)
            return leftAngle < 5f;

        float rightAngle = Quaternion.Angle(rightDoor.localRotation, rightOpenRotation);
        return leftAngle < 5f && rightAngle < 5f;
    }

    private IEnumerator AnimateDoorsRoutine(bool open)
    {
        Quaternion leftStart = leftDoor.localRotation;
        Quaternion leftTarget = open ? leftOpenRotation : leftClosedRotation;

        Quaternion rightStart = Quaternion.identity;
        Quaternion rightTarget = Quaternion.identity;
        bool hasRightDoor = rightDoor != null;

        if (hasRightDoor)
        {
            rightStart = rightDoor.localRotation;
            rightTarget = open ? rightOpenRotation : rightClosedRotation;
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, openDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);

            leftDoor.localRotation = Quaternion.Slerp(leftStart, leftTarget, t);

            if (hasRightDoor)
                rightDoor.localRotation = Quaternion.Slerp(rightStart, rightTarget, t);

            yield return null;
        }

        leftDoor.localRotation = leftTarget;

        if (hasRightDoor)
            rightDoor.localRotation = rightTarget;

        isOpen = open;
        doorRoutine = null;
    }
private void PlayDoorSound(bool open)
{
    if (sfxSource == null) return;

    AudioClip clip = open ? openSound : closeSound;
    if (clip == null) return;

    sfxSource.pitch = Random.Range(0.95f, 1.05f);
    sfxSource.PlayOneShot(clip);
}
}

