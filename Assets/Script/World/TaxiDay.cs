using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TaxiDay : MonoBehaviour
{
    [Header("Path")]
    [SerializeField] private Transform pointB;

    [Header("Timing")]
    [SerializeField] private float delayBeforeMove = 5f;
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float arriveDistance = 0.1f;

    [Header("Behavior")]
    [SerializeField] private bool rotateTowardMoveDirection = true;
    [SerializeField] private bool destroyWhenArrived = false;

    [Header("Scene Return")]
    [SerializeField] private bool canInteract = true;
    [SerializeField] private bool advanceDayOnReturn = true;
    [SerializeField] private bool useOpeningEffectTransition = true;
    [SerializeField] private string targetSceneName;
    [SerializeField] private int targetSceneIndex = -1;
    [SerializeField] private string targetSpawnPointId = "TaxiSpawn";
    [SerializeField] private Vector3 targetSpawnOffset = Vector3.zero;

    public bool CanShowInteractPromptForRaycast()
    {
        return canInteract;
    }

    public void SetPointB(Transform targetPointB)
    {
        pointB = targetPointB;
    }

    public void ConfigureReturnScene(string sceneName, int sceneIndex, bool useOpeningTransition, string spawnPointId, Vector3 spawnOffset)
    {
        targetSceneName = sceneName;
        targetSceneIndex = sceneIndex;
        useOpeningEffectTransition = useOpeningTransition;
        targetSpawnPointId = spawnPointId;
        targetSpawnOffset = spawnOffset;
    }

    private void Start()
    {
        StartCoroutine(MoveAfterDelayRoutine());
    }

    private IEnumerator MoveAfterDelayRoutine()
    {
        if (pointB == null)
        {
            Debug.LogWarning("[TaxiDay] Point B is not assigned.");
            yield break;
        }

        if (delayBeforeMove > 0f)
        {
            yield return new WaitForSeconds(delayBeforeMove);
        }

        Vector3 startPosition = transform.position;
        Vector3 targetPosition = pointB.position;
        Vector3 path = targetPosition - startPosition;
        float totalDistance = path.magnitude;

        if (totalDistance <= arriveDistance)
        {
            if (destroyWhenArrived)
            {
                Destroy(gameObject);
            }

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

        if (destroyWhenArrived)
        {
            Destroy(gameObject);
        }
    }

    public void Interact()
    {
        if (!canInteract)
        {
            return;
        }

        canInteract = false;
        AdvanceDayIfNeeded();

        if (useOpeningEffectTransition && OpeningEffect.Instance != null)
        {
            if (targetSceneIndex >= 0)
            {
                OpeningEffect.Instance.StartSceneTransitionByIndex(targetSceneIndex, targetSpawnPointId, targetSpawnOffset);
                return;
            }

            if (!string.IsNullOrWhiteSpace(targetSceneName))
            {
                OpeningEffect.Instance.StartSceneTransitionByName(targetSceneName, targetSpawnPointId, targetSpawnOffset);
                return;
            }
        }

        if (targetSceneIndex >= 0)
        {
            SceneManager.LoadScene(targetSceneIndex);
            return;
        }

        if (!string.IsNullOrWhiteSpace(targetSceneName))
        {
            SceneManager.LoadScene(targetSceneName);
            return;
        }

        Debug.LogWarning("[TaxiDay] No target scene configured for taxi interaction.");
    }

    private void AdvanceDayIfNeeded()
    {
        if (!advanceDayOnReturn)
        {
            return;
        }

        if (GameDayProgress.Instance != null)
        {
            GameDayProgress.Instance.AdvanceToNextDay();
        }
        else
        {
            GameObject progressObject = new GameObject("GameDayProgress");
            GameDayProgress progress = progressObject.AddComponent<GameDayProgress>();
            progress.AdvanceToNextDay();
        }
    }
}
