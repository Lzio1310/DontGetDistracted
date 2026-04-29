using UnityEngine;
using TMPro;

public class PlayerClockUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WorldClock worldClock;
    [SerializeField] private TextMeshProUGUI clockText;

    [Header("Display")]
    [SerializeField] private bool showTimeRange = false;

    private string lastRenderedText;

    void Awake()
    {
        ResolveReferences();
        RefreshClock(true);
    }

    void Start()
    {
        RefreshClock(true);
    }

    void Update()
    {
        RefreshClock(false);
    }

    private void ResolveReferences()
    {
        if (worldClock == null)
            worldClock = FindFirstObjectByType<WorldClock>();

        if (clockText == null)
            clockText = GetComponent<TextMeshProUGUI>();
    }

    private void RefreshClock(bool force)
    {
        if (worldClock == null || clockText == null)
        {
            ResolveReferences();
        }

        if (worldClock == null || clockText == null)
            return;

        string textToShow = worldClock.CurrentTimeText;

        if (showTimeRange)
            textToShow += $" ({worldClock.TimeRangeText})";

        if (!force && textToShow == lastRenderedText)
            return;

        lastRenderedText = textToShow;
        clockText.text = textToShow;
    }
}
