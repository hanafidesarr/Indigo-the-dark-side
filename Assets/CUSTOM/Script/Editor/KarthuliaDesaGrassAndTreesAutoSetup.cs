#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// One-shot sesuai permintaan USER (Cara 1):
/// Menambahkan mesh gundukan bukit organik bertekstur Terrain (ForestFloor_Layer: forest-floor-terrain_0043_01_S_enl.jpg)
/// tepat di atas & samping Gua_Karhutla_Group sehingga dari luar/atas gua menyatu alami dengan bukit terrain,
/// sementara mulut gua tetap terbuka 100% dan aman untuk Android APK (0 risiko shader TerrainHoles).
/// </summary>
[InitializeOnLoad]
public static class KarthuliaDesaGrassAndTreesAutoSetup
{
    private const string LogPrefix = "[GuaBukitMound] ";
    private const string DonePrefKey = "NSN_Karthulia_AddGuaTerrainMound_v1";
    private const string CaveGroupName = "Gua_Karhutla_Group";
    private const string MoundObjName = "Gundukan_Bukit_Atap_Gua";
    private const string ForestFloorTexPath = "Assets/CUSTOM/Texture/forest-floor-terrain_0043_01_S_enl.jpg";
    private const string MoundMeshPath = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/Meshes/Gua_Bukit_Atap_Mesh.asset";
    private const string MoundMatPath = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/Materials/M_Gua_Bukit_ForestFloor.mat";

    static KarthuliaDesaGrassAndTreesAutoSetup()
    {
        EditorApplication.delayCall += TryAddTerrainMoundOverCave;
    }

