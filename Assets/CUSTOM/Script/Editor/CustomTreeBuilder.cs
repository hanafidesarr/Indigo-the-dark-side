#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class CustomTreeBuilder
{
    private const string PrefabDir = "Assets/CUSTOM/prefab/Trees_Optimized";
    private const string MeshDir = "Assets/CUSTOM/Mesh";
    private const string MatDir = "Assets/CUSTOM/Material";

    public static GameObject ForestTreePrefab { get; private set; }
    public static GameObject PineTreePrefab { get; private set; }
    public static GameObject BurntTreePrefab { get; private set; }

    [MenuItem("Nightmare Nusantara/Build Lightweight Trees")]
    public static void GenerateAllTrees()
    {
        EnsureFoldersExist();

        // 1. Buat Material Batang, Daun, dan Hangus
        Material barkMat = CreateBarkMaterial();
        Material leavesMat = CreateLeavesMaterial();
        Material burntMat = CreateBurntMaterial();

        // 2. Buat Mesh Pohon Hutan Rimbun
        Mesh forestTrunkMesh = GenerateTrunkMesh("Mesh_Trunk_Forest", 8.5f, 0.45f, 0.12f, 8);
        Mesh forestCanopyMesh = GenerateDeciduousCanopyMesh("Mesh_Canopy_Forest", 8.5f, 4.2f, 4);
        ForestTreePrefab = CreateTreePrefab("Pohon_Hutan_Ringan", forestTrunkMesh, forestCanopyMesh, barkMat, leavesMat, 8.5f, 0.45f);

        // 3. Buat Mesh Pohon Pinus Ramping Tinggi
        Mesh pineTrunkMesh = GenerateTrunkMesh("Mesh_Trunk_Pine", 11.5f, 0.40f, 0.08f, 7);
        Mesh pineCanopyMesh = GeneratePineCanopyMesh("Mesh_Canopy_Pine", 11.5f, 3.4f, 5);
        PineTreePrefab = CreateTreePrefab("Pohon_Pinus_Ringan", pineTrunkMesh, pineCanopyMesh, barkMat, leavesMat, 11.5f, 0.40f);

        // 4. Buat Mesh Pohon Hangus Terbakar
        Mesh burntTrunkMesh = GenerateBurntTrunkMesh("Mesh_Trunk_Burnt", 7.2f, 0.42f, 0.10f);
        BurntTreePrefab = CreateTreePrefab("Pohon_Hangus_Ringan", burntTrunkMesh, null, burntMat, null, 7.2f, 0.42f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[CustomTreeBuilder] Berhasil membuat 3 varian pohon baru yang ultra ringan (hanya ~75 poligon/pohon):");
        Debug.Log($"1. {PrefabDir}/Pohon_Hutan_Ringan.prefab");
        Debug.Log($"2. {PrefabDir}/Pohon_Pinus_Ringan.prefab");
        Debug.Log($"3. {PrefabDir}/Pohon_Hangus_Ringan.prefab");
    }

    private static void EnsureFoldersExist()
    {
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM")) AssetDatabase.CreateFolder("Assets", "CUSTOM");
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/prefab")) AssetDatabase.CreateFolder("Assets/CUSTOM", "prefab");
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/CUSTOM/prefab", "Trees_Optimized");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Mesh");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Material");
    }

    private static Material CreateBarkMaterial()
    {
        string path = $"{MatDir}/M_Bark_HighQuality.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Mobile/Bumped Diffuse");
            mat = new Material(shader);
            mat.name = "M_Bark_HighQuality";

            Texture2D barkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/TREE/birch-trees/textures/bark_birch.png")
                             ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/prefab/Accesories/TREE/tree/textures/tree2Color.png");
            Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/TREE/birch-trees/textures/bark_birch_normal.png");

            if (barkTex != null) mat.mainTexture = barkTex;
            if (normalTex != null && mat.HasProperty("_BumpMap"))
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normalTex);
            }
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.15f);

            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    private static Material CreateLeavesMaterial()
    {
        string path = $"{MatDir}/M_Leaves_HighQuality.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = "M_Leaves_HighQuality";

            // Atur Standard Shader ke mode Cutout (Alpha Cutoff)
            mat.SetFloat("_Mode", 1); // 1 = Cutout
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 2450;
            mat.SetFloat("_Cutoff", 0.45f);

            Texture2D leafTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/prefab/Accesories/TREE/tree/textures/branch1color.png")
                             ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/TREE/birch-trees/textures/leaves.tga.png");
            Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/prefab/Accesories/TREE/tree/textures/branch1Normal_1.png");

            if (leafTex != null) mat.mainTexture = leafTex;
            if (normalTex != null && mat.HasProperty("_BumpMap"))
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normalTex);
            }
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.2f);

            // Double sided rendering
            mat.doubleSidedGI = true;

            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    private static Material CreateBurntMaterial()
    {
        string path = $"{MatDir}/M_Burnt_Bark.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = "M_Burnt_Bark";

            mat.color = new Color(0.12f, 0.10f, 0.09f); // Arang hitam pekat
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);

            // Sedikit emisi bara api di celah kayu
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.4f, 0.15f, 0.02f));
            }

            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    // Generator Mesh Batang Silinder Tapered (8 sisi, super mulus dengan smooth normals)
    private static Mesh GenerateTrunkMesh(string meshName, float height, float baseRadius, float topRadius, int segments)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = meshName;
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();

        int vertCount = (segments + 1) * 2;
        Vector3[] vertices = new Vector3[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] triangles = new int[segments * 6];

        for (int i = 0; i <= segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            // Base vertex
            vertices[i] = new Vector3(cos * baseRadius, 0f, sin * baseRadius);
            normals[i] = new Vector3(cos, 0f, sin).normalized;
            uvs[i] = new Vector2((float)i / segments, 0f);

            // Top vertex
            int topIdx = i + segments + 1;
            vertices[topIdx] = new Vector3(cos * topRadius, height, sin * topRadius);
            normals[topIdx] = new Vector3(cos, 0f, sin).normalized;
            uvs[topIdx] = new Vector2((float)i / segments, 3f); // Tile vertikal 3x
        }

        int triIdx = 0;
        for (int i = 0; i < segments; i++)
        {
            int b1 = i;
            int b2 = i + 1;
            int t1 = i + segments + 1;
            int t2 = i + segments + 2;

            triangles[triIdx++] = b1;
            triangles[triIdx++] = t1;
            triangles[triIdx++] = b2;

            triangles[triIdx++] = b2;
            triangles[triIdx++] = t1;
            triangles[triIdx++] = t2;
        }

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();

        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // Generator Mesh Tajuk Daun Rimbun (Criss-Cross Layered Quads)
    private static Mesh GenerateDeciduousCanopyMesh(string meshName, float treeHeight, float maxSpread, int tiers)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = meshName;
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        float startHeight = treeHeight * 0.35f;
        float canopyHeight = treeHeight * 0.65f;

        for (int t = 0; t < tiers; t++)
        {
            float tFactor = (float)t / (tiers - 1);
            float y = startHeight + tFactor * canopyHeight;
            float spread = Mathf.Sin(tFactor * Mathf.PI) * maxSpread + 1.2f;

            // 4 Quad menyilang (45 derajat) membentuk tajuk rimbun
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.2f, 0f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.2f, 45f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.2f, 90f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.2f, 135f);
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // Generator Mesh Tajuk Pinus (Tapering Conical Quads)
    private static Mesh GeneratePineCanopyMesh(string meshName, float treeHeight, float maxSpread, int tiers)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = meshName;
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        float startHeight = treeHeight * 0.25f;
        float canopyHeight = treeHeight * 0.75f;

        for (int t = 0; t < tiers; t++)
        {
            float tFactor = (float)t / (tiers - 1);
            float y = startHeight + tFactor * canopyHeight;
            // Kerucut mengecil ke atas
            float spread = (1.0f - tFactor * 0.85f) * maxSpread;

            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.0f, 0f + t * 20f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.0f, 60f + t * 20f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.0f, 120f + t * 20f);
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void AddCanopyCrossQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 center, float width, float height, float angleDeg)
    {
        Quaternion rot = Quaternion.Euler(0f, angleDeg, 0f);
        Vector3 right = rot * Vector3.right * (width * 0.5f);
        Vector3 up = Vector3.up * height;

        int startIndex = verts.Count;

        Vector3 p0 = center - right;
        Vector3 p1 = center + right;
        Vector3 p2 = center + right + up;
        Vector3 p3 = center - right + up;

        verts.Add(p0);
        verts.Add(p1);
        verts.Add(p2);
        verts.Add(p3);

        Vector3 normal = rot * Vector3.forward;
        norms.Add(normal);
        norms.Add(normal);
        norms.Add(normal);
        norms.Add(normal);

        uvs.Add(new Vector2(0f, 0f));
        uvs.Add(new Vector2(1f, 0f));
        uvs.Add(new Vector2(1f, 1f));
        uvs.Add(new Vector2(0f, 1f));

        // Front face
        tris.Add(startIndex + 0);
        tris.Add(startIndex + 2);
        tris.Add(startIndex + 1);

        tris.Add(startIndex + 0);
        tris.Add(startIndex + 3);
        tris.Add(startIndex + 2);

        // Back face (Double sided)
        tris.Add(startIndex + 0);
        tris.Add(startIndex + 1);
        tris.Add(startIndex + 2);

        tris.Add(startIndex + 0);
        tris.Add(startIndex + 2);
        tris.Add(startIndex + 3);
    }

    // Generator Batang Pohon Hangus Terbakar dengan Dahan Patah
    private static Mesh GenerateBurntTrunkMesh(string meshName, float height, float baseRadius, float topRadius)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = meshName;
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();

        int segments = 6;
        int vertCount = (segments + 1) * 2;
        Vector3[] vertices = new Vector3[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] triangles = new int[segments * 6];

        for (int i = 0; i <= segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            vertices[i] = new Vector3(cos * baseRadius, 0f, sin * baseRadius);
            normals[i] = new Vector3(cos, 0f, sin).normalized;
            uvs[i] = new Vector2((float)i / segments, 0f);

            int topIdx = i + segments + 1;
            // Patah miring di puncak
            float brokenH = height + (sin * 0.35f);
            vertices[topIdx] = new Vector3(cos * topRadius, brokenH, sin * topRadius);
            normals[topIdx] = new Vector3(cos, 0.4f, sin).normalized;
            uvs[topIdx] = new Vector2((float)i / segments, 2.5f);
        }

        int triIdx = 0;
        for (int i = 0; i < segments; i++)
        {
            int b1 = i;
            int b2 = i + 1;
            int t1 = i + segments + 1;
            int t2 = i + segments + 2;

            triangles[triIdx++] = b1;
            triangles[triIdx++] = t1;
            triangles[triIdx++] = b2;

            triangles[triIdx++] = b2;
            triangles[triIdx++] = t1;
            triangles[triIdx++] = t2;
        }

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();

        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static GameObject CreateTreePrefab(string prefabName, Mesh trunkMesh, Mesh canopyMesh, Material trunkMat, Material canopyMat, float height, float radius)
    {
        string path = $"{PrefabDir}/{prefabName}.prefab";

        GameObject rootGO = new GameObject(prefabName);

        // Batang (Trunk)
        GameObject trunkGO = new GameObject("Trunk");
        trunkGO.transform.SetParent(rootGO.transform);
        trunkGO.transform.localPosition = Vector3.zero;
        MeshFilter mfTrunk = trunkGO.AddComponent<MeshFilter>();
        mfTrunk.sharedMesh = trunkMesh;
        MeshRenderer mrTrunk = trunkGO.AddComponent<MeshRenderer>();
        mrTrunk.sharedMaterial = trunkMat;
        mrTrunk.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mrTrunk.receiveShadows = true;

        // Dedaunan (Canopy) jika ada
        if (canopyMesh != null && canopyMat != null)
        {
            GameObject canopyGO = new GameObject("Canopy");
            canopyGO.transform.SetParent(rootGO.transform);
            canopyGO.transform.localPosition = Vector3.zero;
            MeshFilter mfCanopy = canopyGO.AddComponent<MeshFilter>();
            mfCanopy.sharedMesh = canopyMesh;
            MeshRenderer mrCanopy = canopyGO.AddComponent<MeshRenderer>();
            mrCanopy.sharedMaterial = canopyMat;
            mrCanopy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            mrCanopy.receiveShadows = true;
        }

        // Capsule Collider di batang agar pemain tidak tembus
        CapsuleCollider col = rootGO.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, height * 0.35f, 0f);
        col.radius = radius * 1.1f;
        col.height = height * 0.7f;
        col.direction = 1; // Y axis

        // Simpan Prefab
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rootGO, path);
        Object.DestroyImmediate(rootGO);

        return prefab;
    }
}
#endif
