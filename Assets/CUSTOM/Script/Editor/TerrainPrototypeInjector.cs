#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Otomatis menyuntikkan 6 model pohon ke tab "Paint Trees" dan 5 model detail ke tab "Paint Details"
/// pada seluruh TerrainData asset di proyek dan Terrain aktif di scene.
/// </summary>
[InitializeOnLoad]
public static class TerrainPrototypeInjector
{
    private const string PrefabDir = "Assets/CUSTOM/prefab/Nature";

    static TerrainPrototypeInjector()
    {
        // Jangan pasang Selection.selectionChanged agar tidak menimpa prototipe semak/rumput pengguna secara sepihak
    }

    [MenuItem("Horror Tools/Nature/Force Inject Nature Palette into All Terrains", priority = 203)]
    public static void InjectAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        // 1. Bangun ulang seluruh 11 prefab alam jika belum ada
        KarthuliaNatureBuilder.BuildAllNaturePrefabs();

        // 2. Load 6 Tree Prefabs
        string[] treeNames = new string[]
        {
            "Pohon_1_Beringin_Tinggi_Lebat",
            "Pohon_2_Sedang_Rimba",
            "Pohon_3_Rendah_Semai",
            "Pohon_4_Tinggi_Mati_Ranting",
            "Pohon_5_Tinggi_Hangus_Terbakar",
            "Pohon_6_Tumbang_Tergeletak"
        };

        List<TreePrototype> treeProtos = new List<TreePrototype>();
        foreach (var tName in treeNames)
        {
            string pPath = $"{KarthuliaNatureBuilder.KarthuliaTreeDir}/{tName}.prefab";
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(pPath);
            if (go == null) go = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{tName}.prefab");

            if (go != null)
            {
                TreePrototype tp = new TreePrototype();
                tp.prefab = go;
                tp.bendFactor = 0.1f;
                treeProtos.Add(tp);
            }
            else
            {
                Debug.LogWarning($"[TerrainPrototypeInjector] Tree prefab not found at {pPath}");
            }
        }

        // 2. Load 5 Detail Prefabs
        string[] detailNames = new string[]
        {
            "Semak_1_Rimbun",
            "Ranting_2_Gugur_Tanah",
            "Rumput_3_Bergoyang",
            "Bunga_4_Hutan_Liar",
            "Batu_5_Kecil_Hutan"
        };

        List<DetailPrototype> detailProtos = new List<DetailPrototype>();
        foreach (var dName in detailNames)
        {
            string dPath = $"{KarthuliaNatureBuilder.KarthuliaDetailDir}/{dName}.prefab";
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(dPath);
            if (go == null) go = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{dName}.prefab");

            if (go != null)
            {
                DetailPrototype dp = new DetailPrototype();
                dp.usePrototypeMesh = true;
                dp.prototype = go;
                dp.renderMode = DetailRenderMode.VertexLit;
                dp.minWidth = 0.85f;
                dp.maxWidth = 1.25f;
                dp.minHeight = 0.85f;
                dp.maxHeight = 1.25f;
                dp.noiseSpread = 0.15f;
                dp.dryColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                dp.healthyColor = Color.white;
                detailProtos.Add(dp);
            }
            else
            {
                Debug.LogWarning($"[TerrainPrototypeInjector] Detail prefab not found at {dPath}");
            }
        }

        if (treeProtos.Count == 0 && detailProtos.Count == 0) return;

        // 3. Inject ke seluruh file TerrainData.asset di project
        string[] terrainDataGuids = AssetDatabase.FindAssets("t:TerrainData");
        int assetCount = 0;
        foreach (var guid in terrainDataGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (td != null)
            {
                Undo.RecordObject(td, "Inject Nature Prototypes");
                // Jangan timpa jika sudah berisi semak Yughues
                bool hasYughues = false;
                if (td.detailPrototypes != null)
                {
                    foreach (var dp in td.detailPrototypes)
                    {
                        if (dp != null && dp.prototype != null && (dp.prototype.name.Contains("Bush") || dp.prototype.name == "Semak-semak"))
                        {
                            hasYughues = true;
                            break;
                        }
                    }
                }
                if (!hasYughues)
                {
                    td.detailPrototypes = detailProtos.ToArray();
                    td.RefreshPrototypes();
                }
                EditorUtility.SetDirty(td);
                assetCount++;
            }
        }

        // 4. Inject ke seluruh Terrain yang ada di Scene
        Terrain[] activeTerrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int sceneCount = 0;
        if (activeTerrains != null)
        {
            foreach (var t in activeTerrains)
            {
                if (t.terrainData != null)
                {
                    Undo.RecordObject(t.terrainData, "Inject Nature Prototypes Scene");
                    Undo.RecordObject(t, "Inject Nature Prototypes Scene");
                    t.terrainData.treePrototypes = treeProtos.ToArray();
                    bool hasYughuesScene = false;
                    if (t.terrainData.detailPrototypes != null)
                    {
                        foreach (var dp in t.terrainData.detailPrototypes)
                        {
                            if (dp != null && dp.prototype != null && (dp.prototype.name.Contains("Bush") || dp.prototype.name == "Semak-semak"))
                            {
                                hasYughuesScene = true;
                                break;
                            }
                        }
                    }
                    if (!hasYughuesScene)
                    {
                        t.terrainData.detailPrototypes = detailProtos.ToArray();
                        t.terrainData.RefreshPrototypes();
                    }
                    t.Flush();
                    EditorUtility.SetDirty(t.terrainData);
                    EditorUtility.SetDirty(t);
                    sceneCount++;
                }
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[TerrainPrototypeInjector] Sukses menginjeksi {treeProtos.Count} pohon & {detailProtos.Count} detail ke {assetCount} TerrainData assets & {sceneCount} Terrain di scene!");
    }
}
#endif
