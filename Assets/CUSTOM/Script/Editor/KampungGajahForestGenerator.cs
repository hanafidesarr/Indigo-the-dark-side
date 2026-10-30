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

    // Ukuran Hutan Kampung Gajah
    private const float MapSize = 130f;
    private const float MapHeight = 22f;
    private const int TerrainResolution = 129; // 128 + 1 (Optimal & Ringan)
    private const int AlphamapResolution = 128;
    private const int DetailResolution = 128;

    // Koordinat Segmen Jalan Setapak (Trail Network)
    // Jalan Utama
    private static readonly Vector2[] MainRoad = new Vector2[]
    {
        new Vector2(20f, 20f), // Spawn point
        new Vector2(35f, 32f),
        new Vector2(50f, 48f),
        new Vector2(68f, 65f), // Pertigaan Tengah
        new Vector2(85f, 78f),
        new Vector2(102f, 96f) // Ujung Hutan
    };

    // Jalan Cabang Kiri (Ridge Trail)
    private static readonly Vector2[] LeftTrail = new Vector2[]
    {
        new Vector2(35f, 32f),
        new Vector2(24f, 58f),
        new Vector2(36f, 82f),
        new Vector2(68f, 65f)
    };

    // Jalan Cabang Kanan (Burnt Valley Trail)
    private static readonly Vector2[] RightTrail = new Vector2[]
    {
        new Vector2(50f, 48f),
        new Vector2(76f, 38f), // Menuju titik api utama
        new Vector2(96f, 52f),
        new Vector2(85f, 78f)
    };

    // Titik-titik Api Kebakaran Hutan
    private static readonly Vector3[] FireCenters = new Vector3[]
    {
        new Vector3(76f, 0f, 38f),  // Api Utama (Lembah Api)
        new Vector3(92f, 0f, 54f),  // Pohon Terbakar 1
        new Vector3(36f, 0f, 78f),  // Api Tebing Hutan
        new Vector3(88f, 0f, 80f)   // Api Dekat Persimpangan Ujung
    };

    [MenuItem("Nightmare Nusantara/Transform Kampung Gajah to Burning Forest")]
    public static void TransformToBurningForest()
    {
        Debug.Log("[KampungGajah] Memulai transformasi scene Kampung_Gajah menjadi Hutan Terbakar yang dioptimasi...");

        // 1. Pastikan Scene Kampung_Gajah terbuka
        Scene currentScene = SceneManager.GetActiveScene();
        if (currentScene.path != ScenePath)
        {
            currentScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // 2. Setup Terrain Data & Komponen Terrain
        Terrain terrain = SetupForestTerrain();

        // 3. Bersihkan atau Rapikan Objek Lama agar Scene Ringan
        OptimizeOldSceneObjects();

        // 4. Setup Pepohonan Alami via Fitur Terrain (Trees)
        SetupTerrainTrees(terrain);

        // 5. Setup Rumput & Batu via Fitur Terrain (Detail Grass & Detail Mesh)
        SetupTerrainDetails(terrain);

        // 6. Buat Partikel Api, Asap, dan Bara Melayang (Burning Forest FX)
        SetupBurningForestParticles(terrain);

        // 7. Setup Pencahayaan Horror & Kabut Asap (Atmospheric Fog)
        SetupAtmosphereAndLighting();

        // 8. Setup Pembatas Map (Invisible Boundaries)
        SetupBoundaries(terrain.transform);

        // 9. Setup Player dan UI Controls di Awal Jalan Setapak
        SetupPlayerAndControls(terrain);

        // 10. Tandai scene dirty dan simpan
        EditorSceneManager.MarkSceneDirty(currentScene);
        EditorSceneManager.SaveScene(currentScene);

        Debug.Log("[KampungGajah] Transformasi Hutan Terbakar Selesai! Scene siap di-test.");
        EditorUtility.DisplayDialog("Sukses", "Scene Kampung_Gajah berhasil ditransformasi menjadi Hutan Terbakar!\n\nPohon, rumput, dan batu terintegrasi penuh ke Terrain, jalan setapak telah terpasang, partikel api & asap menyala, dan kontrol pemain siap dimainkan.", "OK");
    }

    private static Terrain SetupForestTerrain()
    {
        // Cari Terrain lama atau buat baru
        GameObject terrainGO = GameObject.Find("Terrain");
        Terrain terrain = null;
        if (terrainGO != null)
        {
            terrain = terrainGO.GetComponent<Terrain>();
        }

        // Muat atau buat TerrainData
        TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataAssetPath);
        if (terrainData == null)
        {
            terrainData = new TerrainData();
            AssetDatabase.CreateAsset(terrainData, TerrainDataAssetPath);
        }

        terrainData.heightmapResolution = TerrainResolution;
        terrainData.size = new Vector3(MapSize, MapHeight, MapSize);

        // Generate Heightmap dengan bukit kecil, cekungan, dan jalan yang landai
        float[,] heights = new float[TerrainResolution, TerrainResolution];
        for (int y = 0; y < TerrainResolution; y++)
        {
            for (int x = 0; x < TerrainResolution; x++)
            {
                float worldX = (float)x / (TerrainResolution - 1) * MapSize;
                float worldZ = (float)y / (TerrainResolution - 1) * MapSize;

                // Multi-octave Perlin Noise untuk kontur alami
                float n1 = Mathf.PerlinNoise(worldX * 0.025f + 10.5f, worldZ * 0.025f + 10.5f) * 0.16f;
                float n2 = Mathf.PerlinNoise(worldX * 0.06f + 25.1f, worldZ * 0.06f + 25.1f) * 0.06f;
                float baseHeight = 0.06f + n1 + n2;

                // Cek jarak ke jalan setapak
                float roadDist = GetDistanceToRoadNetwork(worldX, worldZ);
                if (roadDist < 5.0f)
                {
                    // Di area jalan, ketinggian diratakan dan sedikit melandai agar nyaman dilalui
                    float roadBlend = Mathf.Clamp01(roadDist / 5.0f);
                    float roadFlatHeight = 0.10f; // Ketinggian standar jalan setapak
                    baseHeight = Mathf.Lerp(roadFlatHeight, baseHeight, roadBlend);
                }

                // Dinding pembatas tepi alami (tepi bukit agar tertutup rapi)
                float edgeX = Mathf.Min(worldX, MapSize - worldX);
                float edgeZ = Mathf.Min(worldZ, MapSize - worldZ);
                float edgeDist = Mathf.Min(edgeX, edgeZ);
                if (edgeDist < 12f)
                {
                    float edgeRise = Mathf.Pow((12f - edgeDist) / 12f, 2f) * 0.35f;
                    baseHeight += edgeRise;
                }

                heights[y, x] = Mathf.Clamp(baseHeight, 0.02f, 0.95f);
            }
        }
        terrainData.SetHeights(0, 0, heights);

        // Setup 4 Terrain Layers (Forest Floor, Burned Ash, Trail Road, Rock Cliff)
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

        // Optimasi Pengaturan Terrain untuk Mobile
        terrain.heightmapPixelError = 6;
        terrain.basemapDistance = 80f;
        terrain.drawInstanced = true; // GPU Instancing
        terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // Hemat fillrate mobile
        terrain.drawTreesAndFoliage = true;
        terrain.treeDistance = 110f;
        terrain.treeBillboardDistance = 35f;
        terrain.treeCrossFadeLength = 5f;
        terrain.treeMaximumFullLODCount = 30;
        terrain.detailObjectDistance = 48f;
        terrain.detailObjectDensity = 0.75f;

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

        // Lukis Alphamaps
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

                // Bobot jalan setapak
                float roadWeight = 0f;
                if (roadDist < 2.5f)
                {
                    roadWeight = 1f;
                }
                else if (roadDist < 4.2f)
                {
                    roadWeight = Mathf.Clamp01((4.2f - roadDist) / 1.7f);
                }

                // Bobot tanah hangus terbakar di dekat titik api
                float ashWeight = 0f;
                if (fireDist < 12f)
                {
                    ashWeight = Mathf.Clamp01((12f - fireDist) / 12f) * (1f - roadWeight);
                }

                // Bobot batu tebing pada lereng curam
                float rockWeight = Mathf.Clamp01((steepness - 20f) / 15f) * (1f - roadWeight);

                // Sisa permukaan adalah tanah rumput hutan
                float forestWeight = Mathf.Max(0f, 1f - roadWeight - ashWeight - rockWeight);

                float total = forestWeight + ashWeight + roadWeight + rockWeight;
                if (total > 0f)
                {
                    alphamap[y, x, 0] = forestWeight / total; // Forest Floor
                    alphamap[y, x, 1] = ashWeight / total;    // Burned Ash
                    alphamap[y, x, 2] = roadWeight / total;   // Trail Road
                    alphamap[y, x, 3] = rockWeight / total;   // Rock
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

        // Pasang Tree Prototypes (Pohon Pinus, Birch, Leaf Tree, dan Model Tree Low-Poly)
        string[] treePaths = new string[]
        {
            "Assets/CUSTOM/kampung gajah/TREE/psxps1-style-pine-tree/source/PineTreeFull.fbx",
            "Assets/CUSTOM/kampung gajah/TREE/birch-trees/source/brich-2.fbx",
            "Assets/CUSTOM/kampung gajah/TREE/leaf-tree-ps1-low-poly (1)/source/tree_leaf.fbx",
            "Assets/CUSTOM/prefab/Accesories/TREE/tree/source/tree2.fbx"
        };

        List<TreePrototype> protoList = new List<TreePrototype>();
        foreach (string path in treePaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                TreePrototype tp = new TreePrototype();
                tp.prefab = prefab;
                tp.bendFactor = 0.2f;
                protoList.Add(tp);
            }
        }

        if (protoList.Count == 0)
        {
            Debug.LogError("[KampungGajah] Tidak ada pohon ditemukan!");
            return;
        }

        td.treePrototypes = protoList.ToArray();

        // Tanam pohon secara rimbun alami (450 - 550 pohon)
        // Pohon diproses oleh Unity Terrain Engine: sangat ringan, auto-billboard, instanced
        List<TreeInstance> trees = new List<TreeInstance>();
        Random.InitState(54321);

        int candidateCount = 900;
        for (int i = 0; i < candidateCount; i++)
        {
            float normX = Random.Range(0.04f, 0.96f);
            float normZ = Random.Range(0.04f, 0.96f);
            float worldX = normX * MapSize;
            float worldZ = normZ * MapSize;

            // 1. JANGAN tanam pohon di atas jalan setapak!
            float roadDist = GetDistanceToRoadNetwork(worldX, worldZ);
            if (roadDist < 3.2f) continue;

            // 2. JANGAN tanam pohon tepat di tengah titik api kebakaran
            float fireDist = GetDistanceToNearestFire(worldX, worldZ);
            if (fireDist < 2.5f) continue;

            // 3. JANGAN tanam pohon di lereng yang terlalu curam
            float steepness = td.GetSteepness(normX, normZ);
            if (steepness > 35f) continue;

            // Clustering density dengan perlin noise untuk sebaran rimbun alami
            float densityNoise = Mathf.PerlinNoise(worldX * 0.05f, worldZ * 0.05f);
            if (densityNoise < 0.25f && Random.value > 0.35f) continue;

            TreeInstance tree = new TreeInstance();
            tree.prototypeIndex = Random.Range(0, protoList.Count);
            tree.position = new Vector3(normX, 0f, normZ); // y diatur otomatis oleh terrain
            float scale = Random.Range(0.85f, 1.35f);
            tree.widthScale = scale;
            tree.heightScale = scale * Random.Range(0.9f, 1.15f);
            tree.color = Color.white;
            tree.lightmapColor = Color.white;

            trees.Add(tree);
        }

        td.SetTreeInstances(trees.ToArray(), true);
        Debug.Log($"[KampungGajah] Berhasil menanam {trees.Count} pohon di Terrain.");
    }

    private static void SetupTerrainDetails(Terrain terrain)
    {
        TerrainData td = terrain.terrainData;

        // Prototype 0: Grass Billboard
        Texture2D grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/prefab/Accesories/TREE/grass-green/textures/Grass_green.png");
        // Prototype 1: Rock 3D Mesh
        GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/ROCK/low-poly-rock-model-asset/source/A111081224_rock.fbx");
        if (rockPrefab == null) rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/rock3.prefab");
        // Prototype 2: Low-Poly Grass/Foliage Mesh
        GameObject foliagePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/Accesories/TREE/LowPolyGrass1.fbx");

        List<DetailPrototype> detailProtoList = new List<DetailPrototype>();

        int grassIdx = -1;
        if (grassTex != null)
        {
            DetailPrototype dpGrass = new DetailPrototype();
            dpGrass.prototypeTexture = grassTex;
            dpGrass.renderMode = DetailRenderMode.GrassBillboard;
            dpGrass.minWidth = 0.9f;
            dpGrass.maxWidth = 1.6f;
            dpGrass.minHeight = 0.7f;
            dpGrass.maxHeight = 1.3f;
            dpGrass.noiseSpread = 0.1f;
            dpGrass.healthyColor = new Color(0.40f, 0.44f, 0.30f);
            dpGrass.dryColor = new Color(0.38f, 0.30f, 0.20f); // agak kering/hangus
            detailProtoList.Add(dpGrass);
            grassIdx = detailProtoList.Count - 1;
        }

        int rockIdx = -1;
        if (rockPrefab != null)
        {
            DetailPrototype dpRock = new DetailPrototype();
            dpRock.prototype = rockPrefab;
            dpRock.usePrototypeMesh = true;
            dpRock.renderMode = DetailRenderMode.VertexLit;
            dpRock.minWidth = 0.4f;
            dpRock.maxWidth = 1.1f;
            dpRock.minHeight = 0.4f;
            dpRock.maxHeight = 1.0f;
            dpRock.noiseSpread = 0.2f;
            dpRock.healthyColor = Color.white;
            dpRock.dryColor = Color.gray;
            detailProtoList.Add(dpRock);
            rockIdx = detailProtoList.Count - 1;
        }

        int foliageIdx = -1;
        if (foliagePrefab != null)
        {
            DetailPrototype dpFoliage = new DetailPrototype();
            dpFoliage.prototype = foliagePrefab;
            dpFoliage.usePrototypeMesh = true;
            dpFoliage.renderMode = DetailRenderMode.VertexLit;
            dpFoliage.minWidth = 0.8f;
            dpFoliage.maxWidth = 1.3f;
            dpFoliage.minHeight = 0.7f;
            dpFoliage.maxHeight = 1.2f;
            dpFoliage.noiseSpread = 0.15f;
            dpFoliage.healthyColor = new Color(0.35f, 0.40f, 0.28f);
            dpFoliage.dryColor = new Color(0.30f, 0.25f, 0.18f);
            detailProtoList.Add(dpFoliage);
            foliageIdx = detailProtoList.Count - 1;
        }

        td.detailPrototypes = detailProtoList.ToArray();
        td.SetDetailResolution(DetailResolution, 16);

        // Lukis Kepadatan Rumput & Batu
        int res = DetailResolution;
        int[,] grassLayer = (grassIdx >= 0) ? new int[res, res] : null;
        int[,] rockLayer = (rockIdx >= 0) ? new int[res, res] : null;
        int[,] foliageLayer = (foliageIdx >= 0) ? new int[res, res] : null;

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float worldX = (float)x / (res - 1) * MapSize;
                float worldZ = (float)y / (res - 1) * MapSize;
                float roadDist = GetDistanceToRoadNetwork(worldX, worldZ);
                float fireDist = GetDistanceToNearestFire(worldX, worldZ);

                // Rumput: rimbun di hutan, kosong di jalan, tipis di dekat api
                if (grassLayer != null)
                {
                    if (roadDist < 2.0f)
                    {
                        grassLayer[y, x] = 0;
                    }
                    else if (fireDist < 5.0f)
                    {
                        grassLayer[y, x] = Random.Range(0, 2); // hangus
                    }
                    else
                    {
                        float perlin = Mathf.PerlinNoise(worldX * 0.1f, worldZ * 0.1f);
                        grassLayer[y, x] = (perlin > 0.35f) ? Random.Range(4, 9) : Random.Range(1, 3);
                    }
                }

                // Batu: muncul di pinggiran jalan (bahu jalan) dan tebing
                if (rockLayer != null)
                {
                    if (roadDist >= 2.0f && roadDist <= 4.5f && Random.value < 0.15f)
                    {
                        rockLayer[y, x] = Random.Range(1, 3);
                    }
                    else if (td.GetSteepness((float)x / (res - 1), (float)y / (res - 1)) > 25f && Random.value < 0.25f)
                    {
                        rockLayer[y, x] = Random.Range(1, 4);
                    }
                    else
                    {
                        rockLayer[y, x] = 0;
                    }
                }

                // Foliage / semak
                if (foliageLayer != null)
                {
                    if (roadDist > 3.5f && fireDist > 7.0f && Random.value < 0.08f)
                    {
                        foliageLayer[y, x] = Random.Range(1, 3);
                    }
                    else
                    {
                        foliageLayer[y, x] = 0;
                    }
                }
            }
        }

        if (grassLayer != null) td.SetDetailLayer(0, 0, grassIdx, grassLayer);
        if (rockLayer != null) td.SetDetailLayer(0, 0, rockIdx, rockLayer);
        if (foliageLayer != null) td.SetDetailLayer(0, 0, foliageIdx, foliageLayer);

        Debug.Log("[KampungGajah] Detail Prototypes (Rumput, Batu, Semak) berhasil dipasang.");
    }

    private static void SetupBurningForestParticles(Terrain terrain)
    {
        // Cari atau buat root FX
        GameObject fxRoot = GameObject.Find("[BURNING_FOREST_FX]");
        if (fxRoot != null)
        {
            Object.DestroyImmediate(fxRoot);
        }
        fxRoot = new GameObject("[BURNING_FOREST_FX]");
        fxRoot.transform.position = Vector3.zero;

        Material particleMat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");

        // 1. Buat 4 Titik Api & Asap Kebakaran Hutan
        for (int i = 0; i < FireCenters.Length; i++)
        {
            Vector3 center = FireCenters[i];
            center.y = terrain.SampleHeight(center);

            GameObject firePoint = new GameObject($"FireSite_{i + 1}");
            firePoint.transform.SetParent(fxRoot.transform);
            firePoint.transform.position = center;

            // Particle Api (Flame)
            GameObject flameGO = new GameObject("Flame");
            flameGO.transform.SetParent(firePoint.transform);
            flameGO.transform.localPosition = Vector3.zero;
            ParticleSystem psFlame = flameGO.AddComponent<ParticleSystem>();

            var mainFlame = psFlame.main;
            mainFlame.startLifetime = 1.3f;
            mainFlame.startSpeed = 1.8f;
            mainFlame.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            mainFlame.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.05f, 0.9f), new Color(1f, 0.85f, 0.1f, 0.9f));
            mainFlame.maxParticles = 40; // Ringan
            mainFlame.simulationSpace = ParticleSystemSimulationSpace.World;

            var emissionFlame = psFlame.emission;
            emissionFlame.rateOverTime = 25f;

            var shapeFlame = psFlame.shape;
            shapeFlame.shapeType = ParticleSystemShapeType.Cone;
            shapeFlame.angle = 15f;
            shapeFlame.radius = 0.8f;

            var colFlame = psFlame.colorOverLifetime;
            colFlame.enabled = true;
            Gradient gradFlame = new Gradient();
            gradFlame.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0f), new GradientColorKey(new Color(1f, 0.25f, 0.05f), 0.6f), new GradientColorKey(new Color(0.3f, 0.05f, 0f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.85f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            colFlame.color = gradFlame;

            ParticleSystemRenderer rendFlame = flameGO.GetComponent<ParticleSystemRenderer>();
            if (particleMat != null) rendFlame.material = particleMat;

            // Particle Asap (Dark Smoke)
            GameObject smokeGO = new GameObject("Smoke");
            smokeGO.transform.SetParent(firePoint.transform);
            smokeGO.transform.localPosition = Vector3.up * 0.5f;
            ParticleSystem psSmoke = smokeGO.AddComponent<ParticleSystem>();

            var mainSmoke = psSmoke.main;
            mainSmoke.startLifetime = 3.8f;
            mainSmoke.startSpeed = 1.4f;
            mainSmoke.startSize = new ParticleSystem.MinMaxCurve(1.5f, 3.8f);
            mainSmoke.startColor = new Color(0.12f, 0.10f, 0.10f, 0.55f);
            mainSmoke.maxParticles = 25; // Ringan
            mainSmoke.simulationSpace = ParticleSystemSimulationSpace.World;

            var emissionSmoke = psSmoke.emission;
            emissionSmoke.rateOverTime = 8f;

            var shapeSmoke = psSmoke.shape;
            shapeSmoke.shapeType = ParticleSystemShapeType.Cone;
            shapeSmoke.angle = 25f;
            shapeSmoke.radius = 1.2f;

            ParticleSystemRenderer rendSmoke = smokeGO.GetComponent<ParticleSystemRenderer>();
            if (particleMat != null) rendSmoke.material = particleMat;

            // Dynamic Point Light dengan efek kedipan api
            GameObject lightGO = new GameObject("FireLight");
            lightGO.transform.SetParent(firePoint.transform);
            lightGO.transform.localPosition = Vector3.up * 1.5f;
            Light light = lightGO.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.45f, 0.1f);
            light.range = 14f;
            light.intensity = 2.0f;
            light.shadows = LightShadows.None; // Hemat mobile
            System.Type flickerType = System.Type.GetType("FireLightFlicker, Assembly-CSharp") ?? System.Type.GetType("FireLightFlicker");
            if (flickerType != null) lightGO.AddComponent(flickerType);
        }

        // 2. Partikel Bara Api Melayang di Udara (Floating Ash / Embers)
        GameObject embersGO = new GameObject("Floating_Ash_Embers");
        embersGO.transform.SetParent(fxRoot.transform);
        embersGO.transform.position = new Vector3(MapSize * 0.5f, 6f, MapSize * 0.5f);

        ParticleSystem psEmbers = embersGO.AddComponent<ParticleSystem>();
        var mainEmbers = psEmbers.main;
        mainEmbers.startLifetime = 6.5f;
        mainEmbers.startSpeed = 0.5f;
        mainEmbers.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        mainEmbers.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.65f, 0.15f, 0.9f), new Color(1f, 0.9f, 0.3f, 0.9f));
        mainEmbers.maxParticles = 120; // 120 partikel untuk seluruh hutan (sangat ringan!)
        mainEmbers.simulationSpace = ParticleSystemSimulationSpace.World;

        var emissionEmbers = psEmbers.emission;
        emissionEmbers.rateOverTime = 20f;

        var shapeEmbers = psEmbers.shape;
        shapeEmbers.shapeType = ParticleSystemShapeType.Box;
        shapeEmbers.scale = new Vector3(MapSize * 0.85f, 12f, MapSize * 0.85f);

        var velEmbers = psEmbers.velocityOverLifetime;
        velEmbers.enabled = true;
        velEmbers.y = 0.4f; // Naik ke atas perlahan
        velEmbers.x = new ParticleSystem.MinMaxCurve(0.3f, 0.7f); // Hanyut tertiup angin

        ParticleSystemRenderer rendEmbers = embersGO.GetComponent<ParticleSystemRenderer>();
        if (particleMat != null) rendEmbers.material = particleMat;

        Debug.Log("[KampungGajah] Partikel Api, Asap, dan Bara Melayang berhasil dibuat.");
    }

    private static void SetupAtmosphereAndLighting()
    {
        // 1. Kabut Horror Berasap
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.032f;
        RenderSettings.fogColor = new Color(0.08f, 0.06f, 0.05f); // Hitam kemerahan berasap
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientSkyColor = new Color(0.12f, 0.10f, 0.09f);

        // 2. Directional Light Malam Gelap
        Light[] lights = Object.FindObjectsOfType<Light>();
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
        dirLight.color = new Color(0.20f, 0.22f, 0.28f); // Cahaya malam redup
        dirLight.intensity = 0.35f;
        dirLight.shadows = LightShadows.Hard;
    }

    private static void SetupBoundaries(Transform parent)
    {
        GameObject oldBounds = GameObject.Find("[BOUNDARIES]");
        if (oldBounds != null) Object.DestroyImmediate(oldBounds);

        Transform boundsParent = new GameObject("[BOUNDARIES]").transform;
        boundsParent.SetParent(parent);

        float size = MapSize;
        float height = 25f;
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
        // 1. Posisikan Player di Awal Jalan Setapak (x=20, z=20)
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
            Vector3 spawnPos = new Vector3(20f, 0f, 20f);
            spawnPos.y = terrain.SampleHeight(spawnPos) + 1.2f;
            playerInstance.transform.position = spawnPos;
            playerInstance.transform.rotation = Quaternion.Euler(0f, 45f, 0f); // Menghadap ke arah jalan setapak
        }

        // 2. Hubungkan GameManager & PlayerController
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

                // Auto-wire Mobile Controls & Sliders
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
        // Nonaktifkan mesh-mesh lama seperti Plane raksasa atau objek duplikat agar draw calls turun drastis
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

    // Helper: Jarak ke jaringan jalan setapak
    private static float GetDistanceToRoadNetwork(float x, float z)
    {
        Vector2 pt = new Vector2(x, z);
        float d1 = GetDistanceToPolyline(pt, MainRoad);
        float d2 = GetDistanceToPolyline(pt, LeftTrail);
        float d3 = GetDistanceToPolyline(pt, RightTrail);
        return Mathf.Min(d1, Mathf.Min(d2, d3));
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

    // Helper: Jarak ke titik api terdekat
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
    [MenuItem("Nightmare Nusantara/Kampung Gajah Forest Generator Window")]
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
            "• Hutan rimbun terintegrasi penuh ke fitur Terrain (Trees, Grass, Detail Rocks)\n" +
            "• Jalan setapak alami (Main Trail, Ridge Trail, Burnt Valley Trail)\n" +
            "• Efek Hutan Terbakar: Partikel api, kepulan asap, dan bara melayang\n" +
            "• Optimasi mobile: drawInstanced, billboard LOD, pixel error hemat\n" +
            "• Player & GameManager auto-wired di awal jalan setapak",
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
