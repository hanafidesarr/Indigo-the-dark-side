#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Tool pembuat model alam (Pohon, Semak, Ranting, Rumput, Bunga, Batu)
/// khusus untuk scene Karthulia (Terrain 100x100).
/// Menghasilkan 6 model pohon + 5 elemen vegetasi/batu, cukup detail namun ultra-ringan (LOD & Batching).
/// </summary>
public static class KarthuliaNatureBuilder
{
    public const string KarthuliaDir = "Assets/CUSTOM/Scenes/Karthulia/Nature";
    public const string KarthuliaTreeDir = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees";
    public const string KarthuliaDetailDir = "Assets/CUSTOM/Scenes/Karthulia/Nature/Details";
    public const string PrefabDir = "Assets/CUSTOM/prefab/Nature";
    public const string MeshDir = "Assets/CUSTOM/Mesh";
    public const string MatDir = "Assets/CUSTOM/Material";

    [MenuItem("Horror Tools/Nature/Build Nature & Populate Karthulia 100x100", priority = 200)]
    public static void BuildAndPopulateKarthuliaMenu()
    {
        EnsureFolders();

        // 1. Optimasi & Resize Terrain Karthulia ke 100x100m
        Terrain terrain = Object.FindFirstObjectByType<Terrain>(FindObjectsInactive.Include);
        if (terrain != null)
        {
            TerrainOptimizer.ResizeTerrain(terrain, 100f, 15f);
            Debug.Log("[KarthuliaNatureBuilder] Terrain Karthulia berhasil diubah menjadi 100x100m teroptimasi.");
        }
        else
        {
            terrain = TerrainOptimizer.AddLightweightTerrain100Menu()?.GetComponent<Terrain>();
        }

        // 2. Bersihkan seluruh pohon di Terrain & Scene sesuai permintaan user (agar bisa dilukis sendiri)
        ClearAllTreesInActiveScene();

        // 3. Bangun/Perbarui Seluruh 11 Prefab Alam dengan MeshRenderer pada Root
        BuildAllNaturePrefabs();

        // 4. Daftarkan 6 Pohon ke Tab 'Paint Trees' dan 5 Vegetasi ke Tab 'Paint Details' Terrain
        int treeCount = 0;
        int detailCount = 0;
        if (terrain != null)
        {
            RegisterPrototypesToTerrain(terrain, out treeCount, out detailCount);
        }

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
        EditorUtility.DisplayDialog("Sukses!", 
            "6 Model Pohon Lebat & 5 Detail berhasil disimpan di folder 'Karthulia/Nature' dan didaftarkan ke Palette Terrain!\n\n" +
            "• Lokasi Objek: 'Assets/CUSTOM/Scenes/Karthulia/Nature/Trees' & 'Details'\n" +
            "• Terrain 100x100m bersih & siap dilukis mandiri\n" +
            $"• Tab 'Paint Trees': {treeCount} Pohon siap dilukis\n" +
            $"• Tab 'Paint Details': {detailCount} Detail/Rumput/Semak/Batu siap dilukis\n" +
            "• Model menggunakan asset 3D berdaun lebat + GPU Instancing aktif (Anti-Lag 60 FPS).", 
            "Mantap Sekali!");
    }

    [MenuItem("Horror Tools/Nature/Register 6 Trees & 5 Details to Active Terrain Palette", priority = 201)]
    public static void RegisterPrototypesToActiveTerrainMenu()
    {
        Terrain terrain = Object.FindFirstObjectByType<Terrain>(FindObjectsInactive.Include);
        if (terrain == null)
        {
            EditorUtility.DisplayDialog("Peringatan", "Tidak ditemukan Terrain di scene aktif!", "OK");
            return;
        }

        int treeCount, detailCount;
        RegisterPrototypesToTerrain(terrain, out treeCount, out detailCount);

        EditorUtility.DisplayDialog("Sukses!", 
            $"Palette Terrain berhasil di-setup!\n\n" +
            $"• Tab 'Paint Trees' : {treeCount} Pohon terdaftar\n" +
            $"• Tab 'Paint Details' : {detailCount} Vegetasi/Props terdaftar\n\n" +
            $"Silakan klik Terrain Anda, buka tab 'Paint Trees' atau 'Paint Details', lalu kuas langsung di Terrain!", 
            "Mantap!");
    }

    [MenuItem("Horror Tools/Nature/Fix All Pink Materials (Restore Standard Shader)", priority = 202)]
    public static void FixAllPinkMaterialsMenu()
    {
        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { MatDir });
        int fixedCount = 0;
        Shader standardShader = Shader.Find("Standard") ?? Shader.Find("Mobile/Diffuse");

