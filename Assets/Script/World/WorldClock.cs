using UnityEngine;

public class WorldClock : MonoBehaviour
{
    [Header("Night Time Window")]
    [SerializeField, Range(0, 23)] private int startHour = 22;
    [SerializeField, Range(0, 23)] private int endHour = 6;

    [Header("Simulation Speed")]
    [SerializeField, Min(0.1f)] private float realMinutesForWholeNight = 8f;
    [SerializeField] private bool loopAfterEnd = false;
    [SerializeField] private bool useUnscaledTime = false;

    [Header("Taxi Spawn (05:45)")]
    [SerializeField] private bool enableTaxiSpawn = true;
    [SerializeField, Range(0, 23)] private int taxiSpawnHour = 5;
    [SerializeField, Range(0, 59)] private int taxiSpawnMinute = 45;
    [SerializeField] public TaxiDay taxiPrefab;
    [SerializeField] private Transform taxiPointA;
    [SerializeField] private Transform taxiPointB;
    [SerializeField] private bool useOpeningEffectTransition = true;
    [SerializeField] private string taxiTargetSceneName;
    [SerializeField] private int taxiTargetSceneIndex = -1;
    [SerializeField] private string taxiTargetSpawnPointId = "TaxiSpawn";
    [SerializeField] private Vector3 taxiTargetSpawnOffset = Vector3.zero;

    private const float MinutesPerDay = 24f * 60f;

    private float nightDurationInMinutes;
    private float elapsedNightMinutes;
    private bool taxiSpawnedThisCycle;
    private TaxiDay activeTaxi;

    public int StartHour => startHour;
    public int EndHour => endHour;
    public int CurrentHour => Mathf.FloorToInt(CurrentWorldMinutes / 60f) % 24;
    public int CurrentMinute => Mathf.FloorToInt(CurrentWorldMinutes) % 60;
    public int CurrentTotalMinutes => CurrentHour * 60 + CurrentMinute;
    public string CurrentTimeText => $"{CurrentHour:00}:{CurrentMinute:00}";
    public string TimeRangeText => $"{StartHour:00}:00-{EndHour:00}:00";
    public bool HasReachedEnd => !loopAfterEnd && elapsedNightMinutes >= nightDurationInMinutes;
    public float Progress01 => nightDurationInMinutes <= 0f ? 0f : Mathf.Clamp01(elapsedNightMinutes / nightDurationInMinutes);

    private float CurrentWorldMinutes
    {
        get
        {
            float startMinutes = startHour * 60f;
            return Mathf.Repeat(startMinutes + elapsedNightMinutes, MinutesPerDay);
        }
    }

    void Awake()
    {
        RecalculateNightDuration();
        ResetClock();
    }

    void OnValidate()
    {
        RecalculateNightDuration();

        if (!Application.isPlaying)
            elapsedNightMinutes = 0f;
    }

    void Update()
    {
        float deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        Advance(deltaTime);
    }

    public void ResetClock()
    {
        elapsedNightMinutes = 0f;
        taxiSpawnedThisCycle = false;

        if (activeTaxi != null)
        {
            Destroy(activeTaxi.gameObject);
            activeTaxi = null;
        }
    }

    public void Advance(float deltaTime)
    {
        if (deltaTime <= 0f || nightDurationInMinutes <= 0f || realMinutesForWholeNight <= 0f)
            return;

        float previousElapsed = elapsedNightMinutes;
        float realSecondsForWholeNight = realMinutesForWholeNight * 60f;
        float gameMinutesPerSecond = nightDurationInMinutes / realSecondsForWholeNight;

        elapsedNightMinutes += deltaTime * gameMinutesPerSecond;

        if (loopAfterEnd)
        {
            elapsedNightMinutes = Mathf.Repeat(elapsedNightMinutes, nightDurationInMinutes);
        }
        else
        {
            elapsedNightMinutes = Mathf.Min(elapsedNightMinutes, nightDurationInMinutes);
        }

        TrySpawnTaxi(previousElapsed, elapsedNightMinutes);
    }

    public bool IsTimeInRange(int rangeStartHour, int rangeStartMinute, int rangeEndHour, int rangeEndMinute, bool includeEndTime = false)
    {
        int startMinutes = Mathf.Clamp(rangeStartHour, 0, 23) * 60 + Mathf.Clamp(rangeStartMinute, 0, 59);
        int endMinutes = Mathf.Clamp(rangeEndHour, 0, 23) * 60 + Mathf.Clamp(rangeEndMinute, 0, 59);
        int nowMinutes = CurrentTotalMinutes;

        // Same start/end means always valid.
        if (startMinutes == endMinutes)
            return true;

        if (startMinutes < endMinutes)
        {
            if (includeEndTime)
                return nowMinutes >= startMinutes && nowMinutes <= endMinutes;

            return nowMinutes >= startMinutes && nowMinutes < endMinutes;
        }

        // Handle ranges crossing midnight (example: 22:00 -> 06:00).
        if (includeEndTime)
            return nowMinutes >= startMinutes || nowMinutes <= endMinutes;

        return nowMinutes >= startMinutes || nowMinutes < endMinutes;
    }

    private void RecalculateNightDuration()
    {
        float startMinutes = Mathf.Clamp(startHour, 0, 23) * 60f;
        float endMinutes = Mathf.Clamp(endHour, 0, 23) * 60f;

        // Handle the range crossing midnight (example: 22:00 -> 06:00).
        float duration = endMinutes - startMinutes;
        if (duration <= 0f)
            duration += MinutesPerDay;

        nightDurationInMinutes = duration;
    }

    private void TrySpawnTaxi(float previousElapsed, float currentElapsed)
    {
        if (!enableTaxiSpawn || taxiSpawnedThisCycle)
            return;

        if (taxiPrefab == null || taxiPointA == null || taxiPointB == null)
            return;

        float targetElapsed = GetElapsedMinutesForTime(taxiSpawnHour, taxiSpawnMinute);
        if (targetElapsed < 0f)
            return;

        bool crossedTarget = previousElapsed < targetElapsed && currentElapsed >= targetElapsed;

        if (loopAfterEnd && currentElapsed < previousElapsed)
        {
            // New cycle started.
            taxiSpawnedThisCycle = false;
            crossedTarget = currentElapsed >= targetElapsed;
        }

        if (!crossedTarget)
            return;

        SpawnTaxi();
        taxiSpawnedThisCycle = true;
    }

    private float GetElapsedMinutesForTime(int hour, int minute)
    {
        int clampedHour = Mathf.Clamp(hour, 0, 23);
        int clampedMinute = Mathf.Clamp(minute, 0, 59);
        float targetMinutes = clampedHour * 60f + clampedMinute;
        float startMinutes = Mathf.Clamp(startHour, 0, 23) * 60f;
        float delta = targetMinutes - startMinutes;

        if (delta < 0f)
            delta += MinutesPerDay;

        if (delta > nightDurationInMinutes)
            return -1f;

        return delta;
    }

    private void SpawnTaxi()
    {
        if (activeTaxi != null)
            return;

        TaxiDay spawned = Instantiate(taxiPrefab, taxiPointA.position, taxiPointA.rotation);
        spawned.SetPointB(taxiPointB);
        spawned.ConfigureReturnScene(
            taxiTargetSceneName,
            taxiTargetSceneIndex,
            useOpeningEffectTransition,
            taxiTargetSpawnPointId,
            taxiTargetSpawnOffset
        );

        activeTaxi = spawned;
    }
}
