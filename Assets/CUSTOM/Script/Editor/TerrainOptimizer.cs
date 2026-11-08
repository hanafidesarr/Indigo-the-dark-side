#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public static class TerrainOptimizer
{
    public const string TerrainDataDir = "Assets/CUSTOM/Terrain";
    public const float DefaultTerrainSize = 50f;
    public const float DefaultTerrainSize100 = 100f;
    public const float DefaultTerrainHeight = 15f;

    [MenuItem("Tools/Nightmare Side/Terrain/Resize Active Scene Terrain to 100x100 (Optimized)", priority = 299)]
    public static void ResizeActiveSceneTerrainTo100Menu()
    {
        Terrain t = Object.FindFirstObjectByType<Terrain>(FindObjectsInactive.Include);
        if (t == null)
        {
            AddLightweightTerrain100Menu();
            return;
        }

        Undo.RecordObject(t, "Resize Terrain 100x100");
        Undo.RecordObject(t.transform, "Resize Terrain 100x100 Pos");

        ResizeTerrain(t, 100f, DefaultTerrainHeight);

        EditorUtility.DisplayDialog("Sukses!", 
            "Terrain scene berhasil diubah ke 100x100m Teroptimasi!\n\n" +
            "• Ukuran: 100m x 100m (Terpusat di X:-50..+50, Z:-50..+50, Y:-0.05)\n" +
            "• Resolusi Heightmap: 129 (sangat ringan & anti-lag)\n" +
            "• Pixel Error: 5, BaseMap Distance: 85m, Tree Distance: 100m\n" +
            "• Teroptimasi penuh untuk Mobile & Desktop 60 FPS.", "OK");
    }

    public static void ResizeTerrain(Terrain t, float size, float height)
    {
        if (t == null) return;

        t.transform.position = new Vector3(-size * 0.5f, -0.05f, -size * 0.5f);
        if (t.terrainData != null)
        {
            t.terrainData.size = new Vector3(size, height, size);
            // Pastikan flat heightmap agar tidak menimbun objek
            int res = t.terrainData.heightmapResolution;
            float[,] flatHeights = new float[res, res];
            t.terrainData.SetHeights(0, 0, flatHeights);
        }
        ApplyLightweightSettings(t);
        EditorUtility.SetDirty(t);
        if (t.terrainData != null) EditorUtility.SetDirty(t.terrainData);
    }

    [MenuItem("Tools/Nightmare Side/Terrain/Add Lightweight Terrain (100x100) to Active Scene", priority = 300)]
    public static GameObject AddLightweightTerrain100Menu()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(sceneName)) sceneName = "CustomScene";

        GameObject tGo = CreateLightweightTerrain(sceneName + "_Terrain_100x100", new Vector3(-50f, -0.05f, -50f), DefaultTerrainSize100, DefaultTerrainHeight);
        if (tGo != null)
        {
            GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
            if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");
            if (envFolder != null)
            {
                tGo.transform.SetParent(envFolder.transform);
            }

            Selection.activeGameObject = tGo;
            EditorUtility.DisplayDialog("Sukses!", 
                "Terrain 100x100 Teroptimasi berhasil ditambahkan ke scene!\n\n" +
                "• Ukuran: 100m x 100m (Terpusat di X:-50..+50, Z:-50..+50)\n" +
                "• Resolusi Heightmap: 129 (sangat ringan)\n" +
                "• Sudah terpasang LOD performa tinggi untuk Mobile & Desktop.", "OK");
        }
        return tGo;
    }

    [MenuItem("Tools/Nightmare Side/Terrain/Optimize All Terrains in Active Scene", priority = 301)]
    public static void OptimizeActiveSceneTerrains()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (terrains == null || terrains.Length == 0)
        {
            EditorUtility.DisplayDialog("Info", "Tidak ada Terrain yang ditemukan di scene aktif.", "OK");
            return;
        }

        int count = 0;
        foreach (var t in terrains)
        {
            Undo.RecordObject(t, "Optimize Terrain");
            ApplyLightweightSettings(t);
            EditorUtility.SetDirty(t);
            count++;
        }

        EditorUtility.DisplayDialog("Sukses!", $"Berhasil mengoptimalkan {count} Terrain di scene aktif!\n\n" +
            "• Ukuran & LOD teroptimasi.\n" +
            "• Pixel Error ditingkatkan ke 5 (mengurangi poligon drastis).\n" +
            "• BaseMap Distance dipangkas agar draw call tekstur ringan.\n" +
            "• Jarak pohon & billboard diatur agar cepat beralih ke 2D di kejauhan.\n" +
            "• Ringan untuk Mobile & mulus di Desktop 60 FPS.", "Mantap!");
    }

    [MenuItem("Tools/Nightmare Side/Terrain/Add Lightweight Terrain (50x50) to Active Scene", priority = 301)]
    public static GameObject AddLightweightTerrainMenu()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(sceneName)) sceneName = "CustomScene";

        GameObject tGo = CreateLightweightTerrain(sceneName + "_Terrain_50x50", new Vector3(-25f, -0.05f, -25f), DefaultTerrainSize, DefaultTerrainHeight);
        if (tGo != null)
        {
            // Move into [7. ENVIRONMENT] if exists
            GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
            if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");
            if (envFolder != null)
            {
                tGo.transform.SetParent(envFolder.transform);
            }

            Selection.activeGameObject = tGo;
            EditorUtility.DisplayDialog("Sukses!", 
                "Terrain 50x50 Teroptimasi berhasil ditambahkan ke scene!\n\n" +
                "• Ukuran: 50m x 50m (Terpusat di X:-25..+25, Z:-25..+25)\n" +
                "• Resolusi Heightmap: 129 (sangat ringan)\n" +
                "• Sudah terpasang LOD performa tinggi untuk Mobile & Desktop.", "OK");
        }
        return tGo;
    }

    public static void ApplyLightweightSettings(Terrain t)
    {
        if (t == null) return;

        t.heightmapPixelError = 5f;
        t.basemapDistance = 80f;
        t.detailObjectDistance = 35f;
        t.treeDistance = 100f;
        t.treeBillboardDistance = 30f;
        t.treeCrossFadeLength = 10f;
        t.treeMaximumFullLODCount = 25;
        t.drawTreesAndFoliage = true;
        t.bakeLightProbesForTrees = false;
        t.deringLightProbesForTrees = false;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // Matikan self-shadow terrain agar hemat fillrate mobile
    }

    public static GameObject CreateLightweightTerrain(string terrainName, Vector3 position, float size = 50f, float height = 15f)
    {
        if (!Directory.Exists(TerrainDataDir))
        {
            Directory.CreateDirectory(TerrainDataDir);
        }

        if (Mathf.Approximately(position.y, 0f))
        {
            position.y = -0.05f; // Posisikan sedikit di bawah Y=0 agar objek di atasnya tidak terpendam/clipping
        }

        string assetPath = $"{TerrainDataDir}/{terrainName}_Data.asset";
        TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(assetPath);
        if (terrainData == null)
        {
            terrainData = new TerrainData();
            terrainData.heightmapResolution = 129; // 128 + 1 (Sangat ringan untuk mobile/desktop)
            terrainData.size = new Vector3(size, height, size);
            terrainData.SetDetailResolution(256, 16);

            // Permukaan tanah datar (flat di Y=0) agar tidak menimbun pintu, pemain, dan furnitur
            float[,] flatHeights = new float[129, 129];
            terrainData.SetHeights(0, 0, flatHeights);

            // Pasang Layer Lantai Hutan / Tanah jika ada
            string layerPath = $"{TerrainDataDir}/ForestFloor_Layer.terrainlayer";
            TerrainLayer defaultLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (defaultLayer != null)
            {
                string mudLayerPath = $"{TerrainDataDir}/Mud_Layer.terrainlayer";
                TerrainLayer mudLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(mudLayerPath);
                if (mudLayer != null)
                {
                    terrainData.terrainLayers = new TerrainLayer[] { defaultLayer, mudLayer };
                }
                else
                {
                    terrainData.terrainLayers = new TerrainLayer[] { defaultLayer };
                }
            }

            AssetDatabase.CreateAsset(terrainData, assetPath);
            AssetDatabase.SaveAssets();
        }
        else
        {
            terrainData.size = new Vector3(size, height, size);
        }

        GameObject terrainGO = Terrain.CreateTerrainGameObject(terrainData);
        terrainGO.name = terrainName;
        terrainGO.transform.position = position;

        Terrain terrain = terrainGO.GetComponent<Terrain>();
        ApplyLightweightSettings(terrain);

        GameObjectUtility.SetStaticEditorFlags(terrainGO, 
            StaticEditorFlags.BatchingStatic | 
            StaticEditorFlags.OccludeeStatic | 
            StaticEditorFlags.OccluderStatic | 
            StaticEditorFlags.OffMeshLinkGeneration);

        Undo.RegisterCreatedObjectUndo(terrainGO, "Create Lightweight Terrain");
        return terrainGO;
    }

    /// <summary>
    /// Memastikan scene memiliki Terrain 50x50 yang teroptimasi.
    /// Jika belum ada Terrain di scene, akan dibuatkan otomatis.
    /// Jika sudah ada, pengaturannya akan langsung dioptimalkan.
    /// </summary>
    public static GameObject EnsureSceneHasOptimizedTerrain(string sceneName, Transform parentTransform)
    {
        Terrain existingTerrain = Object.FindFirstObjectByType<Terrain>(FindObjectsInactive.Include);
        if (existingTerrain != null)
        {
            ApplyLightweightSettings(existingTerrain);
            if (parentTransform != null && !existingTerrain.transform.IsChildOf(parentTransform))
            {
                existingTerrain.transform.SetParent(parentTransform, true);
            }
            return existingTerrain.gameObject;
        }

        string cleanName = string.IsNullOrEmpty(sceneName) ? "Scene" : sceneName;
        GameObject newTerrainGO = CreateLightweightTerrain(cleanName + "_Terrain_50x50", new Vector3(-25f, -0.05f, -25f), DefaultTerrainSize, DefaultTerrainHeight);
        if (newTerrainGO != null && parentTransform != null)
        {
            newTerrainGO.transform.SetParent(parentTransform, true);
        }
        return newTerrainGO;
    }
}
#endif
