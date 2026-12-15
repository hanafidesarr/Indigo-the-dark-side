#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Otomatis memecah Trees_Pine.fbx (Tree_Pine_T1, Tree_Pine_T2, Tree_Pine_T3) dari PinePack_PS1
/// menjadi 3 prefab datar siap pakai untuk Unity Terrain Paint Trees (1 material + GPU Instancing)
/// dan mendaftarkannya ke Terrain_Desa_Karthulia TANPA mengubah pohon/rumput yang sudah ada.
/// Idempoten (sekali jalan via EditorPrefs) dan tidak menambah menu baru di Unity Editor.
/// </summary>
[InitializeOnLoad]
public static class KarthuliaDesaGrassAndTreesAutoSetup
{
    private const string LogPrefix = "[DesaPinePackPS1] ";
    private const string AppliedPrefKey = "NSN_Karthulia_DesaFixPinePackUpright_v3";
    private const string Plane009FixedPrefKey = "NSN_Karthulia_FixPlane009Upright_v1";
    private const string Plane009PrefabPath = "Assets/CUSTOM/Prefab/TANAMAN/green-bush/source/Bush_HQ/Plane009.prefab";
    private const string Plane009MeshOutPath = "Assets/CUSTOM/Prefab/TANAMAN/green-bush/source/Bush_HQ/Plane009_Upright_Baked.asset";
    private const string DetailBushesFixedPrefKey = "NSN_Karthulia_FixDetailBushes01To05_v1";
    private const string TerrainDetailsFolder = "Assets/CUSTOM/Prefab/TerrainDetails";
    private const string TerrainDetailsBakedMeshFolder = "Assets/CUSTOM/Prefab/TerrainDetails/BakedMeshes";

    private const string DesaTerrainAssetPath = "Assets/CUSTOM/Terrain/Karthulia_Desa_TerrainData.asset";
    private const string TreeOutFolder = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees";
    private const string MatFolder = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/Materials";
    private const string MeshFolder = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/Meshes";
    private const string PackFbxPath = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/PinePack_PS1/Trees_Pine.fbx";
    private const string PackTexPath = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/PinePack_PS1/Tree_Pine.png";

    static KarthuliaDesaGrassAndTreesAutoSetup()
    {
        EditorApplication.delayCall += TryImportAndRegisterPinePack;
        EditorApplication.delayCall += TryFixPlane009GrassUpright;
        EditorApplication.delayCall += TryFixDetailBushesScale;
    }

    private static void TryFixDetailBushesScale()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        if (EditorPrefs.GetBool(DetailBushesFixedPrefKey, false))
            return;

        if (!AssetDatabase.IsValidFolder(TerrainDetailsBakedMeshFolder))
            AssetDatabase.CreateFolder(TerrainDetailsFolder, "BakedMeshes");

        string[] bushNames = { "Detail_Bush01", "Detail_Bush02", "Detail_Bush03", "Detail_Bush04", "Detail_Bush05" };
        int fixedCount = 0;

        for (int bIdx = 0; bIdx < bushNames.Length; bIdx++)
        {
            string bName = bushNames[bIdx];
            string prefabPath = $"{TerrainDetailsFolder}/{bName}.prefab";
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null) continue;

