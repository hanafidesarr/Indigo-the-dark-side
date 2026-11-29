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
    public float moonIntensity = 0.04f; // Bulan sangat redup, spotlight senter player jadi cahaya utama!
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
        // Controller ini KHUSUS dan HANYA untuk scene gameplay "Karthulia"!
        // Jangan jalankan override kamera/lighting jika berada di scene lain (misal MainMenu).
        if (gameObject.scene.name != "Karthulia")
        {
            enabled = false;
            return;
        }

        Instance = this;

        // Simpan referensi skybox malam bawaan scene sebelum diganti (penting untuk AssetBundle Android)
        if (nightSkyboxMaterial == null && RenderSettings.skybox != null &&
            !RenderSettings.skybox.name.Contains("day") && !RenderSettings.skybox.name.Contains("Day"))
        {
            nightSkyboxMaterial = RenderSettings.skybox;
        }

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
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;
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
        currentMode = AtmosphereMode.Night_Hutan;

        // 1. Skybox Malam Gelap
        if (nightSkyboxMaterial == null)
        {
#if UNITY_EDITOR
            nightSkyboxMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/SKY/night_sky.mat");
#endif
            if (nightSkyboxMaterial == null && RenderSettings.skybox != null &&
                !RenderSettings.skybox.name.Contains("day") && !RenderSettings.skybox.name.Contains("Day"))
            {
                nightSkyboxMaterial = RenderSettings.skybox;
            }
        }

        if (nightSkyboxMaterial != null)
        {
            RenderSettings.skybox = nightSkyboxMaterial;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            AssetBundleSkyboxShaderFixer.FixSkyboxRuntime();

            if (RenderSettings.skybox.HasProperty("_Exposure"))
                RenderSettings.skybox.SetFloat("_Exposure", 0.18f);
            if (RenderSettings.skybox.HasProperty("_Tint"))
                RenderSettings.skybox.SetColor("_Tint", new Color(0.18f, 0.20f, 0.26f, 0.5f));
        }

        // 2. Trilight Ambient Gelap Gulita (Malam Hutan)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = nightSkyAmbient;
        RenderSettings.ambientEquatorColor = nightEquatorAmbient;
        RenderSettings.ambientGroundColor = nightGroundAmbient;
        RenderSettings.ambientIntensity = 0.35f;

        // 3. Fog Dimatikan Total Sesuai Permintaan
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;

        // 4. Directional Light (Moonlight - Redup Minim, Tanpa Shadow) & Senter Player Nyala
        QualitySettings.shadows = ShadowQuality.Disable;
        EnsureMainLight();
        if (mainLight != null)
        {
            mainLight.transform.rotation = Quaternion.Euler(moonRotation);
            mainLight.color = moonColor;
            mainLight.intensity = 0.04f;
            mainLight.shadows = LightShadows.None;
            RenderSettings.sun = mainLight;
        }

        Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l == null) continue;
            l.shadows = LightShadows.None;
            string lName = l.gameObject.name;
            string pName = l.transform.parent != null ? l.transform.parent.name : "";
            if (lName.Contains("Cliff_PeatEmbers") || lName.Contains("Cahaya_Lentera") || pName.Contains("Lentera_"))
            {
                l.enabled = false;
                continue;
            }
            if (l.type == LightType.Spot)
            {
                l.enabled = true;
                l.renderMode = LightRenderMode.ForcePixel;
                // Pertahankan range & intensity yang diatur user di Inspector (jangan overwrite ke 20f)
                if (l.range <= 0f) l.range = 30f;
                if (l.intensity <= 0f) l.intensity = 2.0f;
            }
            else if (l.type == LightType.Point)
            {
                l.renderMode = LightRenderMode.ForceVertex;
                if (l.range > 9f) l.range = 9f;
                if (l.intensity > 1.2f) l.intensity = 1.2f;
            }
        }

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            if (cam == null || cam.gameObject.name.Contains("UI") || cam.gameObject.name.Contains("Overlay")) continue;
            cam.farClipPlane = 50f;
        }

        DynamicGI.UpdateEnvironment();
        Debug.Log("[KarthuliaAtmosphereController] Berhasil beralih ke Atmosfer MALAM HARI (Terrain_Hutan)!");
    }

    public void ApplyDayAtmosphere()
    {
        currentMode = AtmosphereMode.Day_Desa;

        // 1. Skybox Siang (Terrain_Desa)
        if (daySkyboxMaterial == null)
        {
#if UNITY_EDITOR
            daySkyboxMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/SKY/karthulia_day_sky.mat");
#endif
            if (daySkyboxMaterial == null)
            {
                Shader procShader = Shader.Find("Skybox/Procedural");
                if (procShader != null)
                {
                    daySkyboxMaterial = new Material(procShader);
                    daySkyboxMaterial.name = "M_Runtime_Karthulia_Day_Sky";
                }
            }
        }

        if (daySkyboxMaterial != null)
        {
            Shader procShader = Shader.Find("Skybox/Procedural");
            if (procShader != null) daySkyboxMaterial.shader = procShader;

            daySkyboxMaterial.EnableKeyword("_SUNDISK_HIGH_QUALITY");
            if (daySkyboxMaterial.HasProperty("_SunDisk")) daySkyboxMaterial.SetFloat("_SunDisk", 2f);
            if (daySkyboxMaterial.HasProperty("_SunSize")) daySkyboxMaterial.SetFloat("_SunSize", 0.04f);
            if (daySkyboxMaterial.HasProperty("_SunSizeConvergence")) daySkyboxMaterial.SetFloat("_SunSizeConvergence", 5f);
            if (daySkyboxMaterial.HasProperty("_AtmosphereThickness")) daySkyboxMaterial.SetFloat("_AtmosphereThickness", 1.35f);
            if (daySkyboxMaterial.HasProperty("_SkyTint")) daySkyboxMaterial.SetColor("_SkyTint", new Color(0.70f, 0.65f, 0.58f, 1f));
            if (daySkyboxMaterial.HasProperty("_GroundColor")) daySkyboxMaterial.SetColor("_GroundColor", new Color(0.32f, 0.28f, 0.22f, 1f));
            if (daySkyboxMaterial.HasProperty("_Exposure")) daySkyboxMaterial.SetFloat("_Exposure", 0.95f);

            RenderSettings.skybox = daySkyboxMaterial;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            AssetBundleSkyboxShaderFixer.FixSkyboxRuntime();
        }

        // 2. Trilight Ambient Siang Terang (Terrain_Desa)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = daySkyAmbient;
        RenderSettings.ambientEquatorColor = dayEquatorAmbient;
        RenderSettings.ambientGroundColor = dayGroundAmbient;
        RenderSettings.ambientIntensity = 1.0f;

        // 3. Fog Siang (Dimatikan / Jernih)
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;

        // 4. Directional Light (Sunlight Terik Siang Tanpa Shadow) & Matikan Senter Malam
        QualitySettings.shadows = ShadowQuality.Disable;
        EnsureMainLight();
        if (mainLight != null)
        {
            mainLight.transform.rotation = Quaternion.Euler(sunRotation);
            mainLight.color = sunColor;
            mainLight.intensity = sunIntensity;
            mainLight.shadows = LightShadows.None;
            RenderSettings.sun = mainLight;
        }

        Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l == null) continue;
            l.shadows = LightShadows.None;
            if (l.type == LightType.Spot || l.type == LightType.Point)
            {
                l.intensity = 0f;
                l.enabled = false;
            }
        }

        // 5. Jarak pandang kamera untuk area Desa Siang (120m sudah mencakup seluruh lembah desa)
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            if (cam == null || cam.gameObject.name.Contains("UI") || cam.gameObject.name.Contains("Overlay")) continue;
            cam.farClipPlane = 120f;
        }

        DynamicGI.UpdateEnvironment();
        Debug.Log("[KarthuliaAtmosphereController] Berhasil beralih ke Atmosfer SIANG HARI (Terrain_Desa)!");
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
