using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RestaurantLightFlickerPhenomenon : MonoBehaviour
{
    [SerializeField] private string lightTag = "RestaurantLight";
    [SerializeField] private float flickerDuration = 2.5f;
    [SerializeField] private float minInterval = 0.03f;
    [SerializeField] private float maxInterval = 0.12f;
    [SerializeField] private float minIntensityMultiplier = 0.15f;
    [SerializeField] private float maxIntensityMultiplier = 1f;

    private readonly List<Light> lights = new();
    private readonly List<float> baseIntensity = new();

    private void OnEnable()
    {
        CacheLights();
        StartCoroutine(FlickerRoutine());
    }

    private void CacheLights()
    {
        lights.Clear();
        baseIntensity.Clear();

        GameObject[] tagged = GameObject.FindGameObjectsWithTag(lightTag);
        for (int i = 0; i < tagged.Length; i++)
        {
            Light l = tagged[i].GetComponent<Light>();
            if (l == null) continue;
            lights.Add(l);
            baseIntensity.Add(l.intensity);
        }
    }

    private IEnumerator FlickerRoutine()
    {
        float endTime = Time.time + flickerDuration;

        while (Time.time < endTime)
        {
            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i] == null) continue;
                lights[i].intensity = baseIntensity[i] * Random.Range(minIntensityMultiplier, maxIntensityMultiplier);
            }

            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
        }

        for (int i = 0; i < lights.Count; i++)
        {
            if (lights[i] != null) lights[i].intensity = baseIntensity[i];
        }
    }
}