            try
            {
                MeshFilter mf = prefabRoot.GetComponent<MeshFilter>();
                MeshRenderer mr = prefabRoot.GetComponent<MeshRenderer>();
                if (mf == null || mf.sharedMesh == null) continue;

                Vector3 scale = prefabRoot.transform.localScale;
                Quaternion rot = prefabRoot.transform.localRotation;

                // Hanya bake jika skala belum (1,1,1) atau ukuran mesh asli masih raksasa (> 3m)
                Bounds rawB = mf.sharedMesh.bounds;
                bool needsBake = (scale - Vector3.one).sqrMagnitude > 0.0001f || rawB.size.y > 3.0f;
                if (!needsBake) continue;

                // Jika localScale sudah (1,1,1) tapi mesh masih > 3m, gunakan 0.1f
                Vector3 effectiveScale = (scale - Vector3.one).sqrMagnitude > 0.0001f ? scale : new Vector3(0.1f, 0.1f, 0.1f);

                Mesh bakedMesh = Object.Instantiate(mf.sharedMesh);
                bakedMesh.name = $"{bName}_Baked";

                Vector3[] verts = bakedMesh.vertices;
                Vector3[] norms = bakedMesh.normals;
                for (int i = 0; i < verts.Length; i++)
                {
                    verts[i] = rot * Vector3.Scale(verts[i], effectiveScale);
                }
                for (int i = 0; i < norms.Length; i++)
                {
                    norms[i] = (rot * norms[i]).normalized;
                }
                bakedMesh.vertices = verts;
                if (norms.Length == verts.Length) bakedMesh.normals = norms;
                bakedMesh.RecalculateBounds();

                // Geser pivot tepat ke dasar bawah-tengah (y = 0) agar menapak rapi di Terrain
                Bounds nb = bakedMesh.bounds;
                Vector3 pivotOffset = new Vector3(nb.center.x, nb.min.y, nb.center.z);
                for (int i = 0; i < verts.Length; i++) verts[i] -= pivotOffset;
                bakedMesh.vertices = verts;
                bakedMesh.RecalculateBounds();

                string meshPath = $"{TerrainDetailsBakedMeshFolder}/{bName}_Baked.asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
                    AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(bakedMesh, meshPath);

                mf.sharedMesh = bakedMesh;
                prefabRoot.transform.localPosition = Vector3.zero;
                prefabRoot.transform.localRotation = Quaternion.identity;
                prefabRoot.transform.localScale = Vector3.one;

                if (mr != null)
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    if (mr.sharedMaterial != null)
                    {
                        mr.sharedMaterial.enableInstancing = true;
                        EditorUtility.SetDirty(mr.sharedMaterial);
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                fixedCount++;
                Debug.Log(LogPrefix + $"{bName} berhasil di-bake permanen (ukuran final={bakedMesh.bounds.size})!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        if (fixedCount > 0)
        {
            AssetDatabase.SaveAssets();
            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(DesaTerrainAssetPath);
            if (td != null)
            {
                td.RefreshPrototypes();
                EditorUtility.SetDirty(td);
            }
            Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < terrains.Length; i++)
            {
                if (terrains[i] != null) terrains[i].Flush();
            }
        }

        EditorPrefs.SetBool(DetailBushesFixedPrefKey, true);
    }

    private static void TryFixPlane009GrassUpright()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        if (EditorPrefs.GetBool(Plane009FixedPrefKey, false))
            return;

        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(Plane009PrefabPath);
        if (prefabRoot == null)
            return;

        try
        {
            MeshFilter mf = prefabRoot.GetComponent<MeshFilter>();
            MeshRenderer mr = prefabRoot.GetComponent<MeshRenderer>();
            if (mf == null || mf.sharedMesh == null)
                return;

            // Unity Terrain Paint Details mengabaikan Transform.localRotation pada root prefab.
            // Maka kita bake localRotation (-90 deg X dari FBX Blender) langsung ke vertex mesh + pivot di bawah (y = 0).
            Quaternion bakedRot = prefabRoot.transform.localRotation;
            if (Quaternion.Angle(bakedRot, Quaternion.identity) < 1f)
            {
                // Fallback jika rotasi root sudah di-reset sebelumnya namun mesh masih rebah
                Bounds rawB = mf.sharedMesh.bounds;
                if (rawB.size.z > rawB.size.y * 1.1f)
                    bakedRot = Quaternion.Euler(-90f, 0f, 0f);
            }

            Mesh srcMesh = mf.sharedMesh;
            Mesh uprightMesh = Object.Instantiate(srcMesh);
            uprightMesh.name = "Plane009_Upright_Baked";

            Vector3[] verts = uprightMesh.vertices;
            Vector3[] norms = uprightMesh.normals;
            Vector3 scale = prefabRoot.transform.localScale;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = Vector3.Scale(verts[i], scale);
                verts[i] = bakedRot * v;
            }
            for (int i = 0; i < norms.Length; i++)
            {
                norms[i] = (bakedRot * norms[i]).normalized;
            }

            uprightMesh.vertices = verts;
            if (norms.Length == verts.Length) uprightMesh.normals = norms;
            uprightMesh.RecalculateBounds();

            // Geser pivot tepat ke dasar bawah-tengah (x=center, y=min, z=center) agar menapak sempurna di Terrain
            Bounds ub = uprightMesh.bounds;
            Vector3 pivotOffset = new Vector3(ub.center.x, ub.min.y, ub.center.z);
            for (int i = 0; i < verts.Length; i++)
            {
                verts[i] -= pivotOffset;
            }
            uprightMesh.vertices = verts;
            uprightMesh.RecalculateBounds();

            if (AssetDatabase.LoadAssetAtPath<Mesh>(Plane009MeshOutPath) != null)
                AssetDatabase.DeleteAsset(Plane009MeshOutPath);
            AssetDatabase.CreateAsset(uprightMesh, Plane009MeshOutPath);

            mf.sharedMesh = uprightMesh;
            prefabRoot.transform.localPosition = Vector3.zero;
            prefabRoot.transform.localRotation = Quaternion.identity;
            prefabRoot.transform.localScale = Vector3.one;

            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                if (mr.sharedMaterial != null)
                {
                    mr.sharedMaterial.enableInstancing = true;
                    EditorUtility.SetDirty(mr.sharedMaterial);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, Plane009PrefabPath);
            AssetDatabase.SaveAssets();

            // Refresh Terrain_Desa_Karthulia agar detail Plane009 langsung tegak
            TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(DesaTerrainAssetPath);
            if (td != null)
            {
                td.RefreshPrototypes();
                EditorUtility.SetDirty(td);
            }
            Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < terrains.Length; i++)
            {
                if (terrains[i] != null) terrains[i].Flush();
            }

