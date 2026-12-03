using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightmareSide.EditorTools
{
    public static class ScenePerformanceAuditor
    {
        [MenuItem("Horror Tools/Utility/Audit Terrain & Lighting Performance", priority = 1)]
        [InitializeOnLoadMethod]
        public static void AuditActiveScene()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== [PERFORMANCE AUDIT REPORT] ===");

            // 1. Audit Terrains
            Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine($"\n[1. TERRAINS IN SCENE] Total: {terrains.Length}");

            foreach (var t in terrains)
            {
                if (t == null) continue;
                sb.AppendLine($"\nTerrain: '{t.name}' (Active: {t.gameObject.activeInHierarchy})");
                sb.AppendLine($"  - Draw Heightmap: {t.drawHeightmap}");
                sb.AppendLine($"  - Draw Trees & Foliage: {t.drawTreesAndFoliage}");
                sb.AppendLine($"  - Detail Object Distance: {t.detailObjectDistance}m (Rekomendasi mobile: <= 35m)");
                sb.AppendLine($"  - Detail Object Density: {t.detailObjectDensity} (Rekomendasi: 0.5 - 0.7)");
                sb.AppendLine($"  - Tree Distance: {t.treeDistance}m");
                sb.AppendLine($"  - Tree Billboard Distance: {t.treeBillboardDistance}m");
                sb.AppendLine($"  - Heightmap Pixel Error: {t.heightmapPixelError}");
                sb.AppendLine($"  - Basemap Distance: {t.basemapDistance}m");
                sb.AppendLine($"  - Material Template: {(t.materialTemplate != null ? t.materialTemplate.name : "Default")}");

                if (t.terrainData != null)
                {
                    TerrainData td = t.terrainData;
                    sb.AppendLine($"  - TerrainData: '{td.name}' (Size: {td.size.x}x{td.size.z}m)");
                    
                    // Layers
                    int layerCount = td.terrainLayers != null ? td.terrainLayers.Length : 0;
                    sb.AppendLine($"  - Terrain Layers Count: {layerCount} {(layerCount > 4 ? "<color=red>[PERINGATAN: >4 LAYER MEMICU ADDPASS DOBEL RENDER!]</color>" : "<color=green>[AMAN: <= 4 Layer]</color>")}");
                    if (td.terrainLayers != null)
                    {
                        for (int i = 0; i < td.terrainLayers.Length; i++)
                        {
                            var l = td.terrainLayers[i];
                            sb.AppendLine($"      Layer [{i}]: {(l != null ? l.name : "null")}");
                        }
                    }

                    // Details (Grass / Mesh)
                    int detailCount = td.detailPrototypes != null ? td.detailPrototypes.Length : 0;
                    sb.AppendLine($"  - Detail Prototypes: {detailCount}");
                    if (td.detailPrototypes != null)
                    {
                        for (int i = 0; i < td.detailPrototypes.Length; i++)
                        {
                            var dp = td.detailPrototypes[i];
                            string pName = dp.usePrototypeMesh ? (dp.prototype != null ? dp.prototype.name : "null mesh") : (dp.prototypeTexture != null ? dp.prototypeTexture.name : "null tex");
                            sb.AppendLine($"      Detail [{i}]: {pName} | Type: {(dp.usePrototypeMesh ? "Mesh" : "Texture")} | Instancing: {dp.useInstancing} | RenderMode: {dp.renderMode}");
                        }
                    }

                    // Trees
                    int treeCount = td.treePrototypes != null ? td.treePrototypes.Length : 0;
                    sb.AppendLine($"  - Tree Prototypes: {treeCount} | Placed Trees: {td.treeInstanceCount}");
                }
            }

            // 2. Audit Lights
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine($"\n[2. LIGHTS IN SCENE] Total: {lights.Length}");
            int pixelLights = 0;
            foreach (var l in lights)
            {
                if (l == null || !l.gameObject.activeInHierarchy || !l.enabled) continue;
                bool isPixel = l.renderMode == LightRenderMode.ForcePixel || (l.renderMode == LightRenderMode.Auto && l.type == LightType.Directional);
                if (isPixel) pixelLights++;
                sb.AppendLine($"  Light: '{l.name}' | Type: {l.type} | Range: {l.range}m | Intensity: {l.intensity} | Shadows: {l.shadows} | Mode: {l.renderMode}");
            }
            sb.AppendLine($"  Active Pixel Lights: {pixelLights} (Rekomendasi mobile: <= 2)");

            // 3. Quality Settings
            sb.AppendLine($"\n[3. QUALITY SETTINGS]");
            sb.AppendLine($"  - Pixel Light Count: {QualitySettings.pixelLightCount}");
            sb.AppendLine($"  - Shadow Distance: {QualitySettings.shadowDistance}m");
            sb.AppendLine($"  - Shadow Cascades: {QualitySettings.shadowCascades}");
            sb.AppendLine($"  - Target Frame Rate: {Application.targetFrameRate}");

            sb.AppendLine("\n=== [END OF AUDIT REPORT] ===");
            Debug.Log(sb.ToString());
        }
    }
}