    private static void TryAddTerrainMoundOverCave()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        if (EditorPrefs.GetBool(DonePrefKey, false))
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || !activeScene.name.Contains("Karthulia"))
            return;

        GameObject caveRoot = FindExactObjectByName(CaveGroupName);
        if (caveRoot == null)
        {
            Debug.LogWarning(LogPrefix + "Gua_Karhutla_Group belum ditemukan di scene.");
            return;
        }

        Terrain desaTerrain = FindDesaTerrain();
        if (desaTerrain == null || desaTerrain.terrainData == null)
            return;

        // Hapus gundukan lama jika ada sebelum membangun ulang
        Transform oldMound = caveRoot.transform.Find(MoundObjName);
        if (oldMound != null)
            Object.DestroyImmediate(oldMound.gameObject);

        // Hitung dimensi lokal rangka gua (dari Lantai_Gua & Atap_Puncak_*)
        float halfW = 2.1f;
        float halfD = 3.2f;
        float caveHeight = 3.5f;

        Transform lantai = caveRoot.transform.Find("Lantai_Gua");
        if (lantai != null)
        {
            halfW = Mathf.Max(1.8f, (lantai.localScale.x - 1.2f) * 0.5f);
            halfD = Mathf.Max(2.8f, (lantai.localScale.z - 1.2f) * 0.5f);
        }
        Transform atap1 = caveRoot.transform.Find("Atap_Puncak_1");
        if (atap1 != null)
        {
            caveHeight = Mathf.Max(3.2f, atap1.localPosition.y + atap1.localScale.y * 0.5f);
        }

        // Bangun mesh bukit organik rendah poligon (~648 tris) yang melengkung di atas atap gua & menyatu ke terrain sekitar
        Mesh moundMesh = BuildOrganicHillMoundMesh(caveRoot.transform, desaTerrain, halfW, halfD, caveHeight);

        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/Meshes"))
            AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes/Karthulia/Nature/Trees", "Meshes");
        if (AssetDatabase.LoadAssetAtPath<Mesh>(MoundMeshPath) != null)
            AssetDatabase.DeleteAsset(MoundMeshPath);
        AssetDatabase.CreateAsset(moundMesh, MoundMeshPath);

        Material moundMat = GetOrCreateForestFloorMoundMaterial();

        GameObject moundGO = new GameObject(MoundObjName);
        moundGO.transform.SetParent(caveRoot.transform, false);
        moundGO.transform.localPosition = Vector3.zero;
        moundGO.transform.localRotation = Quaternion.identity;
        moundGO.transform.localScale = Vector3.one;
        moundGO.isStatic = true;

        MeshFilter mf = moundGO.AddComponent<MeshFilter>();
        mf.sharedMesh = moundMesh;

        MeshRenderer mr = moundGO.AddComponent<MeshRenderer>();
        mr.sharedMaterial = moundMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;

        // MeshCollider agar Player bisa berjalan di atas bukit atap gua dengan mulus
        MeshCollider mc = moundGO.AddComponent<MeshCollider>();
        mc.sharedMesh = moundMesh;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        EditorPrefs.SetBool(DonePrefKey, true);
        Debug.Log(LogPrefix + $"Gundukan bukit organik bertekstur ForestFloor berhasil dipasang di atas {CaveGroupName} ({moundMesh.triangles.Length / 3} tris, menyatu ke kontur Terrain)!");
    }

    private static Mesh BuildOrganicHillMoundMesh(Transform caveTr, Terrain terrain, float halfW, float halfD, float caveHeight)
    {
        const int segX = 18;
        const int segZ = 18;

        float skirtSide = 4.8f;  // Pelebaran melandai ke sisi kiri & kanan terrain
        float skirtBack = 5.5f;  // Pelebaran melandai ke belakang gua
        float xMin = -(halfW + skirtSide);
        float xMax = +(halfW + skirtSide);
        float zMin = -halfD - 0.15f; // Mulai tepat di bibir atas mulut gua (mulut tetap terbuka 100%)
        float zMax = +(halfD + skirtBack);

        int cols = segX + 1;
        int rows = segZ + 1;
        Vector3[] verts = new Vector3[cols * rows];
        Vector2[] uvs = new Vector2[cols * rows];

        float floorWorldY = caveTr.position.y;

        for (int rz = 0; rz < rows; rz++)
        {
            float vz = (float)rz / segZ; // 0 = mulut gua, 1 = ujung belakang bukit
            float lz = Mathf.Lerp(zMin, zMax, vz);

            for (int rx = 0; rx < cols; rx++)
            {
                float vx = (float)rx / segX;
                float lx = Mathf.Lerp(xMin, xMax, vx);

                Vector3 worldPt = caveTr.TransformPoint(new Vector3(lx, 0f, lz));
                float terrainWorldY = terrain.SampleHeight(worldPt) + terrain.transform.position.y;
                float terrainLocalY = terrainWorldY - floorWorldY;

                // Faktor penutup lateral (1 di atas badan gua, melandai halus ke 0 di tepi luar samping)
                float absX = Mathf.Abs(lx);
                float bodyW = halfW + 0.85f;
                float latT = absX <= bodyW
                    ? 1f
                    : 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((absX - bodyW) / (skirtSide - 0.85f)));

                // Faktor penutup belakang (1 di sepanjang atap gua, melandai halus ke 0 di ujung belakang)
                float backT = lz <= (halfD + 0.75f)
                    ? 1f
                    : 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((lz - (halfD + 0.75f)) / (skirtBack - 0.75f)));

                // Bentuk lengkungan bukit di atas atap gua + variasi Perlin organik agar tidak kaku
                float normX = Mathf.Clamp01(absX / Mathf.Max(0.5f, bodyW));
                float domeArch = caveHeight + 0.75f - 0.55f * (normX * normX);
                float noise = (Mathf.PerlinNoise(worldPt.x * 0.22f + 3.1f, worldPt.z * 0.22f + 7.4f) - 0.5f) * 0.65f;

                float moundTopY = domeArch + noise * latT * backT;
                float blend = latT * backT;

                // Di tepi luar (blend -> 0), masukkan sedikit ke bawah tanah (-0.25m) agar sambungan rapat tanpa celah
                float edgeGroundY = terrainLocalY - 0.25f;
                float finalY = Mathf.Lerp(edgeGroundY, moundTopY, blend);

                // Khusus baris paling depan (bibir mulut gua): bagian tengah tetap melengkung tinggi di atas pintu,
                // sedangkan samping kiri-kanan turun halus memeluk tanah mulut gua
                if (rz == 0 && absX < halfW - 0.2f)
                {
                    float mouthMinY = caveHeight - 0.15f - 0.35f * (normX * normX);
                    finalY = Mathf.Max(finalY, mouthMinY);
                }

                // Pastikan gundukan di atas ruang dalam gua tidak pernah turun menembus atap interior
                if (absX < halfW + 0.3f && lz >= -halfD && lz <= halfD + 0.3f)
                {
                    finalY = Mathf.Max(finalY, caveHeight + 0.12f - 0.35f * (normX * normX));
                }

                int idx = rz * cols + rx;
                verts[idx] = new Vector3(lx, finalY, lz);
                // Tiling UV 2.5m x 2.5m agar skala tekstur rumput persis sama dengan ForestFloor_Layer di Terrain
                uvs[idx] = new Vector2(worldPt.x / 2.5f, worldPt.z / 2.5f);
            }
        }

        int[] tris = new int[segX * segZ * 6];
        int t = 0;
        for (int rz = 0; rz < segZ; rz++)
        {
            for (int rx = 0; rx < segX; rx++)
            {
                int i0 = rz * cols + rx;
                int i1 = i0 + 1;
                int i2 = i0 + cols;
                int i3 = i2 + 1;

                tris[t++] = i0;
                tris[t++] = i2;
                tris[t++] = i1;

                tris[t++] = i1;
                tris[t++] = i2;
                tris[t++] = i3;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "Gua_Bukit_Atap_Mesh";
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Material GetOrCreateForestFloorMoundMaterial()
    {
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/Materials"))
            AssetDatabase.CreateFolder("Assets/CUSTOM/Scenes/Karthulia/Nature/Trees", "Materials");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MoundMatPath);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ForestFloorTexPath);

        if (mat == null)
        {
            Shader sh = Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Standard");
            mat = new Material(sh);
            mat.name = "M_Gua_Bukit_ForestFloor";
            if (tex != null) mat.mainTexture = tex;
            mat.color = Color.white;
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, MoundMatPath);
        }
        else
        {
            if (tex != null) mat.mainTexture = tex;
            mat.color = Color.white;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static GameObject FindExactObjectByName(string objName)
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && string.Equals(all[i].name.Trim(), objName, System.StringComparison.OrdinalIgnoreCase))
                return all[i].gameObject;
        }
        return null;
    }

    private static Terrain FindDesaTerrain()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < terrains.Length; i++)
        {
            if (terrains[i] != null && terrains[i].name.Contains("Desa"))
                return terrains[i];
        }
        return null;
    }
}
#endif
