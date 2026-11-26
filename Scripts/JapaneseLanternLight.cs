using UnityEngine;

[RequireComponent(typeof(Light))]
public sealed class JapaneseLanternLight : MonoBehaviour
{
    [SerializeField, Min(0f)] private float baseIntensity = 0.75f;
    [SerializeField, Range(0f, 1f)] private float flickerAmount = 0.22f;
    [SerializeField, Min(0.01f)] private float flickerSpeed = 1.5f;

    private Light lanternLight;
    private float noiseOffset;

    private void Awake()
    {
        lanternLight = GetComponent<Light>();
        noiseOffset = Random.Range(0f, 1000f);
    }

    private void Update()
    {
        float noise = Mathf.PerlinNoise(noiseOffset, Time.time * flickerSpeed);
        float flicker = Mathf.Lerp(1f - flickerAmount, 1f + flickerAmount, noise);
        lanternLight.intensity = baseIntensity * flicker;
    }
}
