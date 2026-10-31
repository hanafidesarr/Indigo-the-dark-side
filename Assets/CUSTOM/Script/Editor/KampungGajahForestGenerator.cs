#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class KampungGajahForestGenerator
{
    private const string ScenePath = "Assets/HorrorEyes/HE Project/Scenes/Kampung_Gajah.unity";
    private const string TerrainDataDir = "Assets/CUSTOM/Terrain";
    private const string TerrainDataAssetPath = "Assets/CUSTOM/Terrain/KampungGajah_TerrainData.asset";
    private const string MaterialDir = "Assets/CUSTOM/Material";
    private const string TextureDir = "Assets/CUSTOM/Texture";

    // Dimensi Hutan Kampung Gajah (Skala Luas 300x300m)
    private const float MapSize = 300f;
    private const float MapHeight = 32f;
    private const int TerrainResolution = 257; // 256 + 1 (Optimal & Halus untuk 300m)
    private const int AlphamapResolution = 256;
    private const int DetailResolution = 256;

    // Koordinat Segmen Jaringan Jalan Setapak (Trail Network) di Hutan Luas 300x300m
    private static readonly Vector2[] MainRoad = new Vector2[]
    {
        new Vector2(35f, 35f),   // Spawn point awal
        new Vector2(70f, 60f),
        new Vector2(115f, 95f),
        new Vector2(150f, 150f), // Pertigaan Hutan Pusat
        new Vector2(200f, 190f),
        new Vector2(245f, 235f),
        new Vector2(275f, 275f)  // Ujung Hutan / Gerbang Misterius
    };

    private static readonly Vector2[] LeftTrail = new Vector2[]
    {
        new Vector2(70f, 60f),
        new Vector2(48f, 115f),
        new Vector2(45f, 175f),  // Lembah Hutan Beringin Angker
        new Vector2(90f, 225f),
        new Vector2(150f, 150f)
    };

    private static readonly Vector2[] RightTrail = new Vector2[]
    {
        new Vector2(115f, 95f),
        new Vector2(175f, 75f),  // Titik Api Kebakaran Utama 1
        new Vector2(235f, 110f), // Titik Api Kebakaran Utama 2
        new Vector2(255f, 175f),
        new Vector2(200f, 190f)
    };

    private static readonly Vector2[] SouthSecretTrail = new Vector2[]
    {
        new Vector2(175f, 75f),
        new Vector2(225f, 45f),  // Situs/Kemah Terbakar Selatan
        new Vector2(265f, 65f)
    };

    // Titik-titik Kobaran Api Kebakaran Hutan di Seluruh Area 300x300m
    private static readonly Vector3[] FireCenters = new Vector3[]
    {
        new Vector3(175f, 0f, 75f),  // Api Utama 1 (Lembah Api Besar)
        new Vector3(235f, 0f, 110f), // Api Utama 2 (Pohon Tumbang Hangus)
        new Vector3(225f, 0f, 45f),  // Kemah Terbakar Selatan
        new Vector3(255f, 0f, 175f), // Api Persimpangan Timur
        new Vector3(90f, 0f, 225f),  // Api Lereng Barat
        new Vector3(245f, 0f, 235f)  // Api Dekat Gerbang Ujung Hutan
    };

    // [MenuItem("Nightmare Nusantara/Transform Kampung Gajah to Burning Forest")]
    public static void TransformToBurningForest()
    {
        Debug.Log("[KampungGajah] Memulai transformasi scene Kampung_Gajah menjadi Hutan Terbakar yang dioptimasi dan berkualitas tinggi...");

        // 1. Buka Scene Kampung_Gajah jika belum aktif
        Scene currentScene = SceneManager.GetActiveScene();
        if (currentScene.path != ScenePath)
        {
            currentScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // 2. Setup Terrain Data & Kontur Alam
        Terrain terrain = SetupForestTerrain();

        // 3. Bersihkan Mesh-mesh Lama yang Redundant
        OptimizeOldSceneObjects();

        // 4. Setup Pepohonan Berkualitas Tinggi via Fitur Terrain (3D Full View)
        SetupTerrainTrees(terrain);

        // 5. Setup Rumput Terrain yang Rimbun
        SetupTerrainDetails(terrain);

        // 6. Setup Batu & Semak Dekoratif High-Quality di Pinggir Jalan
        SetupRoadsideRocksAndBushes(terrain);

        // 7. Setup Efek Hutan Terbakar Nyata (Api Berkobar, Pohon Tumbang, Asap, Bara Melayang)
        SetupBurningForestParticles(terrain);

        // 8. Setup Pencahayaan Horror & Kabut Asap Tebal
        SetupAtmosphereAndLighting();

        // 9. Setup Pembatas Map (Invisible Boundaries)
        SetupBoundaries(terrain.transform);

        // 10. Setup Player dan UI Controls di Awal Jalan Setapak
        SetupPlayerAndControls(terrain);

        // 11. Tandai scene dirty dan simpan
        EditorSceneManager.MarkSceneDirty(currentScene);
        EditorSceneManager.SaveScene(currentScene);

        Debug.Log("[KampungGajah] Transformasi Hutan Terbakar Selesai! Scene siap di-test.");
        EditorUtility.DisplayDialog("Sukses", "Scene Kampung_Gajah berhasil ditransformasi menjadi Hutan Terbakar!\n\n• Pohon 3D Full LOD (bukan PS1/retro gepeng)\n• Rumput rimbun & batu tebing berkualitas tinggi\n• Efek api menyala, batang kayu hangus, asap pekat & bara melayang\n• Jalan setapak telah terbuka dan pemain siap dimainkan.", "OK");
    }

    private static Terrain SetupForestTerrain()
    {
        GameObject terrainGO = GameObject.Find("Terrain");
        Terrain terrain = null;
        if (terrainGO != null)
        {
            terrain = terrainGO.GetComponent<Terrain>();
        }

        TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataAssetPath);
        if (terrainData == null)
        {
            terrainData = new TerrainData();
            AssetDatabase.CreateAsset(terrainData, TerrainDataAssetPath);
        }

        terrainData.heightmapResolution = TerrainResolution;
        terrainData.size = new Vector3(MapSize, MapHeight, MapSize);

        // Heightmap: bukit bergelombang alami dan jalan setapak yang mulus
        float[,] heights = new float[TerrainResolution, TerrainResolution];
        for (int y = 0; y < TerrainResolution; y++)
        {
            for (int x = 0; x < TerrainResolution; x++)
            {
                float worldX = (float)x / (TerrainResolution - 1) * MapSize;
                float worldZ = (float)y / (TerrainResolution - 1) * MapSize;

                float n1 = Mathf.PerlinNoise(worldX * 0.022f + 12.3f, worldZ * 0.022f + 12.3f) * 0.16f;
                float n2 = Mathf.PerlinNoise(worldX * 0.055f + 30.1f, worldZ * 0.055f + 30.1f) * 0.06f;
                float baseHeight = 0.07f + n1 + n2;

                // Ratakan ketinggian di jalur jalan setapak
                float roadDist = GetDistanceToRoadNetwork(worldX, worldZ);
                if (roadDist < 6.0f)
                {
                    float roadBlend = Mathf.Clamp01(roadDist / 6.0f);
                    float roadFlatHeight = 0.10f;
                    baseHeight = Mathf.Lerp(roadFlatHeight, baseHeight, roadBlend);
                }

                // Dinding tebing alami di tepi map (20m dari batas)
                float edgeX = Mathf.Min(worldX, MapSize - worldX);
                float edgeZ = Mathf.Min(worldZ, MapSize - worldZ);
                float edgeDist = Mathf.Min(edgeX, edgeZ);
                if (edgeDist < 20f)
                {
                    float edgeRise = Mathf.Pow((20f - edgeDist) / 20f, 2f) * 0.40f;
                    baseHeight += edgeRise;
                }

                heights[y, x] = Mathf.Clamp(baseHeight, 0.02f, 0.95f);
            }
        }
        terrainData.SetHeights(0, 0, heights);

        SetupTerrainLayers(terrainData);

        if (terrainGO == null)
        {
            terrainGO = Terrain.CreateTerrainGameObject(terrainData);
            terrainGO.name = "Terrain";
            terrain = terrainGO.GetComponent<Terrain>();
        }
        else
        {
            terrain.terrainData = terrainData;
            TerrainCollider collider = terrainGO.GetComponent<TerrainCollider>();
            if (collider != null) collider.terrainData = terrainData;
        }

        terrainGO.transform.position = Vector3.zero;

        // Pengaturan Kualitas Visual & Performa Terrain (Skala 300x300m)
        terrain.heightmapPixelError = 3;
        terrain.basemapDistance = 180f;
        terrain.drawInstanced = true;
        terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        terrain.drawTreesAndFoliage = true;

        // Tampilan Pohon 3D Full LOD Skala Luas
        terrain.treeDistance = 350f;
        terrain.treeBillboardDistance = 140f;     // Pohon 3D penuh hingga 140m
        terrain.treeMaximumFullLODCount = 500;     // 500 pohon 3D penuh di sekitar pemain
        terrain.treeCrossFadeLength = 25f;

        // Tampilan Rumput Luas
        terrain.detailObjectDistance = 85f;
        terrain.detailObjectDensity = 0.85f;

        return terrain;
    }

    private static void SetupTerrainLayers(TerrainData terrainData)
    {
        Texture2D forestTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/Texture/forest-floor-terrain_0043_01_S_enl.jpg");
        Texture2D ashTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/Texture/ground.jpg");
        Texture2D roadTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/kampung gajah/Texture/ashpalt-2.jpg");
        Texture2D rockTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/Texture/rock_cave_0031_01_s.jpg");

        TerrainLayer layer0 = CreateOrGetLayer("ForestFloor_Layer", forestTex, new Vector2(4f, 4f));
        TerrainLayer layer1 = CreateOrGetLayer("BurnedAsh_Layer", ashTex, new Vector2(3f, 3f));
        TerrainLayer layer2 = CreateOrGetLayer("TrailRoad_Layer", roadTex, new Vector2(3.5f, 3.5f));
        TerrainLayer layer3 = CreateOrGetLayer("Rock_Layer", rockTex, new Vector2(5f, 5f));

        terrainData.terrainLayers = new TerrainLayer[] { layer0, layer1, layer2, layer3 };

        int res = AlphamapResolution;
        terrainData.alphamapResolution = res;
        float[,,] alphamap = new float[res, res, 4];

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float worldX = (float)x / (res - 1) * MapSize;
                float worldZ = (float)y / (res - 1) * MapSize;
                float u = (float)x / (res - 1);
                float v = (float)y / (res - 1);

                float steepness = terrainData.GetSteepness(u, v);
                float roadDist = GetDistanceToRoadNetwork(worldX, worldZ);
                float fireDist = GetDistanceToNearestFire(worldX, worldZ);

                float roadWeight = 0f;
                if (roadDist < 2.5f) roadWeight = 1f;
                else if (roadDist < 4.2f) roadWeight = Mathf.Clamp01((4.2f - roadDist) / 1.7f);

                float ashWeight = 0f;
                if (fireDist < 14f)
                {
                    ashWeight = Mathf.Clamp01((14f - fireDist) / 14f) * (1f - roadWeight);
                }

                float rockWeight = Mathf.Clamp01((steepness - 20f) / 15f) * (1f - roadWeight);
                float forestWeight = Mathf.Max(0f, 1f - roadWeight - ashWeight - rockWeight);

                float total = forestWeight + ashWeight + roadWeight + rockWeight;
                if (total > 0f)
                {
                    alphamap[y, x, 0] = forestWeight / total;
                    alphamap[y, x, 1] = ashWeight / total;
                    alphamap[y, x, 2] = roadWeight / total;
                    alphamap[y, x, 3] = rockWeight / total;
                }
                else
                {
                    alphamap[y, x, 0] = 1f;
                }
            }
        }
        terrainData.SetAlphamaps(0, 0, alphamap);
    }

    private static TerrainLayer CreateOrGetLayer(string layerName, Texture2D diffuseTex, Vector2 tileSize)
    {
        string path = $"{TerrainDataDir}/{layerName}.terrainlayer";
        TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer == null)
        {
            layer = new TerrainLayer();
            layer.name = layerName;
            layer.diffuseTexture = diffuseTex;
            layer.tileSize = tileSize;
            AssetDatabase.CreateAsset(layer, path);
        }
        return layer;
    }

    private static void SetupTerrainTrees(Terrain terrain)
    {
        TerrainData td = terrain.terrainData;

        // 1. Generate / Muat Koleksi Pohon Baru yang Dioptimasi (Mahoni, Beringin, Transisi Terbakar, Pinus, dll)
        CustomTreeBuilder.GenerateAllTrees();

        string mahoniPath = "Assets/CUSTOM/prefab/Trees_Optimized/Pohon_Mahoni.prefab";
        string beringinPath = "Assets/CUSTOM/prefab/Trees_Optimized/Pohon_Beringin.prefab";
        string transisiPath = "Assets/CUSTOM/prefab/Trees_Optimized/Pohon_Transisi_Terbakar.prefab";
        string burntPath = "Assets/CUSTOM/prefab/Trees_Optimized/Pohon_Hangus_Ringan.prefab";
        string pinePath = "Assets/CUSTOM/prefab/Trees_Optimized/Pohon_Pinus_Ringan.prefab";
        string forestPath = "Assets/CUSTOM/prefab/Trees_Optimized/Pohon_Hutan_Ringan.prefab";

        GameObject mahoniPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(mahoniPath);
        GameObject beringinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(beringinPath);
        GameObject transisiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(transisiPath);
        GameObject burntPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(burntPath);
        GameObject pinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(pinePath);
        GameObject forestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(forestPath);

        List<TreePrototype> protoList = new List<TreePrototype>();

        int mahoniIdx = -1;
        if (mahoniPrefab != null)
        {
            protoList.Add(new TreePrototype { prefab = mahoniPrefab, bendFactor = 0.22f });
            mahoniIdx = protoList.Count - 1;
        }

        int beringinIdx = -1;
        if (beringinPrefab != null)
        {
            protoList.Add(new TreePrototype { prefab = beringinPrefab, bendFactor = 0.12f });
            beringinIdx = protoList.Count - 1;
        }

        int transisiIdx = -1;
        if (transisiPrefab != null)
        {
            protoList.Add(new TreePrototype { prefab = transisiPrefab, bendFactor = 0.10f });
            transisiIdx = protoList.Count - 1;
        }

        int burntIdx = -1;
        if (burntPrefab != null)
        {
            protoList.Add(new TreePrototype { prefab = burntPrefab, bendFactor = 0.05f });
            burntIdx = protoList.Count - 1;
        }

        int pineIdx = -1;
        if (pinePrefab != null)
        {
            protoList.Add(new TreePrototype { prefab = pinePrefab, bendFactor = 0.18f });
            pineIdx = protoList.Count - 1;
        }

        int forestIdx = -1;
        if (forestPrefab != null)
        {
            protoList.Add(new TreePrototype { prefab = forestPrefab, bendFactor = 0.20f });
            forestIdx = protoList.Count - 1;
        }

        if (protoList.Count == 0)
        {
            Debug.LogError("[KampungGajah] Prefab pohon tidak ditemukan!");
            return;
        }

        td.treePrototypes = protoList.ToArray();

        List<TreeInstance> trees = new List<TreeInstance>();
        Random.InitState(889900);

        int candidateCount = 2600; // Skala 300x300m: ~1700 pohon lebat
        for (int i = 0; i < candidateCount; i++)
        {
            float normX = Random.Range(0.04f, 0.96f);
            float normZ = Random.Range(0.04f, 0.96f);
            float worldX = normX * MapSize;
            float worldZ = normZ * MapSize;

            // 1. Jangan tanam pohon di atas jalan setapak
            float roadDist = GetDistanceToRoadNetwork(worldX, worldZ);
            if (roadDist < 3.4f) continue;

            // 2. Jangan tanam pohon tepat di tengah titik api
            float fireDist = GetDistanceToNearestFire(worldX, worldZ);
            if (fireDist < 2.8f) continue;

            float steepness = td.GetSteepness(normX, normZ);
            if (steepness > 35f) continue;

            float densityNoise = Mathf.PerlinNoise(worldX * 0.045f, worldZ * 0.045f);
            if (densityNoise < 0.20f && Random.value > 0.35f) continue;

            TreeInstance tree = new TreeInstance();
            float scale = 1.0f;

            // ZONA 1: Pusat Kebakaran (3m - 7m dari api) -> Pohon Hangus Total
            if (fireDist <= 7.0f && burntIdx >= 0)
            {
                tree.prototypeIndex = burntIdx;
                scale = Random.Range(0.95f, 1.35f);
            }
            // ZONA 2: Transisi Kebakaran (7m - 19m dari api) -> Pohon Transisi Hitam Terbakar
            else if (fireDist <= 19.0f && transisiIdx >= 0)
            {
                tree.prototypeIndex = (Random.value < 0.75f) ? transisiIdx : (burntIdx >= 0 ? burntIdx : transisiIdx);
                scale = Random.Range(1.0f, 1.4f);
            }
            // ZONA 3: Lereng Bukit Curam -> Pohon Pinus Ramping
            else if (steepness > 16f && pineIdx >= 0)
            {
                tree.prototypeIndex = pineIdx;
                scale = Random.Range(1.0f, 1.45f);
            }
            // ZONA 4: Hutan Rimbun Alami -> Campuran Mahoni, Beringin Megah, dan Pohon Hutan
            else
            {
                float typeRoll = Random.value;
                if (typeRoll < 0.12f && beringinIdx >= 0) // 12% Pohon Beringin Raksasa
                {
                    tree.prototypeIndex = beringinIdx;
                    scale = Random.Range(1.15f, 1.60f); // Beringin tampak megah dan besar
                }
                else if (typeRoll < 0.60f && mahoniIdx >= 0) // 48% Pohon Mahoni Lebat
                {
                    tree.prototypeIndex = mahoniIdx;
                    scale = Random.Range(1.0f, 1.45f);
                }
                else if (forestIdx >= 0)
                {
                    tree.prototypeIndex = forestIdx;
                    scale = Random.Range(0.95f, 1.35f);
                }
                else
                {
                    tree.prototypeIndex = 0;
                    scale = 1.0f;
                }
            }

            tree.position = new Vector3(normX, 0f, normZ);
            tree.widthScale = scale;
            tree.heightScale = scale * Random.Range(0.95f, 1.25f);
            tree.color = Color.white;
            tree.lightmapColor = Color.white;

            trees.Add(tree);
        }

        td.SetTreeInstances(trees.ToArray(), true);
        Debug.Log($"[KampungGajah] Berhasil menanam {trees.Count} pohon lebat (Mahoni, Beringin, Transisi Terbakar, Pinus) di Terrain.");
    }

    private static void SetupTerrainDetails(Terrain terrain)
    {
        TerrainData td = terrain.terrainData;

        // 1. Set Detail Resolution TERLEBIH DAHULU agar tidak me-reset layer
        int res = DetailResolution;
        td.SetDetailResolution(res, 16);

        // 2. Pastikan Texture Importer Rumput mendukung transparansi Terrain
        string grassPath = "Assets/CUSTOM/prefab/Accesories/TREE/grass-green/textures/Grass_green.png";
        TextureImporter ti = AssetImporter.GetAtPath(grassPath) as TextureImporter;
        if (ti != null)
        {
            bool needReimport = false;
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; needReimport = true; }
            if (!ti.isReadable) { ti.isReadable = true; needReimport = true; }
            if (needReimport) ti.SaveAndReimport();
        }

        Texture2D grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(grassPath);
        GameObject grassMeshPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/Accesories/TREE/LowPolyGrass1.fbx");

        List<DetailPrototype> detailProtoList = new List<DetailPrototype>();
        int grassBillboardIdx = -1;
        int grassMeshIdx = -1;

        // Prototype 0: Rumput Billboard Hutan Alami
        if (grassTex != null)
        {
            DetailPrototype dpGrass = new DetailPrototype();
            dpGrass.prototypeTexture = grassTex;
            dpGrass.renderMode = DetailRenderMode.GrassBillboard;
            dpGrass.minWidth = 1.3f;
            dpGrass.maxWidth = 2.2f;
            dpGrass.minHeight = 1.0f;
            dpGrass.maxHeight = 1.8f;
            dpGrass.noiseSpread = 0.1f;
            dpGrass.healthyColor = new Color(0.30f, 0.38f, 0.22f); // Hijau lumut hutan
            dpGrass.dryColor = new Color(0.38f, 0.30f, 0.18f);     // Cokelat tanah basah
            detailProtoList.Add(dpGrass);
            grassBillboardIdx = detailProtoList.Count - 1;
        }

        // Prototype 1: Rumput 3D Mesh
        if (grassMeshPrefab != null)
        {
            DetailPrototype dpMesh = new DetailPrototype();
            dpMesh.prototype = grassMeshPrefab;
            dpMesh.usePrototypeMesh = true;
            dpMesh.renderMode = DetailRenderMode.VertexLit;
            dpMesh.minWidth = 1.1f;
            dpMesh.maxWidth = 1.6f;
            dpMesh.minHeight = 0.9f;
            dpMesh.maxHeight = 1.5f;
            dpMesh.noiseSpread = 0.15f;
            dpMesh.healthyColor = new Color(0.32f, 0.40f, 0.24f);
            dpMesh.dryColor = new Color(0.35f, 0.28f, 0.18f);
            detailProtoList.Add(dpMesh);
            grassMeshIdx = detailProtoList.Count - 1;
        }

        // 3. Pasangkan Detail Prototypes
        td.detailPrototypes = detailProtoList.ToArray();

        // 4. Lukis Kepadatan Rumput di Seluruh Hutan (Bersih di Jalan Setapak)
        int[,] billboardLayer = (grassBillboardIdx >= 0) ? new int[res, res] : null;
        int[,] meshLayer = (grassMeshIdx >= 0) ? new int[res, res] : null;

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float worldX = (float)x / (res - 1) * MapSize;
                float worldZ = (float)y / (res - 1) * MapSize;
                float roadDist = GetDistanceToRoadNetwork(worldX, worldZ);
                float fireDist = GetDistanceToNearestFire(worldX, worldZ);

                // Rumput Billboard
                if (billboardLayer != null)
                {
                    if (roadDist < 2.2f)
                    {
                        billboardLayer[y, x] = 0; // Bebas rumput di jalan
                    }
                    else if (fireDist < 6.0f)
                    {
                        billboardLayer[y, x] = (Random.value < 0.2f) ? 1 : 0; // Hangus di dekat api
                    }
                    else
                    {
                        float perlin = Mathf.PerlinNoise(worldX * 0.06f, worldZ * 0.06f);
                        billboardLayer[y, x] = (perlin > 0.28f) ? Random.Range(7, 14) : Random.Range(2, 6);
                    }
                }

                // Rumput Mesh 3D Tambahan di Hutan Lebat
                if (meshLayer != null)
                {
                    if (roadDist < 3.0f || fireDist < 8.0f)
                    {
                        meshLayer[y, x] = 0;
                    }
                    else
                    {
                        float perlin = Mathf.PerlinNoise(worldX * 0.09f + 50f, worldZ * 0.09f + 50f);
                        meshLayer[y, x] = (perlin > 0.45f) ? Random.Range(2, 5) : 0;
                    }
                }
            }
        }

        if (billboardLayer != null) td.SetDetailLayer(0, 0, grassBillboardIdx, billboardLayer);
        if (meshLayer != null) td.SetDetailLayer(0, 0, grassMeshIdx, meshLayer);
        Debug.Log("[KampungGajah] Detail Rumput Rimbun (Billboard & 3D Mesh) berhasil dipasang.");
    }

    private static void SetupRoadsideRocksAndBushes(Terrain terrain)
    {
        // Container khusus untuk Batu 3D & Semak HQ di pinggiran jalan
        GameObject decoRoot = GameObject.Find("[FOREST_DECORATIONS]");
        if (decoRoot != null) Object.DestroyImmediate(decoRoot);
        decoRoot = new GameObject("[FOREST_DECORATIONS]");
        decoRoot.transform.position = Vector3.zero;

        // Prefab Batu dan Semak Berkualitas Tinggi
        GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/ROCK/low-poly-rock-model-asset/source/A111081224_rock.fbx");
        if (rockPrefab == null) rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/rock3.prefab");

        string[] bushPaths = new string[]
        {
            "Assets/YughuesFreeBushes2018/Prefabs/P_Bush01.prefab",
            "Assets/YughuesFreeBushes2018/Prefabs/P_Bush03.prefab",
            "Assets/YughuesFreeBushes2018/Prefabs/Semak-semak.prefab"
        };
        List<GameObject> bushPrefabs = new List<GameObject>();
        foreach (string bp in bushPaths)
        {
            GameObject b = AssetDatabase.LoadAssetAtPath<GameObject>(bp);
            if (b != null) bushPrefabs.Add(b);
        }

        Random.InitState(334455);

        // 1. Tempatkan Batu dalam Gugusan Alami (Rock Clusters) di Bahu Jalan dan Lereng Tebing
        Transform rocksParent = new GameObject("Roadside_Rocks").transform;
        rocksParent.SetParent(decoRoot.transform);

        int rockPlaced = 0;
        for (int c = 0; c < 280 && rockPlaced < 75; c++)
        {
            float wx = Random.Range(15f, MapSize - 15f);
            float wz = Random.Range(15f, MapSize - 15f);
            float roadDist = GetDistanceToRoadNetwork(wx, wz);
            float steepness = terrain.terrainData.GetSteepness(wx / MapSize, wz / MapSize);

            // Letakkan di bahu jalan (2.9m - 4.8m dari as jalan) ATAU di kaki tebing lereng batu
            if ((roadDist >= 2.9f && roadDist <= 4.8f) || (steepness > 22f && roadDist > 2.6f))
            {
                int clusterCount = Random.Range(2, 4);
                for (int k = 0; k < clusterCount && rockPlaced < 75; k++)
                {
                    float offsetX = (k == 0) ? 0f : Random.Range(-1.3f, 1.3f);
                    float offsetZ = (k == 0) ? 0f : Random.Range(-1.3f, 1.3f);
                    Vector3 rockPos = new Vector3(wx + offsetX, 0f, wz + offsetZ);

                    if (GetDistanceToRoadNetwork(rockPos.x, rockPos.z) < 2.5f) continue;

                    float scale = (k == 0) ? Random.Range(0.85f, 1.55f) : Random.Range(0.40f, 0.75f);
                    rockPos.y = terrain.SampleHeight(rockPos) - (scale * 0.20f);

                    GameObject rock = (rockPrefab != null)
                        ? (GameObject)PrefabUtility.InstantiatePrefab(rockPrefab)
                        : GameObject.CreatePrimitive(PrimitiveType.Sphere);

                    rock.name = $"Rock_Cluster_{c + 1}_{k + 1}";
                    rock.transform.SetParent(rocksParent);
                    rock.transform.position = rockPos;

                    rock.transform.rotation = Quaternion.Euler(Random.Range(-5f, 5f), Random.Range(0f, 360f), Random.Range(-5f, 5f));
                    rock.transform.localScale = Vector3.one * scale;
                    rockPlaced++;
                }
            }
        }

        // 2. Tempatkan 120 Semak Rimbun HQ di Sela-sela Hutan & Pinggir Jalan
        if (bushPrefabs.Count > 0)
        {
            Transform bushesParent = new GameObject("Forest_Bushes").transform;
            bushesParent.SetParent(decoRoot.transform);

            int bushPlaced = 0;
            for (int i = 0; i < 700 && bushPlaced < 120; i++)
            {
                float wx = Random.Range(10f, MapSize - 10f);
                float wz = Random.Range(10f, MapSize - 10f);
                float roadDist = GetDistanceToRoadNetwork(wx, wz);
                float fireDist = GetDistanceToNearestFire(wx, wz);

                if (roadDist >= 2.8f && fireDist >= 6.0f)
                {
                    Vector3 pos = new Vector3(wx, 0f, wz);
                    pos.y = terrain.SampleHeight(pos);

                    GameObject selectedBush = bushPrefabs[Random.Range(0, bushPrefabs.Count)];
                    GameObject bush = (GameObject)PrefabUtility.InstantiatePrefab(selectedBush);
                    bush.name = $"Bush_{bushPlaced + 1}";
                    bush.transform.SetParent(bushesParent);
                    bush.transform.position = pos;
                    bush.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                    float bScale = Random.Range(0.85f, 1.35f);
                    bush.transform.localScale = Vector3.one * bScale;
                    bushPlaced++;
                }
            }
        }

        Debug.Log($"[KampungGajah] Berhasil menempatkan {rockPlaced} batu dan semak rimbun HQ di pinggir jalan.");
    }

    private static void SetupBurningForestParticles(Terrain terrain)
    {
        GameObject fxRoot = GameObject.Find("[BURNING_FOREST_FX]");
        if (fxRoot != null) Object.DestroyImmediate(fxRoot);
        fxRoot = new GameObject("[BURNING_FOREST_FX]");
        fxRoot.transform.position = Vector3.zero;

        // Ambil atau buat material partikel yang menyala (Additive & Alpha Blended)
        Material fireMat = GetOrCreateParticleMaterial("Fire_Additive_Mat", true);
        Material smokeMat = GetOrCreateParticleMaterial("Smoke_Blended_Mat", false);
        Texture2D softTex = CreateSoftParticleTexture();
        if (softTex != null)
        {
            if (fireMat != null) fireMat.mainTexture = softTex;
            if (smokeMat != null) smokeMat.mainTexture = softTex;
        }

        // Prefab batang pohon hangus untuk diletakkan di titik api sebagai sumber kebakaran
        GameObject burntTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/Trees_Optimized/Pohon_Hangus_Ringan.prefab")
                                  ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/Accesories/TREE/tree/source/tree2.fbx");
        GameObject transisiTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/Trees_Optimized/Pohon_Transisi_Terbakar.prefab");

        // 1. Buat Kobaran Api Raksasa di Seluruh Titik Pusat Kebakaran Hutan (Wildfire Inferno)
        for (int i = 0; i < FireCenters.Length; i++)
        {
            Vector3 center = FireCenters[i];
            center.y = terrain.SampleHeight(center);

            GameObject fireSite = new GameObject($"FireSite_{i + 1}_Wildfire_Blaze");
            fireSite.transform.SetParent(fxRoot.transform);
            fireSite.transform.position = center;

            // Pohon Berdiri yang Sedang Dilalap Api Raksasa
            GameObject standTreePrefab = (transisiTreePrefab != null && i % 2 == 1) ? transisiTreePrefab : burntTreePrefab;
            if (standTreePrefab != null)
            {
                GameObject burningTree = (GameObject)PrefabUtility.InstantiatePrefab(standTreePrefab);
                burningTree.name = "Engulfed_Standing_Burning_Tree";
                burningTree.transform.SetParent(fireSite.transform);
                burningTree.transform.position = center;
                burningTree.transform.rotation = Quaternion.Euler(Random.Range(-4f, 4f), i * 65f + 15f, Random.Range(-4f, 4f));
                burningTree.transform.localScale = Vector3.one * Random.Range(1.15f, 1.45f);
            }

            // Batang Pohon Tumbang Hangus Terbakar di Sekitar Kobaran
            if (burntTreePrefab != null)
            {
                GameObject burntLog = (GameObject)PrefabUtility.InstantiatePrefab(burntTreePrefab);
                burntLog.name = "Burnt_Tree_Log";
                burntLog.transform.SetParent(fireSite.transform);
                burntLog.transform.position = center + new Vector3(Random.Range(-2.2f, 2.2f), -0.1f, Random.Range(-2.2f, 2.2f));
                burntLog.transform.rotation = Quaternion.Euler(78f, i * 45f + 30f, 0f); // Tumbang miring di atas tanah
                burntLog.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
            }

            // A. KOBARAN API UTAMA RAKSASA (Massive Wildfire Core Inferno)
            GameObject flameGO = new GameObject("Massive_Flame_Particles");
            flameGO.transform.SetParent(fireSite.transform);
            flameGO.transform.position = center + Vector3.up * 0.4f;
            ParticleSystem psFlame = flameGO.AddComponent<ParticleSystem>();

            var mainFlame = psFlame.main;
            mainFlame.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            mainFlame.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 10.5f);
            mainFlame.startSize = new ParticleSystem.MinMaxCurve(7.0f, 14.0f); // Kobaran Api Raksasa 7m - 14m
            mainFlame.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.50f, 0.08f, 0.98f), new Color(1f, 0.92f, 0.25f, 0.98f));
            mainFlame.maxParticles = 140;
            mainFlame.simulationSpace = ParticleSystemSimulationSpace.World;

            var emissionFlame = psFlame.emission;
            emissionFlame.rateOverTime = 75f;

            var shapeFlame = psFlame.shape;
            shapeFlame.shapeType = ParticleSystemShapeType.Cone;
            shapeFlame.angle = 22f;
            shapeFlame.radius = 3.5f;

            var colFlame = psFlame.colorOverLifetime;
            colFlame.enabled = true;
            Gradient gradFlame = new Gradient();
            gradFlame.SetKeys(
                new GradientColorKey[] { 
                    new GradientColorKey(new Color(1f, 0.95f, 0.5f), 0f), 
                    new GradientColorKey(new Color(1f, 0.45f, 0.05f), 0.45f), 
                    new GradientColorKey(new Color(0.65f, 0.10f, 0.02f), 0.85f),
                    new GradientColorKey(new Color(0.15f, 0.05f, 0.02f), 1f)
                },
                new GradientAlphaKey[] { 
                    new GradientAlphaKey(0.98f, 0f), 
                    new GradientAlphaKey(0.95f, 0.4f), 
                    new GradientAlphaKey(0.40f, 0.85f),
                    new GradientAlphaKey(0f, 1f) 
                }
            );
            colFlame.color = gradFlame;

            ParticleSystemRenderer rendFlame = flameGO.GetComponent<ParticleSystemRenderer>();
            if (fireMat != null) rendFlame.material = fireMat;

            // B. LIDAH API MEREMBET DI TANAH (Ground Wildfire Floor Tongues)
            GameObject groundFireGO = new GameObject("Ground_Wildfire_Tongues");
            groundFireGO.transform.SetParent(fireSite.transform);
            groundFireGO.transform.position = center + Vector3.up * 0.15f;
            ParticleSystem psGround = groundFireGO.AddComponent<ParticleSystem>();

            var mainGround = psGround.main;
            mainGround.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            mainGround.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 4.5f);
            mainGround.startSize = new ParticleSystem.MinMaxCurve(4.5f, 8.5f); // Lidah api merambat di tanah
            mainGround.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.40f, 0.05f, 0.95f), new Color(1f, 0.80f, 0.18f, 0.95f));
            mainGround.maxParticles = 80;
            mainGround.simulationSpace = ParticleSystemSimulationSpace.World;

            var emissionGround = psGround.emission;
            emissionGround.rateOverTime = 45f;

            var shapeGround = psGround.shape;
            shapeGround.shapeType = ParticleSystemShapeType.Circle;
            shapeGround.radius = 5.5f;

            var colGround = psGround.colorOverLifetime;
            colGround.enabled = true;
            colGround.color = gradFlame;

            ParticleSystemRenderer rendGround = groundFireGO.GetComponent<ParticleSystemRenderer>();
            if (fireMat != null) rendGround.material = fireMat;

            // C. PANCARAN PERCIKAN BARA API MELAMBUNG TINGGI (Ember Sparks Fountain)
            GameObject sparksGO = new GameObject("Ember_Sparks_Fountain");
            sparksGO.transform.SetParent(fireSite.transform);
            sparksGO.transform.position = center + Vector3.up * 1.5f;
            ParticleSystem psSparks = sparksGO.AddComponent<ParticleSystem>();

            var mainSparks = psSparks.main;
            mainSparks.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 4.8f);
            mainSparks.startSpeed = new ParticleSystem.MinMaxCurve(9.0f, 19.0f); // Melambung 15m - 25m ke atas
            mainSparks.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.45f);
            mainSparks.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.70f, 0.15f, 0.98f), new Color(1f, 0.95f, 0.40f, 0.98f));
            mainSparks.maxParticles = 110;
            mainSparks.simulationSpace = ParticleSystemSimulationSpace.World;

            var emissionSparks = psSparks.emission;
            emissionSparks.rateOverTime = 40f;

            var shapeSparks = psSparks.shape;
            shapeSparks.shapeType = ParticleSystemShapeType.Cone;
            shapeSparks.angle = 18f;
            shapeSparks.radius = 2.2f;

            ParticleSystemRenderer rendSparks = sparksGO.GetComponent<ParticleSystemRenderer>();
            if (fireMat != null) rendSparks.material = fireMat;

            // D. KEPEKATAN ASAP RAKSASA MENJULANG (Giant Dark Smoke Column - 50 Meter)
            GameObject smokeGO = new GameObject("Giant_Smoke_Column");
            smokeGO.transform.SetParent(fireSite.transform);
            smokeGO.transform.position = center + Vector3.up * 1.2f;
            ParticleSystem psSmoke = smokeGO.AddComponent<ParticleSystem>();

            var mainSmoke = psSmoke.main;
            mainSmoke.startLifetime = new ParticleSystem.MinMaxCurve(9.0f, 15.0f);
            mainSmoke.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 9.0f);
            mainSmoke.startSize = new ParticleSystem.MinMaxCurve(10.0f, 24.0f); // Asap raksasa 10m - 24m
            mainSmoke.startColor = new Color(0.12f, 0.10f, 0.09f, 0.75f);     // Asap hitam pekat pelepasan jelaga
            mainSmoke.maxParticles = 75;
            mainSmoke.simulationSpace = ParticleSystemSimulationSpace.World;

            var emissionSmoke = psSmoke.emission;
            emissionSmoke.rateOverTime = 22f;

            var shapeSmoke = psSmoke.shape;
            shapeSmoke.shapeType = ParticleSystemShapeType.Cone;
            shapeSmoke.angle = 28f;
            shapeSmoke.radius = 4.0f;

            var colSmoke = psSmoke.colorOverLifetime;
            colSmoke.enabled = true;
            Gradient gradSmoke = new Gradient();
            gradSmoke.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(0.18f, 0.12f, 0.08f), 0f), new GradientColorKey(new Color(0.10f, 0.09f, 0.08f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            colSmoke.color = gradSmoke;

            ParticleSystemRenderer rendSmoke = smokeGO.GetComponent<ParticleSystemRenderer>();
            if (smokeMat != null) rendSmoke.material = smokeMat;

            // E. CAHAYA API DINAMIS RAKSASA (Massive Dynamic Wildfire Light)
            GameObject lightGO = new GameObject("Fire_Dynamic_Light");
            lightGO.transform.SetParent(fireSite.transform);
            lightGO.transform.position = center + Vector3.up * 2.5f;
            Light fireLight = lightGO.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.48f, 0.12f);
            fireLight.range = 42f;       // Menerangi radius 42 meter
            fireLight.intensity = 6.0f;  // Api berkobar terang
            fireLight.shadows = LightShadows.None;

            System.Type flickerType = System.Type.GetType("FireLightFlicker, Assembly-CSharp") ?? System.Type.GetType("FireLightFlicker");
            if (flickerType != null) lightGO.AddComponent(flickerType);
        }

        // 2. Partikel Bara Api Melayang di Udara Seluruh Area Hutan (Floating Embers & Sparks)
        GameObject embersGO = new GameObject("Floating_Embers_Over_Forest");
        embersGO.transform.SetParent(fxRoot.transform);
        embersGO.transform.position = new Vector3(MapSize * 0.5f, 8f, MapSize * 0.5f);

        ParticleSystem psEmbers = embersGO.AddComponent<ParticleSystem>();
        var mainEmbers = psEmbers.main;
        mainEmbers.startLifetime = 8.5f;
        mainEmbers.startSpeed = 0.8f;
        mainEmbers.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
        mainEmbers.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.60f, 0.10f, 0.95f), new Color(1f, 0.95f, 0.35f, 0.95f));
        mainEmbers.maxParticles = 350; // Skala 300x300m
        mainEmbers.simulationSpace = ParticleSystemSimulationSpace.World;

        var emissionEmbers = psEmbers.emission;
        emissionEmbers.rateOverTime = 50f;

        var shapeEmbers = psEmbers.shape;
        shapeEmbers.shapeType = ParticleSystemShapeType.Box;
        shapeEmbers.scale = new Vector3(MapSize * 0.92f, 20f, MapSize * 0.92f);

        // PERBAIKAN: Semua kurva velocityOverLifetime HARUS menggunakan mode yang sama (TwoConstants)
        var velEmbers = psEmbers.velocityOverLifetime;
        velEmbers.enabled = true;
        velEmbers.x = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);   // Hanyut tertiup angin ke timur
        velEmbers.y = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);   // Mengapung pelan ke atas
        velEmbers.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f); // Gerak acak lembut

        ParticleSystemRenderer rendEmbers = embersGO.GetComponent<ParticleSystemRenderer>();
        if (fireMat != null) rendEmbers.material = fireMat;

        Debug.Log("[KampungGajah] Kobaran Api Raksasa (Wildfire), Lidah Api Tanah, Asap Menjulang 50m, dan Pancaran Bara Api berhasil dibuat.");
    }

    private static Material GetOrCreateParticleMaterial(string matName, bool isAdditive)
    {
        if (!AssetDatabase.IsValidFolder("Assets/CUSTOM")) AssetDatabase.CreateFolder("Assets", "CUSTOM");
        if (!AssetDatabase.IsValidFolder(MaterialDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Material");

        string path = $"{MaterialDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = null;
            if (isAdditive)
            {
                shader = Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            }
            else
            {
                shader = Shader.Find("Mobile/Particles/Alpha Blended") ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            }

            mat = new Material(shader);
            mat.name = matName;
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    private static Texture2D CreateSoftParticleTexture()
    {
        if (!AssetDatabase.IsValidFolder(TextureDir)) AssetDatabase.CreateFolder("Assets/CUSTOM", "Texture");

        string path = $"{TextureDir}/SoftParticle_Glow.png";
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null)
        {
            int res = 64;
            tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(res * 0.5f, res * 0.5f);
            float radius = res * 0.5f;

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(1f - (dist / radius));
                    alpha = Mathf.Pow(alpha, 1.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            System.IO.File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path);
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        return tex;
    }

    private static void SetupAtmosphereAndLighting()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.030f;
        RenderSettings.fogColor = new Color(0.09f, 0.06f, 0.05f); // Kabut malam gelap bernuansa asap kebakaran
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientSkyColor = new Color(0.12f, 0.10f, 0.09f);

        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        Light dirLight = null;
        foreach (Light l in lights)
        {
            if (l.type == LightType.Directional)
            {
                dirLight = l;
                break;
            }
        }

        if (dirLight == null)
        {
            GameObject lightGO = new GameObject("Moonlight");
            dirLight = lightGO.AddComponent<Light>();
            dirLight.type = LightType.Directional;
        }

        dirLight.transform.rotation = Quaternion.Euler(38f, 135f, 0f);
        dirLight.color = new Color(0.22f, 0.24f, 0.30f);
        dirLight.intensity = 0.40f;
        dirLight.shadows = LightShadows.Hard;
    }

    private static void SetupBoundaries(Transform parent)
    {
        GameObject oldBounds = GameObject.Find("[BOUNDARIES]");
        if (oldBounds != null) Object.DestroyImmediate(oldBounds);

        Transform boundsParent = new GameObject("[BOUNDARIES]").transform;
        boundsParent.SetParent(parent);

        float size = MapSize;
        float height = 35f;
        float thickness = 2f;

        CreateWall(boundsParent, new Vector3(size * 0.5f, height * 0.5f, 0f), new Vector3(size, height, thickness), "Wall_South");
        CreateWall(boundsParent, new Vector3(size * 0.5f, height * 0.5f, size), new Vector3(size, height, thickness), "Wall_North");
        CreateWall(boundsParent, new Vector3(0f, height * 0.5f, size * 0.5f), new Vector3(thickness, height, size), "Wall_West");
        CreateWall(boundsParent, new Vector3(size, height * 0.5f, size * 0.5f), new Vector3(thickness, height, size), "Wall_East");
    }

    private static void CreateWall(Transform parent, Vector3 pos, Vector3 size, string name)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent);
        wall.transform.position = pos;
        BoxCollider col = wall.AddComponent<BoxCollider>();
        col.size = size;
    }

    private static void SetupPlayerAndControls(Terrain terrain)
    {
        GameObject playerInstance = GameObject.Find("Player");
        if (playerInstance == null)
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HorrorEyes/HE Project/Resources/Player.prefab");
            if (playerPrefab != null)
            {
                playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                playerInstance.name = "Player";
            }
        }

        if (playerInstance != null)
        {
            Vector3 spawnPos = new Vector3(35f, 0f, 35f);
            spawnPos.y = terrain.SampleHeight(spawnPos) + 1.2f;
            playerInstance.transform.position = spawnPos;
            playerInstance.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
        }

        GameObject gmInstance = GameObject.Find("GameManager");
        if (gmInstance == null)
        {
            GameObject gmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HorrorEyes/HE Project/Resources/GameManager.prefab");
            if (gmPrefab != null)
            {
                gmInstance = (GameObject)PrefabUtility.InstantiatePrefab(gmPrefab);
                gmInstance.name = "GameManager";
            }
        }

        if (gmInstance != null && playerInstance != null)
        {
            GameControll gc = gmInstance.GetComponentInChildren<GameControll>();
            PlayerController pc = playerInstance.GetComponent<PlayerController>();

            if (gc != null && pc != null)
            {
                gc.player = pc;
                pc.gameControll = gc;

                Transform[] allChildren = gmInstance.GetComponentsInChildren<Transform>(true);
                foreach (Transform child in allChildren)
                {
                    if (child.name == "JoystickMovement" && gc.joystickController == null)
                    {
                        gc.joystickController = child.gameObject;
                    }
                    else if (child.name == "TurnAndLookTouchpad" && gc.touchpadController == null)
                    {
                        gc.touchpadController = child.gameObject;
                    }
                    else if (child.name == "VolumeSlider" && gc.volumeSlider == null)
                    {
                        gc.volumeSlider = child.GetComponent<UnityEngine.UI.Slider>();
                    }
                    else if (child.name == "SensitivitySlider" && gc.sensitivitySlider == null)
                    {
                        gc.sensitivitySlider = child.GetComponent<UnityEngine.UI.Slider>();
                    }
                    else if (child.name == "PauseMenu" && gc.pausePanel == null)
                    {
                        gc.pausePanel = child.gameObject;
                    }
                    else if (child.name == "StartCutscenePrint" && gc.m_cutscenePanel == null)
                    {
                        gc.m_cutscenePanel = child.gameObject;
                    }
                    else if (child.name == "RunArrows" && pc.m_runArrownImage == null)
                    {
                        pc.m_runArrownImage = child.gameObject;
                    }
                    else if (child.name == "RunBar" && pc.m_staminaBar == null)
                    {
                        pc.m_staminaBar = child.GetComponent<UnityEngine.UI.Image>();
                    }
                }

                pc.m_stamina = 100f;
                pc.m_maxStamina = 100f;
                pc.m_staminaConsumptionSpeed = 40f;
                pc.m_staminaRecoverySpeed = 5f;
                pc.baseStaminaRecoverySpeed = 100f;

                gc.m_cutsceneText = "";
                if (gc.m_cutscenePanel != null) gc.m_cutscenePanel.SetActive(false);

                EditorUtility.SetDirty(pc);
                EditorUtility.SetDirty(gc);
            }
        }
    }

    private static void OptimizeOldSceneObjects()
    {
        string[] redundantNames = new string[] { "Plane", "Cylinder", "Cylinder (1)", "BOX COLLIDER" };
        foreach (string name in redundantNames)
        {
            GameObject go = GameObject.Find(name);
            if (go != null)
            {
                go.SetActive(false);
            }
        }
    }

    private static float GetDistanceToRoadNetwork(float x, float z)
    {
        Vector2 pt = new Vector2(x, z);
        float d1 = GetDistanceToPolyline(pt, MainRoad);
        float d2 = GetDistanceToPolyline(pt, LeftTrail);
        float d3 = GetDistanceToPolyline(pt, RightTrail);
        float d4 = GetDistanceToPolyline(pt, SouthSecretTrail);
        return Mathf.Min(Mathf.Min(d1, d2), Mathf.Min(d3, d4));
    }

    private static float GetDistanceToPolyline(Vector2 pt, Vector2[] poly)
    {
        float minDist = float.MaxValue;
        for (int i = 0; i < poly.Length - 1; i++)
        {
            float d = DistancePointToSegment(pt, poly[i], poly[i + 1]);
            if (d < minDist) minDist = d;
        }
        return minDist;
    }

    private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq == 0f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        Vector2 projection = a + t * ab;
        return Vector2.Distance(p, projection);
    }

    private static float GetDistanceToNearestFire(float x, float z)
    {
        float minDist = float.MaxValue;
        foreach (Vector3 center in FireCenters)
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(center.x, center.z));
            if (d < minDist) minDist = d;
        }
        return minDist;
    }
}

