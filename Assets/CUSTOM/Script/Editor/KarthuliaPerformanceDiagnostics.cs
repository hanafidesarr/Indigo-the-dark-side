#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class KarthuliaPerformanceDiagnostics
{
    [MenuItem("Horror Tools/Karhutla/Run Karthulia Performance Diagnostics")]
    public static void RunDiagnostics()
    {
        Debug.Log("=== [KARTHULIA PERFORMANCE DIAGNOSTICS] ===");

        // 1. Check Terrains
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Debug.Log($"[DIAGNOSTICS] Terrains Found: {terrains.Length}");
        foreach (var t in terrains)
        {
            if (t == null) continue;
            Debug.Log($"• Terrain: {t.name} (Active: {t.gameObject.activeInHierarchy}) | Size: {t.terrainData?.size} | Heightmap Res: {t.terrainData?.heightmapResolution} | Detail Dist: {t.detailObjectDistance} | Tree Dist: {t.treeDistance} | Pixel Error: {t.heightmapPixelError}");
        }

        // 2. Check Lights
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int realtimeShadowLights = 0;
        int activeLights = 0;
        foreach (var l in lights)
        {
            if (l.gameObject.activeInHierarchy)
            {
                activeLights++;
                if (l.shadows != LightShadows.None) realtimeShadowLights++;
            }
        }
        Debug.Log($"[DIAGNOSTICS] Total Lights: {lights.Length} (Active: {activeLights}, Realtime Shadow Casters: {realtimeShadowLights})");

        // 3. Check Particle Systems
        ParticleSystem[] particles = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int activeParticles = 0;
        foreach (var p in particles)
        {
            if (p.gameObject.activeInHierarchy) activeParticles++;
        }
        Debug.Log($"[DIAGNOSTICS] Particle Systems: {particles.Length} (Active: {activeParticles})");

        // 4. Check Mesh Renderers & Shadows
        MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int shadowCasters = 0;
        int activeRenderers = 0;
        foreach (var r in renderers)
        {
            if (r.gameObject.activeInHierarchy)
            {
                activeRenderers++;
                if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) shadowCasters++;
            }
        }
        Debug.Log($"[DIAGNOSTICS] Mesh Renderers: {renderers.Length} (Active: {activeRenderers}, Shadow Casters: {shadowCasters})");

        // 5. Check GrassWindSway components
        GrassWindSway[] sways = Object.FindObjectsByType<GrassWindSway>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Debug.Log($"[DIAGNOSTICS] GrassWindSway Components (Update loops): {sways.Length}");

        // 6. Check Cameras
        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Debug.Log($"[DIAGNOSTICS] Cameras: {cameras.Length}");

        Debug.Log("=== [END DIAGNOSTICS] ===");
    }
}
#endif
