using UnityEngine;

public class SmoothFlicker : MonoBehaviour
{
    public Light lightSource;
    public float speed = 5f;
    public float minIntensity = 0.5f;
    public float maxIntensity = 1.2f;

    void Update()
    {
        float noise = Mathf.PerlinNoise(Time.time * speed, 0.0f);
        lightSource.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise);
    }
}