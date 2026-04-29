using UnityEngine;

public class DayNightSystem : MonoBehaviour
{
    private const float Epsilon = 0.001f;

    private static readonly Vector3 LegacyEulerAt22h = new Vector3(15f, -30f, 0f);
    private static readonly Vector3 LegacyEulerAt6h = new Vector3(185f, -30f, 0f);
    private static readonly Color LegacyColorAt22h = new Color(1f, 0.78f, 0.58f);
    private static readonly Color LegacyColorAtMidnight = new Color(0.35f, 0.45f, 0.75f);
    private static readonly Color LegacyColorAt6h = new Color(1f, 0.85f, 0.65f);
    private static readonly Color LegacyAmbientAt22h = new Color(0.20f, 0.20f, 0.25f);
    private static readonly Color LegacyAmbientAtMidnight = new Color(0.08f, 0.08f, 0.12f);
    private static readonly Color LegacyAmbientAt6h = new Color(0.24f, 0.22f, 0.20f);

    [Header("References")]
    [SerializeField] private WorldClock worldClock;
    [SerializeField] private Light directionalLight;

    [Header("Directional Light Rotation")]
    [SerializeField] private Vector3 lightEulerAt22h = new Vector3(210f, -30f, 0f);
    [SerializeField] private Vector3 lightEulerAt6h = new Vector3(330f, -30f, 0f);

    [Header("Directional Light Intensity")]
    [SerializeField] private float intensityAt22h = 0.08f;
    [SerializeField] private float intensityAtMidnight = 0.02f;
    [SerializeField] private float intensityAt4h = 0.10f;
    [SerializeField] private float intensityAt6h = 0.32f;

    [Header("Directional Light Color")]
    [SerializeField] private Color colorAt22h = new Color(0.78f, 0.67f, 0.56f);
    [SerializeField] private Color colorAtMidnight = new Color(0.26f, 0.34f, 0.55f);
    [SerializeField] private Color colorAt4h = new Color(0.60f, 0.62f, 0.70f);
    [SerializeField] private Color colorAt6h = new Color(1.0f, 0.90f, 0.76f);

    [Header("Directional Light Shadows")]
    [SerializeField] private bool controlDirectionalShadows = true;
    [SerializeField] private LightShadows directionalShadowMode = LightShadows.Soft;
    [SerializeField, Range(0f, 1f)] private float shadowStrengthAt22h = 0.18f;
    [SerializeField, Range(0f, 1f)] private float shadowStrengthAtMidnight = 0.08f;
    [SerializeField, Range(0f, 1f)] private float shadowStrengthAt4h = 0.14f;
    [SerializeField, Range(0f, 1f)] private float shadowStrengthAt6h = 0.30f;
    [SerializeField, Range(0f, 2f)] private float directionalShadowBias = 0.08f;
    [SerializeField, Range(0f, 3f)] private float directionalShadowNormalBias = 0.85f;

    [Header("Ambient Light")]
    [SerializeField] private bool updateAmbientLight = true;
    [SerializeField] private Color ambientAt22h = new Color(0.06f, 0.06f, 0.08f);
    [SerializeField] private Color ambientAtMidnight = new Color(0.015f, 0.018f, 0.03f);
    [SerializeField] private Color ambientAt4h = new Color(0.050f, 0.052f, 0.060f);
    [SerializeField] private Color ambientAt6h = new Color(0.11f, 0.105f, 0.10f);

    [Header("Environment Intensity")]
    [SerializeField] private bool updateEnvironmentIntensity = true;
    [SerializeField, Range(0f, 1f)] private float ambientIntensityAt22h = 0.26f;
    [SerializeField, Range(0f, 1f)] private float ambientIntensityAtMidnight = 0.10f;
    [SerializeField, Range(0f, 1f)] private float ambientIntensityAt4h = 0.22f;
    [SerializeField, Range(0f, 1f)] private float ambientIntensityAt6h = 0.48f;
    [SerializeField, Range(0f, 1f)] private float reflectionIntensityAt22h = 0.14f;
    [SerializeField, Range(0f, 1f)] private float reflectionIntensityAtMidnight = 0.06f;
    [SerializeField, Range(0f, 1f)] private float reflectionIntensityAt4h = 0.17f;
    [SerializeField, Range(0f, 1f)] private float reflectionIntensityAt6h = 0.34f;

    [Header("Dawn")]
    [SerializeField, Range(0, 23)] private int dawnStartHour = 4;

