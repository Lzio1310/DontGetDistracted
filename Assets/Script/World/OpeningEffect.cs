using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class OpeningEffect : MonoBehaviour
{
    public static OpeningEffect Instance { get; private set; }

    [Header("Transition Visual")]
    [SerializeField] private CanvasGroup transitionCanvasGroup;
    [SerializeField] private float fadeToBlackDuration = 0.6f;
    [SerializeField] private float holdBlackDuration = 0.1f;
    [SerializeField] private float fadeFromBlackDuration = 0.6f;

    [Header("Audio")]
    [SerializeField] private AudioSource persistentAudioSource;
    [SerializeField] private AudioClip taxiDoorOpenClip;
    [SerializeField, Range(0f, 1f)] private float taxiDoorVolume = 1f;
    [SerializeField] private bool waitDoorSoundBeforeLoadingScene = true;

    [Header("Spawn")]
    [SerializeField] private string playerTag = "Player";

    private bool isTransitioning;
    private string pendingSpawnPointId;
    private Vector3 pendingSpawnOffset;

    public bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Only remove duplicate OpeningEffect component, keep the host object alive.
            if (transitionCanvasGroup != null)
            {
                transitionCanvasGroup.alpha = 0f;
                transitionCanvasGroup.blocksRaycasts = false;
                transitionCanvasGroup.interactable = false;
                transitionCanvasGroup.gameObject.SetActive(false);
            }

            HideLoadingImmediate();
            Destroy(this);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        AttachCanvasToPersistentRoot(transitionCanvasGroup);
        AttachCanvasToPersistentRoot(loadingCanvasGroup);

        if (transitionCanvasGroup != null)
        {
            transitionCanvasGroup.alpha = 0f;
            transitionCanvasGroup.blocksRaycasts = false;
            transitionCanvasGroup.interactable = false;
            transitionCanvasGroup.gameObject.SetActive(false);
        }

        HideLoadingImmediate();
    }

    public void StartSceneTransitionByName(string sceneName, string spawnPointId, Vector3 spawnOffset)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("[OpeningEffect] Scene name is empty.");
            return;
        }

        if (isTransitioning)
        {
            return;
        }

        StartCoroutine(TransitionRoutine(() => SceneManager.LoadSceneAsync(sceneName), spawnPointId, spawnOffset));
    }

    public void StartSceneTransitionByIndex(int sceneIndex, string spawnPointId, Vector3 spawnOffset)
    {
        if (sceneIndex < 0)
        {
            Debug.LogError("[OpeningEffect] Scene index is invalid.");
            return;
        }

        if (isTransitioning)
        {
            return;
        }

        StartCoroutine(TransitionRoutine(() => SceneManager.LoadSceneAsync(sceneIndex), spawnPointId, spawnOffset));
    }

    private System.Collections.IEnumerator TransitionRoutine(System.Func<AsyncOperation> loadOperationFactory, string spawnPointId, Vector3 spawnOffset)
    {
        isTransitioning = true;
        pendingSpawnPointId = spawnPointId;
        pendingSpawnOffset = spawnOffset;
        ShowLoading();

        if (transitionCanvasGroup != null)
        {
            transitionCanvasGroup.gameObject.SetActive(true);
            transitionCanvasGroup.blocksRaycasts = true;
            transitionCanvasGroup.interactable = true;
            yield return FadeCanvasGroup(transitionCanvasGroup, 0f, 1f, fadeToBlackDuration);
        }

        float doorSoundDuration = PlayTaxiDoorSound();
        float waitBeforeLoad = holdBlackDuration;
        if (waitDoorSoundBeforeLoadingScene)
        {
            waitBeforeLoad = Mathf.Max(waitBeforeLoad, doorSoundDuration);
        }

        if (waitBeforeLoad > 0f)
        {
            yield return new WaitForSeconds(waitBeforeLoad);
        }

        AsyncOperation loadOperation = loadOperationFactory?.Invoke();
        if (loadOperation == null)
        {
            Debug.LogError("[OpeningEffect] Failed to load scene.");
            HideLoading();
            isTransitioning = false;
            yield break;
        }

        while (!loadOperation.isDone)
        {
            yield return null;
        }

        yield return null;
        PlacePlayerAtPendingSpawnPoint();

        if (transitionCanvasGroup != null)
        {
            yield return FadeCanvasGroup(transitionCanvasGroup, 1f, 0f, fadeFromBlackDuration);
            transitionCanvasGroup.blocksRaycasts = false;
            transitionCanvasGroup.interactable = false;
            transitionCanvasGroup.gameObject.SetActive(false);
        }

        yield return FadeOutLoading();
        HideLoading();
        isTransitioning = false;
    }

    private float PlayTaxiDoorSound()
    {
        if (persistentAudioSource == null || taxiDoorOpenClip == null)
        {
            return 0f;
        }

        persistentAudioSource.PlayOneShot(taxiDoorOpenClip, taxiDoorVolume);
        return Mathf.Max(0f, taxiDoorOpenClip.length);
    }

    private void PlacePlayerAtPendingSpawnPoint()
    {
        if (string.IsNullOrWhiteSpace(pendingSpawnPointId))
        {
            return;
        }

        SceneSpawnPoint[] spawnPoints = FindObjectsByType<SceneSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        SceneSpawnPoint selectedSpawn = null;

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i].SpawnId == pendingSpawnPointId)
            {
                selectedSpawn = spawnPoints[i];
                break;
            }
        }

        if (selectedSpawn == null)
        {
            Debug.LogWarning($"[OpeningEffect] Spawn point '{pendingSpawnPointId}' was not found in scene '{SceneManager.GetActiveScene().name}'.");
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player == null)
        {
            Debug.LogWarning($"[OpeningEffect] No GameObject with tag '{playerTag}' found after scene load.");
            return;
        }

        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        player.transform.SetPositionAndRotation(selectedSpawn.transform.position + pendingSpawnOffset, selectedSpawn.transform.rotation);

        if (controller != null)
        {
            controller.enabled = true;
        }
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

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    [Header("Loading")]
    [SerializeField] private CanvasGroup loadingCanvasGroup;
    [SerializeField] private TextMeshProUGUI loadingText;
    [SerializeField, Min(0.1f)] private float loadingBlinkSpeed = 2f;
    [SerializeField, Range(0f, 1f)] private float loadingTextMinAlpha = 0.25f;
    [SerializeField] private bool loadingBlinkUseUnscaledTime = true;

    private float loadingBlinkTimer;

    private void ShowLoading()
    {
        if (loadingCanvasGroup == null) return;
        loadingCanvasGroup.gameObject.SetActive(true);
        loadingCanvasGroup.alpha = 1f;
        loadingCanvasGroup.blocksRaycasts = true;
        loadingCanvasGroup.interactable = false;
        loadingBlinkTimer = 0f;

        if (loadingText != null)
        {
            SetLoadingTextAlpha(1f);
        }
    }

    private void HideLoading()
    {
        if (loadingCanvasGroup == null) return;
        loadingCanvasGroup.alpha = 0f;
        loadingCanvasGroup.blocksRaycasts = false;
        loadingCanvasGroup.interactable = false;
        loadingCanvasGroup.gameObject.SetActive(false);

        if (loadingText != null)
        {
            SetLoadingTextAlpha(1f);
        }
    }

    private System.Collections.IEnumerator FadeOutLoading()
    {
        if (loadingCanvasGroup == null || !loadingCanvasGroup.gameObject.activeInHierarchy)
        {
            yield break;
        }

        float startAlpha = loadingCanvasGroup.alpha;
        if (startAlpha <= 0f)
        {
            yield break;
        }

        yield return FadeCanvasGroup(loadingCanvasGroup, startAlpha, 0f, fadeFromBlackDuration);
    }

    private void HideLoadingImmediate()
    {
        if (loadingCanvasGroup == null)
        {
            return;
        }

        loadingCanvasGroup.alpha = 0f;
        loadingCanvasGroup.blocksRaycasts = false;
        loadingCanvasGroup.interactable = false;
        loadingCanvasGroup.gameObject.SetActive(false);

        if (loadingText != null)
        {
            SetLoadingTextAlpha(1f);
        }
    }

    private void Update()
    {
        if (loadingCanvasGroup == null || loadingText == null || !loadingCanvasGroup.gameObject.activeInHierarchy)
        {
            return;
        }

        float delta = loadingBlinkUseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        loadingBlinkTimer += delta * loadingBlinkSpeed;

        float t = Mathf.PingPong(loadingBlinkTimer, 1f);
        float alpha = Mathf.Lerp(loadingTextMinAlpha, 1f, t);
        SetLoadingTextAlpha(alpha);
    }

    private void SetLoadingTextAlpha(float alpha)
    {
        Color color = loadingText.color;
        color.a = alpha;
        loadingText.color = color;
    }

    private void AttachCanvasToPersistentRoot(CanvasGroup canvasGroup)
    {
        if (canvasGroup == null)
        {
            return;
        }

        Transform canvasTransform = canvasGroup.transform;
        if (canvasTransform == transform || canvasTransform.IsChildOf(transform))
        {
            return;
        }

        canvasTransform.SetParent(transform, true);
    }
}