        foreach (var guid in matGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                bool needFix = mat.shader == null || 
                               mat.shader.name.Contains("Universal Render Pipeline") || 
                               mat.shader.name == "Hidden/InternalErrorShader";

                if (needFix && standardShader != null)
                {
                    Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : 
                               (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white);
                    mat.shader = standardShader;
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                    fixedCount++;
                }
                else
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Sukses!", 
            $"Perbaikan Material Selesai!\n\n" +
            $"• {fixedCount} material berhasil dipulihkan ke Standard Shader (Bebas Pink!).\n" +
            $"• GPU Instancing telah diaktifkan untuk seluruh material alam.\n" +
            $"• Pohon & Vegetasi di Terrain kini tampil normal sesuai warnanya.", "OK");
    }

    [MenuItem("Horror Tools/Nature/Clear All Trees from Terrain & Scene", priority = 204)]
    public static void ClearAllTerrainTreesMenu()
    {
        ClearAllTreesInActiveScene();
        EditorUtility.DisplayDialog("Sukses!", 
            "Seluruh pohon di Terrain & Scene berhasil dibersihkan!\n\n" +
            "• Instance pohon di Terrain telah direset (0 pohon).\n" +
            "• Objek pohon di Hierarchy telah dihapus bersih.\n\n" +
            "Sekarang Anda bisa mulai melukis pohon baru yang super lebat dan detail secara leluasa!", "Mantap!");
    }

    public static void ClearAllTreesInActiveScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;
        // 1. Bersihkan pohon yang dilukis di Terrain (Tree Instances)
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (terrains != null)
        {
            foreach (var t in terrains)
            {
                if (t.terrainData != null)
                {
                    Undo.RecordObject(t.terrainData, "Clear Terrain Trees");
                    t.terrainData.treeInstances = new TreeInstance[0];
                    t.Flush();
                    EditorUtility.SetDirty(t.terrainData);
                    EditorUtility.SetDirty(t);
                }
            }
        }

        // 2. Bersihkan objek GameObject foliage pohon/vegetasi lama di hierarki
        string[] groupNames = new string[]
        {
            "--- [FOLIAGE_TREES] ---",
            "--- [FOLIAGE_VEGETATION] ---",
            "--- [FOLIAGE_PROPS] ---",
            "--- [NATURE_KARTHULIA] ---"
        };

        foreach (var gName in groupNames)
        {
            GameObject go = GameObject.Find(gName);
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
            }
        }

        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");
        if (envFolder != null)
        {
            List<GameObject> toDelete = new List<GameObject>();
            for (int i = 0; i < envFolder.transform.childCount; i++)
            {
                Transform child = envFolder.transform.GetChild(i);
                if (child.name.StartsWith("Pohon_") || child.name.StartsWith("Semak_") || child.name.StartsWith("Rumput_"))
                {
                    toDelete.Add(child.gameObject);
                }
            }
            foreach (var d in toDelete)
            {
                Undo.DestroyObjectImmediate(d);
            }
        }

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
    }

    // DILARANG menambahkan treePrototypes atau detailPrototypes secara otomatis saat klik Terrain (Selection.selectionChanged)
    // Biarkan user menambahkan Tree / Detail Mesh / Grass Texture secara manual di Inspector Terrain.
    private static void SetupAutoRegistrarDisabled()
    {
        // Selection.selectionChanged += OnSelectionChanged; // Dinonaktifkan sesuai instruksi user
    }

    private static void OnSelectionChanged()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        if (Selection.activeGameObject != null)
        {
            Terrain t = Selection.activeGameObject.GetComponent<Terrain>();
            if (t != null && t.terrainData != null)
            {
                if (t.terrainData.treePrototypes == null || t.terrainData.treePrototypes.Length < 6 ||
                    t.terrainData.detailPrototypes == null || t.terrainData.detailPrototypes.Length < 5)
                {
                    int tc, dc;
                    RegisterPrototypesToTerrain(t, out tc, out dc);
                }
            }
        }
    }

    private static void CheckAndRegisterPrototypes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        Terrain t = Object.FindFirstObjectByType<Terrain>(FindObjectsInactive.Include);
        if (t != null && t.terrainData != null)
        {
            if (t.terrainData.treePrototypes == null || t.terrainData.treePrototypes.Length < 6 ||
                t.terrainData.detailPrototypes == null || t.terrainData.detailPrototypes.Length < 5)
            {
                int tc, dc;
                RegisterPrototypesToTerrain(t, out tc, out dc);
            }
        }
    }

    public static void RegisterPrototypesToTerrain(Terrain terrain, out int treeCount, out int detailCount)
    {
        treeCount = 0;
        detailCount = 0;
        if (terrain == null || terrain.terrainData == null) return;

        Undo.RecordObject(terrain.terrainData, "Register Terrain Prototypes");
        RegisterPrototypesToTerrainInstance(terrain.terrainData, out treeCount, out detailCount);
        terrain.Flush();
        EditorUtility.SetDirty(terrain);
        Debug.Log($"[KarthuliaNatureBuilder] Sukses mendaftarkan {treeCount} Pohon ke Tab 'Paint Trees' & {detailCount} Elemen ke Tab 'Paint Details' di Terrain '{terrain.name}'.");
    }

    public static void RegisterPrototypesToTerrainInstance(TerrainData td, out int treeCount, out int detailCount)
    {
        treeCount = 0;
        detailCount = 0;
        if (td == null) return;

        Undo.RecordObject(td, "Register Terrain Prototypes");

        // 1. Load 6 Tree Prefabs -> Masuk ke Tab 'Paint Trees'
        string[] treeNames = new string[]
        {
            "Pohon_1_Beringin_Tinggi_Lebat",
            "Pohon_2_Sedang_Rimba",
            "Pohon_3_Rendah_Semai",
            "Pohon_4_Tinggi_Mati_Ranting",
            "Pohon_5_Tinggi_Hangus_Terbakar",
            "Pohon_6_Tumbang_Tergeletak"
        };

        List<TreePrototype> treeList = new List<TreePrototype>();
        foreach (var tName in treeNames)
        {
            string path = $"{KarthuliaTreeDir}/{tName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{tName}.prefab");

            if (prefab != null)
            {
                TreePrototype tp = new TreePrototype();
                tp.prefab = prefab;
                tp.bendFactor = 0.1f;
                treeList.Add(tp);
            }
            else
            {
                Debug.LogWarning($"[KarthuliaNatureBuilder] Prefab pohon tidak ditemukan di: {path}");
            }
        }
        td.treePrototypes = treeList.ToArray();
        treeCount = treeList.Count;

        // 2. Load 5 Detail Prefabs -> Masuk ke Tab 'Paint Details'
        string[] detailNames = new string[]
        {
            "Semak_1_Rimbun",
            "Ranting_2_Gugur_Tanah",
            "Rumput_3_Bergoyang",
            "Bunga_4_Hutan_Liar",
            "Batu_5_Kecil_Hutan"
        };

        List<DetailPrototype> detailList = new List<DetailPrototype>();
        foreach (var dName in detailNames)
        {
            string path = $"{KarthuliaDetailDir}/{dName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{dName}.prefab");

            if (prefab != null)
            {
                DetailPrototype dp = new DetailPrototype();
                dp.usePrototypeMesh = true;
                dp.prototype = prefab;
                dp.renderMode = DetailRenderMode.VertexLit;
                dp.minWidth = 0.85f;
                dp.maxWidth = 1.25f;
                dp.minHeight = 0.85f;
                dp.maxHeight = 1.25f;
                dp.noiseSpread = 0.15f;
                dp.dryColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                dp.healthyColor = Color.white;
                detailList.Add(dp);
            }
            else
            {
                Debug.LogWarning($"[KarthuliaNatureBuilder] Prefab detail tidak ditemukan di: {path}");
            }
        }
        td.detailPrototypes = detailList.ToArray();
        detailCount = detailList.Count;

        td.RefreshPrototypes();
        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();
    }

    public static GameObject[] BuildAllNaturePrefabs()
    {
        EnsureFolders();

        Material barkBeringinMat = GetOrCreateMaterial("M_Bark_Beringin", new Color(0.42f, 0.39f, 0.35f), 0.1f);
        Material leavesBeringinMat = GetOrCreateMaterial("M_Leaves_Beringin", new Color(0.20f, 0.40f, 0.15f), 0.2f);

        Material barkNormalMat = GetOrCreateMaterial("M_Bark_Mahoni", new Color(0.48f, 0.35f, 0.24f), 0.15f);
        Material leavesNormalMat = GetOrCreateMaterial("M_Leaves_Mahoni", new Color(0.28f, 0.52f, 0.18f), 0.25f);

        Material deadBarkMat = GetOrCreateMaterial("M_Bark_DeadTree", new Color(0.38f, 0.34f, 0.30f), 0.05f);
        Material burntBarkMat = GetOrCreateMaterial("M_Burnt_Bark_Full", new Color(0.08f, 0.07f, 0.06f), 0.05f);

        Material grassMat = GetOrCreateMaterial("M_Grass_Forest", new Color(0.30f, 0.55f, 0.20f), 0.1f);
        Material flowerMat = GetOrCreateMaterial("M_Flower_Wild", new Color(0.95f, 0.35f, 0.30f), 0.2f);
        Material rockMat = GetOrCreateMaterial("M_Rock_Forest", new Color(0.45f, 0.43f, 0.40f), 0.1f);

        GameObject p1 = BuildPohonBeringinTinggi(barkBeringinMat, leavesBeringinMat);
        GameObject p2 = BuildPohonSedangRimba(barkNormalMat, leavesNormalMat);
        GameObject p3 = BuildPohonRendahSemai(barkNormalMat, leavesNormalMat);
        GameObject p4 = BuildPohonTinggiMati(deadBarkMat);
        GameObject p5 = BuildPohonTinggiHangus(burntBarkMat);
        GameObject p6 = BuildPohonTumbang(deadBarkMat);

        GameObject v1 = BuildSemakRimbun(leavesNormalMat, barkNormalMat);
        GameObject v2 = BuildRantingGugur(deadBarkMat);
        GameObject v3 = BuildRumputBergoyang(grassMat);
        GameObject v4 = BuildBungaLiar(grassMat, flowerMat);
        GameObject v5 = BuildBatuKecil(rockMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return new GameObject[] { p1, p2, p3, p4, p5, p6, v1, v2, v3, v4, v5 };
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM")) AssetDatabase.CreateFolder("Assets", "CUSTOM");
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/Scenes")) AssetDatabase.CreateFolder("Assets/CUSTOM", "Scenes");
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/Scenes/Karthulia")) AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes", "Karthulia");
        if (!AssetDatabase.IsValidFolder(KarthuliaDir)) AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes/Karthulia", "Nature");
        if (!AssetDatabase.IsValidFolder(KarthuliaTreeDir)) AssetDatabase.CreateFolder(KarthuliaDir, "Trees");
        if (!AssetDatabase.IsValidFolder(KarthuliaDetailDir)) AssetDatabase.CreateFolder(KarthuliaDir, "Details");

        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/prefab")) AssetDatabase.CreateFolder("Assets/CUSTOM", "prefab");
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/CUSTOM/prefab", "Nature");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Mesh");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Material");
    }

    private static Material GetOrCreateMaterial(string matName, Color color, float smoothness)
    {
        string path = $"{MatDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Mobile/Diffuse");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            // Jika shader salah/pink (misal URP di project built-in pipeline), pulihkan ke Standard
            if (mat.shader == null || mat.shader.name.Contains("Universal Render Pipeline") || mat.shader.name == "Hidden/InternalErrorShader")
            {
                mat.shader = Shader.Find("Standard") ?? Shader.Find("Mobile/Diffuse");
            }
        }

        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Mesh CreateCombinedTreeMesh(string meshName, Mesh trunkMesh, Mesh canopyMesh)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null) { m = new Mesh { name = meshName }; AssetDatabase.CreateAsset(m, path); }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> trunkTris = new List<int>();
        List<int> canopyTris = new List<int>();

        if (trunkMesh != null)
        {
            int trunkOffset = verts.Count;
            verts.AddRange(trunkMesh.vertices);
            norms.AddRange(trunkMesh.normals);
            uvs.AddRange(trunkMesh.uv);
            int[] tIndices = trunkMesh.triangles;
            for (int i = 0; i < tIndices.Length; i++) trunkTris.Add(tIndices[i] + trunkOffset);
        }

        if (canopyMesh != null)
        {
            int canopyOffset = verts.Count;
            verts.AddRange(canopyMesh.vertices);
            norms.AddRange(canopyMesh.normals);
            uvs.AddRange(canopyMesh.uv);
            int[] cIndices = canopyMesh.triangles;
            for (int i = 0; i < cIndices.Length; i++) canopyTris.Add(cIndices[i] + canopyOffset);
        }

        m.subMeshCount = 2;
        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(trunkTris, 0);
        m.SetTriangles(canopyTris, 1);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    // =========================================================================
    // BUILDERS: 6 POHON REALISTIS + 5 ELEMEN VEGETASI/PROPS
    // (Cabang & Ranting Fisik dengan Daun Lebat di Ujung Ranting - Target 3GB RAM)
    // =========================================================================

    public static GameObject BuildPohonBeringinTinggi(Material barkMat, Material leavesMat)
    {
        string kPath = $"{KarthuliaTreeDir}/Pohon_1_Beringin_Tinggi_Lebat.prefab";
        string fPath = $"{PrefabDir}/Pohon_1_Beringin_Tinggi_Lebat.prefab";
        GameObject root = new GameObject("Pohon_1_Beringin_Tinggi_Lebat");

        // Pohon beringin berbentuk brokoli rimbun + 3 ranting kecil dengan daun lebat di ujungnya
        Mesh combinedMesh = CreateBroccoliBeringinMesh("Mesh_Tree_Beringin_Broccoli", 8.2f, 1.35f, 0.75f, 4.5f, 3);

        root.AddComponent<MeshFilter>().sharedMesh = combinedMesh;
        MeshRenderer mr = root.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new Material[] { barkMat, leavesMat };

        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.radius = 1.5f;
        col.height = 11.5f;
        col.center = new Vector3(0f, 5.75f, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildPohonSedangRimba(Material barkMat, Material leavesMat)
    {
        string kPath = $"{KarthuliaTreeDir}/Pohon_2_Sedang_Rimba.prefab";
        string fPath = $"{PrefabDir}/Pohon_2_Sedang_Rimba.prefab";
        GameObject root = new GameObject("Pohon_2_Sedang_Rimba");

        Mesh combinedMesh = CreateRealisticBranchingTreeMesh("Mesh_Tree_Sedang_Realistic", 3.2f, 0.20f, 0.08f, 7, 2, 2.2f, 1.4f, 4, false, false, false);

        root.AddComponent<MeshFilter>().sharedMesh = combinedMesh;
        MeshRenderer mr = root.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new Material[] { barkMat, leavesMat };

        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.radius = 0.35f;
        col.height = 3.2f;
        col.center = new Vector3(0f, 1.6f, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildPohonRendahSemai(Material barkMat, Material leavesMat)
    {
        string kPath = $"{KarthuliaTreeDir}/Pohon_3_Rendah_Semai.prefab";
        string fPath = $"{PrefabDir}/Pohon_3_Rendah_Semai.prefab";
        GameObject root = new GameObject("Pohon_3_Rendah_Semai");

        Mesh combinedMesh = CreateRealisticBranchingTreeMesh("Mesh_Tree_Semai_Realistic", 0.75f, 0.05f, 0.02f, 4, 2, 0.65f, 0.55f, 4, false, false, false);

        root.AddComponent<MeshFilter>().sharedMesh = combinedMesh;
        MeshRenderer mr = root.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new Material[] { barkMat, leavesMat };

        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.radius = 0.12f;
        col.height = 0.75f;
        col.center = new Vector3(0f, 0.375f, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildPohonTinggiMati(Material barkMat)
    {
        string kPath = $"{KarthuliaTreeDir}/Pohon_4_Tinggi_Mati_Ranting.prefab";
        string fPath = $"{PrefabDir}/Pohon_4_Tinggi_Mati_Ranting.prefab";
        GameObject root = new GameObject("Pohon_4_Tinggi_Mati_Ranting");

        Mesh deadMesh = CreateRealisticBranchingTreeMesh("Mesh_Tree_Mati_Realistic", 10.5f, 0.45f, 0.12f, 10, 3, 5.2f, 0f, 0, false, true, false);

        root.AddComponent<MeshFilter>().sharedMesh = deadMesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = barkMat;

        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.radius = 0.5f;
        col.height = 10.5f;
        col.center = new Vector3(0f, 5.25f, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildPohonTinggiHangus(Material burntMat)
    {
        string kPath = $"{KarthuliaTreeDir}/Pohon_5_Tinggi_Hangus_Terbakar.prefab";
        string fPath = $"{PrefabDir}/Pohon_5_Tinggi_Hangus_Terbakar.prefab";
        GameObject root = new GameObject("Pohon_5_Tinggi_Hangus_Terbakar");

        Mesh burntMesh = CreateRealisticBranchingTreeMesh("Mesh_Tree_Hangus_Realistic", 9.0f, 0.50f, 0.12f, 8, 2, 3.8f, 0f, 0, false, true, true);

        root.AddComponent<MeshFilter>().sharedMesh = burntMesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = burntMat;

        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.radius = 0.55f;
        col.height = 9.0f;
        col.center = new Vector3(0f, 4.5f, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildPohonTumbang(Material barkMat)
    {
        string kPath = $"{KarthuliaTreeDir}/Pohon_6_Tumbang_Tergeletak.prefab";
        string fPath = $"{PrefabDir}/Pohon_6_Tumbang_Tergeletak.prefab";
        GameObject root = new GameObject("Pohon_6_Tumbang_Tergeletak");

        Mesh logMesh = CreateRealisticFallenLogMesh("Mesh_Log_Tumbang_Realistic", 7.2f, 0.45f, 0.20f);

        root.AddComponent<MeshFilter>().sharedMesh = logMesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = barkMat;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(1.2f, 1.0f, 7.2f);
        col.center = new Vector3(0f, 0.45f, 3.6f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildSemakRimbun(Material leavesMat, Material branchMat)
    {
        string kPath = $"{KarthuliaDetailDir}/Semak_1_Rimbun.prefab";
        string fPath = $"{PrefabDir}/Semak_1_Rimbun.prefab";
        GameObject root = new GameObject("Semak_1_Rimbun");

        Mesh bushMesh = CreateRealisticBushMesh("Mesh_Bush_Realistic", 1.8f, 1.2f);

        root.AddComponent<MeshFilter>().sharedMesh = bushMesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = leavesMat;

        SphereCollider col = root.AddComponent<SphereCollider>();
        col.radius = 0.9f;
        col.center = new Vector3(0f, 0.6f, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildRantingGugur(Material barkMat)
    {
        string kPath = $"{KarthuliaDetailDir}/Ranting_2_Gugur_Tanah.prefab";
        string fPath = $"{PrefabDir}/Ranting_2_Gugur_Tanah.prefab";
        GameObject root = new GameObject("Ranting_2_Gugur_Tanah");

        Mesh twigsMesh = CreateRealisticTwigsMesh("Mesh_Twigs_Realistic", 2.5f);

        root.AddComponent<MeshFilter>().sharedMesh = twigsMesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = barkMat;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildRumputBergoyang(Material grassMat)
    {
        string kPath = $"{KarthuliaDetailDir}/Rumput_3_Bergoyang.prefab";
        string fPath = $"{PrefabDir}/Rumput_3_Bergoyang.prefab";
        GameObject root = new GameObject("Rumput_3_Bergoyang");

        Mesh grassMesh = CreateRealisticGrassPatchMesh("Mesh_Grass_Realistic", 1.6f, 0.85f);

        root.AddComponent<MeshFilter>().sharedMesh = grassMesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = grassMat;
        root.AddComponent<GrassWindSway>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildBungaLiar(Material grassMat, Material flowerMat)
    {
        string kPath = $"{KarthuliaDetailDir}/Bunga_4_Hutan_Liar.prefab";
        string fPath = $"{PrefabDir}/Bunga_4_Hutan_Liar.prefab";
        GameObject root = new GameObject("Bunga_4_Hutan_Liar");

        Mesh flowerMesh = CreateRealisticFlowerMesh("Mesh_Flower_Realistic", 1.3f, 0.75f);

        root.AddComponent<MeshFilter>().sharedMesh = flowerMesh;
        MeshRenderer mr = root.AddComponent<MeshRenderer>();
        // Unity DetailPrototype mewajibkan TEPAT 1 material (sharedMaterials.Length == 1)
        // Lebih dari 1 material akan membuat DetailDatabase::ValidatePrototype gagal dan memicu crash C++ di DetailDatabase::SetupPreloadTextureAtlasData!
        mr.sharedMaterial = grassMat != null ? grassMat : flowerMat;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject BuildBatuKecil(Material rockMat)
    {
        string kPath = $"{KarthuliaDetailDir}/Batu_5_Kecil_Hutan.prefab";
        string fPath = $"{PrefabDir}/Batu_5_Kecil_Hutan.prefab";
        GameObject root = new GameObject("Batu_5_Kecil_Hutan");

        Mesh rockMesh = CreateRealisticRockMesh("Mesh_Rock_Realistic", 0.65f, 0.42f, 0.55f);

        root.AddComponent<MeshFilter>().sharedMesh = rockMesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = rockMat;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(0.65f, 0.42f, 0.55f);
        col.center = new Vector3(0f, 0.21f, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, kPath);
        PrefabUtility.SaveAsPrefabAsset(root, fPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // =========================================================================
    // REALISTIC PROCEDURAL NATURE GENERATORS
    // Batang -> Dahan -> Ranting Fisik -> Daun Lebat di Ujung Ranting
    // =========================================================================

    private static Mesh CreateBroccoliBeringinMesh(string meshName, float trunkHeight, float bRad, float tRad, float crownRadius, int sideTwigsCount)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null) { m = new Mesh { name = meshName }; AssetDatabase.CreateAsset(m, path); }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> trunkTris = new List<int>();
        List<int> leafTris = new List<int>();

        // 1. Batang Brokoli (Stalk Kokoh & Melebar ke Bawah)
        int hRings = 7;
        int radSegs = 8;
        for (int r = 0; r <= hRings; r++)
        {
            float t = (float)r / hRings;
            float y = t * trunkHeight;
            float radius = Mathf.Lerp(bRad, tRad, Mathf.Pow(t, 0.7f));
            float flute = (r == 0) ? 1.25f : 1.0f;

            for (int s = 0; s <= radSegs; s++)
            {
                float a = (float)s / radSegs * Mathf.PI * 2f;
                float nx = Mathf.Cos(a);
                float nz = Mathf.Sin(a);
                verts.Add(new Vector3(nx * radius * flute, y, nz * radius * flute));
                norms.Add(new Vector3(nx, 0.1f, nz).normalized);
                uvs.Add(new Vector2((float)s / radSegs, t * 3.5f));
            }
        }

        for (int r = 0; r < hRings; r++)
        {
            int rowA = r * (radSegs + 1);
            int rowB = (r + 1) * (radSegs + 1);
            for (int s = 0; s < radSegs; s++)
            {
                trunkTris.Add(rowA + s);
                trunkTris.Add(rowB + s);
                trunkTris.Add(rowA + s + 1);

                trunkTris.Add(rowA + s + 1);
                trunkTris.Add(rowB + s);
                trunkTris.Add(rowB + s + 1);
            }
        }

        // Akar gantung beringin di sekeliling pangkal batang brokoli
        int roots = 4;
        for (int i = 0; i < roots; i++)
        {
            float ra = (float)i / roots * Mathf.PI * 2f + 0.4f;
            Vector3 baseP = new Vector3(Mathf.Cos(ra) * (bRad * 1.5f), 0f, Mathf.Sin(ra) * (bRad * 1.5f));
            Vector3 topP = new Vector3(Mathf.Cos(ra) * (bRad * 0.9f), trunkHeight * 0.45f, Mathf.Sin(ra) * (bRad * 0.9f));
            AddPillar(verts, norms, uvs, trunkTris, baseP, topP, 0.18f, 0.08f);
        }

        // Dahan penyangga di dalam kepala brokoli (Interior support branches)
        Vector3 crownBase = new Vector3(0f, trunkHeight, 0f);
        int crownSupports = 4;
        for (int cs = 0; cs < crownSupports; cs++)
        {
            float ca = (float)cs / crownSupports * Mathf.PI * 2f + 0.25f;
            Vector3 cTop = crownBase + new Vector3(Mathf.Cos(ca) * (crownRadius * 0.4f), crownRadius * 0.35f, Mathf.Sin(ca) * (crownRadius * 0.4f));
            AddPillar(verts, norms, uvs, trunkTris, crownBase, cTop, tRad * 0.5f, tRad * 0.2f);
        }

        // 2. Tepat 2 - 3 Ranting Kecil dengan Daun Lebat di Ujungnya (Side Twigs)
        float[] twigAngles = new float[] { 0.45f, 2.55f, 4.60f };
        float[] twigHeights = new float[] { trunkHeight * 0.52f, trunkHeight * 0.68f, trunkHeight * 0.60f };
        float[] twigLengths = new float[] { 2.4f, 2.2f, 2.5f };

        int actualTwigs = Mathf.Clamp(sideTwigsCount, 2, 3);
        for (int tw = 0; tw < actualTwigs; tw++)
        {
            float a = twigAngles[tw];
            float y = twigHeights[tw];
            float len = twigLengths[tw];

            Vector3 startP = new Vector3(Mathf.Cos(a) * (tRad * 1.1f), y, Mathf.Sin(a) * (tRad * 1.1f));
            Vector3 twigTip = startP + new Vector3(Mathf.Cos(a) * len, 0.45f, Mathf.Sin(a) * len);

            // Batang ranting kecil yang terlihat jelas (slender wooden twig)
            AddPillar(verts, norms, uvs, trunkTris, startP, twigTip, 0.08f, 0.035f);

            // Daun lebat di ujung ranting kecil (Dense leaf cluster right at the tip)
            AddVolumetricTerminalFoliage(verts, norms, uvs, leafTris, twigTip, 2.2f, 5);
        }

        // 3. Mahkota Berbentuk Brokoli Penuh & Bulat Rimbun (Puffy Broccoli Crown)
        // Apex kubah tengah
        AddVolumetricTerminalFoliage(verts, norms, uvs, leafTris, crownBase + new Vector3(0f, crownRadius * 0.7f, 0f), crownRadius * 0.95f, 6);

        // Lapisan bunga brokoli atas (Upper broccoli florets ring)
        int upperFlorets = 6;
        for (int i = 0; i < upperFlorets; i++)
        {
            float a = (float)i / upperFlorets * Mathf.PI * 2f;
            float r = crownRadius * 0.60f;
            float yOff = crownRadius * 0.45f + ((i % 2 == 0) ? 0.25f : -0.2f);
            Vector3 pos = crownBase + new Vector3(Mathf.Cos(a) * r, yOff, Mathf.Sin(a) * r);
            AddVolumetricTerminalFoliage(verts, norms, uvs, leafTris, pos, crownRadius * 0.85f, 5);
        }

        // Lapisan bunga brokoli bawah (Lower perimeter broccoli florets ring)
        int lowerFlorets = 7;
        for (int i = 0; i < lowerFlorets; i++)
        {
            float a = ((float)i + 0.5f) / lowerFlorets * Mathf.PI * 2f;
            float r = crownRadius * 0.85f;
            float yOff = crownRadius * 0.15f + ((i % 2 == 0) ? 0.15f : -0.25f);
            Vector3 pos = crownBase + new Vector3(Mathf.Cos(a) * r, yOff, Mathf.Sin(a) * r);
            AddVolumetricTerminalFoliage(verts, norms, uvs, leafTris, pos, crownRadius * 0.90f, 5);
        }

        m.subMeshCount = 2;
        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(trunkTris, 0);
        m.SetTriangles(leafTris, 1);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Mesh CreateRealisticBranchingTreeMesh(
        string meshName, float height, float bRad, float tRad, 
        int mainBranches, int twigsPerBranch, float branchSpread, 
        float cardSize, int cardsPerCluster, bool isBeringin, bool isDead, bool isCharred)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null) { m = new Mesh { name = meshName }; AssetDatabase.CreateAsset(m, path); }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> trunkTris = new List<int>();
        List<int> leafTris = new List<int>();

        // 1. Batang Pokok Silinder Organik Melengkung
        int hRings = 7;
        int radSegs = 8;
        for (int r = 0; r <= hRings; r++)
        {
            float t = (float)r / hRings;
            float y = t * height;
            float radius = Mathf.Lerp(bRad, tRad, t);
            float bendX = Mathf.Sin(t * Mathf.PI) * (height * 0.04f);
            float bendZ = Mathf.Cos(t * Mathf.PI * 0.7f) * (height * 0.03f);

            for (int s = 0; s <= radSegs; s++)
            {
                float a = (float)s / radSegs * Mathf.PI * 2f;
                float nx = Mathf.Cos(a);
                float nz = Mathf.Sin(a);
                verts.Add(new Vector3(bendX + nx * radius, y, bendZ + nz * radius));
                norms.Add(new Vector3(nx, 0.1f, nz).normalized);
                uvs.Add(new Vector2((float)s / radSegs, t * 4f));
            }
        }

        for (int r = 0; r < hRings; r++)
        {
            int rowA = r * (radSegs + 1);
            int rowB = (r + 1) * (radSegs + 1);
            for (int s = 0; s < radSegs; s++)
            {
                trunkTris.Add(rowA + s);
                trunkTris.Add(rowB + s);
                trunkTris.Add(rowA + s + 1);

                trunkTris.Add(rowA + s + 1);
                trunkTris.Add(rowB + s);
                trunkTris.Add(rowB + s + 1);
            }
        }

        // 2. Akar Gantung Beringin Menjuntai ke Tanah
        if (isBeringin)
        {
            int rootCount = 6;
            for (int i = 0; i < rootCount; i++)
            {
                float ra = (float)i / rootCount * Mathf.PI * 2f + 0.3f;
                Vector3 baseP = new Vector3(Mathf.Cos(ra) * (bRad * 2.0f), 0f, Mathf.Sin(ra) * (bRad * 2.0f));
                Vector3 midP = new Vector3(Mathf.Cos(ra) * (bRad * 1.3f), height * 0.35f, Mathf.Sin(ra) * (bRad * 1.3f));
                Vector3 topP = new Vector3(Mathf.Cos(ra) * (bRad * 0.85f), height * 0.65f, Mathf.Sin(ra) * (bRad * 0.85f));
                AddPillar(verts, norms, uvs, trunkTris, baseP, midP, 0.22f, 0.14f);
                AddPillar(verts, norms, uvs, trunkTris, midP, topP, 0.14f, 0.08f);
            }
        }

        // 3. Dahan & Ranting Bercabang (Physical Branching Structure)
        Random.InitState(meshName.GetHashCode());
        List<Vector3> leafClusterPositions = new List<Vector3>();

        for (int b = 0; b < mainBranches; b++)
        {
            float hPct = Mathf.Lerp(0.38f, 0.92f, (float)b / Mathf.Max(1, mainBranches - 1));
            float startY = height * hPct;
            float branchAngle = (float)b / mainBranches * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            
            float bDist = branchSpread * Random.Range(0.75f, 1.15f);
            float bLift = isBeringin ? Random.Range(0.8f, 2.2f) : Random.Range(1.2f, 2.8f);
            
            float trunkRadAtH = Mathf.Lerp(bRad, tRad, hPct);
            Vector3 startP = new Vector3(Mathf.Cos(branchAngle) * trunkRadAtH, startY, Mathf.Sin(branchAngle) * trunkRadAtH);
            
            Vector3 midDir = new Vector3(Mathf.Cos(branchAngle), 0.35f, Mathf.Sin(branchAngle)).normalized;
            Vector3 midP = startP + midDir * (bDist * 0.55f) + Vector3.up * (bLift * 0.4f);
            
            Vector3 endDir = new Vector3(Mathf.Cos(branchAngle + Random.Range(-0.15f, 0.15f)), 0.15f, Mathf.Sin(branchAngle + Random.Range(-0.15f, 0.15f))).normalized;
            Vector3 mainTip = midP + endDir * (bDist * 0.5f) + Vector3.up * (bLift * 0.5f);

            float bThickness = isBeringin ? 0.32f : 0.20f;
            AddPillar(verts, norms, uvs, trunkTris, startP, midP, bThickness, bThickness * 0.65f);
            AddPillar(verts, norms, uvs, trunkTris, midP, mainTip, bThickness * 0.65f, bThickness * 0.32f);

            leafClusterPositions.Add(mainTip);

            // Ranting-Ranting Cabang
            for (int tw = 0; tw < twigsPerBranch; tw++)
            {
                float twPct = (tw + 1f) / (twigsPerBranch + 1f);
                Vector3 twStart = Vector3.Lerp(midP, mainTip, twPct);
                float sideSign = (tw % 2 == 0) ? 1f : -1f;
                float twAngle = branchAngle + sideSign * Random.Range(0.45f, 0.85f);
                float twLen = bDist * Random.Range(0.35f, 0.6f);
                float twRise = Random.Range(0.2f, 0.8f);

                Vector3 twTip = twStart + new Vector3(Mathf.Cos(twAngle) * twLen, twRise, Mathf.Sin(twAngle) * twLen);
                AddPillar(verts, norms, uvs, trunkTris, twStart, twTip, bThickness * 0.35f, bThickness * 0.12f);

                leafClusterPositions.Add(twTip);

                // Jika pohon mati/hangus, tambah ranting patah runcing
                if (isDead || isCharred)
                {
                    if (Random.value > 0.35f)
                    {
                        Vector3 subTw = twTip + new Vector3(Mathf.Cos(twAngle + 0.6f) * (twLen * 0.4f), 0.3f, Mathf.Sin(twAngle + 0.6f) * (twLen * 0.4f));
                        AddPillar(verts, norms, uvs, trunkTris, twTip, subTw, bThickness * 0.12f, 0.02f);
                    }
                }
            }
        }

        // Puncak Mahkota (Crown Apex)
        int crownTwigs = isBeringin ? 6 : 4;
        Vector3 apexCenter = new Vector3(0f, height, 0f);
        for (int c = 0; c < crownTwigs; c++)
        {
            float ca = (float)c / crownTwigs * Mathf.PI * 2f;
            Vector3 cTip = apexCenter + new Vector3(Mathf.Cos(ca) * (branchSpread * 0.38f), Random.Range(1.2f, 2.5f), Mathf.Sin(ca) * (branchSpread * 0.38f));
            AddPillar(verts, norms, uvs, trunkTris, apexCenter, cTip, tRad * 0.6f, tRad * 0.18f);
            leafClusterPositions.Add(cTip);
        }

        // 4. Daun di Ujung Ranting (Volumetric Terminal Foliage at Branch Tips)
        if (!isDead && !isCharred)
        {
            foreach (var tipPos in leafClusterPositions)
            {
                AddVolumetricTerminalFoliage(verts, norms, uvs, leafTris, tipPos, cardSize, cardsPerCluster);
            }
        }

        m.subMeshCount = 2;
        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(trunkTris, 0);
        m.SetTriangles(leafTris, 1);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void AddVolumetricTerminalFoliage(
        List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> leafTris, 
        Vector3 tipPos, float cardSize, int cardCount)
    {
        float halfW = cardSize * 0.5f;
        float halfH = cardSize * 0.5f;

        for (int i = 0; i < cardCount; i++)
        {
            float angle = (float)i / cardCount * Mathf.PI;
            float tilt = ((i % 2 == 0) ? 1f : -1f) * 0.28f;
            Vector3 right = new Vector3(Mathf.Cos(angle), tilt, Mathf.Sin(angle)).normalized * halfW;
            Vector3 up = Vector3.up * halfH;

            Vector3 cardCenter = tipPos + new Vector3(Mathf.Cos(angle * 2f) * (halfW * 0.25f), ((i % 2 == 0) ? 0.15f : -0.1f) * halfH, Mathf.Sin(angle * 2f) * (halfW * 0.25f));

            int start = verts.Count;
            Vector3 vBL = cardCenter - right - up;
            Vector3 vBR = cardCenter + right - up;
            Vector3 vTL = cardCenter - right + up;
            Vector3 vTR = cardCenter + right + up;

            verts.Add(vBL);
            verts.Add(vBR);
            verts.Add(vTL);
            verts.Add(vTR);

            norms.Add((vBL - cardCenter + Vector3.up * 0.4f).normalized);
            norms.Add((vBR - cardCenter + Vector3.up * 0.4f).normalized);
            norms.Add((vTL - cardCenter + Vector3.up * 0.4f).normalized);
            norms.Add((vTR - cardCenter + Vector3.up * 0.4f).normalized);

            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 1f));

            // Sisi Depan
            leafTris.Add(start);
            leafTris.Add(start + 2);
            leafTris.Add(start + 1);

            leafTris.Add(start + 1);
            leafTris.Add(start + 2);
            leafTris.Add(start + 3);

            // Sisi Belakang (Double sided anti tembus pandang)
            leafTris.Add(start);
            leafTris.Add(start + 1);
            leafTris.Add(start + 2);

            leafTris.Add(start + 1);
            leafTris.Add(start + 3);
            leafTris.Add(start + 2);
        }
    }

    private static Mesh CreateRealisticBushMesh(string meshName, float width, float height)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null) { m = new Mesh { name = meshName }; AssetDatabase.CreateAsset(m, path); }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        // Ranting cabang kayu penyangga di dalam semak
        int stemCount = 5;
        for (int i = 0; i < stemCount; i++)
        {
            float a = (float)i / stemCount * Mathf.PI * 2f;
            Vector3 baseP = new Vector3(0f, 0f, 0f);
            Vector3 topP = new Vector3(Mathf.Cos(a) * (width * 0.35f), height * 0.65f, Mathf.Sin(a) * (width * 0.35f));
            AddPillar(verts, norms, uvs, tris, baseP, topP, 0.06f, 0.02f);
        }

        // Daun lebat kubah semak
        int cardCount = 8;
        for (int i = 0; i < cardCount; i++)
        {
            float a = (float)i / cardCount * Mathf.PI * 2f;
            Vector3 pos = new Vector3(Mathf.Cos(a) * (width * 0.28f), height * 0.45f, Mathf.Sin(a) * (width * 0.28f));
            AddVolumetricTerminalFoliage(verts, norms, uvs, tris, pos, width * 0.65f, 4);
        }
        // Lapisan atas semak
        AddVolumetricTerminalFoliage(verts, norms, uvs, tris, new Vector3(0f, height * 0.75f, 0f), width * 0.75f, 5);

        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Mesh CreateRealisticGrassPatchMesh(string meshName, float spread, float height)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null) { m = new Mesh { name = meshName }; AssetDatabase.CreateAsset(m, path); }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        int blades = 12;
        for (int i = 0; i < blades; i++)
        {
            float a = (float)i / blades * Mathf.PI * 2f;
            float r = (i % 2 == 0) ? (spread * 0.35f) : (spread * 0.15f);
            Vector3 rootPos = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            float bH = height * Random.Range(0.85f, 1.25f);
            float bW = 0.45f;

            Vector3 right = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)).normalized * (bW * 0.5f);
            Vector3 tipPos = rootPos + new Vector3(Mathf.Cos(a) * 0.25f, bH, Mathf.Sin(a) * 0.25f);

            int start = verts.Count;
            verts.Add(rootPos - right);
            verts.Add(rootPos + right);
            verts.Add(tipPos - right * 0.4f);
            verts.Add(tipPos + right * 0.4f);

            Vector3 norm = Vector3.up;
            norms.Add(norm); norms.Add(norm);
            norms.Add(norm); norms.Add(norm);

            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 1f));

            tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
            tris.Add(start + 1); tris.Add(start + 2); tris.Add(start + 3);

            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
            tris.Add(start + 1); tris.Add(start + 3); tris.Add(start + 2);
        }

        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Mesh CreateRealisticFlowerMesh(string meshName, float spread, float height)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null) { m = new Mesh { name = meshName }; AssetDatabase.CreateAsset(m, path); }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> stemTris = new List<int>();
        List<int> petalTris = new List<int>();

        int flowers = 5;
        for (int i = 0; i < flowers; i++)
        {
            float a = (float)i / flowers * Mathf.PI * 2f;
            Vector3 baseP = new Vector3(Mathf.Cos(a) * 0.12f, 0f, Mathf.Sin(a) * 0.12f);
            float fH = height * Random.Range(0.85f, 1.15f);
            Vector3 topP = baseP + new Vector3(Mathf.Cos(a) * (spread * 0.35f), fH, Mathf.Sin(a) * (spread * 0.35f));

            AddPillar(verts, norms, uvs, stemTris, baseP, topP, 0.025f, 0.012f);

            // Mahkota kelopak bunga di pucuk tangkai
            AddVolumetricTerminalFoliage(verts, norms, uvs, petalTris, topP, 0.28f, 3);
        }

        // Unity DetailPrototype mewajibkan 1 subMesh dan 1 material untuk mencegah crash C++ DetailDatabase::SetupPreloadTextureAtlasData
        stemTris.AddRange(petalTris);
        m.subMeshCount = 1;
        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(stemTris, 0);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Mesh CreateRealisticRockMesh(string meshName, float xSize, float ySize, float zSize)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null) { m = new Mesh { name = meshName }; AssetDatabase.CreateAsset(m, path); }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        AddFoliageSphere(verts, norms, uvs, tris, new Vector3(0f, ySize * 0.45f, 0f), xSize * 0.5f, 5, 6);

        // Skala tidak simetris agar alami seperti batu alam
        for (int i = 0; i < verts.Count; i++)
        {
            Vector3 v = verts[i];
            v.y *= (ySize / xSize);
            v.z *= (zSize / xSize);
            verts[i] = v;
        }

        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Mesh CreateRealisticFallenLogMesh(string meshName, float length, float rBase, float rEnd)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null) { m = new Mesh { name = meshName }; AssetDatabase.CreateAsset(m, path); }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        int segs = 7;
        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * rBase, Mathf.Sin(a) * rBase + rBase, 0f));
            norms.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f).normalized);
            uvs.Add(new Vector2((float)i / segs, 0f));
        }
        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * rEnd, Mathf.Sin(a) * rEnd + rEnd, length));
            norms.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f).normalized);
            uvs.Add(new Vector2((float)i / segs, 3.5f));
        }
        for (int i = 0; i < segs; i++)
        {
            int b1 = i; int b2 = i + 1;
            int t1 = i + segs + 1; int t2 = i + segs + 2;
            tris.Add(b1); tris.Add(b2); tris.Add(t1);
            tris.Add(b2); tris.Add(t2); tris.Add(t1);
        }

        // Pangkal akar patah dan cabang patah mengarah ke atas
        AddPillar(verts, norms, uvs, tris, new Vector3(0f, rBase * 1.2f, length * 0.35f), new Vector3(0.35f, rBase * 2.2f, length * 0.4f), 0.14f, 0.05f);
        AddPillar(verts, norms, uvs, tris, new Vector3(0f, rBase * 1.1f, length * 0.65f), new Vector3(-0.3f, rBase * 1.9f, length * 0.7f), 0.12f, 0.04f);

        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Mesh CreateRealisticTwigsMesh(string meshName, float spread)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null) { m = new Mesh { name = meshName }; AssetDatabase.CreateAsset(m, path); }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        // 3 Ranting bercabang jatuh di tanah
        AddPillar(verts, norms, uvs, tris, new Vector3(-spread * 0.45f, 0.03f, -0.2f), new Vector3(spread * 0.45f, 0.04f, 0.3f), 0.045f, 0.015f);
        AddPillar(verts, norms, uvs, tris, new Vector3(0f, 0.04f, 0.05f), new Vector3(0.4f, 0.05f, -0.5f), 0.03f, 0.012f);
        AddPillar(verts, norms, uvs, tris, new Vector3(-0.2f, 0.03f, -0.1f), new Vector3(-0.5f, 0.04f, 0.4f), 0.025f, 0.010f);

        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void AddPillar(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 bP, Vector3 tP, float bR, float tR)
    {
        int segs = 5;
        int start = verts.Count;
        Vector3 dir = (tP - bP).normalized;
        Vector3 side = Vector3.Cross(dir, Vector3.up).normalized;
        if (side == Vector3.zero) side = Vector3.right;
        Vector3 fwd = Vector3.Cross(dir, side).normalized;

        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            Vector3 off = (side * Mathf.Cos(a) + fwd * Mathf.Sin(a));
            verts.Add(bP + off * bR);
            norms.Add(off.normalized);
            uvs.Add(new Vector2((float)i / segs, 0f));
        }
        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            Vector3 off = (side * Mathf.Cos(a) + fwd * Mathf.Sin(a));
            verts.Add(tP + off * tR);
            norms.Add(off.normalized);
            uvs.Add(new Vector2((float)i / segs, 2f));
        }
        for (int i = 0; i < segs; i++)
        {
            int b1 = start + i; int b2 = start + i + 1;
            int t1 = start + i + segs + 1; int t2 = start + i + segs + 2;
            tris.Add(b1); tris.Add(t1); tris.Add(b2);
            tris.Add(b2); tris.Add(t1); tris.Add(t2);
        }
    }

    private static void AddFoliageSphere(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 center, float radius, int rings, int segments)
    {
        int startIndex = verts.Count;
        for (int r = 0; r <= rings; r++)
        {
            float v = (float)r / rings;
            float phi = v * Mathf.PI;
            for (int s = 0; s <= segments; s++)
            {
                float u = (float)s / segments;
                float theta = u * Mathf.PI * 2f;

                float x = Mathf.Sin(phi) * Mathf.Cos(theta);
                float y = Mathf.Cos(phi);
                float z = Mathf.Sin(phi) * Mathf.Sin(theta);

                Vector3 normal = new Vector3(x, y, z);
                verts.Add(center + normal * radius);
                norms.Add(normal);
                uvs.Add(new Vector2(u, v));
            }
        }

        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < segments; s++)
            {
                int curr = startIndex + r * (segments + 1) + s;
                int next = curr + segments + 1;

                tris.Add(curr);
                tris.Add(next);
                tris.Add(curr + 1);

                tris.Add(curr + 1);
                tris.Add(next);
                tris.Add(next + 1);
            }
        }
    }

    // =========================================================================
    // POPULASI ORGANIK DI SCENE KARTHULIA (TERRAIN 100x100)
    // =========================================================================
    private static void PopulateSceneFoliage(
        GameObject beringin, GameObject pohonSedang, GameObject pohonSemai, 
        GameObject pohonMati, GameObject pohonHangus, GameObject pohonTumbang,
        GameObject semak, GameObject ranting, GameObject rumput, GameObject bunga, GameObject batu)
    {
        // 1. Wadah Parent di dalam [7. ENVIRONMENT]
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");
        if (envFolder == null) envFolder = new GameObject("--- [7. ENVIRONMENT (EDIT HERE)] ---");

        Transform oldFoliage = envFolder.transform.Find("Environment_Foliage_100x100");
        if (oldFoliage != null)
        {
            Object.DestroyImmediate(oldFoliage.gameObject);
        }

        GameObject foliageRoot = new GameObject("Environment_Foliage_100x100");
        foliageRoot.transform.SetParent(envFolder.transform, false);

        GameObject groupPohon = new GameObject("Trees_Group");
        groupPohon.transform.SetParent(foliageRoot.transform, false);

        GameObject groupVegetasi = new GameObject("Vegetation_Group");
        groupVegetasi.transform.SetParent(foliageRoot.transform, false);

        GameObject groupProps = new GameObject("Rocks_And_Twigs_Group");
        groupProps.transform.SetParent(foliageRoot.transform, false);

        // Radius perlindungan agar shelter di (0,0) dan tebing (0,10) bebas dari tabrakan pohon raksasa
        Bounds safeZone = new Bounds(new Vector3(0f, 0f, 5f), new Vector3(8f, 10f, 16f));

        Random.InitState(1997); // Seed tetap agar sebaran konsisten & estetik

        // A. Pohon Beringin Raksasa (10 pohon megah di perimeter map)
        for (int i = 0; i < 10; i++)
        {
            float a = (float)i / 10 * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
            float dist = Random.Range(32f, 44f);
            Vector3 pos = new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist);
            SpawnInst(beringin, pos, Random.Range(0.9f, 1.25f), groupPohon.transform);
        }

        // B. Pohon Sedang Rimba (28 pohon tersebar)
        for (int i = 0; i < 28; i++)
        {
            Vector3 pos = GetRandomMapPos(12f, 46f, safeZone);
            SpawnInst(pohonSedang, pos, Random.Range(0.85f, 1.25f), groupPohon.transform);
        }

        // C. Pohon Rendah Semai (40 semai selutut player)
        for (int i = 0; i < 40; i++)
        {
            Vector3 pos = GetRandomMapPos(6f, 46f, safeZone);
            SpawnInst(pohonSemai, pos, Random.Range(0.8f, 1.2f), groupPohon.transform);
        }

        // D. Pohon Mati Banyak Ranting (14 pohon di bukit/lereng)
        for (int i = 0; i < 14; i++)
        {
            Vector3 pos = GetRandomMapPos(10f, 44f, safeZone);
            SpawnInst(pohonMati, pos, Random.Range(0.9f, 1.2f), groupPohon.transform);
        }

        // E. Pohon Hangus Terbakar Karhutla (16 pohon hangus)
        for (int i = 0; i < 16; i++)
        {
            Vector3 pos = GetRandomMapPos(14f, 46f, safeZone);
            SpawnInst(pohonHangus, pos, Random.Range(0.85f, 1.25f), groupPohon.transform);
        }

        // F. Pohon Tumbang Tergeletak (8 batang tumbang di tanah)
        for (int i = 0; i < 8; i++)
        {
            Vector3 pos = GetRandomMapPos(8f, 42f, safeZone);
            GameObject log = SpawnInst(pohonTumbang, pos, Random.Range(0.9f, 1.2f), groupPohon.transform);
            if (log != null) log.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        // G. Semak Rimbun (45 semak)
        for (int i = 0; i < 45; i++)
        {
            Vector3 pos = GetRandomMapPos(4f, 46f, safeZone);
            SpawnInst(semak, pos, Random.Range(0.85f, 1.35f), groupVegetasi.transform);
        }

        // H. Rumput Bergoyang (65 rumpun)
        for (int i = 0; i < 65; i++)
        {
            Vector3 pos = GetRandomMapPos(3f, 47f, safeZone);
            SpawnInst(rumput, pos, Random.Range(0.8f, 1.3f), groupVegetasi.transform);
        }

        // I. Bunga-Bunga Hutan Liar (30 rumpun)
        for (int i = 0; i < 30; i++)
        {
            Vector3 pos = GetRandomMapPos(5f, 45f, safeZone);
            SpawnInst(bunga, pos, Random.Range(0.85f, 1.25f), groupVegetasi.transform);
        }

        // J. Ranting-Ranting Gugur (35 sebaran)
        for (int i = 0; i < 35; i++)
        {
            Vector3 pos = GetRandomMapPos(3f, 46f, safeZone);
            GameObject tw = SpawnInst(ranting, pos, Random.Range(0.8f, 1.3f), groupProps.transform);
            if (tw != null) tw.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        // K. Batu-Batu Kecil (40 batu)
        for (int i = 0; i < 40; i++)
        {
            Vector3 pos = GetRandomMapPos(3f, 47f, safeZone);
            GameObject rk = SpawnInst(batu, pos, Random.Range(0.6f, 1.5f), groupProps.transform);
            if (rk != null) rk.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 360f), Random.Range(-8f, 8f));
        }
    }

    private static Vector3 GetRandomMapPos(float minR, float maxR, Bounds safeZone)
    {
        for (int attempt = 0; attempt < 15; attempt++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(minR, maxR);
            Vector3 pos = new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist);
            if (!safeZone.Contains(pos))
            {
                return pos;
            }
        }
        return new Vector3(minR + 3f, 0f, minR + 3f);
    }

    private static GameObject SpawnInst(GameObject prefab, Vector3 pos, float scale, Transform parent)
    {
        if (prefab == null) return null;
        GameObject go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (go == null) go = Object.Instantiate(prefab);

        Terrain t = Terrain.activeTerrain;
        if (t == null)
        {
            Terrain[] allT = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allT != null && allT.Length > 0) t = allT[0];
        }

        if (t != null)
        {
            float groundY = t.SampleHeight(pos) + t.transform.position.y;
            pos.y = groundY;
        }

        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        go.transform.localScale = Vector3.one * scale;
        go.transform.SetParent(parent, true);

        GameObjectUtility.SetStaticEditorFlags(go, 
            StaticEditorFlags.BatchingStatic | 
            StaticEditorFlags.OccludeeStatic | 
            StaticEditorFlags.OccluderStatic);

        return go;
    }
}
#endif