    [Header("Dawn Brightness Floor")]
    [SerializeField] private bool enforceDawnBrightnessFloor = true;
    [SerializeField] private float minimumDirectionalIntensityAt6h = 0.30f;
    [SerializeField, Range(0f, 1f)] private float minimumAmbientIntensityAt6h = 0.45f;
    [SerializeField, Range(0f, 1f)] private float minimumReflectionIntensityAt6h = 0.30f;

    [Header("Behavior")]
    [SerializeField] private bool applyOnStart = true;

    void Awake()
    {
        UpgradeFromLegacyBrightPreset();
        ResolveReferences();
    }

    void Start()
    {
        if (applyOnStart)
            ApplyFromClock();
    }

    void Update()
    {
        ApplyFromClock();
    }

    void OnValidate()
    {
        UpgradeFromLegacyBrightPreset();

        if (Application.isPlaying)
            return;

        ResolveReferences();
        ApplyFromClock();
    }

    public void ApplyFromClock()
    {
        if (worldClock == null)
        {
            ResolveReferences();
        }

        if (worldClock == null)
            return;

        float t = worldClock.Progress01;
        float midnightProgress = GetProgressForHour(0);
        float dawnProgress = GetProgressForHour(dawnStartHour);
        float dawnLift01 = Mathf.InverseLerp(dawnProgress, 1f, t);

        if (directionalLight != null)
        {
            directionalLight.transform.rotation = Quaternion.Euler(Vector3.Lerp(lightEulerAt22h, lightEulerAt6h, t));
            float directionalIntensity = Evaluate4Point(t, midnightProgress, dawnProgress, intensityAt22h, intensityAtMidnight, intensityAt4h, intensityAt6h);

            if (enforceDawnBrightnessFloor)
            {
                float dawnFloor = Mathf.Lerp(intensityAt4h, minimumDirectionalIntensityAt6h, dawnLift01);
                directionalIntensity = Mathf.Max(directionalIntensity, dawnFloor);
            }

            directionalLight.intensity = directionalIntensity;
            directionalLight.color = Evaluate4PointColor(t, midnightProgress, dawnProgress, colorAt22h, colorAtMidnight, colorAt4h, colorAt6h);

            if (controlDirectionalShadows)
            {
                directionalLight.shadows = directionalShadowMode;
                directionalLight.shadowStrength = Evaluate4Point(t, midnightProgress, dawnProgress, shadowStrengthAt22h, shadowStrengthAtMidnight, shadowStrengthAt4h, shadowStrengthAt6h);
                directionalLight.shadowBias = directionalShadowBias;
                directionalLight.shadowNormalBias = directionalShadowNormalBias;
            }
        }

        if (updateAmbientLight)
        {
            RenderSettings.ambientLight = Evaluate4PointColor(t, midnightProgress, dawnProgress, ambientAt22h, ambientAtMidnight, ambientAt4h, ambientAt6h);
        }

        if (updateEnvironmentIntensity)
        {
            float ambientIntensity = Evaluate4Point(t, midnightProgress, dawnProgress, ambientIntensityAt22h, ambientIntensityAtMidnight, ambientIntensityAt4h, ambientIntensityAt6h);
            float reflectionIntensity = Evaluate4Point(t, midnightProgress, dawnProgress, reflectionIntensityAt22h, reflectionIntensityAtMidnight, reflectionIntensityAt4h, reflectionIntensityAt6h);

            if (enforceDawnBrightnessFloor)
            {
                float ambientFloor = Mathf.Lerp(ambientIntensityAt4h, minimumAmbientIntensityAt6h, dawnLift01);
                float reflectionFloor = Mathf.Lerp(reflectionIntensityAt4h, minimumReflectionIntensityAt6h, dawnLift01);

                ambientIntensity = Mathf.Max(ambientIntensity, ambientFloor);
                reflectionIntensity = Mathf.Max(reflectionIntensity, reflectionFloor);
            }

            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.reflectionIntensity = reflectionIntensity;
        }
    }

