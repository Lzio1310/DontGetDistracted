using UnityEngine;
using UnityEngine.UI;

public class WakeUpEffect : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup fullBlackGroup;

    [Header("Timings")]
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private float delayBeforeOpen = 0.35f;
    [SerializeField] private float openDuration = 1.4f;

    [Header("Fade")]
    [SerializeField] private AnimationCurve openCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private bool isPlaying;
    public bool IsPlaying => isPlaying;

    private void Awake()
    {
        if (playOnStart)
        {
            SetClosedState();
        }
        else
        {
            ApplyOpenAmount(1f);
        }
    }

    private void Start()
    {
        if (playOnStart)
        {
            Play();
        }
        else
        {
            ApplyOpenAmount(1f);
        }
    }

    [ContextMenu("Play Wake Up Effect")]
    public void Play()
    {
        if (isPlaying)
        {
            return;
        }

        StartCoroutine(PlayRoutine());
    }

    public System.Collections.IEnumerator PlayAndWait()
    {
        if (!isPlaying)
        {
            yield return PlayRoutine();
            yield break;
        }

        while (isPlaying)
        {
            yield return null;
        }
    }

    private System.Collections.IEnumerator PlayRoutine()
    {
        isPlaying = true;

        SetClosedState();

        if (delayBeforeOpen > 0f)
        {
            yield return new WaitForSeconds(delayBeforeOpen);
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, openDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = openCurve.Evaluate(t);
            ApplyOpenAmount(eased);
            yield return null;
        }

        ApplyOpenAmount(1f);
        isPlaying = false;
    }

    private void SetClosedState()
    {
        ApplyOpenAmount(0f);
    }

    private void ApplyOpenAmount(float amount)
    {
        if (fullBlackGroup != null)
        {
            fullBlackGroup.alpha = 1f - amount;
            fullBlackGroup.blocksRaycasts = amount < 1f;
            fullBlackGroup.interactable = amount < 1f;
        }
    }
}
