#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Builder prosedural untuk Sawah Berundak (Terraced Rice Fields) dan Kolam Ikan Kotak Tradisional (Village Fish Pond)
/// lengkap dengan permukaan air transparan reflektif, tanggul persegi, pancuran air bambu,
/// dermaga pakan kayu, batuan alami tepian, daun teratai, dan rumpun tanaman padi realistis
/// dengan bilah daun melengkung dan malai bulir padi yang menguning merunduk.
/// Dioptimalkan untuk performa Android (RAM 3GB).
/// </summary>
public static class KarthuliaWaterFeaturesBuilder
{
    private const string MaterialDir = "Assets/CUSTOM/Material";
    private const string MeshDir = "Assets/CUSTOM/Mesh";

    [MenuItem("Horror Tools/Terrain/Tambahkan Sawah & Kolam Ikan ke Desa Karthulia", priority = 204)]
    public static void BuildWaterFeaturesMenu()
    {
        Terrain desaTerrain = FindDesaTerrain();
        if (desaTerrain == null)
        {
            EditorUtility.DisplayDialog("Peringatan", "Terrain_Desa_Karthulia tidak ditemukan di scene!", "OK");
            return;
        }

        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        if (envFolder == null) envFolder = GameObject.Find("--- [7. ENVIRONMENT] ---");
        if (envFolder == null) envFolder = new GameObject("--- [7. ENVIRONMENT (EDIT HERE)] ---");

        BuildOrUpdateAllWaterFeatures(desaTerrain, envFolder.transform);

        EditorUtility.DisplayDialog("Sukses!",
            "Fitur Air Pedesaan Karthulia Berhasil Diperbarui:\n\n" +
            "1. Kolam Ikan Kotak Tradisional (World X: 422, Z: 87):\n" +
            "   • Bentuk persegi panjang rapi (12m x 8.5m) dengan dinding tanggul batu alam\n" +
            "   • Permukaan air jernih kehijauan transparan (M_Air_Kolam_Karthulia)\n" +
            "   • Titian dermaga kayu pakan ikan kokoh menjorok ke kolam\n" +
            "   • Pancuran air bambu tradisional dengan efek partikel gemericik air\n" +
            "   • Daun teratai & bunga mekar mengapung serta siluet ikan berenang\n\n" +
            "2. Sawah Berundak Terasering (World X: 335 - 375, Z: 55 - 95):\n" +
            "   • 3 Petak sawah terasering berundak dengan genangan air dangkal\n" +
            "   • Rumpun padi realistis: bilah daun melengkung & malai bulir padi menguning merunduk\n" +
            "   • Pematang sawah alami yang dapat dilewati oleh pemain\n" +
            "   • Gubuk saung petani bambu dengan atap jerami tradisional\n" +
            "   • GPU Instancing aktif (1 draw call untuk seluruh tanaman padi)",
            "Mantap!");
    }

