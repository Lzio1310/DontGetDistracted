using UnityEngine;
using System.Collections;

public class AutomaticDoor : MonoBehaviour
{
    [Header("Door Settings")]
    [SerializeField] private Transform door;  // Cánh cửa
    [SerializeField] private Vector3 openDirection = Vector3.left; // Hướng mở (left, right, forward, back)

    [Header("Movement Settings")]
    [SerializeField] private float openDistance = 1.5f;     // Khoảng cách mở cửa
    [SerializeField] private float openSpeed = 2f;          // Tốc độ mở
    [SerializeField] private float detectionRadius = 2.5f;  // Bán kính phát hiện
    [SerializeField] private float autoCloseDelay = 2f;     // Đợi rồi đóng

    [Header("Detection")]
    [SerializeField] private bool detectPlayer = true;
    [SerializeField] private bool detectNPC = true;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource doorAudioSource;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    private Vector3 doorClosedPos;
    private Vector3 doorOpenPos;

    private bool isOpen = false;
    private bool isMoving = false;
    private Coroutine closeCoroutine;

    void Start()
    {
        InitializeDoor();
    }

    private void InitializeDoor()
    {
        // Lưu vị trí ban đầu
        if (door != null)
        {
            doorClosedPos = door.localPosition;
            doorOpenPos = doorClosedPos + openDirection.normalized * openDistance;
        }
        else
        {
        }
    }

    void Update()
    {
        CheckForTargets();
    }

    private void CheckForTargets()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRadius);

        bool shouldOpen = false;

        foreach (Collider col in colliders)
        {
            // Kiểm tra Player
            if (detectPlayer && col.CompareTag("Player"))
            {
                shouldOpen = true;
                break;
            }

            // Kiểm tra NPC
            if (detectNPC && col.GetComponent<CustomerNPCScript>() != null)
            {
                shouldOpen = true;
                break;
            }
        }

        if (shouldOpen && !isOpen)
        {
            OpenDoor();
        }
        else if (!shouldOpen && isOpen && !isMoving)
        {
            if (closeCoroutine == null)
            {
                closeCoroutine = StartCoroutine(AutoClose());
            }
        }
    }

    public void OpenDoor()
    {
        if (isOpen && !isMoving) return;

        if (closeCoroutine != null)
        {
            StopCoroutine(closeCoroutine);
            closeCoroutine = null;
        }

        StartCoroutine(MoveDoor(true));
    }

    public void CloseDoor()
    {
        if (!isOpen && !isMoving) return;
        StartCoroutine(MoveDoor(false));
    }

    private IEnumerator MoveDoor(bool open)
    {
        isMoving = true;
        isOpen = open;

        // Play sound
        if (doorAudioSource != null)
        {
            AudioClip clip = open ? openSound : closeSound;
            if (clip != null)
            {
                doorAudioSource.PlayOneShot(clip);
            }
        }

        float duration = 1f / openSpeed;
        float elapsed = 0f;

        Vector3 startPos = door != null ? door.localPosition : Vector3.zero;
        Vector3 targetPos = open ? doorOpenPos : doorClosedPos;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, elapsed / duration);

            if (door != null)
                door.localPosition = Vector3.Lerp(startPos, targetPos, t);

            yield return null;
        }

        // Đảm bảo vị trí chính xác
        if (door != null)
            door.localPosition = targetPos;

        isMoving = false;
    }

    private IEnumerator AutoClose()
    {
        yield return new WaitForSeconds(autoCloseDelay);
        CloseDoor();
        closeCoroutine = null;
    }

    // Gizmos để visualize detection radius
    private void OnDrawGizmos()
    {
        Gizmos.color = isOpen ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Vẽ vùng cửa
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, new Vector3(1.5f, 2, 0.5f));
    }

    private void OnDrawGizmosSelected()
    {
        // Hiển thị chi tiết khi được chọn
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Vẽ hướng mở cửa
        if (door != null)
        {
            Gizmos.color = Color.magenta;
            Vector3 doorPos = transform.position + door.localPosition;
            Gizmos.DrawLine(doorPos, doorPos + openDirection.normalized * openDistance);
            Gizmos.DrawSphere(doorPos + openDirection.normalized * openDistance, 0.1f);
        }
    }

    // Public properties
    public bool IsOpen => isOpen;
    public bool IsMoving => isMoving;
}