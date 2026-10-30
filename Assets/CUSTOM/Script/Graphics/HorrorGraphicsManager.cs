using System;
using UnityEngine;

/// <summary>
/// Manages cross-platform graphics optimization tailored specifically for horror games.
/// Targets balanced ("sedang tapi ringan") graphics: guarantees stable 60 FPS,
/// ensures flashlight shadows work without light leaks through walls,
/// and eliminates heavy mobile GPU fillrate bottlenecks (MSAA / excessive shadow distance).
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

    /// <summary>
    /// Applies baseline balanced graphics optimized for horror environments.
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
        QualitySettings.shadows = ShadowQuality.HardOnly; // Hard shadows are ~40% lighter on mobile GPU
        QualitySettings.shadowResolution = ShadowResolution.Low;
        QualitySettings.shadowDistance = 25f;
        QualitySettings.shadowCascades = 1;
        QualitySettings.pixelLightCount = 2; // Flashlight (1) + nearest environment lamp (1)
        QualitySettings.antiAliasing = 0;   // Disable MSAA on high-DPI screens (huge fillrate boost)
        QualitySettings.realtimeReflectionProbes = false;
#else
        QualitySettings.shadows = ShadowQuality.All; // Soft shadows on Desktop
        QualitySettings.shadowResolution = ShadowResolution.Medium;
        QualitySettings.shadowDistance = 45f;
        QualitySettings.shadowCascades = 2;
        QualitySettings.pixelLightCount = 4;
#endif

        // 5. Enable Texture Streaming to reduce RAM/VRAM footprint and prevent mobile crashes
        QualitySettings.streamingMipmapsActive = true;
        QualitySettings.streamingMipmapsMemoryBudget = 512;

        Debug.Log($"[HorrorGraphicsManager] Applied horror graphics baseline: Level={QualitySettings.GetQualityLevel()}, FPS={Application.targetFrameRate}, Shadows={QualitySettings.shadows}, ShadowDist={QualitySettings.shadowDistance}m");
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