    public static Terrain FindDesaTerrain()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in terrains)
        {
            if (t.name.Contains("Desa")) return t;
        }
        return null;
    }

    public static GameObject BuildOrUpdateAllWaterFeatures(Terrain desaTerrain, Transform parent)
    {
        GameObject root = GameObject.Find("Fitur_Air_Desa");
        if (root == null)
        {
            root = new GameObject("Fitur_Air_Desa");
        }
        if (parent != null) root.transform.SetParent(parent, true);
        root.transform.position = Vector3.zero;

        // 1. Bangun Kolam Ikan Kotak Tradisional (Dekat Rumah Warga Desa)
        BuildOrUpdateKolamIkan(desaTerrain, root.transform);

        // 2. Bangun Sawah Berundak Terasering (Di Dataran Barat Desa)
        BuildOrUpdateSawahBerundak(desaTerrain, root.transform);

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorUtility.SetDirty(root);
        }

        Debug.Log("[KarthuliaWaterFeatures] Kolam Ikan Kotak & Sawah Berundak Padi Realistis berhasil dibangun!");
        return root;
    }

    // =========================================================================
    // 1. KOLAM IKAN KOTAK WARGA (VILLAGE RECTANGULAR FISH POND)
    // =========================================================================
    public static GameObject BuildOrUpdateKolamIkan(Terrain desaTerrain, Transform parent)
    {
        GameObject pondRoot = GameObject.Find("Kolam_Ikan_Warga");
        if (pondRoot == null)
        {
            pondRoot = new GameObject("Kolam_Ikan_Warga");
        }
        pondRoot.transform.SetParent(parent, true);

        // Hapus child lama agar dapat di-rebuild secara bersih
        while (pondRoot.transform.childCount > 0)
        {
            Object.DestroyImmediate(pondRoot.transform.GetChild(0).gameObject);
        }

        // Posisi Pusat Kolam: World X: 422, Z: 87
        Vector3 pondCenterWorld = new Vector3(422f, 0f, 87f);
        float baseGroundY = desaTerrain != null ? desaTerrain.SampleHeight(pondCenterWorld) + desaTerrain.transform.position.y : 6.3f;
        // Ketinggian permukaan air kolam (sedikit di bawah bibir daratan)
        float waterSurfaceY = baseGroundY + 0.65f;
        pondCenterWorld.y = waterSurfaceY;

        pondRoot.transform.position = pondCenterWorld;

        // Material Air Kolam & Bahan Konstruksi
        Material waterMat = GetOrCreateWaterMaterial("M_Air_Kolam_Karthulia", new Color(0.12f, 0.42f, 0.46f, 0.68f), 0.94f, 0.12f);
        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Wood light.mat");
        if (woodMat == null) woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_Mahoni.mat");
        Material rockMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Rock_Forest.mat");
        if (rockMat == null) rockMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/rock.mat");
        Material bambooMat = GetOrCreateBambooMaterial();
        Material lilyMat = GetOrCreateLilyPadMaterial();

        // 1.1 Permukaan Air Kolam Kotak (Rectangular Water Plane: 12.0m x 8.5m)
        GameObject waterObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        waterObj.name = "Permukaan_Air_Kolam";
        waterObj.transform.SetParent(pondRoot.transform, false);
        waterObj.transform.localPosition = Vector3.zero;
        waterObj.transform.localScale = new Vector3(12.0f, 0.04f, 8.5f);
        Collider waterCol = waterObj.GetComponent<Collider>();
        if (waterCol != null) Object.DestroyImmediate(waterCol); // Non-blocking water
        if (waterMat != null) waterObj.GetComponent<Renderer>().sharedMaterial = waterMat;

        // 1.2 Dinding Tanggul Kotak Tradisional (4 Sisi Persegi)
        GameObject borderFolder = new GameObject("Tanggul_Kolam_Kotak");
        borderFolder.transform.SetParent(pondRoot.transform, false);

        // Barat (X = -6.0m)
        CreateBorderWall(borderFolder, "Tanggul_Barat", new Vector3(-6.05f, 0.12f, 0f), new Vector3(0.40f, 0.35f, 8.9f), rockMat);
        // Timur (X = +6.0m)
        CreateBorderWall(borderFolder, "Tanggul_Timur", new Vector3(6.05f, 0.12f, 0f), new Vector3(0.40f, 0.35f, 8.9f), rockMat);
        // Utara (Z = +4.25m)
        CreateBorderWall(borderFolder, "Tanggul_Utara", new Vector3(0f, 0.12f, 4.30f), new Vector3(12.5f, 0.35f, 0.40f), rockMat);
        // Selatan (Z = -4.25m)
        CreateBorderWall(borderFolder, "Tanggul_Selatan", new Vector3(0f, 0.12f, -4.30f), new Vector3(12.5f, 0.35f, 0.40f), rockMat);

        // 1.3 Batuan Alami di Sepanjang Tepian Persegi Kolam
        GameObject rockFolder = new GameObject("Batu_Alam_Tepian_Kotak");
        rockFolder.transform.SetParent(pondRoot.transform, false);

        int rockIdx = 1;
        // Batu sisi Utara & Selatan
        for (float rx = -5.6f; rx <= 5.6f; rx += 1.8f)
        {
            CreateEdgeRock(rockFolder, $"Batu_Utara_{rockIdx}", new Vector3(rx + Random.Range(-0.2f, 0.2f), 0.14f, 4.55f), rockMat);
            CreateEdgeRock(rockFolder, $"Batu_Selatan_{rockIdx}", new Vector3(rx + Random.Range(-0.2f, 0.2f), 0.14f, -4.55f), rockMat);
            rockIdx++;
        }
        // Batu sisi Barat & Timur
        for (float rz = -3.4f; rz <= 3.4f; rz += 1.7f)
        {
            CreateEdgeRock(rockFolder, $"Batu_Barat_{rockIdx}", new Vector3(-6.30f, 0.14f, rz + Random.Range(-0.2f, 0.2f)), rockMat);
            CreateEdgeRock(rockFolder, $"Batu_Timur_{rockIdx}", new Vector3(6.30f, 0.14f, rz + Random.Range(-0.2f, 0.2f)), rockMat);
            rockIdx++;
        }

        // 1.4 Titian Dermaga Kayu & Bambu Pakan Ikan (Feeding Pier)
        // Memanjang dari bibir barat (arah rumah warga, X: -6m) ke dalam kolam (X: -2.2m)
        GameObject pierFolder = new GameObject("Dermaga_Pakan_Ikan");
        pierFolder.transform.SetParent(pondRoot.transform, false);
        pierFolder.transform.localPosition = new Vector3(-4.1f, 0.16f, 0f);

        // Papan dek dermaga
        for (int p = 0; p < 9; p++)
        {
            GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plank.name = $"Papan_Dermaga_{p + 1}";
            plank.transform.SetParent(pierFolder.transform, false);
            plank.transform.localPosition = new Vector3(-1.8f + p * 0.45f, 0.05f, 0f);
            plank.transform.localScale = new Vector3(0.40f, 0.08f, 1.4f);
            if (woodMat != null) plank.GetComponent<Renderer>().sharedMaterial = woodMat;
        }

        // Tiang pancang dermaga ke dasar kolam (4 tiang)
        Vector3[] stiltOffsets = new Vector3[]
        {
            new Vector3(-1.7f, -0.6f, -0.6f),
            new Vector3(-1.7f, -0.6f, 0.6f),
            new Vector3(1.7f, -0.6f, -0.6f),
            new Vector3(1.7f, -0.6f, 0.6f)
        };
        for (int s = 0; s < stiltOffsets.Length; s++)
        {
            GameObject stilt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stilt.name = $"Tiang_Pancang_{s + 1}";
            stilt.transform.SetParent(pierFolder.transform, false);
            stilt.transform.localPosition = stiltOffsets[s];
            stilt.transform.localScale = new Vector3(0.12f, 0.8f, 0.12f);
            if (bambooMat != null) stilt.GetComponent<Renderer>().sharedMaterial = bambooMat;
        }

        // Ember pakan ikan di ujung dermaga
        GameObject bucket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bucket.name = "Ember_Pakan_Ikan";
        bucket.transform.SetParent(pierFolder.transform, false);
        bucket.transform.localPosition = new Vector3(1.5f, 0.22f, 0.35f);
        bucket.transform.localScale = new Vector3(0.32f, 0.22f, 0.32f);
        if (woodMat != null) bucket.GetComponent<Renderer>().sharedMaterial = woodMat;

        // 1.5 Pancuran Air Bambu Tradisional di Sudut Timur Laut Kolam Kotak
        GameObject spoutFolder = new GameObject("Pancuran_Air_Bambu");
        spoutFolder.transform.SetParent(pondRoot.transform, false);
        spoutFolder.transform.localPosition = new Vector3(5.2f, 0.4f, 3.6f);
        spoutFolder.transform.localRotation = Quaternion.Euler(0f, -145f, 0f);

        // Pipa talang bambu miring
        GameObject bambooSpout = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bambooSpout.name = "Pipa_Talang_Bambu";
        bambooSpout.transform.SetParent(spoutFolder.transform, false);
        bambooSpout.transform.localPosition = new Vector3(0f, 0.45f, 0.8f);
        bambooSpout.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
        bambooSpout.transform.localScale = new Vector3(0.14f, 1.1f, 0.14f);
        if (bambooMat != null) bambooSpout.GetComponent<Renderer>().sharedMaterial = bambooMat;

        // Penyangga Kuda-kuda X
        GameObject leg1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        leg1.name = "Penyangga_Bambu_1";
        leg1.transform.SetParent(spoutFolder.transform, false);
        leg1.transform.localPosition = new Vector3(-0.15f, 0.15f, 0.5f);
        leg1.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
        leg1.transform.localScale = new Vector3(0.08f, 0.65f, 0.08f);
        if (bambooMat != null) leg1.GetComponent<Renderer>().sharedMaterial = bambooMat;

        GameObject leg2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        leg2.name = "Penyangga_Bambu_2";
        leg2.transform.SetParent(spoutFolder.transform, false);
        leg2.transform.localPosition = new Vector3(0.15f, 0.15f, 0.5f);
        leg2.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
        leg2.transform.localScale = new Vector3(0.08f, 0.65f, 0.08f);
        if (bambooMat != null) leg2.GetComponent<Renderer>().sharedMaterial = bambooMat;

        // Efek Partikel Gemericik Air Pancuran
        GameObject waterSplash = new GameObject("Efek_Gemericik_Air_Pancuran");
        waterSplash.transform.SetParent(spoutFolder.transform, false);
        waterSplash.transform.localPosition = new Vector3(0f, 0.10f, 1.8f);

        ParticleSystem ps = waterSplash.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.55f;
        main.startSpeed = 1.4f;
        main.startSize = 0.08f;
        main.startColor = new Color(0.85f, 0.95f, 1f, 0.65f);
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 25f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.05f;

        var pRenderer = waterSplash.GetComponent<ParticleSystemRenderer>();
        pRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Smoke_Blended_Mat.mat");

        // 1.6 Daun Teratai Air Mengapung di Kolam Kotak
        GameObject lilyFolder = new GameObject("Daun_Teratai_Mengapung");
        lilyFolder.transform.SetParent(pondRoot.transform, false);

        Vector2[] lilyPositions = new Vector2[]
        {
            new Vector2(-3.2f, 2.2f),
            new Vector2(-2.5f, 1.5f),
            new Vector2(-1.2f, 2.8f),
            new Vector2(2.0f, 1.8f),
            new Vector2(3.2f, -1.8f),
            new Vector2(1.5f, -2.5f),
            new Vector2(3.5f, -2.2f),
            new Vector2(-3.5f, -2.0f),
            new Vector2(-2.0f, -2.5f),
            new Vector2(0.2f, 2.6f)
        };

        for (int l = 0; l < lilyPositions.Length; l++)
        {
            GameObject lily = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lily.name = $"Daun_Teratai_{l + 1}";
            lily.transform.SetParent(lilyFolder.transform, false);
            lily.transform.localPosition = new Vector3(lilyPositions[l].x, 0.025f, lilyPositions[l].y);
            float scale = 0.55f + Mathf.Sin(l * 1.9f) * 0.15f;
            lily.transform.localScale = new Vector3(scale, 0.01f, scale);
            lily.transform.localRotation = Quaternion.Euler(0f, l * 37f, 0f);
            Collider col = lily.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            if (lilyMat != null) lily.GetComponent<Renderer>().sharedMaterial = lilyMat;

            // Bunga Teratai Mekar pada beberapa daun
            if (l == 1 || l == 4 || l == 7)
            {
                GameObject flower = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flower.name = "Bunga_Teratai";
                flower.transform.SetParent(lily.transform, false);
                flower.transform.localPosition = new Vector3(0.1f, 1.5f, 0f);
                flower.transform.localScale = new Vector3(0.28f, 0.45f, 0.28f);
                Collider fCol = flower.GetComponent<Collider>();
                if (fCol != null) Object.DestroyImmediate(fCol);

                Material flowerMat = GetOrCreateOpaqueMaterial("M_Bunga_Teratai_Pink", new Color(0.96f, 0.65f, 0.78f, 1f), 0.2f, 0f);
                if (flowerMat != null) flower.GetComponent<Renderer>().sharedMaterial = flowerMat;
            }
        }

        // 1.7 Siluet Ikan Air Tawar di Kolam Kotak
        GameObject fishFolder = new GameObject("Ikan_Air_Tawar");
        fishFolder.transform.SetParent(pondRoot.transform, false);

        Material fishMat = GetOrCreateOpaqueMaterial("M_Ikan_Koi_Oranye", new Color(0.92f, 0.38f, 0.12f, 1f), 0.5f, 0.1f);
        Material darkFishMat = GetOrCreateOpaqueMaterial("M_Ikan_Nila_Hitam", new Color(0.20f, 0.22f, 0.22f, 1f), 0.4f, 0.1f);

        Vector3[] fishOffsets = new Vector3[]
        {
            new Vector3(1.0f, -0.25f, 0.8f),
            new Vector3(-0.8f, -0.32f, -1.2f),
            new Vector3(2.2f, -0.28f, -1.5f),
            new Vector3(-2.2f, -0.35f, 1.4f),
            new Vector3(0.5f, -0.30f, 2.0f)
        };

        for (int f = 0; f < fishOffsets.Length; f++)
        {
            GameObject fish = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            fish.name = $"Ikan_{f + 1}";
            fish.transform.SetParent(fishFolder.transform, false);
            fish.transform.localPosition = fishOffsets[f];
            fish.transform.localRotation = Quaternion.Euler(0f, f * 65f + 20f, 90f);
            fish.transform.localScale = new Vector3(0.12f, 0.35f, 0.08f);
            Collider fCol = fish.GetComponent<Collider>();
            if (fCol != null) Object.DestroyImmediate(fCol);

            Material chosenMat = (f % 2 == 0) ? fishMat : darkFishMat;
            if (chosenMat != null) fish.GetComponent<Renderer>().sharedMaterial = chosenMat;
        }

        return pondRoot;
    }

    private static void CreateBorderWall(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent.transform, false);
        wall.transform.localPosition = pos;
        wall.transform.localScale = scale;
        if (mat != null) wall.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void CreateEdgeRock(GameObject parent, string name, Vector3 pos, Material mat)
    {
        GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rock.name = name;
        rock.transform.SetParent(parent.transform, false);
        rock.transform.localPosition = pos;
        rock.transform.localScale = new Vector3(Random.Range(0.7f, 1.1f), Random.Range(0.45f, 0.7f), Random.Range(0.7f, 1.1f));
        rock.transform.localRotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
        if (mat != null) rock.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // =========================================================================
    // 2. SAWAH BERUNDAK TERASERING DENGAN PADI REALISTIS
    // =========================================================================
    public static GameObject BuildOrUpdateSawahBerundak(Terrain desaTerrain, Transform parent)
    {
        GameObject sawahRoot = GameObject.Find("Sawah_Berundak_Karthulia");
        if (sawahRoot == null)
        {
            sawahRoot = new GameObject("Sawah_Berundak_Karthulia");
        }
        sawahRoot.transform.SetParent(parent, true);

        // Hapus child lama agar bersih saat rebuild
        while (sawahRoot.transform.childCount > 0)
        {
            Object.DestroyImmediate(sawahRoot.transform.GetChild(0).gameObject);
        }

        sawahRoot.transform.position = Vector3.zero;

        Material sawahWaterMat = GetOrCreateWaterMaterial("M_Air_Sawah_Karthulia", new Color(0.28f, 0.32f, 0.22f, 0.62f), 0.88f, 0.08f);
        Material padiMat = GetOrCreatePadiMaterial();
        Material bambooMat = GetOrCreateBambooMaterial();
        Material thatchMat = GetOrCreateThatchMaterial();
        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Wood light.mat");
        if (woodMat == null) woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_Mahoni.mat");

        // Ambil atau buat Mesh Rumpun Padi Realistis
        Mesh realisticPadiMesh = GetOrCreateRealisticPadiMesh();

        // 3 Petak Sawah Terasering:
        // Petak 1 (Atas, Barat Laut): World X: 348, Z: 85, Ketinggian Air: 6.55m
        // Petak 2 (Tengah, Timur Laut): World X: 366, Z: 83, Ketinggian Air: 6.25m
        // Petak 3 (Bawah, Selatan): World X: 356, Z: 65, Ketinggian Air: 5.95m
        BuildSawahPlot(sawahRoot.transform, "Petak_1_Atas", new Vector3(348f, 6.55f, 85f), new Vector3(20f, 0.04f, 16f), sawahWaterMat, realisticPadiMesh, padiMat, 8, 6);
        BuildSawahPlot(sawahRoot.transform, "Petak_2_Tengah", new Vector3(366f, 6.25f, 83f), new Vector3(15f, 0.04f, 16f), sawahWaterMat, realisticPadiMesh, padiMat, 6, 6);
        BuildSawahPlot(sawahRoot.transform, "Petak_3_Bawah", new Vector3(356f, 5.95f, 65f), new Vector3(31f, 0.04f, 16f), sawahWaterMat, realisticPadiMesh, padiMat, 12, 6);

        // 2.2 Gubuk Sawah Petani (Saung Bambu Tradisional)
        Vector3 gubukPos = new Vector3(357f, 6.45f, 75f);
        BuildGubukSawah(sawahRoot.transform, gubukPos, bambooMat, woodMat, thatchMat);

        // 2.3 Patok Pembatas Pematang Bambu Tradisional di Sepanjang Jalur
        GameObject patokFolder = new GameObject("Patok_Pematang_Bambu");
        patokFolder.transform.SetParent(sawahRoot.transform, false);

        Vector3[] patokPositions = new Vector3[]
        {
            new Vector3(338f, 6.75f, 85f),
            new Vector3(338f, 6.75f, 93f),
            new Vector3(357f, 6.75f, 93f),
            new Vector3(374f, 6.45f, 91f),
            new Vector3(374f, 6.45f, 83f),
            new Vector3(374f, 6.15f, 65f),
            new Vector3(340f, 6.15f, 57f),
            new Vector3(356f, 6.15f, 57f),
            new Vector3(372f, 6.15f, 57f)
        };

        for (int pt = 0; pt < patokPositions.Length; pt++)
        {
            GameObject patok = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            patok.name = $"Patok_Bambu_{pt + 1}";
            patok.transform.SetParent(patokFolder.transform, false);
            patok.transform.position = patokPositions[pt];
            patok.transform.localScale = new Vector3(0.09f, 0.65f, 0.09f);
            patok.transform.rotation = Quaternion.Euler(Random.Range(-5f, 5f), Random.Range(0f, 360f), Random.Range(-5f, 5f));
            if (bambooMat != null) patok.GetComponent<Renderer>().sharedMaterial = bambooMat;
        }

        return sawahRoot;
    }

    private static void BuildSawahPlot(Transform parent, string plotName, Vector3 centerPos, Vector3 waterScale, Material waterMat, Mesh padiMesh, Material padiMat, int rowsX, int rowsZ)
    {
        GameObject plotObj = new GameObject(plotName);
        plotObj.transform.SetParent(parent, false);
        plotObj.transform.position = centerPos;

        // Permukaan Air Sawah Kotak
        GameObject waterQuad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        waterQuad.name = $"Air_{plotName}";
        waterQuad.transform.SetParent(plotObj.transform, false);
        waterQuad.transform.localPosition = Vector3.zero;
        waterQuad.transform.localScale = waterScale;
        Collider col = waterQuad.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        if (waterMat != null) waterQuad.GetComponent<Renderer>().sharedMaterial = waterMat;

        // Rumpun Tanaman Padi Realistis Tertata Rapi (Tandur Padi)
        GameObject padiFolder = new GameObject("Rumpun_Padi");
        padiFolder.transform.SetParent(plotObj.transform, false);

        float spanX = waterScale.x * 0.84f;
        float spanZ = waterScale.z * 0.82f;

        float stepX = spanX / Mathf.Max(1, rowsX - 1);
        float stepZ = spanZ / Mathf.Max(1, rowsZ - 1);

        float startX = -spanX * 0.5f;
        float startZ = -spanZ * 0.5f;

        for (int ix = 0; ix < rowsX; ix++)
        {
            for (int iz = 0; iz < rowsZ; iz++)
            {
                float px = startX + ix * stepX + Mathf.Sin(ix * 3.1f + iz * 1.7f) * 0.15f;
                float pz = startZ + iz * stepZ + Mathf.Cos(iz * 2.3f + ix * 1.1f) * 0.15f;

                // Bangun Rumpun Padi Realistis menggunakan Mesh teroptimasi
                GameObject clump = new GameObject($"Rumpun_{ix}_{iz}");
                clump.transform.SetParent(padiFolder.transform, false);
                // Menancap di lumpur dasar sedikit di bawah permukaan air
                clump.transform.localPosition = new Vector3(px, 0.02f, pz);

                float sVar = Random.Range(0.88f, 1.14f);
                clump.transform.localScale = new Vector3(sVar, sVar * Random.Range(0.95f, 1.1f), sVar);
                clump.transform.localRotation = Quaternion.Euler(Random.Range(-4f, 4f), (ix * 47f + iz * 83f) % 360f, Random.Range(-4f, 4f));

                if (padiMesh != null)
                {
                    MeshFilter mf = clump.AddComponent<MeshFilter>();
                    mf.sharedMesh = padiMesh;

                    MeshRenderer mr = clump.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = padiMat;
                }
            }
        }
    }

    /// <summary>
    /// Menghasilkan Mesh Rumpun Padi Realistis dengan 10 helai daun padi organik melengkung
    /// dan 4 malai bulir padi yang menguning merunduk secara anggun.
    /// Dilengkapi vertex color gradasi dari hijau pekat pangkal ke hijau segar hingga kuning keemasan di ujung.
    /// </summary>
    public static Mesh GetOrCreateRealisticPadiMesh()
    {
        if (!AssetDatabase.IsValidFolder(MeshDir))
        {
            AssetDatabase.CreateFolder("Assets/CUSTOM", "Mesh");
        }

        string path = $"{MeshDir}/Mesh_Rumpun_Padi_Realistic.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m == null)
        {
            m = new Mesh { name = "Mesh_Rumpun_Padi_Realistic" };
            AssetDatabase.CreateAsset(m, path);
        }
        m.Clear();

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<Color> colors = new List<Color>();
        List<int> tris = new List<int>();

        // 1. 10 Helai Daun Padi Melengkung Menyebar (Fountain arching leaves)
        int leafCount = 10;
        for (int i = 0; i < leafCount; i++)
        {
            float angle = (i * 360f / leafCount + Mathf.Sin(i * 2.3f) * 12f) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 right = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 0.042f;

            float leafH = 0.58f + Mathf.Cos(i * 1.7f) * 0.08f;
            float archRadius = 0.28f + Mathf.Sin(i * 2.1f) * 0.06f;

            // 4 titik kurva: Pangkal -> Batang Bawah -> Lengkungan Daun -> Ujung Merunduk
            Vector3 p0 = Vector3.zero;
            Vector3 p1 = dir * (archRadius * 0.20f) + Vector3.up * (leafH * 0.40f);
            Vector3 p2 = dir * (archRadius * 0.75f) + Vector3.up * (leafH * 0.90f);
            Vector3 p3 = dir * (archRadius * 1.25f) + Vector3.up * (leafH * 0.62f); // Menjuntai merunduk ke bawah

            AddRibbonSegment(verts, norms, uvs, colors, tris, p0, p1, right * 0.9f, right * 0.8f, 0.0f, 0.35f,
                new Color(0.22f, 0.48f, 0.14f), new Color(0.36f, 0.62f, 0.18f));
            AddRibbonSegment(verts, norms, uvs, colors, tris, p1, p2, right * 0.8f, right * 0.5f, 0.35f, 0.75f,
                new Color(0.36f, 0.62f, 0.18f), new Color(0.55f, 0.72f, 0.20f));
            AddRibbonSegment(verts, norms, uvs, colors, tris, p2, p3, right * 0.5f, right * 0.05f, 0.75f, 1.0f,
                new Color(0.55f, 0.72f, 0.20f), new Color(0.78f, 0.76f, 0.26f));
        }

        // 2. 4 Malai Bulir Padi Emas Merunduk (Golden Heavy Rice Panicles)
        int panicleCount = 4;
        for (int p = 0; p < panicleCount; p++)
        {
            float pAngle = (p * 90f + 25f + Mathf.Cos(p * 3.1f) * 15f) * Mathf.Deg2Rad;
            Vector3 pDir = new Vector3(Mathf.Cos(pAngle), 0f, Mathf.Sin(pAngle));
            Vector3 pRight = new Vector3(-Mathf.Sin(pAngle), 0f, Mathf.Cos(pAngle)) * 0.038f;

            Vector3 v0 = Vector3.up * 0.25f;
            Vector3 v1 = pDir * 0.14f + Vector3.up * 0.65f;
            Vector3 v2 = pDir * 0.32f + Vector3.up * 0.74f;
            Vector3 v3 = pDir * 0.48f + Vector3.up * 0.50f; // Bulir berisi penuh merunduk ke bawah

            // Batang malai tengah
            AddRibbonSegment(verts, norms, uvs, colors, tris, v0, v1, pRight * 0.5f, pRight * 0.5f, 0.0f, 0.45f,
                new Color(0.38f, 0.58f, 0.18f), new Color(0.62f, 0.68f, 0.22f));
            // Bulir-bulir gabah padi tebal menguning
            AddRibbonSegment(verts, norms, uvs, colors, tris, v1, v2, pRight * 0.5f, pRight * 1.3f, 0.45f, 0.80f,
                new Color(0.65f, 0.70f, 0.24f), new Color(0.86f, 0.80f, 0.28f));
            AddRibbonSegment(verts, norms, uvs, colors, tris, v2, v3, pRight * 1.3f, pRight * 0.25f, 0.80f, 1.0f,
                new Color(0.86f, 0.80f, 0.28f), new Color(0.94f, 0.84f, 0.32f));
        }

        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetColors(colors);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    private static void AddRibbonSegment(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<Color> colors, List<int> tris,
        Vector3 a, Vector3 b, Vector3 rightA, Vector3 rightB, float vStart, float vEnd, Color colA, Color colB)
    {
        int start = verts.Count;
        Vector3 normal = Vector3.Cross(b - a, (rightA + rightB) * 0.5f).normalized;
        if (normal == Vector3.zero) normal = Vector3.up;

        verts.Add(a - rightA);
        verts.Add(a + rightA);
        verts.Add(b - rightB);
        verts.Add(b + rightB);

        norms.Add(normal);
        norms.Add(normal);
        norms.Add(normal);
        norms.Add(normal);

        uvs.Add(new Vector2(0f, vStart));
        uvs.Add(new Vector2(1f, vStart));
        uvs.Add(new Vector2(0f, vEnd));
        uvs.Add(new Vector2(1f, vEnd));

        colors.Add(colA);
        colors.Add(colA);
        colors.Add(colB);
        colors.Add(colB);

        // Muka depan
        tris.Add(start);
        tris.Add(start + 2);
        tris.Add(start + 1);

        tris.Add(start + 1);
        tris.Add(start + 2);
        tris.Add(start + 3);

        // Muka belakang (Double-sided)
        tris.Add(start);
        tris.Add(start + 1);
        tris.Add(start + 2);

        tris.Add(start + 1);
        tris.Add(start + 3);
        tris.Add(start + 2);
    }

    private static void BuildGubukSawah(Transform parent, Vector3 pos, Material bambooMat, Material woodMat, Material thatchMat)
    {
        GameObject gubuk = new GameObject("Gubuk_Sawah_Petani");
        gubuk.transform.SetParent(parent, false);
        gubuk.transform.position = pos;
        gubuk.transform.rotation = Quaternion.Euler(0f, 25f, 0f);

        // 4 Tiang Bambu Utama
        Vector3[] poleOffsets = new Vector3[]
        {
            new Vector3(-1.4f, 1.3f, -1.1f),
            new Vector3(-1.4f, 1.3f, 1.1f),
            new Vector3(1.4f, 1.3f, -1.1f),
            new Vector3(1.4f, 1.3f, 1.1f)
        };

        for (int p = 0; p < poleOffsets.Length; p++)
        {
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = $"Tiang_Bambu_{p + 1}";
            pole.transform.SetParent(gubuk.transform, false);
            pole.transform.localPosition = poleOffsets[p];
            pole.transform.localScale = new Vector3(0.12f, 1.3f, 0.12f);
            if (bambooMat != null) pole.GetComponent<Renderer>().sharedMaterial = bambooMat;
        }

        // Lantai Panggung Kayu (0.65m di atas pematang)
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Lantai_Bambu_Panggung";
        floor.transform.SetParent(gubuk.transform, false);
        floor.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        floor.transform.localScale = new Vector3(3.1f, 0.12f, 2.5f);
        if (woodMat != null) floor.GetComponent<Renderer>().sharedMaterial = woodMat;

        // Atap Jerami Miring Tradisional (Gable / Pelana Thatch Roof)
        GameObject roofLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roofLeft.name = "Atap_Jerami_Kiri";
        roofLeft.transform.SetParent(gubuk.transform, false);
        roofLeft.transform.localPosition = new Vector3(-0.95f, 2.85f, 0f);
        roofLeft.transform.localRotation = Quaternion.Euler(0f, 0f, 32f);
        roofLeft.transform.localScale = new Vector3(2.1f, 0.14f, 3.0f);
        if (thatchMat != null) roofLeft.GetComponent<Renderer>().sharedMaterial = thatchMat;

        GameObject roofRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roofRight.name = "Atap_Jerami_Kanan";
        roofRight.transform.SetParent(gubuk.transform, false);
        roofRight.transform.localPosition = new Vector3(0.95f, 2.85f, 0f);
        roofRight.transform.localRotation = Quaternion.Euler(0f, 0f, -32f);
        roofRight.transform.localScale = new Vector3(2.1f, 0.14f, 3.0f);
        if (thatchMat != null) roofRight.GetComponent<Renderer>().sharedMaterial = thatchMat;

        // Bangku Sandaran Bambu
        GameObject bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bench.name = "Bangku_Istirahat_Petani";
        bench.transform.SetParent(gubuk.transform, false);
        bench.transform.localPosition = new Vector3(0f, 0.95f, -0.85f);
        bench.transform.localScale = new Vector3(2.4f, 0.28f, 0.45f);
        if (woodMat != null) bench.GetComponent<Renderer>().sharedMaterial = woodMat;

        // Caping Petani Bambu (Conical Farmer Hat)
        GameObject caping = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        caping.name = "Topi_Caping_Petani";
        caping.transform.SetParent(gubuk.transform, false);
        caping.transform.localPosition = new Vector3(-1.35f, 1.25f, -0.95f);
        caping.transform.localRotation = Quaternion.Euler(55f, 15f, 0f);
        caping.transform.localScale = new Vector3(0.48f, 0.04f, 0.48f);
        Collider capCol = caping.GetComponent<Collider>();
        if (capCol != null) Object.DestroyImmediate(capCol);
        if (bambooMat != null) caping.GetComponent<Renderer>().sharedMaterial = bambooMat;

        // Lentera gantung kecil
        GameObject lantern = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lantern.name = "Lentera_Gubuk";
        lantern.transform.SetParent(gubuk.transform, false);
        lantern.transform.localPosition = new Vector3(0f, 2.35f, 0f);
        lantern.transform.localScale = new Vector3(0.18f, 0.25f, 0.18f);
        Collider lCol = lantern.GetComponent<Collider>();
        if (lCol != null) Object.DestroyImmediate(lCol);
        Material lanternMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Lampu Redup.mat");
        if (lanternMat == null) lanternMat = woodMat;
        if (lanternMat != null) lantern.GetComponent<Renderer>().sharedMaterial = lanternMat;
    }

    // =========================================================================
    // MATERIAL CREATORS & HELPERS
    // =========================================================================
    public static Material GetOrCreateWaterMaterial(string name, Color tintColor, float smoothness, float metallic)
    {
        string path = $"{MaterialDir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader standardShader = Shader.Find("Standard");
            mat = new Material(standardShader);
            mat.name = name;

            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;

            mat.SetColor("_Color", tintColor);
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
        else
        {
            mat.SetFloat("_Mode", 3f);
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetColor("_Color", tintColor);
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    public static Material GetOrCreateLilyPadMaterial()
    {
        string path = $"{MaterialDir}/M_Daun_Teratai.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.name = "M_Daun_Teratai";
            mat.SetColor("_Color", new Color(0.14f, 0.42f, 0.18f, 1f));
            mat.SetFloat("_Glossiness", 0.65f);
            mat.SetFloat("_Metallic", 0.05f);
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }

    public static Material GetOrCreatePadiMaterial()
    {
        string path = $"{MaterialDir}/M_Padi_Karthulia.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.name = "M_Padi_Karthulia";
            mat.SetColor("_Color", new Color(0.48f, 0.65f, 0.22f, 1f));
            mat.SetFloat("_Glossiness", 0.25f);
            mat.SetFloat("_Metallic", 0.0f);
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

    public static Material GetOrCreateBambooMaterial()
    {
        string path = $"{MaterialDir}/M_Bambu_Karthulia.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.name = "M_Bambu_Karthulia";
            mat.SetColor("_Color", new Color(0.68f, 0.62f, 0.38f, 1f));
            mat.SetFloat("_Glossiness", 0.40f);
            mat.SetFloat("_Metallic", 0.0f);
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }

    public static Material GetOrCreateThatchMaterial()
    {
        string path = $"{MaterialDir}/M_Atap_Jerami.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.name = "M_Atap_Jerami";
            mat.SetColor("_Color", new Color(0.48f, 0.40f, 0.28f, 1f));
            mat.SetFloat("_Glossiness", 0.15f);
            mat.SetFloat("_Metallic", 0.0f);
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }

    public static Material GetOrCreateOpaqueMaterial(string name, Color color, float smoothness, float metallic)
    {
        string path = $"{MaterialDir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.name = name;
            mat.SetColor("_Color", color);
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }
}
#endif
