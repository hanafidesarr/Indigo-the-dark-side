using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Memperbaiki bug shader pada Skybox dan Terrain saat dimuat dari AssetBundle di Android.
/// 
/// PENYEBAB MASALAH DI MOBILE:
/// Ketika scene atau material dimuat dari AssetBundle di HP (Android), Unity memutuskan pointer internal
/// ke built-in shader (seperti Nature/Terrain/Standard, Skybox/Cubemap, atau Skybox/Procedural).
/// Selain itu, jika project berjalan di Built-in Render Pipeline (GraphicsSettings.currentRenderPipeline == null),
/// pemasangan shader URP (Universal Render Pipeline/Terrain/Lit) akan membuat Terrain tidak terlihat (invisible).
/// 
/// SOLUSI:
/// Script ini otomatis berjalan setiap kali scene selesai dimuat, mendeteksi pipeline aktif (Built-in vs URP),
/// dan menyambungkan kembali shader Terrain serta Skybox yang tepat secara instan.
/// </summary>
public static class AssetBundleSkyboxShaderFixer
{
    private static Material s_CachedBuiltInTerrainMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        CacheDummyTerrainMaterial();
        FixSkyboxRuntime();
        FixTerrainRuntime();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CacheDummyTerrainMaterial();
        FixSkyboxRuntime();
        FixTerrainRuntime();
    }

    private static void CacheDummyTerrainMaterial()
    {
        if (s_CachedBuiltInTerrainMaterial != null) return;

        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (terrains == null) return;

        foreach (var t in terrains)
        {
            if (t != null && t.gameObject.name.Contains("Dummy") && t.materialTemplate != null)
            {
                Shader s = t.materialTemplate.shader;
                if (s != null && s.isSupported && !s.name.Contains("Universal Render Pipeline") && !s.name.Contains("Error"))
                {
                    s_CachedBuiltInTerrainMaterial = new Material(t.materialTemplate);
                    s_CachedBuiltInTerrainMaterial.name = "M_Cached_Default_Terrain_Standard";
                    Object.DontDestroyOnLoad(s_CachedBuiltInTerrainMaterial);
                    break;
                }
            }
        }
    }

    public static void FixTerrainRuntime()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (terrains == null || terrains.Length == 0) return;

        bool isSRPActive = GraphicsSettings.currentRenderPipeline != null && QualitySettings.renderPipeline != null;

        Shader targetTerrainShader = null;
        if (isSRPActive)
        {
            targetTerrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        }

        if (targetTerrainShader == null)
        {
            targetTerrainShader = Shader.Find("Nature/Terrain/Standard");
        }
        if (targetTerrainShader == null)
        {
            targetTerrainShader = Shader.Find("Nature/Terrain/Diffuse");
        }

        if (targetTerrainShader == null) return;

        foreach (var t in terrains)
        {
            if (t == null) continue;
            // Abaikan dummy terrain di bawah tanah
            if (t.gameObject.name.Contains("Dummy")) continue;

            // Pastikan render heightmap terrain selalu menyala
            t.drawHeightmap = true;
            if (!t.enabled) t.enabled = true;

            bool needsRebind = false;
            if (t.materialTemplate == null)
            {
                needsRebind = true;
            }
            else
            {
                Shader s = t.materialTemplate.shader;
                if (s == null || !s.isSupported || s.name.Contains("Error") || s.name.Contains("InternalErrorShader"))
                {
                    needsRebind = true;
                }
                else if (!isSRPActive && s.name.Contains("Universal Render Pipeline"))
                {
                    // Project berjalan di Built-in RP, shader URP akan membuat terrain invisible!
                    needsRebind = true;
                }
#if !UNITY_EDITOR
                // Di Android dari AssetBundle, pointer built-in shader selalu perlu di-refresh ke shader lokal APK
                needsRebind = true;
#endif
            }

            if (needsRebind)
            {
                if (!isSRPActive && s_CachedBuiltInTerrainMaterial != null)
                {
                    t.materialTemplate = s_CachedBuiltInTerrainMaterial;
                }
                else if (t.materialTemplate == null || t.materialTemplate.name.StartsWith("Default-Terrain") || t.materialTemplate.shader.name.Contains("Universal Render Pipeline"))
                {
                    Material newMat = new Material(targetTerrainShader);
                    newMat.name = "M_Runtime_TerrainStandard_" + t.name;
                    t.materialTemplate = newMat;
                }
                else
                {
                    t.materialTemplate.shader = targetTerrainShader;
                }
                Debug.Log($"[AssetBundleTerrainFixer] Berhasil menyambungkan shader '{targetTerrainShader.name}' ke Terrain '{t.name}'!");
            }
        }
    }

    public static void FixSkyboxRuntime()
    {
        if (RenderSettings.skybox == null) return;

        Material sky = RenderSettings.skybox;
        Shader s = sky.shader;

        // Cek apakah shader hilang, tidak didukung di HP, atau berupa error shader (pink)
        bool isInvalid = s == null || 
                         !s.isSupported || 
                         s.name.Contains("InternalErrorShader") || 
                         s.name.Contains("Error") ||
                         s.name.Contains("Hidden");

#if !UNITY_EDITOR
        // Di mobile Android dari AssetBundle, pointer shader bawaan selalu perlu disambungkan ulang
        isInvalid = true;
#endif

        if (isInvalid)
        {
            Shader targetShader = null;

            // 1. Cek apakah ini Skybox Procedural (Siang Hari Desa mempunya _SunSize / _AtmosphereThickness)
            if (sky.HasProperty("_SunSize") || sky.HasProperty("_AtmosphereThickness") || sky.name.Contains("day_sky"))
            {
                targetShader = Shader.Find("Skybox/Procedural");
            }

            // 2. Coba Skybox/Cubemap jika material punya properti cubemap _Tex
            if (targetShader == null && sky.HasProperty("_Tex") && sky.GetTexture("_Tex") != null)
            {
                targetShader = Shader.Find("Skybox/Cubemap");
            }

            // 3. Jika tidak ada _Tex, coba Skybox/Panoramic
            if (targetShader == null && sky.HasProperty("_MainTex") && sky.GetTexture("_MainTex") != null)
            {
                targetShader = Shader.Find("Skybox/Panoramic");
            }

            // 4. Fallback umum
            if (targetShader == null) targetShader = Shader.Find("Skybox/Cubemap");
            if (targetShader == null) targetShader = Shader.Find("Skybox/Panoramic");
            if (targetShader == null) targetShader = Shader.Find("Skybox/Procedural");

            if (targetShader != null)
            {
                sky.shader = targetShader;
                Debug.Log($"[AssetBundleSkyboxShaderFixer] Berhasil menyambungkan shader '{targetShader.name}' ke Skybox ({sky.name})!");
            }
            else
            {
                Debug.LogWarning("[AssetBundleSkyboxShaderFixer] Gagal menemukan shader Skybox di build APK!");
            }
        }
    }
}