public class KampungGajahForestGeneratorWindow : EditorWindow
{
    // [MenuItem("Nightmare Nusantara/Kampung Gajah Forest Generator Window")]
    public static void ShowWindow()
    {
        GetWindow<KampungGajahForestGeneratorWindow>("Hutan Terbakar Generator");
    }

    private void OnGUI()
    {
        GUILayout.Space(10);
        GUILayout.Label("Kampung Gajah - Burning Forest Generator", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Generator Hutan Terbakar Kampung Gajah:\n" +
            "• Pohon 3D Full LOD (model HQ, bukan PS1/retro gepeng)\n" +
            "• Rumput rimbun & batu tebing berkualitas tinggi di pinggir jalan\n" +
            "• Efek Hutan Terbakar: Api berkobar, pohon tumbang hangus, asap pekat & bara melayang\n" +
            "• Jalan setapak mulus (Main Trail, Ridge Trail, Burnt Valley Trail)\n" +
            "• Optimasi mobile: drawInstanced, 0 error particle velocity",
            MessageType.Info
        );

        GUILayout.Space(15);
        if (GUILayout.Button("Transformasikan ke Hutan Terbakar", GUILayout.Height(40)))
        {
            KampungGajahForestGenerator.TransformToBurningForest();
        }
    }
}
#endif
