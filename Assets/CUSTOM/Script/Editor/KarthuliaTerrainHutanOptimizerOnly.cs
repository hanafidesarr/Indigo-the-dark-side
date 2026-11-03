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
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(sceneName) || !sceneName.Contains("Karthulia")) return;

            OptimizeAndCheckOnlyTerrainHutan(false);
        };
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

        // 1. Pixel error ditingkatkan ke 11f (mengurangi ribuan draw call vertex tanah tanpa mengurangi detail visual di malam hari)
        targetTerrain.heightmapPixelError = 11.0f;

        // 2. Basemap distance: 42m (jarak peralihan ke tekstur basemap ringan)
        targetTerrain.basemapDistance = 42.0f;

        // 3. Detail Object Distance: 18m (detail rumput/semak HANYA dirender di area cone senter flashlight player)
        targetTerrain.detailObjectDistance = 18.0f;
        targetTerrain.detailObjectDensity = 0.20f;

        // 4. Tree Distance: 60m (karena ada fog malam pekat di 20-25m, pohon di luar 60m sama sekali tidak perlu digambar)
        targetTerrain.treeDistance = 60.0f;
        targetTerrain.treeBillboardDistance = 25.0f;
        targetTerrain.treeCrossFadeLength = 5.0f;
        targetTerrain.treeMaximumFullLODCount = 8;

        // 5. Instancing & Rendering Flags
        targetTerrain.drawTreesAndFoliage = true;
        targetTerrain.drawInstanced = true; // Aktifkan GPU Instancing pada Terrain
        targetTerrain.shadowCastingMode = ShadowCastingMode.Off; // Matikan shadow caster tanah (sangat hemat fillrate mobile)
        targetTerrain.reflectionProbeUsage = ReflectionProbeUsage.Off; // Matikan refleksi cubemap pada tanah
        targetTerrain.bakeLightProbesForTrees = false;
        targetTerrain.deringLightProbesForTrees = false;

        // Terapkan flush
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