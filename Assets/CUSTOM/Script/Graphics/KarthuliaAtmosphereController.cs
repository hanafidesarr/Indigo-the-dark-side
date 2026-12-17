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
    public Color nightSkyAmbient = new Color(0.12f, 0.14f, 0.20f, 1f); // Moonlight indigo horor yang terlihat jelas di Editor & Gameplay
    public Color nightEquatorAmbient = new Color(0.06f, 0.07f, 0.09f, 1f);
    public Color nightGroundAmbient = new Color(0.03f, 0.03f, 0.035f, 1f); // Tanah gambut malam
    public Color nightFogColor = new Color(0.040f, 0.048f, 0.062f, 1f); // Kabut malam atmosferik
    public float nightFogDensity = 0.045f;
    public Color stormFogColor = new Color(0.030f, 0.038f, 0.050f, 1f);
    public float stormFogDensity = 0.065f;
    public Color moonColor = new Color(0.50f, 0.58f, 0.72f, 1f);
    public float moonIntensity = 0.35f; // Cahaya bulan perak malam horor, daratan dan pepohonan terlihat jelas
    public Vector3 moonRotation = new Vector3(42f, -45f, 0f);

    [Header("=== DAY SETTINGS (DESA - SIANG ASAP GAMBUT) ===")]
    public Material daySkyboxMaterial;
    public Color daySkyAmbient = new Color(0.44f, 0.39f, 0.38f, 1f);
    public Color dayEquatorAmbient = new Color(0.35f, 0.31f, 0.29f, 1f);
    public Color dayGroundAmbient = new Color(0.16f, 0.14f, 0.12f, 1f);
    [Tooltip("Aktifkan kabut asap gambut siang hari di Desa Karhutla (jarak pandang ~30-45m, samarkan pop-in rumput/pohon)")]
    public bool enableDayPeatFog = true;
    public Color dayFogColor = new Color(0.50f, 0.45f, 0.44f, 1f); // Kabut asap dusk mauve-taupe (selaras referensi)
    [Range(0f, 0.06f)]
    public float dayFogDensity = 0.026f;
    [Tooltip("Warna kabut asap lebih pekat/oranye-kelabu setelah mimpi api Ratih (Bagian 3 / Klimaks)")]
    public Color climaxDayFogColor = new Color(0.52f, 0.41f, 0.36f, 1f);
    [Range(0f, 0.06f)]
    public float climaxDayFogDensity = 0.033f;
    [Range(0.2f, 1.3f)]
    public float daySkyboxExposure = 0.48f;
    [Range(0.5f, 4.0f)]
    public float dayAtmosphereThickness = 2.6f;
    public Color sunColor = new Color(1.0f, 0.78f, 0.58f, 1f);
    public float sunIntensity = 0.85f;
    public Vector3 sunRotation = new Vector3(24f, -35f, 0f);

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
        if (currentMode == AtmosphereMode.Day_Desa && enableDayPeatFog)
            return;
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;
    }

    /// <summary>
    /// Mengatur transisi halus kabut asap gambut siang di Desa Karhutla
    /// (normal saat awal tiba di desa, menebal & agak kelabu-oranye setelah mimpi api Ratih).
    /// </summary>
    public void SetVillagePeatFog(bool climaxIntensity, float duration = 2.5f)
    {
        if (!enableDayPeatFog)
        {
            RenderSettings.fog = false;
            RenderSettings.fogDensity = 0f;
            return;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;

        float targetDensity = climaxIntensity ? climaxDayFogDensity : dayFogDensity;
        Color targetColor = climaxIntensity ? climaxDayFogColor : dayFogColor;

        if (fogRoutine != null) StopCoroutine(fogRoutine);
        if (duration <= 0.01f || !isActiveAndEnabled)
        {
            RenderSettings.fogDensity = targetDensity;
            RenderSettings.fogColor = targetColor;
        }
        else
        {
            fogRoutine = StartCoroutine(TransitionFogRoutine(targetDensity, targetColor, duration));
        }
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

        // 3. Kabut Malam Hutan (samarkan transisi billboard pohon & perkuat atmosfer horor)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.025f, 0.032f, 0.048f, 1f);
        RenderSettings.fogDensity = 0.034f;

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
                bool isCampfireLight = lName.Contains("Campfire") || lName.Contains("ApiUnggun") || pName.Contains("Campfire") || pName.Contains("ApiUnggun");
                l.renderMode = isCampfireLight ? LightRenderMode.ForcePixel : LightRenderMode.ForceVertex;
                // Pertahankan range & intensity yang diatur user di Inspector
                if (l.range <= 0f) l.range = 9f;
                if (l.intensity <= 0f) l.intensity = 1.2f;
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

            daySkyboxMaterial.DisableKeyword("_SUNDISK_HIGH_QUALITY");
            daySkyboxMaterial.EnableKeyword("_SUNDISK_SIMPLE");
            if (daySkyboxMaterial.HasProperty("_SunDisk")) daySkyboxMaterial.SetFloat("_SunDisk", 1f);
            if (daySkyboxMaterial.HasProperty("_SunSize")) daySkyboxMaterial.SetFloat("_SunSize", 0.055f);
            if (daySkyboxMaterial.HasProperty("_SunSizeConvergence")) daySkyboxMaterial.SetFloat("_SunSizeConvergence", 2.2f);
            if (daySkyboxMaterial.HasProperty("_AtmosphereThickness")) daySkyboxMaterial.SetFloat("_AtmosphereThickness", dayAtmosphereThickness);
            if (daySkyboxMaterial.HasProperty("_SkyTint")) daySkyboxMaterial.SetColor("_SkyTint", new Color(dayFogColor.r * 0.78f, dayFogColor.g * 0.76f, dayFogColor.b * 0.74f, 1f));
            if (daySkyboxMaterial.HasProperty("_GroundColor")) daySkyboxMaterial.SetColor("_GroundColor", new Color(dayFogColor.r * 0.72f, dayFogColor.g * 0.70f, dayFogColor.b * 0.66f, 1f));
            if (daySkyboxMaterial.HasProperty("_Exposure")) daySkyboxMaterial.SetFloat("_Exposure", daySkyboxExposure);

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

        // 3. Kabut Asap Gambut Siang (Karhutla) — sedang-tebal agar atmosfer kuat & samarkan pop-in
        RenderSettings.fog = enableDayPeatFog;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = dayFogColor;
        RenderSettings.fogDensity = enableDayPeatFog ? dayFogDensity : 0f;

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
                bool isHandLanternLight = GameControll.Instance != null
                    && GameControll.Instance.inventory != null
                    && GameControll.Instance.inventory.m_handLantern != null
                    && l.transform.IsChildOf(GameControll.Instance.inventory.m_handLantern.transform);
                if (isHandLanternLight)
                {
                    continue;
                }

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

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying && currentMode == AtmosphereMode.Day_Desa)
        {
            RenderSettings.fog = enableDayPeatFog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = dayFogColor;
            RenderSettings.fogDensity = enableDayPeatFog ? dayFogDensity : 0f;

            if (RenderSettings.skybox != null)
            {
                if (RenderSettings.skybox.HasProperty("_Exposure")) RenderSettings.skybox.SetFloat("_Exposure", daySkyboxExposure);
                if (RenderSettings.skybox.HasProperty("_AtmosphereThickness")) RenderSettings.skybox.SetFloat("_AtmosphereThickness", dayAtmosphereThickness);
                if (RenderSettings.skybox.HasProperty("_SkyTint")) RenderSettings.skybox.SetColor("_SkyTint", new Color(dayFogColor.r * 0.78f, dayFogColor.g * 0.76f, dayFogColor.b * 0.74f, 1f));
                if (RenderSettings.skybox.HasProperty("_GroundColor")) RenderSettings.skybox.SetColor("_GroundColor", new Color(dayFogColor.r * 0.72f, dayFogColor.g * 0.70f, dayFogColor.b * 0.66f, 1f));
            }
        }
    }
#endif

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
