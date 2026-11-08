#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Pengelola Khusus Detail Prototypes (Grass & Bushes):
/// 1. Tab Trees (Pohon): Menggunakan Prefab Asli di Assets/YughuesFreeBushes2018/Prefabs/ (dengan LODGroup utuh).
/// 2. Tab Paint Details (Grass/Rumput & Semak):
///    - 3D Detail Mesh: Dari Assets/CUSTOM/prefab/TerrainDetails/ (Detail_Bush01 s/d 05 & Detail_Semak, tanpa LODGroup).
///    - 2D Grass Billboard: Dari Assets/CUSTOM/Texture/TerrainDetails/ (Tex_GrassBush_01 s/d 05 & Semak).
/// </summary>
public static class TerrainDetailBushManager
{
    private const string DetailPrefabFolder = "Assets/CUSTOM/prefab/TerrainDetails";
    private const string DetailTextureFolder = "Assets/CUSTOM/Texture/TerrainDetails";
    private const string OriginalYughuesFolder = "Assets/YughuesFreeBushes2018/Prefabs";

    [MenuItem("Horror Tools/Terrain/Sync Detail Prototypes (Grass & Semak ke Paint Details)", priority = 196)]
    public static void SyncDetailsToActiveTerrain()
    {
        Terrain activeTerrain = Terrain.activeTerrain;
        if (activeTerrain == null)
        {
            Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in terrains)
            {
                if (t != null && t.name.Contains("Hutan"))
                {
                    activeTerrain = t;
                    break;
                }
            }
        }

        if (activeTerrain == null || activeTerrain.terrainData == null)
        {
            Debug.LogWarning("[TerrainDetailBushManager] Tidak ditemukan Terrain Hutan aktif di scene.");
            return;
        }

        TerrainData td = activeTerrain.terrainData;
        Undo.RecordObject(td, "Sync Grass & Bush Details");

        List<DetailPrototype> list = BuildAllDetailPrototypes();
        td.detailPrototypes = list.ToArray();
        td.RefreshPrototypes();
        activeTerrain.Flush();
        EditorUtility.SetDirty(td);

        var activeScene = EditorSceneManager.GetActiveScene();
        if (activeScene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[TerrainDetailBushManager] SUKSES: {list.Count} Prototipe (Detail Meshes & Grass Billboard) berhasil didaftarkan ke tab Paint Details!");
    }

    public static List<DetailPrototype> BuildAllDetailPrototypes()
    {
        List<DetailPrototype> list = new List<DetailPrototype>();

        // 1. 2D Grass Billboard (Menggunakan Texture2D untuk rumput/semak ringan & goyang angin)
        string[] texNames = new string[]
        {
            "Tex_Grass_Ringan",
            "Tex_GrassBush_01",
            "Tex_GrassBush_02",
            "Tex_GrassBush_03",
            "Tex_GrassBush_04",
            "Tex_GrassBush_05",
            "Tex_GrassBush_Semak"
        };

        foreach (var tName in texNames)
        {
            string path = $"{DetailTextureFolder}/{tName}.png";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null)
            {
                DetailPrototype dp = new DetailPrototype();
                dp.usePrototypeMesh = false; // 2D Grass Billboard
                dp.prototypeTexture = tex;
                dp.renderMode = DetailRenderMode.GrassBillboard;
                dp.minWidth = 0.8f;
                dp.maxWidth = 1.3f;
                dp.minHeight = 0.6f;
                dp.maxHeight = 1.1f;
                dp.noiseSpread = 0.25f;
                dp.healthyColor = Color.white;
                dp.dryColor = new Color(0.88f, 0.92f, 0.85f, 1f);
                list.Add(dp);
            }
        }

        // 2. 3D Detail Meshes (Prefab khusus tanpa LODGroup)
        string[] prefabNames = new string[]
        {
            "Detail_Grass_Ringan",
            "Detail_Bush01",
            "Detail_Bush02",
            "Detail_Bush03",
            "Detail_Bush04",
            "Detail_Bush05",
            "Detail_Semak"
        };

        foreach (var pName in prefabNames)
        {
            string path = $"{DetailPrefabFolder}/{pName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                DetailPrototype dp = new DetailPrototype();
                dp.usePrototypeMesh = true; // 3D Mesh
                dp.prototype = prefab;
                dp.useInstancing = true;
                dp.renderMode = DetailRenderMode.VertexLit;
                bool isLightGrass = (pName == "Detail_Grass_Ringan");
                dp.minWidth = isLightGrass ? 0.80f : 0.08f;
                dp.maxWidth = isLightGrass ? 1.30f : 0.12f;
                dp.minHeight = isLightGrass ? 0.65f : 0.08f;
                dp.maxHeight = isLightGrass ? 1.10f : 0.12f;
                dp.noiseSpread = 0.2f;
                dp.healthyColor = Color.white;
                dp.dryColor = new Color(0.88f, 0.92f, 0.85f, 1f);
                list.Add(dp);
            }
        }

        return list;
    }
}
#endif
