using System.Collections;
using UnityEngine;

public class TaxiNight : MonoBehaviour
{
    [Header("Path")]
    [SerializeField] private Transform pointB;

    [Header("Timing")]
    [SerializeField] private float delayBeforeMove = 5f;
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float arriveDistance = 0.1f;

    [Header("Behavior")]
    [SerializeField] private bool rotateTowardMoveDirection = true;
    [SerializeField] private bool destroyWhenArrived = true;

    [Header("Sound")]
    [SerializeField] private AudioSource movingAudioSource; // 👉 kéo trực tiếp AudioSource vào

    private void Start()
    {
        StartCoroutine(MoveAfterDelayRoutine());
    }

    private IEnumerator MoveAfterDelayRoutine()
    {
        if (pointB == null)
        {
            Debug.LogWarning("[TaxiNight] Point B is not assigned.");
            yield break;
        }

        if (delayBeforeMove > 0f)
        {
            yield return new WaitForSeconds(delayBeforeMove);
        }

        // 🔊 Play sound
        if (movingAudioSource != null && !movingAudioSource.isPlaying)
        {
            movingAudioSource.Play();
        }

        Vector3 startPosition = transform.position;
        Vector3 targetPosition = pointB.position;
        Vector3 path = targetPosition - startPosition;
        float totalDistance = path.magnitude;

        if (totalDistance <= arriveDistance)
        {
            StopSound();
            if (destroyWhenArrived) Destroy(gameObject);
            yield break;
        }

        Vector3 moveDirection = path / totalDistance;
        float traveledDistance = 0f;

        if (rotateTowardMoveDirection && moveDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(moveDirection, Vector3.up);
        }

        while (traveledDistance < totalDistance - arriveDistance)
        {
            traveledDistance += moveSpeed * Time.deltaTime;
            float clampedDistance = Mathf.Min(traveledDistance, totalDistance);
            transform.position = startPosition + moveDirection * clampedDistance;
            yield return null;
        }

        transform.position = targetPosition;

        // 🔇 Stop sound
        StopSound();

        if (destroyWhenArrived)
        {
            Destroy(gameObject);
        }
    }

    private void StopSound()
    {
        if (movingAudioSource != null && movingAudioSource.isPlaying)
        {
            movingAudioSource.Stop();
        }
    }
}