using UnityEngine;
using UnityEngine.SceneManagement;

public class Door : MonoBehaviour
{
    [Header("Scene Transition")]
    [SerializeField] private string targetSceneName;
    [SerializeField] private int targetSceneIndex = -1;

    [Header("Interaction")]
    [SerializeField] private bool canInteract = true;

    [Header("Opening Effect Transition")]
    [SerializeField] private bool useOpeningEffectTransition = true;
    [SerializeField] private string targetSpawnPointId = "TaxiSpawn";
    [SerializeField] private Vector3 targetSpawnOffset = Vector3.zero;

    [Header("Optional: Fade Effect")]
    [SerializeField] private bool useFadeEffect = false;
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private float fadeDuration = 1f;

    public bool CanInteract()
    {
        return canInteract;
    }

    public void Interact()
    {
        if (!canInteract)
        {
            Debug.LogWarning("<color=yellow>[Door] Cannot interact with door right now.</color>");
            return;
        }

        Debug.Log($"<color=green>[Door] Interacting with door. Loading scene...</color>");

        if (useOpeningEffectTransition && OpeningEffect.Instance != null)
        {
            if (targetSceneIndex >= 0)
            {
                OpeningEffect.Instance.StartSceneTransitionByIndex(targetSceneIndex, targetSpawnPointId, targetSpawnOffset);
            }
            else if (!string.IsNullOrEmpty(targetSceneName))
            {
                OpeningEffect.Instance.StartSceneTransitionByName(targetSceneName, targetSpawnPointId, targetSpawnOffset);
            }
            else
            {
                Debug.LogError("<color=red>[Door] No target scene specified!</color>");
            }

            return;
        }

        if (useFadeEffect && fadeCanvasGroup != null)
        {
            StartCoroutine(FadeAndLoadScene());
        }
        else
        {
            LoadScene();
        }
    }

    private void LoadScene()
    {
        if (targetSceneIndex >= 0)
        {
            Debug.Log($"<color=cyan>[Door] Loading scene by index: {targetSceneIndex}</color>");
            SceneManager.LoadScene(targetSceneIndex);
        }
        else if (!string.IsNullOrEmpty(targetSceneName))
        {
            Debug.Log($"<color=cyan>[Door] Loading scene by name: {targetSceneName}</color>");
            SceneManager.LoadScene(targetSceneName);
        }
        else
        {
            Debug.LogError("<color=red>[Door] No target scene specified!</color>");
        }
    }

    private System.Collections.IEnumerator FadeAndLoadScene()
    {
        // Fade to black
        fadeCanvasGroup.gameObject.SetActive(true);
        yield return FadeCanvasGroup(fadeCanvasGroup, 0f, 1f, fadeDuration);

        // Load scene
        LoadScene();
    }

    private System.Collections.IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null || duration <= 0f)
        {
            if (group != null)
            {
                group.alpha = to;
            }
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

    public void SetInteractable(bool interactable)
    {
        canInteract = interactable;
    }
}