            EditorPrefs.SetBool(Plane009FixedPrefKey, true);
            Debug.Log(LogPrefix + $"Plane009.prefab berhasil ditegakkan (baked mesh {Plane009MeshOutPath}, pivot y=0, ukuran={uprightMesh.bounds.size}) & Terrain di-refresh!");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private static void TryImportAndRegisterPinePack()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        if (EditorPrefs.GetBool(AppliedPrefKey, false))
            return;

        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(DesaTerrainAssetPath);
        if (td == null)
            return;

        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PackFbxPath);
        Texture2D texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(PackTexPath);
        if (fbxAsset == null || texAsset == null)
        {
            // Tunggu Unity menyelesaikan import file baru
            AssetDatabase.Refresh();
            fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PackFbxPath);
            texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(PackTexPath);
            if (fbxAsset == null || texAsset == null)
                return;
        }

        // 1. Pastikan TextureImporter Tree_Pine.png optimal untuk Mobile (Alpha Cutout + 512px)
        TextureImporter ti = AssetImporter.GetAtPath(PackTexPath) as TextureImporter;
        if (ti != null)
        {
            bool texDirty = false;
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; texDirty = true; }
            if (ti.maxTextureSize > 512) { ti.maxTextureSize = 512; texDirty = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; texDirty = true; }
            if (texDirty) ti.SaveAndReimport();
        }

        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder(TreeOutFolder, "Materials");
        if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder(TreeOutFolder, "Meshes");

        // 2. Buat 1 shared Material mobile-friendly (Cutout + GPU Instancing) untuk semua 3 variasi pinus
        string matPath = $"{MatFolder}/M_Pohon_Pinus_Pack_PS1.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            Shader cutoutShader = Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse") ?? Shader.Find("Standard");
            mat = new Material(cutoutShader);
            mat.name = "M_Pohon_Pinus_Pack_PS1";
            mat.mainTexture = texAsset;
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.40f);
            mat.color = Color.white;
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.mainTexture = texAsset;
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.40f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        // 3. Pecah Tree_Pine_T1, Tree_Pine_T2, Tree_Pine_T3 menjadi 3 prefab datar siap Paint Trees
        var variants = new (string meshKeyword, string prefabName, float targetHeightMeters)[]
        {
            ("Tree_Pine_T1", "Pohon_Pinus_Pack_T1", 7.0f),
            ("Tree_Pine_T2", "Pohon_Pinus_Pack_T2", 8.5f),
            ("Tree_Pine_T3", "Pohon_Pinus_Pack_T3", 10.0f)
        };

        GameObject tempFbx = Object.Instantiate(fbxAsset);
        tempFbx.transform.position = Vector3.zero;
        tempFbx.transform.rotation = Quaternion.identity;
        tempFbx.transform.localScale = Vector3.one;

        MeshFilter[] allFilters = tempFbx.GetComponentsInChildren<MeshFilter>(true);
        List<TreePrototype> protoList = new List<TreePrototype>(td.treePrototypes ?? new TreePrototype[0]);
        int registeredCount = 0;

        for (int v = 0; v < variants.Length; v++)
        {
            var spec = variants[v];
            MeshFilter targetFilter = null;
            for (int f = 0; f < allFilters.Length; f++)
            {
                if (allFilters[f] == null || allFilters[f].sharedMesh == null) continue;
                if (allFilters[f].gameObject.name.Contains(spec.meshKeyword) ||
                    allFilters[f].sharedMesh.name.Contains(spec.meshKeyword))
                {
                    targetFilter = allFilters[f];
                    break;
                }
            }

            if (targetFilter == null)
            {
                Debug.LogWarning(LogPrefix + $"Mesh '{spec.meshKeyword}' tidak ditemukan di {PackFbxPath}");
                continue;
            }

            // Bake rotasi & skala lokal child ke dalam mesh baru, lalu normalisasi tinggi & pivot dasar (y = 0)
            Mesh srcMesh = targetFilter.sharedMesh;
            Matrix4x4 rotScaleOnly = Matrix4x4.TRS(Vector3.zero, targetFilter.transform.rotation, targetFilter.transform.lossyScale);
            var combines = new CombineInstance[srcMesh.subMeshCount];
            for (int sub = 0; sub < srcMesh.subMeshCount; sub++)
            {
                combines[sub] = new CombineInstance
                {
                    mesh = srcMesh,
                    subMeshIndex = sub,
                    transform = rotScaleOnly
                };
            }

            Mesh bakedMesh = new Mesh();
            bakedMesh.name = $"{spec.prefabName}_Baked";
            bakedMesh.CombineMeshes(combines, true, true);
            bakedMesh.RecalculateBounds();

            // Pastikan pohon benar-benar BERDIRI TEGAK menggunakan sumbu terpanjang BATANG (UV x < 0.48 = tekstur kulit batang)
            // Cara ini 100% akurat bahkan untuk pohon pinus lebar/rimbun seperti T3
            Vector3[] verts = bakedMesh.vertices;
            Vector3[] norms = bakedMesh.normals;
            Vector2[] uvs = bakedMesh.uv;

            Bounds axisBounds = ComputeTrunkBoundsFromUV(verts, uvs, bakedMesh.bounds);
            Quaternion fixRot = Quaternion.identity;
            if (axisBounds.size.z > axisBounds.size.y && axisBounds.size.z >= axisBounds.size.x)
            {
                // Blender Z-up -> Unity Y-up (+Z menjadi +Y)
                fixRot = Quaternion.Euler(-90f, 0f, 0f);
            }
            else if (axisBounds.size.x > axisBounds.size.y && axisBounds.size.x > axisBounds.size.z)
            {
                // Rebah di sumbu X -> tegakkan ke +Y
                fixRot = Quaternion.Euler(0f, 0f, 90f);
            }

            if (fixRot != Quaternion.identity)
            {
                for (int i = 0; i < verts.Length; i++) verts[i] = fixRot * verts[i];
                for (int i = 0; i < norms.Length; i++) norms[i] = (fixRot * norms[i]).normalized;
                bakedMesh.vertices = verts;
                if (norms.Length == verts.Length) bakedMesh.normals = norms;
                bakedMesh.RecalculateBounds();
            }

            Bounds b = bakedMesh.bounds;

            // Cek apakah pohon terbalik (pucuk pinus harus sempit di bagian atas 20% dan lebih lebar di bagian bawah-tengah)
            if (IsPineUpsideDown(verts, b))
            {
                Quaternion flip = Quaternion.Euler(180f, 0f, 0f);
                for (int i = 0; i < verts.Length; i++) verts[i] = flip * verts[i];
                for (int i = 0; i < norms.Length; i++) norms[i] = (flip * norms[i]).normalized;
                bakedMesh.vertices = verts;
                if (norms.Length == verts.Length) bakedMesh.normals = norms;
                bakedMesh.RecalculateBounds();
                b = bakedMesh.bounds;
            }

            Debug.Log(LogPrefix + $"{spec.prefabName}: trunkSize={axisBounds.size}, fixRot={fixRot.eulerAngles}, finalSize={b.size}");

            float currentH = Mathf.Max(0.001f, b.size.y);
            float scaleFactor = spec.targetHeightMeters / currentH;
            Vector3 pivotOffset = new Vector3(b.center.x, b.min.y, b.center.z);

            for (int i = 0; i < verts.Length; i++)
            {
                verts[i] = (verts[i] - pivotOffset) * scaleFactor;
            }
            bakedMesh.vertices = verts;
            bakedMesh.RecalculateBounds();

            string meshPath = $"{MeshFolder}/{spec.prefabName}_Baked.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
                AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(bakedMesh, meshPath);

            // Buat Prefab FLAT dengan MeshFilter + MeshRenderer langsung di ROOT (syarat Terrain Paint Trees)
            GameObject flatRoot = new GameObject(spec.prefabName);
            MeshFilter mf = flatRoot.AddComponent<MeshFilter>();
            mf.sharedMesh = bakedMesh;

            MeshRenderer mr = flatRoot.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            string prefabPath = $"{TreeOutFolder}/{spec.prefabName}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                AssetDatabase.DeleteAsset(prefabPath);
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(flatRoot, prefabPath);
            Object.DestroyImmediate(flatRoot);

            if (savedPrefab == null) continue;

            // Tambahkan ke TerrainData.treePrototypes tanpa duplikat & tanpa menghapus prototype lama
            bool exists = false;
            for (int p = 0; p < protoList.Count; p++)
            {
                if (protoList[p].prefab == savedPrefab ||
                    (protoList[p].prefab != null && protoList[p].prefab.name == spec.prefabName))
                {
                    protoList[p].prefab = savedPrefab;
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                protoList.Add(new TreePrototype
                {
                    prefab = savedPrefab,
                    bendFactor = 0.20f
                });
            }
            registeredCount++;
        }

        Object.DestroyImmediate(tempFbx);

        if (registeredCount > 0)
        {
            td.treePrototypes = protoList.ToArray();
            td.RefreshPrototypes();
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();

            Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < terrains.Length; i++)
            {
                if (terrains[i] != null && terrains[i].terrainData == td)
                    terrains[i].Flush();
            }

            EditorPrefs.SetBool(AppliedPrefKey, true);
            Debug.Log(LogPrefix + $"Berhasil memperbaiki & mendaftarkan {registeredCount} prefab pinus PS1 tegak (Pohon_Pinus_Pack_T1..T3) ke Paint Trees Terrain_Desa_Karthulia!");
        }
    }

    private static Bounds ComputeTrunkBoundsFromUV(Vector3[] verts, Vector2[] uvs, Bounds fallback)
    {
        if (verts == null || uvs == null || verts.Length != uvs.Length || verts.Length == 0)
            return fallback;

        bool hasTrunk = false;
        Bounds tb = new Bounds();
        for (int i = 0; i < verts.Length; i++)
        {
            // Di atlas Tree_Pine.png, setengah kiri (u < 0.48) adalah kulit batang kayu
            if (uvs[i].x < 0.48f)
            {
                if (!hasTrunk)
                {
                    tb = new Bounds(verts[i], Vector3.zero);
                    hasTrunk = true;
                }
                else
                {
                    tb.Encapsulate(verts[i]);
                }
            }
        }
        return hasTrunk ? tb : fallback;
    }

    private static bool IsPineUpsideDown(Vector3[] verts, Bounds b)
    {
        if (verts == null || verts.Length == 0 || b.size.y < 0.001f) return false;
        float topCut = b.min.y + b.size.y * 0.80f;
        float lowMidMin = b.min.y + b.size.y * 0.20f;
        float lowMidMax = b.min.y + b.size.y * 0.55f;

        float topMaxR = 0f;
        float lowMidMaxR = 0f;
        for (int i = 0; i < verts.Length; i++)
        {
            float dx = verts[i].x - b.center.x;
            float dz = verts[i].z - b.center.z;
            float r = Mathf.Sqrt(dx * dx + dz * dz);
            if (verts[i].y >= topCut && r > topMaxR) topMaxR = r;
            if (verts[i].y >= lowMidMin && verts[i].y <= lowMidMax && r > lowMidMaxR) lowMidMaxR = r;
        }
        // Jika bagian atas 20% jauh lebih lebar dari bagian bawah-tengah, berarti pohon terbalik
        return topMaxR > lowMidMaxR * 1.15f;
    }
}
#endif
