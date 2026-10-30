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
    public static GameObject MahoniTreePrefab { get; private set; }
    public static GameObject BeringinTreePrefab { get; private set; }
    public static GameObject TransitionBurntTreePrefab { get; private set; }

    [MenuItem("Nightmare Nusantara/Build Lightweight Trees")]
    public static void GenerateAllTrees()
    {
        EnsureFoldersExist();

        // 1. Buat Material Batang dan Daun untuk Berbagai Jenis Pohon
        Material barkForestMat = CreateBarkMaterial("M_Bark_HighQuality", new Color(0.85f, 0.82f, 0.78f), 0.15f);
        Material leavesForestMat = CreateLeavesMaterial("M_Leaves_HighQuality", new Color(0.8f, 0.9f, 0.75f), 0.45f);

        // Material Pohon Mahoni (Kayu kemerahan & daun rimbun hijau tua)
        Material barkMahoniMat = CreateBarkMaterial("M_Bark_Mahoni", new Color(0.48f, 0.32f, 0.22f), 0.20f);
        Material leavesMahoniMat = CreateLeavesMaterial("M_Leaves_Mahoni", new Color(0.65f, 0.82f, 0.55f), 0.42f);

        // Material Pohon Beringin (Akar kayu tua kelabu & daun lebat teduh)
        Material barkBeringinMat = CreateBarkMaterial("M_Bark_Beringin", new Color(0.42f, 0.39f, 0.35f), 0.10f);
        Material leavesBeringinMat = CreateLeavesMaterial("M_Leaves_Beringin", new Color(0.60f, 0.75f, 0.50f), 0.40f);

        // Material Pohon Hangus Terbakar Penuh (Arang hitam)
        Material burntFullMat = CreateBurntMaterial("M_Burnt_Bark_Full", new Color(0.09f, 0.08f, 0.07f), new Color(0.5f, 0.18f, 0.02f));

        // Material Pohon Transisi Terbakar (Kayu hangus sebagian & sisa daun hangus)
        Material barkTransisiMat = CreateBurntMaterial("M_Bark_Transisi", new Color(0.18f, 0.14f, 0.10f), new Color(0.4f, 0.14f, 0.02f));
        Material leavesCharredMat = CreateLeavesMaterial("M_Leaves_Charred", new Color(0.45f, 0.28f, 0.15f), 0.55f); // Daun hangus kecokelatan

        // 2. Buat Pohon Hutan Rimbun Standar
        Mesh forestTrunkMesh = GenerateTrunkMesh("Mesh_Trunk_Forest", 8.5f, 0.45f, 0.12f, 8);
        Mesh forestCanopyMesh = GenerateDeciduousCanopyMesh("Mesh_Canopy_Forest", 8.5f, 4.2f, 4);
        ForestTreePrefab = CreateTreePrefab("Pohon_Hutan_Ringan", forestTrunkMesh, forestCanopyMesh, barkForestMat, leavesForestMat, 8.5f, 0.45f);

        // 3. Buat Pohon Pinus Ramping Tinggi
        Mesh pineTrunkMesh = GenerateTrunkMesh("Mesh_Trunk_Pine", 11.5f, 0.40f, 0.08f, 7);
        Mesh pineCanopyMesh = GeneratePineCanopyMesh("Mesh_Canopy_Pine", 11.5f, 3.4f, 5);
        PineTreePrefab = CreateTreePrefab("Pohon_Pinus_Ringan", pineTrunkMesh, pineCanopyMesh, barkForestMat, leavesForestMat, 11.5f, 0.40f);

        // 4. Buat Pohon Mahoni (Tegak Tinggi, Tajuk Kubah Rimbun Lebat)
        Mesh mahoniTrunkMesh = GenerateTrunkMesh("Mesh_Trunk_Mahoni", 12.5f, 0.55f, 0.15f, 8);
        Mesh mahoniCanopyMesh = GenerateDeciduousCanopyMesh("Mesh_Canopy_Mahoni", 12.5f, 5.8f, 5);
        MahoniTreePrefab = CreateTreePrefab("Pohon_Mahoni", mahoniTrunkMesh, mahoniCanopyMesh, barkMahoniMat, leavesMahoniMat, 12.5f, 0.55f);

        // 5. Buat Pohon Beringin (Akar Gantung Melebar & Tajuk Payung Raksasa Mistis)
        Mesh beringinTrunkMesh = GenerateBanyanTrunkMesh("Mesh_Trunk_Beringin", 10.0f, 1.4f, 0.35f, 4);
        Mesh beringinCanopyMesh = GenerateBanyanCanopyMesh("Mesh_Canopy_Beringin", 10.0f, 9.2f, 4);
        BeringinTreePrefab = CreateTreePrefab("Pohon_Beringin", beringinTrunkMesh, beringinCanopyMesh, barkBeringinMat, leavesBeringinMat, 10.0f, 1.4f);

        // 6. Buat Pohon yang Sudah Terbakar dengan Transisi Hitam Terbakar
        Mesh transisiTrunkMesh = GenerateTrunkMesh("Mesh_Trunk_Transisi", 9.0f, 0.48f, 0.12f, 7);
        Mesh transisiCanopyMesh = GenerateSparseCanopyMesh("Mesh_Canopy_Transisi", 9.0f, 3.5f, 3);
        TransitionBurntTreePrefab = CreateTreePrefab("Pohon_Transisi_Terbakar", transisiTrunkMesh, transisiCanopyMesh, barkTransisiMat, leavesCharredMat, 9.0f, 0.48f);

        // 7. Buat Pohon Hangus Terbakar Total (Batang Arang)
        Mesh burntTrunkMesh = GenerateBurntTrunkMesh("Mesh_Trunk_Burnt", 7.2f, 0.42f, 0.10f);
        BurntTreePrefab = CreateTreePrefab("Pohon_Hangus_Ringan", burntTrunkMesh, null, burntFullMat, null, 7.2f, 0.42f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[CustomTreeBuilder] Berhasil membuat koleksi pohon lengkap:");
        Debug.Log("• Pohon Mahoni (Tegak rimbun lebat)");
        Debug.Log("• Pohon Beringin (Akar gantung melebar & tajuk raksasa)");
        Debug.Log("• Pohon Transisi Terbakar (Gradasi hangus hitam & sisa daun bakar)");
        Debug.Log("• Pohon Pinus & Pohon Hutan Ringan");
    }

    private static void EnsureFoldersExist()
    {
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM")) AssetDatabase.CreateFolder("Assets", "CUSTOM");
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/prefab")) AssetDatabase.CreateFolder("Assets/CUSTOM", "prefab");
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/CUSTOM/prefab", "Trees_Optimized");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Mesh");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Material");
    }

    private static Material CreateBarkMaterial(string matName, Color tint, float glossiness)
    {
        string path = $"{MatDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Mobile/Bumped Diffuse");
            mat = new Material(shader);
            mat.name = matName;

            Texture2D barkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/TREE/birch-trees/textures/bark_birch.png")
                             ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/prefab/Accesories/TREE/tree/textures/tree2Color.png");
            Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/TREE/birch-trees/textures/bark_birch_normal.png");

            if (barkTex != null) mat.mainTexture = barkTex;
            mat.color = tint;
            if (normalTex != null && mat.HasProperty("_BumpMap"))
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normalTex);
            }
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", glossiness);

            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.color = tint;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static Material CreateLeavesMaterial(string matName, Color tint, float cutoff)
    {
        string path = $"{MatDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = matName;

            mat.SetFloat("_Mode", 1); // 1 = Cutout
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 2450;
            mat.SetFloat("_Cutoff", cutoff);

            Texture2D leafTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/prefab/Accesories/TREE/tree/textures/branch1color.png")
                             ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/TREE/birch-trees/textures/leaves.tga.png");
            Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/prefab/Accesories/TREE/tree/textures/branch1Normal_1.png");

            if (leafTex != null) mat.mainTexture = leafTex;
            mat.color = tint;
            if (normalTex != null && mat.HasProperty("_BumpMap"))
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normalTex);
            }
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.15f);

            mat.doubleSidedGI = true;
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.color = tint;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static Material CreateBurntMaterial(string matName, Color tint, Color emission)
    {
        string path = $"{MatDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = matName;

            Texture2D barkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/TREE/birch-trees/textures/bark_birch.png")
                             ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/prefab/Accesories/TREE/tree/textures/tree2Color.png");
            if (barkTex != null) mat.mainTexture = barkTex;

            mat.color = tint;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);

            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }

            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.color = tint;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    // Generator Batang Silinder Tapered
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

            vertices[i] = new Vector3(cos * baseRadius, 0f, sin * baseRadius);
            normals[i] = new Vector3(cos, 0f, sin).normalized;
            uvs[i] = new Vector2((float)i / segments, 0f);

            int topIdx = i + segments + 1;
            vertices[topIdx] = new Vector3(cos * topRadius, height, sin * topRadius);
            normals[topIdx] = new Vector3(cos, 0f, sin).normalized;
            uvs[topIdx] = new Vector2((float)i / segments, 3.5f);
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

    // Generator Batang Pohon Beringin (Batang Utama Besar + 4 Akar Gantung Melebar)
    private static Mesh GenerateBanyanTrunkMesh(string meshName, float height, float baseRadius, float topRadius, int rootPillars)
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

        // 1. Batang Tengah Utama (8 sisi)
        int segs = 8;
        int mainStart = verts.Count;
        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            float cos = Mathf.Cos(a);
            float sin = Mathf.Sin(a);

            verts.Add(new Vector3(cos * baseRadius, 0f, sin * baseRadius));
            norms.Add(new Vector3(cos, 0f, sin).normalized);
            uvs.Add(new Vector2((float)i / segs, 0f));
        }
        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            float cos = Mathf.Cos(a);
            float sin = Mathf.Sin(a);

            verts.Add(new Vector3(cos * topRadius, height, sin * topRadius));
            norms.Add(new Vector3(cos, 0f, sin).normalized);
            uvs.Add(new Vector2((float)i / segs, 3f));
        }
        for (int i = 0; i < segs; i++)
        {
            int b1 = mainStart + i;
            int b2 = mainStart + i + 1;
            int t1 = mainStart + i + segs + 1;
            int t2 = mainStart + i + segs + 2;

            tris.Add(b1); tris.Add(t1); tris.Add(b2);
            tris.Add(b2); tris.Add(t1); tris.Add(t2);
        }

        // 2. Akar-akar Gantung / Buttress Roots di Sekeliling Batang
        float rootSpread = baseRadius * 1.6f;
        for (int r = 0; r < rootPillars; r++)
        {
            float angle = (float)r / rootPillars * Mathf.PI * 2f + 0.35f;
            Vector3 rootBase = new Vector3(Mathf.Cos(angle) * rootSpread, 0f, Mathf.Sin(angle) * rootSpread);
            Vector3 rootTop = new Vector3(Mathf.Cos(angle) * (baseRadius * 0.85f), height * 0.45f, Mathf.Sin(angle) * (baseRadius * 0.85f));

            AddRootPillar(verts, norms, uvs, tris, rootBase, rootTop, 0.22f, 0.10f);
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void AddRootPillar(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 bPos, Vector3 tPos, float bRadius, float tRadius)
    {
        int segs = 5;
        int startIndex = verts.Count;
        Vector3 dir = (tPos - bPos).normalized;
        Vector3 side = Vector3.Cross(dir, Vector3.up).normalized;
        if (side == Vector3.zero) side = Vector3.right;
        Vector3 forward = Vector3.Cross(dir, side).normalized;

        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            Vector3 offset = (side * Mathf.Cos(a) + forward * Mathf.Sin(a)) * bRadius;
            verts.Add(bPos + offset);
            norms.Add(offset.normalized);
            uvs.Add(new Vector2((float)i / segs, 0f));
        }

        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            Vector3 offset = (side * Mathf.Cos(a) + forward * Mathf.Sin(a)) * tRadius;
            verts.Add(tPos + offset);
            norms.Add(offset.normalized);
            uvs.Add(new Vector2((float)i / segs, 2f));
        }

        for (int i = 0; i < segs; i++)
        {
            int b1 = startIndex + i;
            int b2 = startIndex + i + 1;
            int t1 = startIndex + i + segs + 1;
            int t2 = startIndex + i + segs + 2;

            tris.Add(b1); tris.Add(t1); tris.Add(b2);
            tris.Add(b2); tris.Add(t1); tris.Add(t2);
        }
    }

    // Generator Tajuk Beringin (Payung Raksasa Melebar Rimbun)
    private static Mesh GenerateBanyanCanopyMesh(string meshName, float treeHeight, float maxSpread, int tiers)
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

        float startHeight = treeHeight * 0.40f;
        float canopyHeight = treeHeight * 0.60f;

        for (int t = 0; t < tiers; t++)
        {
            float tFactor = (float)t / (tiers - 1);
            float y = startHeight + tFactor * canopyHeight;
            // Melebar horizontal di tengah
            float spread = (1.1f - Mathf.Abs(tFactor - 0.4f) * 0.6f) * maxSpread;

            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.5f, 0f + t * 15f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.5f, 45f + t * 15f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.5f, 90f + t * 15f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.5f, 135f + t * 15f);
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // Generator Tajuk Pohon Rimbun (Criss-Cross Layered Quads)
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

            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.4f, 0f + t * 25f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.4f, 45f + t * 25f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.4f, 90f + t * 25f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 2.4f, 135f + t * 25f);
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // Generator Tajuk Pinus (Tapering Conical Quads)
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

    // Generator Tajuk Jarang untuk Pohon Transisi Terbakar (Sisa Daun Hangus)
    private static Mesh GenerateSparseCanopyMesh(string meshName, float treeHeight, float maxSpread, int tiers)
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

        float startHeight = treeHeight * 0.45f;
        float canopyHeight = treeHeight * 0.55f;

        for (int t = 0; t < tiers; t++)
        {
            float tFactor = (float)t / (tiers - 1);
            float y = startHeight + tFactor * canopyHeight;
            float spread = Mathf.Sin(tFactor * Mathf.PI) * maxSpread * 0.75f;

            // Daun jarang / hangus sebagian
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 1.8f, 20f + t * 35f);
            AddCanopyCrossQuad(verts, norms, uvs, tris, new Vector3(0f, y, 0f), spread, 1.8f, 110f + t * 35f);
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

    // Generator Batang Pohon Hangus Terbakar Total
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

    private static Mesh CombineTrunkAndCanopy(string meshName, Mesh trunkMesh, Mesh canopyMesh)
    {
        string path = $"{MeshDir}/{meshName}.asset";
        Mesh combined = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (combined == null)
        {
            combined = new Mesh();
            combined.name = meshName;
            AssetDatabase.CreateAsset(combined, path);
        }
        combined.Clear();

        if (canopyMesh == null)
        {
            combined.vertices = trunkMesh.vertices;
            combined.normals = trunkMesh.normals;
            combined.uv = trunkMesh.uv;
            combined.triangles = trunkMesh.triangles;
            combined.subMeshCount = 1;
            combined.SetTriangles(trunkMesh.triangles, 0);
        }
        else
        {
            Vector3[] tVerts = trunkMesh.vertices;
            Vector3[] tNorms = trunkMesh.normals;
            Vector2[] tUVs = trunkMesh.uv;
            int[] tTris = trunkMesh.triangles;

            Vector3[] cVerts = canopyMesh.vertices;
            Vector3[] cNorms = canopyMesh.normals;
            Vector2[] cUVs = canopyMesh.uv;
            int[] cTris = canopyMesh.triangles;

            int totalVerts = tVerts.Length + cVerts.Length;
            Vector3[] allVerts = new Vector3[totalVerts];
            Vector3[] allNorms = new Vector3[totalVerts];
            Vector2[] allUVs = new Vector2[totalVerts];

            System.Array.Copy(tVerts, 0, allVerts, 0, tVerts.Length);
            System.Array.Copy(tNorms, 0, allNorms, 0, tNorms.Length);
            System.Array.Copy(tUVs, 0, allUVs, 0, tUVs.Length);

            int offset = tVerts.Length;
            for (int i = 0; i < cVerts.Length; i++)
            {
                allVerts[offset + i] = cVerts[i];
                allNorms[offset + i] = cNorms[i];
                allUVs[offset + i] = cUVs[i];
            }

            int[] offsetCTris = new int[cTris.Length];
            for (int i = 0; i < cTris.Length; i++)
            {
                offsetCTris[i] = cTris[i] + offset;
            }

            combined.vertices = allVerts;
            combined.normals = allNorms;
            combined.uv = allUVs;

            combined.subMeshCount = 2;
            combined.SetTriangles(tTris, 0);       // Submesh 0 = Batang
            combined.SetTriangles(offsetCTris, 1); // Submesh 1 = Dedaunan
        }

        combined.RecalculateBounds();
        EditorUtility.SetDirty(combined);
        return combined;
    }

    private static GameObject CreateTreePrefab(string prefabName, Mesh trunkMesh, Mesh canopyMesh, Material trunkMat, Material canopyMat, float height, float radius)
    {
        string path = $"{PrefabDir}/{prefabName}.prefab";

        GameObject rootGO = new GameObject(prefabName);

        // Satukan trunk dan canopy ke Root GameObject agar valid 100% untuk Unity Terrain Tree Engine
        Mesh combinedMesh = CombineTrunkAndCanopy($"Mesh_{prefabName}_Combined", trunkMesh, canopyMesh);

        MeshFilter mf = rootGO.AddComponent<MeshFilter>();
        mf.sharedMesh = combinedMesh;

        MeshRenderer mr = rootGO.AddComponent<MeshRenderer>();
        if (canopyMesh != null && canopyMat != null)
        {
            mr.sharedMaterials = new Material[] { trunkMat, canopyMat };
        }
        else
        {
            mr.sharedMaterials = new Material[] { trunkMat };
        }
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;

        CapsuleCollider col = rootGO.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, height * 0.35f, 0f);
        col.radius = radius * 1.1f;
        col.height = height * 0.7f;
        col.direction = 1;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rootGO, path);
        Object.DestroyImmediate(rootGO);

        return prefab;
    }
}
#endif
