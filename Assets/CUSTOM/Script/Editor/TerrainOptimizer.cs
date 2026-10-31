#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public static class TerrainOptimizer
{
    private const string TerrainDataDir = "Assets/CUSTOM/Terrain";

    [MenuItem("Tools/Nightmare Side/Terrain/Optimize All Terrains in Active Scene", priority = 300)]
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
            "• Pixel Error ditingkatkan ke 5-6 (mengurangi poligon drastis).\n" +
            "• BaseMap Distance dipangkas agar draw call tekstur ringan.\n" +
            "• Jarak pohon & billboard diatur agar cepat beralih ke 2D di kejauhan.\n" +
            "• Ringan untuk Mobile & mulus di Desktop 60 FPS.", "Mantap!");
    }

    [MenuItem("Tools/Nightmare Side/Terrain/Add Lightweight Terrain to Active Scene", priority = 301)]
    public static GameObject AddLightweightTerrainMenu()
    {
        GameObject tGo = CreateLightweightTerrain("Lightweight_Terrain", new Vector3(-50f, 0f, -50f), 100f, 15f);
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
                "Terrain Ringan berhasil ditambahkan ke scene!\n\n" +
                "• Ukuran: 100m x 100m\n" +
                "• Resolusi Heightmap: 129 (sangat ringan)\n" +
                "• Sudah terpasang LOD performa tinggi untuk Mobile & Desktop.", "OK");
        }
        return tGo;
    }

    public static void ApplyLightweightSettings(Terrain t)
    {
        if (t == null) return;

        t.heightmapPixelError = 5f;
        t.basemapDistance = 90f;
        t.detailObjectDistance = 35f;
        t.treeDistance = 110f;
        t.treeBillboardDistance = 35f;
        t.treeCrossFadeLength = 10f;
        t.treeMaximumFullLODCount = 30;
        t.drawTreesAndFoliage = true;
        t.bakeLightProbesForTrees = false;
        t.deringLightProbesForTrees = false;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // Matikan self-shadow terrain jika ingin ekstra FPS
    }

    public static GameObject CreateLightweightTerrain(string terrainName, Vector3 position, float size = 100f, float height = 15f)
    {
        if (!Directory.Exists(TerrainDataDir))
        {
            Directory.CreateDirectory(TerrainDataDir);
        }

        string assetPath = $"{TerrainDataDir}/{terrainName}_Data.asset";
        TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(assetPath);
        if (terrainData == null)
        {
            terrainData = new TerrainData();
            terrainData.heightmapResolution = 129; // 128 + 1 (Sangat ringan untuk mobile/desktop)
            terrainData.size = new Vector3(size, height, size);

            // Pasang Layer Lantai Hutan jika ada
            string layerPath = $"{TerrainDataDir}/ForestFloor_Layer.terrainlayer";
            TerrainLayer defaultLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (defaultLayer != null)
            {
                terrainData.terrainLayers = new TerrainLayer[] { defaultLayer };
            }

            AssetDatabase.CreateAsset(terrainData, assetPath);
            AssetDatabase.SaveAssets();
        }

        GameObject terrainGO = Terrain.CreateTerrainGameObject(terrainData);
        terrainGO.name = terrainName;
        terrainGO.transform.position = position;

        Terrain terrain = terrainGO.GetComponent<Terrain>();
        ApplyLightweightSettings(terrain);

        Undo.RegisterCreatedObjectUndo(terrainGO, "Create Lightweight Terrain");
        return terrainGO;
    }
}
#endif