    private void ResolveReferences()
    {
        if (worldClock == null)
            worldClock = FindFirstObjectByType<WorldClock>();

        if (directionalLight == null)
            directionalLight = RenderSettings.sun;

        if (directionalLight == null)
        {
            Light[] lights = FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    directionalLight = lights[i];
                    break;
                }
            }
        }
    }

    private float GetProgressForHour(int targetHour)
    {
        float startHour = worldClock != null ? worldClock.StartHour : 22f;
        float endHour = worldClock != null ? worldClock.EndHour : 6f;

        float duration = endHour - startHour;
        if (duration <= 0f)
            duration += 24f;

        float offset = targetHour - startHour;
        if (offset < 0f)
            offset += 24f;

        if (duration <= Epsilon)
            return 0f;

        return Mathf.Clamp01(offset / duration);
    }

    private float Evaluate4Point(float t, float midnightProgress, float dawnProgress, float atStart, float atMidnight, float atDawn, float atEnd)
    {
        float pMidnight = Mathf.Clamp01(midnightProgress);
        float pDawn = Mathf.Clamp01(dawnProgress);

        if (pDawn <= pMidnight + 0.01f)
            pDawn = Mathf.Min(1f, pMidnight + 0.01f);

        if (t <= pMidnight)
            return Mathf.Lerp(atStart, atMidnight, Mathf.InverseLerp(0f, pMidnight, t));

        if (t <= pDawn)
            return Mathf.Lerp(atMidnight, atDawn, Mathf.InverseLerp(pMidnight, pDawn, t));

        return Mathf.Lerp(atDawn, atEnd, Mathf.InverseLerp(pDawn, 1f, t));
    }

    private Color Evaluate4PointColor(float t, float midnightProgress, float dawnProgress, Color atStart, Color atMidnight, Color atDawn, Color atEnd)
    {
        float pMidnight = Mathf.Clamp01(midnightProgress);
        float pDawn = Mathf.Clamp01(dawnProgress);

        if (pDawn <= pMidnight + 0.01f)
            pDawn = Mathf.Min(1f, pMidnight + 0.01f);

        if (t <= pMidnight)
            return Color.Lerp(atStart, atMidnight, Mathf.InverseLerp(0f, pMidnight, t));

        if (t <= pDawn)
            return Color.Lerp(atMidnight, atDawn, Mathf.InverseLerp(pMidnight, pDawn, t));

        return Color.Lerp(atDawn, atEnd, Mathf.InverseLerp(pDawn, 1f, t));
    }

    private void UpgradeFromLegacyBrightPreset()
    {
        bool isLegacyPreset =
            ApproximatelyVector(lightEulerAt22h, LegacyEulerAt22h) &&
            ApproximatelyVector(lightEulerAt6h, LegacyEulerAt6h) &&
            Mathf.Abs(intensityAt22h - 0.45f) < Epsilon &&
            Mathf.Abs(intensityAtMidnight - 0.15f) < Epsilon &&
            Mathf.Abs(intensityAt6h - 0.55f) < Epsilon &&
            ApproximatelyColor(colorAt22h, LegacyColorAt22h) &&
            ApproximatelyColor(colorAtMidnight, LegacyColorAtMidnight) &&
            ApproximatelyColor(colorAt6h, LegacyColorAt6h) &&
            ApproximatelyColor(ambientAt22h, LegacyAmbientAt22h) &&
            ApproximatelyColor(ambientAtMidnight, LegacyAmbientAtMidnight) &&
            ApproximatelyColor(ambientAt6h, LegacyAmbientAt6h);

        if (!isLegacyPreset)
            return;

        lightEulerAt22h = new Vector3(220f, -30f, 0f);
        lightEulerAt6h = new Vector3(335f, -30f, 0f);

        intensityAt22h = 0.05f;
        intensityAtMidnight = 0.015f;
        intensityAt4h = 0.10f;
        intensityAt6h = 0.30f;

        colorAt22h = new Color(0.72f, 0.64f, 0.56f);
        colorAtMidnight = new Color(0.22f, 0.30f, 0.50f);
        colorAt4h = new Color(0.56f, 0.60f, 0.70f);
        colorAt6h = new Color(0.98f, 0.88f, 0.75f);

        ambientAt22h = new Color(0.05f, 0.05f, 0.07f);
        ambientAtMidnight = new Color(0.010f, 0.012f, 0.020f);
        ambientAt4h = new Color(0.045f, 0.047f, 0.055f);
        ambientAt6h = new Color(0.10f, 0.096f, 0.090f);

        ambientIntensityAt22h = 0.20f;
        ambientIntensityAtMidnight = 0.08f;
        ambientIntensityAt4h = 0.20f;
        ambientIntensityAt6h = 0.45f;

        reflectionIntensityAt22h = 0.12f;
        reflectionIntensityAtMidnight = 0.05f;
        reflectionIntensityAt4h = 0.14f;
        reflectionIntensityAt6h = 0.30f;

        dawnStartHour = 4;
    }

    private bool ApproximatelyVector(Vector3 a, Vector3 b)
    {
        return Mathf.Abs(a.x - b.x) < Epsilon &&
               Mathf.Abs(a.y - b.y) < Epsilon &&
               Mathf.Abs(a.z - b.z) < Epsilon;
    }

    private bool ApproximatelyColor(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < Epsilon &&
               Mathf.Abs(a.g - b.g) < Epsilon &&
               Mathf.Abs(a.b - b.b) < Epsilon;
    }
}
