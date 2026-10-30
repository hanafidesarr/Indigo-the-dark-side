using UnityEngine;

[RequireComponent(typeof(Light))]
public class FireLightFlicker : MonoBehaviour
{
    [Tooltip("Minimum intensity cahaya")]
    public float minIntensity = 1.2f;

    [Tooltip("Maximum intensity cahaya")]
    public float maxIntensity = 2.8f;

    [Tooltip("Kecepatan kedipan api")]
    public float flickerSpeed = 7.0f;

    private Light m_light;
    private float m_randomOffset;

    private void Awake()
    {
        m_light = GetComponent<Light>();
        m_randomOffset = Random.Range(0f, 100f);
    }

    private void Update()
    {
        if (m_light == null) return;
        float noise = Mathf.PerlinNoise(Time.time * flickerSpeed + m_randomOffset, 0f);
        m_light.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise);
    }
}

