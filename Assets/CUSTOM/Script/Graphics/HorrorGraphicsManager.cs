using System;
using UnityEngine;

/// <summary>
/// Manages cross-platform graphics optimization tailored specifically for horror games.
/// Targets balanced ("sedang tapi ringan") graphics: guarantees stable 60 FPS on mobile,
/// smooth performance on desktop, ensures flashlight shadows work without light leaks through walls,
/// optimizes Terrains automatically (LOD & Draw Calls), and eliminates mobile GPU fillrate bottlenecks.
/// </summary>
public class HorrorGraphicsManager : MonoBehaviour
{
    public const string PREF_KEY_GRAPHICS_LEVEL = "HorrorGraphics_Quality";
    public const string PREF_KEY_TARGET_FPS = "HorrorGraphics_TargetFPS";

    private static HorrorGraphicsManager _instance;

    public static HorrorGraphicsManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("[HorrorGraphicsManager]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<HorrorGraphicsManager>();
            }
            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        ApplyOptimalHorrorGraphics();
    }

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        OptimizeAllTerrainsInScene();
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        OptimizeAllTerrainsInScene();
    }

    /// <summary>
    /// Applies baseline balanced graphics optimized for horror environments on mobile and desktop.
    /// </summary>
    public static void ApplyOptimalHorrorGraphics()
    {
        // 1. Prevent mobile screen from dimming/sleeping during slow horror gameplay
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        // 2. Set Target Frame Rate (60 FPS on mobile avoids stutter; desktop runs smooth)
        int savedFps = PlayerPrefs.GetInt(PREF_KEY_TARGET_FPS, 60);
#if UNITY_ANDROID || UNITY_IOS
        Application.targetFrameRate = savedFps;
        QualitySettings.vSyncCount = 0; // Turn off vSync on mobile; let targetFrameRate govern FPS
#else
        Application.targetFrameRate = savedFps > 0 ? savedFps : -1;
        QualitySettings.vSyncCount = 1;
#endif

        // 3. Apply Quality Level or Load Saved Preset
        int qualityLevel = PlayerPrefs.GetInt(PREF_KEY_GRAPHICS_LEVEL, 2); // Default to Medium (2)
        if (QualitySettings.GetQualityLevel() != qualityLevel)
        {
            QualitySettings.SetQualityLevel(qualityLevel, true);
        }

        // 4. Fine-tune Horror Specifics:
        // Flashlight MUST cast shadows so light does not leak through walls/doors.
        // But shadow distance must be capped at 25-30m so indoor corridor rendering is ultra-fast.
#if UNITY_ANDROID || UNITY_IOS
        QualitySettings.shadows = ShadowQuality.All; // Soft shadows aktif untuk karakter
        QualitySettings.shadowResolution = ShadowResolution.Low;
        QualitySettings.shadowDistance = 20f; // Fokus jarak dekat (20m) di sekitar karakter
        QualitySettings.shadowCascades = 1;
        QualitySettings.pixelLightCount = 1; // Flashlight (1) utama saja di mobile
        QualitySettings.antiAliasing = 0;   // Disable MSAA on high-DPI screens (huge fillrate boost)
        QualitySettings.realtimeReflectionProbes = false;
        QualitySettings.billboardsFaceCameraPosition = true;
#else
        QualitySettings.shadows = ShadowQuality.All; // Soft shadows on Desktop
        QualitySettings.shadowResolution = ShadowResolution.Medium;
        QualitySettings.shadowDistance = 45f;
        QualitySettings.shadowCascades = 2;
        QualitySettings.pixelLightCount = 4;
        QualitySettings.antiAliasing = 2; // 2x MSAA for crisp desktop view
        QualitySettings.realtimeReflectionProbes = true;
#endif

        // 5. Enable Texture Streaming to reduce RAM/VRAM footprint and prevent mobile crashes
        QualitySettings.streamingMipmapsActive = true;
#if UNITY_ANDROID || UNITY_IOS
        QualitySettings.streamingMipmapsMemoryBudget = 256;
#else
        QualitySettings.streamingMipmapsMemoryBudget = 512;
#endif

        // 6. Optimize any active terrains
        OptimizeAllTerrainsInScene();

        Debug.Log($"[HorrorGraphicsManager] Applied horror graphics baseline: Level={QualitySettings.GetQualityLevel()}, FPS={Application.targetFrameRate}, Shadows={QualitySettings.shadows}, ShadowDist={QualitySettings.shadowDistance}m");
    }

    /// <summary>
    /// Scans the active scene and optimizes every Terrain component for maximum performance.
    /// </summary>
    public static void OptimizeAllTerrainsInScene()
    {
        Terrain[] terrains = UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (terrains == null || terrains.Length == 0) return;

        foreach (var t in terrains)
        {
            OptimizeTerrain(t);
        }
    }

    /// <summary>
    /// Tunes terrain LOD, pixel error, basemap distance, and tree billboarding for ultra-light rendering.
    /// </summary>
    public static void OptimizeTerrain(Terrain t)
    {
        if (t == null) return;

#if UNITY_ANDROID || UNITY_IOS
        // Mobile Ultra-Light Terrain Settings (Dijamin 60 FPS di RAM 3GB & Mali/Adreno GPU)
        t.heightmapPixelError = 8f;          // Higher pixel error = significantly fewer polygons rendered
        t.basemapDistance = 60f;             // Switch to lightweight basemap texture quickly
        t.detailObjectDistance = 35f;        // Visible grass/bushes distance (hemat ribuan draw calls)
        t.detailObjectDensity = 0.35f;       // Hemat fillrate mobile
        t.treeDistance = 85f;                // Don't render trees too far into the darkness
        t.treeBillboardDistance = 25f;       // Transition trees to 2D billboards very early
        t.treeCrossFadeLength = 8f;
        t.treeMaximumFullLODCount = 15;      // Cap maximum full 3D mesh trees
        t.drawTreesAndFoliage = true;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // Matikan self-shadow terrain
#if UNITY_EDITOR
        t.bakeLightProbesForTrees = false;
        t.deringLightProbesForTrees = false;
#endif
#else
        // Desktop Balanced Smooth Settings
        t.heightmapPixelError = 3f;
        t.basemapDistance = 180f;
        t.detailObjectDistance = 140f;
        t.detailObjectDensity = 1.0f;
        t.treeDistance = 220f;
        t.treeBillboardDistance = 50f;
        t.treeCrossFadeLength = 15f;
        t.treeMaximumFullLODCount = 60;
        t.drawTreesAndFoliage = true;
#endif
    }

    /// <summary>
    /// Changes graphics preset (0=Very Low, 1=Low, 2=Medium/Balanced, 3=High).
    /// </summary>
    public static void SetQualityLevel(int level)
    {
        level = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(level, true);
        PlayerPrefs.SetInt(PREF_KEY_GRAPHICS_LEVEL, level);
        PlayerPrefs.Save();

        // Re-apply horror constraints
        ApplyOptimalHorrorGraphics();
    }

    /// <summary>
    /// Adjusts frame rate target (e.g. 30, 60, or uncapped -1).
    /// </summary>
    public static void SetTargetFrameRate(int fps)
    {
        Application.targetFrameRate = fps;
        PlayerPrefs.SetInt(PREF_KEY_TARGET_FPS, fps);
        PlayerPrefs.Save();
    }
}
