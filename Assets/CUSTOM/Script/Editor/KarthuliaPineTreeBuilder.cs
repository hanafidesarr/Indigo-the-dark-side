#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Builder prosedural untuk Pohon Pinus Tinggi & Lebat (Towering Lush Mountain Pines).
/// Menghasilkan pohon pinus pegunungan dengan batang tegak kokoh bertinggi 18m - 24m,
/// tajuk jarum bertingkat 12 layer yang sangat lebat dan rimbun, cabang menjuntai anggun,
/// serta material bertekstur realistis dengan GPU Instancing aktif.
/// </summary>
public static class KarthuliaPineTreeBuilder
{
    private const string MaterialDir = "Assets/CUSTOM/Material";
    private const string MeshDir = "Assets/CUSTOM/Mesh";
    private const string PrefabDir = "Assets/CUSTOM/prefab/Nature";
    private const string KarthuliaTreeDir = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees";

    // DILARANG mengubah treePrototypes secara otomatis saat load (biarkan user mengatur Paint Trees secara manual)
    private static void RemovePinesWhenKarthuliaOpensDisabled()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            if (!UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Karthulia")) return;

            Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Terrain terrain in terrains) RemovePineTreesFromTerrain(terrain);
            RemovePineGroveObjects();
        };
    }

    [MenuItem("Horror Tools/Nature/Hapus Semua Pohon Pinus dari Karhutla", priority = 207)]
    public static void RemovePineTreesMenu()
    {
        RemovePineTreesFromTerrain(FindHutanTerrain());
        RemovePineGroveObjects();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        Debug.Log("[KarthuliaPineTreeBuilder] Semua pohon pinus Karhutla telah dihapus.");
    }

    public static void RemovePinesFromKarthuliaScene()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
            "Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity",
            UnityEditor.SceneManagement.OpenSceneMode.Single);

        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Terrain terrain in terrains) RemovePineTreesFromTerrain(terrain);
        RemovePineGroveObjects();

        var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log("[KarthuliaPineTreeBuilder] Scene Karthulia dibersihkan dari pohon pinus dan disimpan.");
    }

    public static void RemovePineGroveObjects()
    {
        GameObject grove = GameObject.Find("Hutan_Pinus_Tinggi_Karthulia");
        if (grove != null)
            Object.DestroyImmediate(grove);
    }

    public static void RemovePineTreesFromTerrain(Terrain terrain)
    {
        if (terrain == null || terrain.terrainData == null) return;

        TerrainData data = terrain.terrainData;
        var prototypes = new List<TreePrototype>(data.treePrototypes ?? new TreePrototype[0]);
        var removed = new HashSet<int>();

        for (int i = prototypes.Count - 1; i >= 0; i--)
        {
            string name = prototypes[i].prefab != null ? prototypes[i].prefab.name : string.Empty;
            if (name.IndexOf("Pinus", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Pine", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                removed.Add(i);
                prototypes.RemoveAt(i);
            }
        }

        if (removed.Count == 0) return;

        var instances = new List<TreeInstance>(data.treeInstances ?? new TreeInstance[0]);
        instances.RemoveAll(tree => removed.Contains(tree.prototypeIndex));
        for (int i = 0; i < instances.Count; i++)
        {
            TreeInstance tree = instances[i];
            int shift = 0;
            foreach (int removedIndex in removed)
                if (removedIndex < tree.prototypeIndex) shift++;
            tree.prototypeIndex -= shift;
            instances[i] = tree;
        }

        data.treePrototypes = prototypes.ToArray();
        data.treeInstances = instances.ToArray();
        terrain.Flush();
        UnityEditor.EditorUtility.SetDirty(data);
        UnityEditor.EditorUtility.SetDirty(terrain);
    }

    [MenuItem("Horror Tools/Nature/Buat & Tanam Pohon Pinus Tinggi & Lebat", priority = 206)]
    public static void BuildAndPlantPineTreesMenu()
    {
        EnsureDirectories();

        // 1. Bangun Mesh, Material, dan Prefab Pohon Pinus Tinggi & Lebat
        GameObject pinePrefab = BuildOrUpdatePinePrefab();

        // 2. Daftarkan ke Palette Terrain (Tab 'Paint Trees')
        Terrain terrain = FindHutanTerrain();
        if (terrain != null && terrain.terrainData != null && pinePrefab != null)
        {
            RegisterToTerrainPrototypes(terrain, pinePrefab);
        }

        // 3. Tanam formasi pohon pinus tinggi & lebat di sekitar basecamp hutan (belakang tenda & jalan setapak)
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");
        if (envFolder == null) envFolder = new GameObject("--- [7. ENVIRONMENT (EDIT HERE)] ---");

        int plantedCount = PlantPineGroveAroundCamp(terrain, envFolder.transform, pinePrefab);

        EditorUtility.DisplayDialog("Sukses!",
            $"Pohon Pinus Tinggi & Lebat Berhasil Dibuat!\n\n" +
            $"• Tinggi: 18 - 24 meter (Menjulang tinggi & kokoh)\n" +
            $"• Tajuk: 12 Tingkat rimbun padat dengan biku-biku cabang khas pinus gunung\n" +
            $"• Prefab disimpan di:\n" +
            $"  - {PrefabDir}/Pohon_Pinus_Tinggi_Lebat.prefab\n" +
            $"• Palette Terrain: Terdaftar di Tab 'Paint Trees' (Bisa langsung dikuas di Terrain!)\n" +
            $"• Sebanyak {plantedCount} pohon pinus raksasa telah ditanam mengelilingi area tenda & basecamp hutan.",
            "Luar Biasa!");
    }

    public static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM")) AssetDatabase.CreateFolder("Assets", "CUSTOM");
        if (!AssetDatabase.IsValidFolder(MaterialDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Material");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Mesh");
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/prefab")) AssetDatabase.CreateFolder("Assets/CUSTOM", "prefab");
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/CUSTOM/prefab", "Nature");
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/Scenes/Karthulia/Nature"))
        {
            if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/Scenes/Karthulia")) AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes", "Karthulia");
            AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes/Karthulia", "Nature");
        }
        if (!AssetDatabase.IsValidFolder(KarthuliaTreeDir)) AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes/Karthulia/Nature", "Trees");
    }

    public static GameObject BuildOrUpdatePinePrefab()
    {
        EnsureDirectories();

        // 1. Material Batang Kulit Pinus (Furrowed Reddish-Brown Bark)
        Material barkMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_Mahoni.mat");
        if (barkMat == null) barkMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_HighQuality.mat");
        if (barkMat != null)
        {
            barkMat.enableInstancing = true;
            EditorUtility.SetDirty(barkMat);
        }

        // 2. Material Daun Jarum Pinus Lebat (Evergreen Dense Pine Needles)
        Material leavesMat = GetOrCreatePineLeavesMaterial();

        // 3. Bangun Mesh Batang & Tajuk Pinus Tinggi Lebat (Tinggi 21m, Bentang 6m, 12 Tier Tajuk)
        Mesh trunkMesh = GenerateTallPineTrunk("Mesh_Trunk_Pinus_Tinggi_Lebat", 21.0f, 0.52f, 0.08f, 10, 8);
        Mesh canopyMesh = GenerateDensePineCanopy("Mesh_Canopy_Pinus_Tinggi_Lebat", 21.0f, 6.2f, 12);

        // Gabungkan menjadi 1 Mesh komposit 2-submesh (Trunk + Foliage) untuk optimalisasi GPU Instancing
        Mesh combinedMesh = CreateCombinedTreeMesh("Mesh_Pohon_Pinus_Tinggi_Lebat_Combined", trunkMesh, canopyMesh);

        // 4. Buat Prefab
        string prefabPath = $"{PrefabDir}/Pohon_Pinus_Tinggi_Lebat.prefab";
        GameObject tempGO = new GameObject("Pohon_Pinus_Tinggi_Lebat");

        MeshFilter mf = tempGO.AddComponent<MeshFilter>();
        mf.sharedMesh = combinedMesh;

        MeshRenderer mr = tempGO.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new Material[] { barkMat, leavesMat };
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;

        // Capsule Collider pada batang pokok
        CapsuleCollider col = tempGO.AddComponent<CapsuleCollider>();
        col.radius = 0.55f;
        col.height = 21.0f;
        col.center = new Vector3(0f, 10.5f, 0f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempGO, prefabPath);
        // Copy ke KarthuliaTreeDir juga agar sinkron dengan nature builder
        PrefabUtility.SaveAsPrefabAsset(tempGO, $"{KarthuliaTreeDir}/Pohon_Pinus_Tinggi_Lebat.prefab");

        Object.DestroyImmediate(tempGO);
        AssetDatabase.SaveAssets();

        Debug.Log($"[KarthuliaPineTreeBuilder] Prefab Pohon Pinus Tinggi & Lebat berhasil dibuat di: {prefabPath}");
        return prefab;
    }

    /// <summary>
    /// Menghasilkan mesh batang pohon pinus menjulang tinggi dengan diameter meruncing alami dan lekukan organik.
    /// </summary>
    public static Mesh GenerateTallPineTrunk(string meshName, float height, float baseRadius, float topRadius, int heightSegments, int radialSegments)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = meshName };
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int yIdx = 0; yIdx <= heightSegments; yIdx++)
        {
            float t = (float)yIdx / heightSegments;
            float y = t * height;

            // Diameter mengecil dari pangkal ke pucuk
            float currentR = Mathf.Lerp(baseRadius, topRadius, Mathf.Pow(t, 0.85f));

            // Sedikit lekukan alami di bagian tengah batang
            float bendX = Mathf.Sin(t * Mathf.PI * 1.2f) * 0.15f;
            float bendZ = Mathf.Cos(t * Mathf.PI * 0.8f) * 0.12f;

            for (int rIdx = 0; rIdx <= radialSegments; rIdx++)
            {
                float angle = (float)rIdx / radialSegments * Mathf.PI * 2f;
                float nx = Mathf.Cos(angle);
                float nz = Mathf.Sin(angle);

                verts.Add(new Vector3(bendX + nx * currentR, y, bendZ + nz * currentR));
                norms.Add(new Vector3(nx, 0.05f, nz).normalized);
                uvs.Add(new Vector2((float)rIdx / radialSegments, t * 7f));
            }
        }

        int stride = radialSegments + 1;
        for (int yIdx = 0; yIdx < heightSegments; yIdx++)
        {
            for (int rIdx = 0; rIdx < radialSegments; rIdx++)
            {
                int b0 = yIdx * stride + rIdx;
                int b1 = b0 + 1;
                int t0 = (yIdx + 1) * stride + rIdx;
                int t1 = t0 + 1;

                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
            }
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    /// <summary>
    /// Menghasilkan tajuk jarum pinus bertingkat 12 layer yang sangat lebat dan rimbun,
    /// menutupi batang pohon dengan cabang menjuntai keluar membentuk kerucut anggun khas pinus gunung.
    /// </summary>
    public static Mesh GenerateDensePineCanopy(string meshName, float treeHeight, float maxSpread, int tiers)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = meshName };
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        Vector3 canopyCenter = new Vector3(0f, treeHeight * 0.58f, 0f);

        // 12 Tier tajuk dari ketinggian 5.4m hingga 20.5m (aman di atas kepala pemain, bebas blocking kamera)
        float minY = treeHeight * 0.26f; // ~5.46m di atas tanah
        float maxY = treeHeight * 0.96f; // ~20.2m

        for (int t = 0; t < tiers; t++)
        {
            float factor = (float)t / (tiers - 1); // 0.0 (bawah) -> 1.0 (atas)
            float y = Mathf.Lerp(minY, maxY, factor);

            // Radius tajuk kerucut: lebar di bawah (~3.1m radius / 6.2m bentang), meruncing ke atas
            float radius = (1.0f - factor * 0.82f) * (maxSpread * 0.5f);
            float cardScaleW = Mathf.Lerp(3.2f, 1.4f, factor);
            float cardScaleH = Mathf.Lerp(2.6f, 1.6f, factor);

            // 1. Kluster silang di pusat batang (Mencegah tembus pandang)
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), canopyCenter, radius * 1.6f, cardScaleH, t * 35f);

            // 2. Cabang menjuntai keluar khas pinus gunung
            int boughCount = Mathf.Clamp(8 - (int)(factor * 3), 5, 8);
            for (int b = 0; b < boughCount; b++)
            {
                float angle = (float)b / boughCount * Mathf.PI * 2f + t * 0.65f;
                Vector3 bDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 bPos = bDir * radius + new Vector3(0f, y, 0f);

                // Kemiringan cabang menjuntai ke bawah (droop angle 20 - 32 derajat)
                float droop = Mathf.Lerp(28f, 18f, factor);
                AddBoughQuad(verts, norms, uvs, tris, bPos, canopyCenter, cardScaleW, cardScaleH, angle * Mathf.Rad2Deg, droop);
            }

            // 3. Sub-tier lapis kedua (Mengisi celah antar cabang agar super lebat)
            if (t < tiers - 1)
            {
                int subCount = boughCount;
                float subRadius = radius * 0.65f;
                float subY = y + (maxY - minY) / (tiers - 1) * 0.45f;
                for (int s = 0; s < subCount; s++)
                {
                    float sAngle = ((float)s + 0.5f) / subCount * Mathf.PI * 2f + t * 0.65f;
                    Vector3 sDir = new Vector3(Mathf.Cos(sAngle), 0f, Mathf.Sin(sAngle));
                    Vector3 sPos = sDir * subRadius + new Vector3(0f, subY, 0f);
                    AddBoughQuad(verts, norms, uvs, tris, sPos, canopyCenter, cardScaleW * 0.85f, cardScaleH * 0.85f, sAngle * Mathf.Rad2Deg, 22f);
                }
            }
        }

        // Puncak Kerucut Spire (Pucuk Tajam Pinus)
        Vector3 spireTop = new Vector3(0f, treeHeight * 0.98f, 0f);
        AddCanopyCrossQuad(verts, norms, uvs, tris, spireTop, canopyCenter, 1.4f, 2.2f, 45f);

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void AddCanopyCrossQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 center, Vector3 origin, float width, float height, float rotY)
    {
        AddOrientedQuad(verts, norms, uvs, tris, center, origin, width, height, Quaternion.Euler(0f, rotY, 0f));
        AddOrientedQuad(verts, norms, uvs, tris, center, origin, width, height, Quaternion.Euler(0f, rotY + 90f, 0f));
    }

    private static void AddBoughQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 pos, Vector3 origin, float width, float height, float rotY, float droopAngle)
    {
        // Quad menghadap keluar dari batang dengan kemiringan droop ke bawah
        Quaternion rot = Quaternion.Euler(droopAngle, rotY, 0f);
        AddOrientedQuad(verts, norms, uvs, tris, pos, origin, width, height, rot);
    }

    private static void AddOrientedQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 center, Vector3 origin, float w, float h, Quaternion rot)
    {
        int start = verts.Count;
        float hw = w * 0.5f;
        float hh = h * 0.5f;

        Vector3 p0 = center + rot * new Vector3(-hw, -hh, 0f);
        Vector3 p1 = center + rot * new Vector3(hw, -hh, 0f);
        Vector3 p2 = center + rot * new Vector3(-hw, hh, 0f);
        Vector3 p3 = center + rot * new Vector3(hw, hh, 0f);

        verts.Add(p0);
        verts.Add(p1);
        verts.Add(p2);
        verts.Add(p3);

        // Normal bola sferis mengarah keluar dari pusat pohon untuk shading volume lebat
        norms.Add((p0 - origin).normalized);
        norms.Add((p1 - origin).normalized);
        norms.Add((p2 - origin).normalized);
        norms.Add((p3 - origin).normalized);

        uvs.Add(new Vector2(0f, 0f));
        uvs.Add(new Vector2(1f, 0f));
        uvs.Add(new Vector2(0f, 1f));
        uvs.Add(new Vector2(1f, 1f));

        // Muka depan
        tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
        tris.Add(start + 1); tris.Add(start + 2); tris.Add(start + 3);

        // Muka belakang (Double-sided)
        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        tris.Add(start + 1); tris.Add(start + 3); tris.Add(start + 2);
    }

    private static Mesh CreateCombinedTreeMesh(string meshName, Mesh trunkMesh, Mesh canopyMesh)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null)
        {
            m = new Mesh { name = meshName };
            AssetDatabase.CreateAsset(m, path);
        }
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

        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.subMeshCount = 2;
        m.SetTriangles(trunkTris, 0);
        m.SetTriangles(canopyTris, 1);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material GetOrCreatePineLeavesMaterial()
    {
        string path = $"{MaterialDir}/M_Leaves_Pinus_Lebat.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader standardShader = Shader.Find("Standard") ?? Shader.Find("Mobile/Diffuse");
            mat = new Material(standardShader);
            mat.name = "M_Leaves_Pinus_Lebat";

            // Setup Cutout Mode untuk daun jarum pinus
            mat.SetFloat("_Mode", 1);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 2450;
            mat.SetFloat("_Cutoff", 0.38f);

            // Warna hijau jarum pinus pegunungan yang rimbun pekat
            mat.SetColor("_Color", new Color(0.18f, 0.38f, 0.16f, 1f));
            mat.SetFloat("_Glossiness", 0.15f);
            mat.SetFloat("_Metallic", 0.0f);

            // Hubungkan tekstur daun lebat
            Texture2D leafTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/TREE/birch-trees/textures/leaves.tga.png");
            if (leafTex != null) mat.mainTexture = leafTex;

            Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/TREE/birch-trees/textures/leaves_Normal.png");
            if (normalTex != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normalTex);
                mat.SetFloat("_BumpScale", 1.0f);
            }

            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
        else
        {
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    public static void RegisterToTerrainPrototypes(Terrain terrain, GameObject pinePrefab)
    {
        if (terrain == null || terrain.terrainData == null || pinePrefab == null) return;

        TerrainData td = terrain.terrainData;
        List<TreePrototype> list = new List<TreePrototype>(td.treePrototypes ?? new TreePrototype[0]);

        // Cek apakah sudah terdaftar
        bool exists = false;
        foreach (var proto in list)
        {
            if (proto.prefab == pinePrefab || (proto.prefab != null && proto.prefab.name.Contains("Pinus_Tinggi_Lebat")))
            {
                exists = true;
                break;
            }
        }

        if (!exists)
        {
            TreePrototype newProto = new TreePrototype();
            newProto.prefab = pinePrefab;
            newProto.bendFactor = 0.12f;
            list.Add(newProto);

            td.treePrototypes = list.ToArray();
            td.RefreshPrototypes();
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            Debug.Log("[KarthuliaPineTreeBuilder] Pohon_Pinus_Tinggi_Lebat berhasil didaftarkan ke Palette 'Paint Trees' Terrain!");
        }
    }

    public static Terrain FindHutanTerrain()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in terrains)
        {
            if (t.name.Contains("Hutan")) return t;
        }
        foreach (var t in terrains)
        {
            if (!t.name.Contains("Desa")) return t;
        }
        return Terrain.activeTerrain;
    }

    public static Terrain GetTerrainForPosition(Vector3 pos)
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in terrains)
        {
            if (t == null || t.terrainData == null) continue;
            Vector3 tPos = t.transform.position;
            Vector3 tSize = t.terrainData.size;
            if (pos.x >= tPos.x && pos.x <= tPos.x + tSize.x &&
                pos.z >= tPos.z && pos.z <= tPos.z + tSize.z)
            {
                return t;
            }
        }
        return FindHutanTerrain();
    }

    /// <summary>
    /// Menanam formasi pohon pinus raksasa di sekeliling basecamp (belakang tenda, tebing bukit, dan perbatasan hutan).
    /// Koordinat penanaman memiliki jarak aman (clearance >= 15 meter) dari player dan tenda agar kamera tidak terhalang.
    /// </summary>
    public static int PlantPineGroveAroundCamp(Terrain terrain, Transform parent, GameObject pinePrefab)
    {
        if (pinePrefab == null) return 0;

        GameObject groveRoot = GameObject.Find("Hutan_Pinus_Tinggi_Karthulia");
        if (groveRoot == null)
        {
            groveRoot = new GameObject("Hutan_Pinus_Tinggi_Karthulia");
        }
        if (parent != null) groveRoot.transform.SetParent(parent, true);

        // Hapus pohon pinus lama di folder ini agar bersih saat update
        while (groveRoot.transform.childCount > 0)
        {
            Object.DestroyImmediate(groveRoot.transform.GetChild(0).gameObject);
        }

        // Koordinat penanaman pohon pinus raksasa yang lapang & megah
        // Player berada di (x: 100, z: 40), Tenda berada di (x: 100, z: 36.2)
        // Pohon ditempatkan di sekeliling pembatas luar (perimeter) dengan jarak bebas minimal 15-25m
        Vector3[] pineLocations = new Vector3[]
        {
            // Baris belakang tenda & pembatas selatan (Z: 14 - 22m, jarak 16-24m dari tenda)
            new Vector3(90f, 0f, 20f),
            new Vector3(100f, 0f, 18f),   // Jarak aman 18m di belakang tenda
            new Vector3(110f, 0f, 20f),
            new Vector3(80f, 0f, 15f),
            new Vector3(120f, 0f, 15f),
            new Vector3(96f, 0f, 12f),
            new Vector3(104f, 0f, 12f),

            // Sisi Barat Basecamp (Membingkai kiri shelter & api unggun, jarak 24-30m dari player)
            new Vector3(76f, 0f, 34f),
            new Vector3(72f, 0f, 46f),
            new Vector3(70f, 0f, 58f),
            new Vector3(74f, 0f, 70f),

            // Sisi Timur Basecamp (Membingkai kanan shelter & api unggun, jarak 24-30m dari player)
            new Vector3(124f, 0f, 34f),
            new Vector3(128f, 0f, 46f),
            new Vector3(130f, 0f, 58f),
            new Vector3(126f, 0f, 70f),

            // Lereng Bukit & Tepian Atas Tebing (Z: 76 - 82m, tetap di atas dataran)
            new Vector3(80f, 0f, 78f),
            new Vector3(120f, 0f, 78f),
            new Vector3(76f, 0f, 82f),
            new Vector3(124f, 0f, 82f)
        };

        int planted = 0;
        for (int i = 0; i < pineLocations.Length; i++)
        {
            Vector3 pos = pineLocations[i];
            Terrain targetT = GetTerrainForPosition(pos);
            float groundY = targetT != null ? targetT.SampleHeight(pos) + targetT.transform.position.y : 18.2f;
            if (groundY < 5f) groundY = 18.2f; // Fail-safe agar pohon tidak tenggelam ke Y=0
            pos.y = groundY;

            GameObject pine = (GameObject)PrefabUtility.InstantiatePrefab(pinePrefab, groveRoot.transform);
            if (pine == null) pine = Object.Instantiate(pinePrefab, groveRoot.transform);

            pine.name = $"Pinus_Tinggi_Lebat_{i + 1}";
            pine.transform.position = pos;

            // Variasi skala acak (tinggi 19m hingga 25m) dan rotasi alami
            float scaleVar = Random.Range(0.92f, 1.20f);
            pine.transform.localScale = new Vector3(scaleVar, scaleVar * Random.Range(0.95f, 1.15f), scaleVar);
            pine.transform.rotation = Quaternion.Euler(Random.Range(-2.5f, 2.5f), Random.Range(0f, 360f), Random.Range(-2.5f, 2.5f));

            planted++;
        }

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorUtility.SetDirty(groveRoot);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        }

        return planted;
    }

    // Dinonaktifkan dari [InitializeOnLoadMethod] agar tidak memodifikasi scene saat build AssetBundle Browser
    private static void AutoFixGreenScreenAndPinesDisabled()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
                return;

            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(sceneName) || !sceneName.Contains("Karthulia"))
                return;

            FixGreenScreenAndPositioning(false);
        };
    }

    [MenuItem("Horror Tools/Nature/Perbaiki Posisi Pohon Pinus (Hilangkan Layar Hijau)", priority = 208)]
    public static void FixGreenScreenMenu()
    {
        int fixedCount = FixGreenScreenAndPositioning(true);
        EditorUtility.DisplayDialog("Sukses!",
            $"Perbaikan Layar Hijau & Pohon Pinus Selesai!\n\n" +
            $"• Sebanyak {fixedCount} pohon pinus telah dinaikkan dan disesuaikan ketinggiannya menempel sempurna di atas Terrain Hutan.\n" +
            $"• Jarak bebas di sekitar Player dan Tenda kini telah lapang (bebas halangan kamera).\n" +
            $"• Warna kabut, kamera, dan visualisasi telah diverifikasi normal.",
            "Mantap!");
    }

    public static int FixGreenScreenAndPositioning(bool showLogs = false)
    {
        int count = 0;

        // 1. Perbaiki Pohon Pinus yang mungkin tenggelam di Y=0 atau berada terlalu dekat dengan Player
        GameObject groveRoot = GameObject.Find("Hutan_Pinus_Tinggi_Karthulia");
        if (groveRoot != null)
        {
            Vector3 playerPos = new Vector3(100f, 18.2f, 40f);
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc != null) playerPos = pc.transform.position;

            for (int i = 0; i < groveRoot.transform.childCount; i++)
            {
                Transform child = groveRoot.transform.GetChild(i);
                Vector3 curPos = child.position;
                Terrain t = GetTerrainForPosition(curPos);
                float correctGroundY = t != null ? t.SampleHeight(curPos) + t.transform.position.y : 18.2f;
                if (correctGroundY < 5f) correctGroundY = 18.2f;

                // Jika pohon berada di bawah tanah (misal Y < 10) atau Y tidak pas
                if (Mathf.Abs(curPos.y - correctGroundY) > 0.5f)
                {
                    curPos.y = correctGroundY;
                    child.position = curPos;
                    count++;
                }

                // Jika ada pohon pinus yang terlalu dekat dengan posisi player (< 12 meter)
                float distToPlayer = Vector2.Distance(new Vector2(curPos.x, curPos.z), new Vector2(playerPos.x, playerPos.z));
                if (distToPlayer < 14f)
                {
                    Vector2 dirFromPlayer = (new Vector2(curPos.x, curPos.z) - new Vector2(playerPos.x, playerPos.z)).normalized;
                    if (dirFromPlayer.sqrMagnitude < 0.01f) dirFromPlayer = Vector2.down;
                    Vector2 newXZ = new Vector2(playerPos.x, playerPos.z) + dirFromPlayer * 18f;
                    curPos.x = newXZ.x;
                    curPos.z = newXZ.y;
                    curPos.y = t != null ? t.SampleHeight(curPos) + t.transform.position.y : 18.2f;
                    child.position = curPos;
                    count++;
                }
            }

            if (count > 0)
            {
                EditorUtility.SetDirty(groveRoot);
            }
        }

        // 2. Pastikan Fog Color tidak berwarna hijau
        if (RenderSettings.fog && RenderSettings.fogColor.g > 0.35f && RenderSettings.fogColor.g > RenderSettings.fogColor.r * 1.4f)
        {
            RenderSettings.fogColor = new Color(0.052f, 0.062f, 0.082f, 1f);
        }

        // 3. Pastikan Kamera tidak menggunakan solid color hijau
        Camera mainCam = Camera.main;
        if (mainCam == null) mainCam = Object.FindFirstObjectByType<Camera>();
        if (mainCam != null)
        {
            if (mainCam.clearFlags == CameraClearFlags.SolidColor && mainCam.backgroundColor.g > 0.35f && mainCam.backgroundColor.g > mainCam.backgroundColor.r * 1.4f)
            {
                mainCam.clearFlags = CameraClearFlags.Skybox;
                EditorUtility.SetDirty(mainCam);
            }
        }

        // 4. Matikan NavMesh overlay jika aktif
#pragma warning disable CS0618
        if (UnityEditor.AI.NavMeshVisualizationSettings.showNavigation != 0)
        {
            UnityEditor.AI.NavMeshVisualizationSettings.showNavigation = 0;
            SceneView.RepaintAll();
        }
#pragma warning restore CS0618

        if (showLogs)
        {
            Debug.Log($"[KarthuliaPineTreeBuilder] FixGreenScreenAndPositioning selesai. Objek diperbaiki: {count}");
        }

        return count;
    }
}
#endif
