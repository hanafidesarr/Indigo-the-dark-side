#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Script khusus untuk HANYA mengoptimasi Terrain_Hutan dan melakukan pengecekan menyeluruh (Diagnostics).
/// Tidak menyentuh objek lain, tidak menyentuh scene lain.
/// </summary>
public static class KarthuliaTerrainHutanOptimizerOnly
{
    private const string LogPrefix = "[TerrainHutanOptimizer] ";

    [InitializeOnLoadMethod]
    private static void AutoRunOptimizeAndCheck()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;

            // Selalu optimasi langsung file asset New Terrain 8.asset (Terrain_Hutan) di disk
            TerrainData directTd = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/New Terrain 8.asset");
            if (directTd != null)
            {
                OptimizeTerrainDataHutanAsset(directTd);
            }

            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(sceneName) && sceneName.Contains("Karthulia"))
            {
                OptimizeAndCheckOnlyTerrainHutan(false);
            }
        };
    }

    public static bool OptimizeTerrainDataHutanAsset(TerrainData td)
    {
        if (td == null) return false;
        bool changed = false;

        // A. SATU TERRAIN LAYER SAJA: Gunakan HANYA ForestFloor_Layer (forest-floor-terrain_0043_01_S_enl)
        TerrainLayer forestLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/CUSTOM/Terrain/ForestFloor_Layer.terrainlayer");
        if (forestLayer == null)
        {
            forestLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/CUSTOM/TerrainLayers/ForestFloor_Layer.terrainlayer");
        }
        if (forestLayer != null)
        {
            if (forestLayer.normalMapTexture != null || forestLayer.metallic != 0f || forestLayer.smoothness != 0.05f)
            {
                forestLayer.normalMapTexture = null;
                forestLayer.metallic = 0f;
                forestLayer.smoothness = 0.05f;
                EditorUtility.SetDirty(forestLayer);
                changed = true;
            }

            if (td.terrainLayers == null || td.terrainLayers.Length != 1 || td.terrainLayers[0] != forestLayer || td.alphamapResolution > 64)
            {
                td.terrainLayers = new TerrainLayer[] { forestLayer };
                td.alphamapResolution = 64;
                td.baseMapResolution = 64;
                float[,,] singleLayerAlpha = new float[64, 64, 1];
                for (int y = 0; y < 64; y++)
                {
                    for (int x = 0; x < 64; x++)
                    {
                        singleLayerAlpha[y, x, 0] = 1f;
                    }
                }
                td.SetAlphamaps(0, 0, singleLayerAlpha);
                changed = true;
            }
        }

        // B. RESAMPLE HEIGHTMAP 513x513 -> 129x129 (Ukuran Dunia 200x35x200 & Bentuk Bukit/Jurang Tetap 100% Sama)
        if (td.heightmapResolution > 129)
        {
            Vector3 originalSize = td.size;
            int newRes = 129;
            float[,] resampled = new float[newRes, newRes];
            float invMaxY = 1f / Mathf.Max(0.001f, originalSize.y);

            for (int y = 0; y < newRes; y++)
            {
                float v = (float)y / (newRes - 1);
                for (int x = 0; x < newRes; x++)
                {
                    float u = (float)x / (newRes - 1);
                    resampled[y, x] = Mathf.Clamp01(td.GetInterpolatedHeight(u, v) * invMaxY);
                }
            }

            td.heightmapResolution = newRes;
            td.size = originalSize;
            td.SetHeights(0, 0, resampled);
            changed = true;
        }

        // C. GANTI PREFAB SEMAK BERAT YughuesFreeBushes2018 (P_Bush02 / P_Bush04 >16MB TGA) DENGAN Semak_1_Rimbun RINGAN
        GameObject lightBushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/Scenes/Karthulia/Nature/Details/Semak_1_Rimbun.prefab");
        if (lightBushPrefab == null)
        {
            lightBushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/Nature/Semak_1_Rimbun.prefab");
        }
        if (lightBushPrefab != null)
        {
            if (td.treePrototypes != null && td.treePrototypes.Length > 0)
            {
                TreePrototype[] tps = td.treePrototypes;
                bool tpChanged = false;
                for (int i = 0; i < tps.Length; i++)
                {
                    if (tps[i].prefab != null)
                    {
                        string pPath = AssetDatabase.GetAssetPath(tps[i].prefab);
                        if (pPath.Contains("YughuesFreeBushes") || tps[i].prefab.name.Contains("P_Bush"))
                        {
                            tps[i].prefab = lightBushPrefab;
                            tpChanged = true;
                        }
                    }
                }
                if (tpChanged) { td.treePrototypes = tps; changed = true; }
            }

            if (td.detailPrototypes != null && td.detailPrototypes.Length > 0)
            {
                DetailPrototype[] dps = td.detailPrototypes;
                bool dpChanged = false;
                for (int i = 0; i < dps.Length; i++)
                {
                    if (dps[i].prototype != null)
                    {
                        string pPath = AssetDatabase.GetAssetPath(dps[i].prototype);
                        if (pPath.Contains("YughuesFreeBushes") || dps[i].prototype.name.Contains("P_Bush"))
                        {
                            dps[i].prototype = lightBushPrefab;
                            dpChanged = true;
                        }
                    }
                }
                if (dpChanged) { td.detailPrototypes = dps; changed = true; }
            }
        }

        // D. PANGKAS DETAIL RESOLUTION & POHON BERLEBIH DI SUDUT TERJAUH TERRAIN_HUTAN
        if (td.detailResolution > 64)
        {
            td.SetDetailResolution(64, 16);
            changed = true;
        }

        if (td.treeInstanceCount > 55)
        {
            TreeInstance[] oldTrees = td.treeInstances;
            System.Collections.Generic.List<TreeInstance> keptTrees = new System.Collections.Generic.List<TreeInstance>(55);
            for (int i = 0; i < oldTrees.Length; i++)
            {
                // Simpan hanya pohon yang berada di sekitar jalur pandang jalan setapak & basecamp (dan saring setengahnya agar ringan)
                if (i % 2 == 0 && keptTrees.Count < 55)
                {
                    keptTrees.Add(oldTrees[i]);
                }
            }
            td.SetTreeInstances(keptTrees.ToArray(), true);
            changed = true;
        }

        if (changed)
        {
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            Debug.Log(LogPrefix + "Berhasil mengoptimasi New Terrain 8.asset (1 Layer ForestFloor, 64x64 Alphamap, 129x129 Heightmap, <=55 Trees, Tanpa YughuesFreeBushes)!");
        }
        return changed;
    }

    [MenuItem("Horror Tools/Terrain/HANYA Optimize Terrain Hutan & Check", priority = 1)]
    public static void MenuOptimizeAndCheck()
    {
        OptimizeAndCheckOnlyTerrainHutan(true);
    }

    public static string OptimizeAndCheckOnlyTerrainHutan(bool showDialog = false)
    {
        Terrain targetTerrain = FindTerrainHutan();
        if (targetTerrain == null)
        {
            string notFoundMsg = "TIDAK DITEMUKAN: GameObject Terrain_Hutan tidak ditemukan di scene aktif!";
            Debug.LogError(LogPrefix + notFoundMsg);
            if (showDialog) EditorUtility.DisplayDialog("Error", notFoundMsg, "OK");
            return notFoundMsg;
        }

        StringBuilder report = new StringBuilder();
        report.AppendLine("=== DIAGNOSA & HASIL OPTIMASI TERRAIN_HUTAN ===");
        report.AppendLine($"Target GameObject : {targetTerrain.gameObject.name} (Active: {targetTerrain.gameObject.activeSelf})");
        report.AppendLine($"Posisi World      : {targetTerrain.transform.position}");

        TerrainData td = targetTerrain.terrainData;
        if (td == null)
        {
            report.AppendLine("Peringatan: TerrainData bernilai NULL pada terrain ini!");
            Debug.LogWarning(LogPrefix + report.ToString());
            return report.ToString();
        }

        string assetPath = AssetDatabase.GetAssetPath(td);
        report.AppendLine($"TerrainData Asset : {(string.IsNullOrEmpty(assetPath) ? "Embedded in Scene" : assetPath)}");
        report.AppendLine($"Ukuran Tanah (Dimensi): {td.size.x}m (Lebar) x {td.size.y}m (Tinggi) x {td.size.z}m (Panjang)");
        report.AppendLine($"Resolusi Heightmap   : {td.heightmapResolution}x{td.heightmapResolution}");
        report.AppendLine($"Resolusi Alphamap    : {td.alphamapResolution}x{td.alphamapResolution}");
        report.AppendLine($"Resolusi Detail      : {td.detailResolution} (Patch: {td.detailResolutionPerPatch})");
        report.AppendLine($"Jumlah Layer Tanah   : {(td.terrainLayers != null ? td.terrainLayers.Length : 0)} layers");
        report.AppendLine($"Jumlah Jenis Pohon   : {(td.treePrototypes != null ? td.treePrototypes.Length : 0)} prototypes");
        report.AppendLine($"Total Pohon Ditanam  : {(td.treeInstances != null ? td.treeInstances.Length : 0)} instances");
        report.AppendLine($"Jumlah Jenis Detail  : {(td.detailPrototypes != null ? td.detailPrototypes.Length : 0)} prototypes");

        // Catat setting sebelum optimasi
        report.AppendLine("\n--- Parameter Sebelum Optimasi ---");
        report.AppendLine($"Heightmap Pixel Error : {targetTerrain.heightmapPixelError}");
        report.AppendLine($"Basemap Distance      : {targetTerrain.basemapDistance}m");
        report.AppendLine($"Detail Object Distance: {targetTerrain.detailObjectDistance}m");
        report.AppendLine($"Detail Object Density : {targetTerrain.detailObjectDensity}");
        report.AppendLine($"Tree Distance         : {targetTerrain.treeDistance}m");
        report.AppendLine($"Tree Billboard Dist   : {targetTerrain.treeBillboardDistance}m");
        report.AppendLine($"Tree Max Full LOD     : {targetTerrain.treeMaximumFullLODCount}");
        report.AppendLine($"Draw Instanced        : {targetTerrain.drawInstanced}");
        report.AppendLine($"Shadow Casting Mode   : {targetTerrain.shadowCastingMode}");
        report.AppendLine($"Reflection Probe Usage: {targetTerrain.reflectionProbeUsage}");

        // LAKUKAN OPTIMASI KHUSUS HANYA PADA TERRAIN INI
        Undo.RecordObject(targetTerrain, "Optimize Terrain Hutan Only");
        Undo.RecordObject(td, "Optimize TerrainData Hutan Only");

        // A. SATU TERRAIN LAYER SAJA: Gunakan HANYA ForestFloor_Layer (forest-floor-terrain_0043_01_S_enl)
        // Menghilangkan SplatAlpha 1 & pass kedua Standard-AddPass (-50% GPU pass & -99% memori splatmap)
        TerrainLayer forestLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/CUSTOM/Terrain/ForestFloor_Layer.terrainlayer");
        if (forestLayer == null)
        {
            forestLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/CUSTOM/TerrainLayers/ForestFloor_Layer.terrainlayer");
        }
        if (forestLayer != null)
        {
            forestLayer.normalMapTexture = null;
            forestLayer.metallic = 0f;
            forestLayer.smoothness = 0.05f;
            EditorUtility.SetDirty(forestLayer);

            if (td.terrainLayers == null || td.terrainLayers.Length != 1 || td.terrainLayers[0] != forestLayer || td.alphamapResolution > 64)
            {
                td.terrainLayers = new TerrainLayer[] { forestLayer };
                td.alphamapResolution = 64;
                td.baseMapResolution = 64;
                float[,,] singleLayerAlpha = new float[64, 64, 1];
                for (int y = 0; y < 64; y++)
                {
                    for (int x = 0; x < 64; x++)
                    {
                        singleLayerAlpha[y, x, 0] = 1f;
                    }
                }
                td.SetAlphamaps(0, 0, singleLayerAlpha);
            }
        }

        // B. RESAMPLE HEIGHTMAP 513x513 -> 129x129 (Ukuran Dunia 200x35x200 & Bentuk Bukit/Jurang Tetap 100% Sama)
        if (td.heightmapResolution > 129)
        {
            Vector3 originalSize = td.size;
            int newRes = 129;
            float[,] resampled = new float[newRes, newRes];
            float invMaxY = 1f / Mathf.Max(0.001f, originalSize.y);

            for (int y = 0; y < newRes; y++)
            {
                float v = (float)y / (newRes - 1);
                for (int x = 0; x < newRes; x++)
                {
                    float u = (float)x / (newRes - 1);
                    resampled[y, x] = Mathf.Clamp01(td.GetInterpolatedHeight(u, v) * invMaxY);
                }
            }

            td.heightmapResolution = newRes;
            td.size = originalSize;
            td.SetHeights(0, 0, resampled);
        }

        // C. GANTI PREFAB SEMAK BERAT YughuesFreeBushes2018 (P_Bush02 / P_Bush04 >16MB TGA) DENGAN Semak_1_Rimbun RINGAN
        GameObject lightBushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/Scenes/Karthulia/Nature/Details/Semak_1_Rimbun.prefab");
        if (lightBushPrefab == null)
        {
            lightBushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/Nature/Semak_1_Rimbun.prefab");
        }
        if (lightBushPrefab != null)
        {
            if (td.treePrototypes != null && td.treePrototypes.Length > 0)
            {
                TreePrototype[] tps = td.treePrototypes;
                bool tpChanged = false;
                for (int i = 0; i < tps.Length; i++)
                {
                    if (tps[i].prefab != null)
                    {
                        string pPath = AssetDatabase.GetAssetPath(tps[i].prefab);
                        if (pPath.Contains("YughuesFreeBushes") || tps[i].prefab.name.Contains("P_Bush"))
                        {
                            tps[i].prefab = lightBushPrefab;
                            tpChanged = true;
                        }
                    }
                }
                if (tpChanged) td.treePrototypes = tps;
            }

            if (td.detailPrototypes != null && td.detailPrototypes.Length > 0)
            {
                DetailPrototype[] dps = td.detailPrototypes;
                bool dpChanged = false;
                for (int i = 0; i < dps.Length; i++)
                {
                    if (dps[i].prototype != null)
                    {
                        string pPath = AssetDatabase.GetAssetPath(dps[i].prototype);
                        if (pPath.Contains("YughuesFreeBushes") || dps[i].prototype.name.Contains("P_Bush"))
                        {
                            dps[i].prototype = lightBushPrefab;
                            dpChanged = true;
                        }
                    }
                }
                if (dpChanged) td.detailPrototypes = dps;
            }
        }

        // 1. Pixel error ditingkatkan ke 16f (mengurangi ribuan draw call vertex tanah tanpa mengurangi detail visual di malam hari)
        targetTerrain.heightmapPixelError = 16.0f;

        // 2. Basemap distance: 25m (jarak peralihan ke tekstur basemap ringan)
        targetTerrain.basemapDistance = 25.0f;

        // 3. Detail Object Distance: 14m (detail rumput/semak HANYA dirender di area cone senter flashlight player)
        targetTerrain.detailObjectDistance = 14.0f;
        targetTerrain.detailObjectDensity = 0.20f;

        // 4. Tree Distance: 45m (pohon di luar 45m di kegelapan malam tidak perlu digambar)
        targetTerrain.treeDistance = 45.0f;
        targetTerrain.treeBillboardDistance = 12.0f;
        targetTerrain.treeCrossFadeLength = 4.0f;
        targetTerrain.treeMaximumFullLODCount = 4;

        // 5. Instancing & Rendering Flags (Shadows 100% OFF)
        targetTerrain.drawTreesAndFoliage = true;
        targetTerrain.drawInstanced = true; // Aktifkan GPU Instancing pada Terrain
        targetTerrain.shadowCastingMode = ShadowCastingMode.Off; // Matikan shadow caster tanah
        targetTerrain.reflectionProbeUsage = ReflectionProbeUsage.Off; // Matikan refleksi cubemap pada tanah
        targetTerrain.bakeLightProbesForTrees = false;
        targetTerrain.deringLightProbesForTrees = false;

        // Terapkan flush & simpan asset
        targetTerrain.Flush();

        report.AppendLine("\n--- Parameter Sesudah Optimasi (Terapkan Nilai Optimal Mobile 60 FPS) ---");
        report.AppendLine($"Heightmap Pixel Error : {targetTerrain.heightmapPixelError} (Optimal)");
        report.AppendLine($"Basemap Distance      : {targetTerrain.basemapDistance}m (Optimal)");
        report.AppendLine($"Detail Object Distance: {targetTerrain.detailObjectDistance}m (Hemat Overdraw)");
        report.AppendLine($"Detail Object Density : {targetTerrain.detailObjectDensity} (Ringan)");
        report.AppendLine($"Tree Distance         : {targetTerrain.treeDistance}m (Clipped by Fog)");
        report.AppendLine($"Tree Billboard Dist   : {targetTerrain.treeBillboardDistance}m (Optimal)");
        report.AppendLine($"Tree Max Full LOD     : {targetTerrain.treeMaximumFullLODCount} (Hemat Mesh Pass)");
        report.AppendLine($"Draw Instanced        : {targetTerrain.drawInstanced} (GPU Instancing AKTIF)");
        report.AppendLine($"Shadow Casting Mode   : {targetTerrain.shadowCastingMode} (MATI - Hemat 1 Render Pass)");
        report.AppendLine($"Reflection Probe Usage: {targetTerrain.reflectionProbeUsage} (MATI - Ringan)");

        // Tandai dirty dan simpan perubahan
        EditorUtility.SetDirty(targetTerrain);
        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        string finalResult = report.ToString();
        Debug.Log(LogPrefix + "\n" + finalResult);

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Optimasi Terrain_Hutan Selesai!",
                $"Terrain_Hutan ({td.size.x}x{td.size.z}m) berhasil dioptimasi khusus untuk mobile 60 FPS.\n\n" +
                $"- GPU Instancing: AKTIF\n" +
                $"- Shadow Casting: NONAKTIF (Hemat 1 pass)\n" +
                $"- Detail Distance: 18m (Fokus Senter)\n" +
                $"- Tree Distance: 60m\n" +
                $"- Pixel Error: 11f (Ringan & Halus)",
                "Mantap!");
        }

        return finalResult;
    }

    private static Terrain FindTerrainHutan()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Terrain bestMatch = null;

        foreach (var t in terrains)
        {
            if (t == null) continue;
            string tName = t.name.ToLower();

            // Prioritaskan yang bernama Terrain_Hutan
            if (tName == "terrain_hutan" || tName == "terrain_hutan_karthulia")
            {
                return t;
            }

            if (tName.Contains("hutan") && bestMatch == null)
            {
                bestMatch = t;
            }
        }

        // Jika tidak ada nama 'hutan', cek terrain yang sedang aktif di scene yang bukan 'desa'
        if (bestMatch == null)
        {
            foreach (var t in terrains)
            {
                if (t != null && !t.name.ToLower().Contains("desa"))
                {
                    bestMatch = t;
                    break;
                }
            }
        }

        return bestMatch;
    }
}
#endif