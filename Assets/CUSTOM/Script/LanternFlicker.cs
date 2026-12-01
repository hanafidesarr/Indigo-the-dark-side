using UnityEngine;

public class LanternFlicker : MonoBehaviour
{
    public Light lanternLight;
    public float minIntensity = 3.0f;
    public float maxIntensity = 4.0f;
    public float flickerSpeed = 3.5f;

    [Header("Realistic Lantern Flame")]
    [Tooltip("Mengaktifkan sedikit perubahan warna hangat seperti api sumbu minyak asli (matikan untuk lampu non-lentera)")]
    public bool enableWarmColorShift = false;
    public Color coolFlameColor = new Color(1.0f, 0.56f, 0.18f, 1f);
    public Color warmFlameColor = new Color(1.0f, 0.72f, 0.32f, 1f);

    private float _noiseSeed;
    private float _baseRange;

    private void Awake()
    {
        if (lanternLight == null)
            lanternLight = GetComponent<Light>();

        _noiseSeed = Random.Range(0f, 1000f);
        if (lanternLight != null)
        {
            _baseRange = lanternLight.range;
        }
    }

    private void Update()
    {
        if (lanternLight == null) return;

        // Gabungkan gelombang lambat (hembusan angin malam) + kedipan halus sumbu api
        float speed = Mathf.Max(0.25f, flickerSpeed);
        float t = Time.time * speed;
        float slowWave = Mathf.PerlinNoise(_noiseSeed + t * 0.45f, 0.37f);
        float fineFlicker = Mathf.PerlinNoise(_noiseSeed + t * 1.9f, 4.13f);
        float blend = Mathf.Clamp01(slowWave * 0.7f + fineFlicker * 0.3f);

        lanternLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, blend);

        if (_baseRange > 0f)
        {
            // Sedikit napas radius cahaya (+/- 3%) agar terasa hidup seperti lentera sungguhan
            lanternLight.range = _baseRange * Mathf.Lerp(0.97f, 1.03f, blend);
        }

        if (enableWarmColorShift)
        {
            lanternLight.color = Color.Lerp(coolFlameColor, warmFlameColor, blend);
        }
    }
}
