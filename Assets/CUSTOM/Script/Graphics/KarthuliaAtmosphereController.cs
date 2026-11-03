using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Mengatur atmosfer pencahayaan dramatis dan realistis untuk scene Karthulia:
/// Mode 1: Hutan Malam Hari (Badai, Gelap, Moonlight perak, Kabut tebal indigo).
/// Mode 2: Desa Siang Hari (Siang berkabut asap gambut, Matahari pucat terik, Kabut hangat).
/// </summary>
public class KarthuliaAtmosphereController : MonoBehaviour
{
    public enum AtmosphereMode { Night_Hutan, Day_Desa }

    [Header("=== MODE STATUS ===")]
    public AtmosphereMode currentMode = AtmosphereMode.Night_Hutan;

    public static KarthuliaAtmosphereController Instance { get; private set; }

    [Header("=== NIGHT SETTINGS (HUTAN - DARK HORROR OPTIMIZED) ===")]
    public Material nightSkyboxMaterial;
    public Color nightSkyAmbient = new Color(0.020f, 0.024f, 0.035f, 1f); // Gelap pekat, fokus ke senter player
    public Color nightEquatorAmbient = new Color(0.010f, 0.012f, 0.016f, 1f);
    public Color nightGroundAmbient = new Color(0.003f, 0.003f, 0.003f, 1f); // Tanah gambut hitam pekat
    public Color nightFogColor = new Color(0.040f, 0.048f, 0.062f, 1f); // Kabut malam tebal atmosferik yang terlihat jelas
    public float nightFogDensity = 0.075f; // Kabut sangat tebal di depan pandangan player
    public Color stormFogColor = new Color(0.030f, 0.038f, 0.050f, 1f);
    public float stormFogDensity = 0.095f; // Sangat pekat saat badai hujan
    public Color moonColor = new Color(0.40f, 0.48f, 0.62f, 1f);
    public float moonIntensity = 0.06f; // Bulan sangat redup, spotlight senter player jadi cahaya utama!
    public Vector3 moonRotation = new Vector3(42f, -45f, 0f);

    [Header("=== DAY SETTINGS (DESA) ===")]
    public Material daySkyboxMaterial;
    public Color daySkyAmbient = new Color(0.72f, 0.70f, 0.64f, 1f);
    public Color dayEquatorAmbient = new Color(0.52f, 0.50f, 0.45f, 1f);
    public Color dayGroundAmbient = new Color(0.28f, 0.25f, 0.20f, 1f);
    public Color dayFogColor = new Color(0.68f, 0.64f, 0.56f, 1f); // Kabut asap gambut siang
    public float dayFogDensity = 0.016f;
    public Color sunColor = new Color(1.0f, 0.95f, 0.85f, 1f);
    public float sunIntensity = 1.05f;
    public Vector3 sunRotation = new Vector3(52f, -30f, 0f);

    [Header("=== SHARED LIGHT REFERENCE ===")]
    public Light mainLight;

    private Coroutine fogRoutine;

    private void Awake()
    {
        Instance = this;
        if (currentMode == AtmosphereMode.Night_Hutan)
        {
            ApplyNightAtmosphere();
        }
        else
        {
            ApplyDayAtmosphere();
        }
    }

    /// <summary>
    /// Menebalkan kabut area secara dinamis saat hujan badai tiba-tiba mengguyur.
    /// </summary>
    public void SetStormFog(bool isStorm, float duration = 2.5f)
    {
        if (currentMode != AtmosphereMode.Night_Hutan) return;

        if (fogRoutine != null) StopCoroutine(fogRoutine);
        fogRoutine = StartCoroutine(TransitionFogRoutine(
            isStorm ? stormFogDensity : nightFogDensity,
            isStorm ? stormFogColor : nightFogColor,
            duration
        ));
    }

    private System.Collections.IEnumerator TransitionFogRoutine(float targetDensity, Color targetColor, float duration)
    {
        float startDensity = RenderSettings.fogDensity;
        Color startColor = RenderSettings.fogColor;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            RenderSettings.fogDensity = Mathf.Lerp(startDensity, targetDensity, t);
            RenderSettings.fogColor = Color.Lerp(startColor, targetColor, t);
            yield return null;
        }

        RenderSettings.fogDensity = targetDensity;
        RenderSettings.fogColor = targetColor;
        fogRoutine = null;
    }

    public void SwitchToNightMode()
    {
        currentMode = AtmosphereMode.Night_Hutan;
        ApplyNightAtmosphere();
    }

    public void SwitchToDayMode()
    {
        currentMode = AtmosphereMode.Day_Desa;
        ApplyDayAtmosphere();
    }

    public void ApplyNightAtmosphere()
    {
        // 1. Skybox
        if (nightSkyboxMaterial == null)
        {
#if UNITY_EDITOR
            nightSkyboxMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/SKY/night_sky.mat");
#endif
        }

        if (nightSkyboxMaterial != null)
        {
            RenderSettings.skybox = nightSkyboxMaterial;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        }

        // 2. Trilight Ambient Gelap Gulita
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = nightSkyAmbient;
        RenderSettings.ambientEquatorColor = nightEquatorAmbient;
        RenderSettings.ambientGroundColor = nightGroundAmbient;
        RenderSettings.ambientIntensity = 0.35f;

        // 3. Fog Malam Hitam Arang
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = nightFogColor;
        RenderSettings.fogDensity = nightFogDensity;

        // 4. Directional Light (Moonlight - Redup Minim)
        EnsureMainLight();
        if (mainLight != null)
        {
            mainLight.transform.rotation = Quaternion.Euler(moonRotation);
            mainLight.color = moonColor;
            mainLight.intensity = moonIntensity;
            mainLight.shadows = LightShadows.Soft;
            mainLight.shadowStrength = 0.30f;
            RenderSettings.sun = mainLight;
        }
    }

    public void ApplyDayAtmosphere()
    {
        // 1. Skybox Siang
        if (daySkyboxMaterial == null)
        {
#if UNITY_EDITOR
            daySkyboxMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/SKY/karthulia_day_sky.mat");
#endif
        }

        if (daySkyboxMaterial != null)
        {
            RenderSettings.skybox = daySkyboxMaterial;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        }

        // 2. Trilight Ambient Siang
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = daySkyAmbient;
        RenderSettings.ambientEquatorColor = dayEquatorAmbient;
        RenderSettings.ambientGroundColor = dayGroundAmbient;
        RenderSettings.ambientIntensity = 1f;

        // 3. Fog Siang (Kabut Khusus Hanya di Hutan, di Desa Siang Dimatikan/Jernih)
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0.0005f;

        // 4. Directional Light (Sunlight)
        EnsureMainLight();
        if (mainLight != null)
        {
            mainLight.transform.rotation = Quaternion.Euler(sunRotation);
            mainLight.color = sunColor;
            mainLight.intensity = sunIntensity;
            mainLight.shadows = LightShadows.Soft;
            mainLight.shadowStrength = 0.80f;
            RenderSettings.sun = mainLight;
        }

        Debug.Log("[KarthuliaAtmosphereController] Berhasil beralih ke Atmosfer SIANG HARI (Desa)!");
    }

    private void EnsureMainLight()
    {
        if (mainLight == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    mainLight = l;
                    break;
                }
            }
        }
    }
}
