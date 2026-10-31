#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class ForestSceneGenerator
{
    private const string ScenePath = "Assets/HorrorEyes/HE Project/Scenes/Hutan.unity";
    private const string TerrainDataDir = "Assets/CUSTOM/Terrain";
    private const string TerrainDataPath = "Assets/CUSTOM/Terrain/Hutan_TerrainData.asset";

    // [InitializeOnLoadMethod]
    private static void CheckAndGenerateOnInit()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(ScenePath))
            {
                Debug.Log("[ForestSceneGenerator] Scene Hutan belum ada. Membuat scene hutan otomatis...");
                GenerateForestScene();
            }
        };
    }

    // [MenuItem("Nightmare Nusantara/Buat Scene Hutan (Forest)")]
    public static void GenerateForestScene()
    {
        // 1. Buat folder jika belum ada
        if (!Directory.Exists(TerrainDataDir))
        {
            Directory.CreateDirectory(TerrainDataDir);
            AssetDatabase.Refresh();
        }

        string sceneDir = Path.GetDirectoryName(ScenePath);
        if (!Directory.Exists(sceneDir))
        {
            Directory.CreateDirectory(sceneDir);
            AssetDatabase.Refresh();
        }

        // 2. Buat Scene Baru yang Bersih
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 3. Setup Suasana Horror (Lighting & Dense Fog)
        SetupHorrorAtmosphere();

        // 4. Setup Terrain 100x100 dengan bukit, jurang, dan tanah tidak rata
        GameObject terrainGO = CreateTerrain100x100();
        Terrain terrain = terrainGO.GetComponent<Terrain>();

        // 5. Spawn Pepohonan & Bebatuan
        Transform envParent = new GameObject("--- ENVIRONMENT ---").transform;
        terrainGO.transform.SetParent(envParent);

        SpawnForestTrees(terrain, envParent);
        SpawnForestRocks(terrain, envParent);
        SpawnForestFoliage(terrain, envParent);
        CreateBoundaries(envParent);

        // 6. Spawn Player di Ujung Hutan
        SpawnPlayerAndUI(terrain);

        // 7. Simpan Scene
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"<color=green>[ForestSceneGenerator] Scene Hutan BERHASIL dibuat di: {ScenePath}</color>");
    }

    private static void SetupHorrorAtmosphere()
    {
        // Ambient Light gelap kebiruan malam
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.04f, 0.05f, 0.08f, 1f);

        // Fog Horror pekat
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.028f;
        RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.04f, 1f);

        // Directional Light (Cahaya Bulan Redup)
        GameObject moonLightGO = new GameObject("Moonlight");
        Light moonLight = moonLightGO.AddComponent<Light>();
        moonLight.type = LightType.Directional;
        moonLight.color = new Color(0.35f, 0.42f, 0.6f);
        moonLight.intensity = 0.18f;
        moonLight.shadows = LightShadows.Soft;
        moonLightGO.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
    }

    private static GameObject CreateTerrain100x100()
    {
        int resolution = 129; // Resolusi hemat performa mobile
        Vector3 terrainSize = new Vector3(100f, 25f, 100f);

        TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
        if (terrainData == null)
        {
            terrainData = new TerrainData();
            AssetDatabase.CreateAsset(terrainData, TerrainDataPath);
        }

        terrainData.heightmapResolution = resolution;
        terrainData.size = terrainSize;

        // Pahat Kontur: Bukit, Jurang, dan Tanah Tidak Rata
        float[,] heights = new float[resolution, resolution];
        float baseHeight = 0.18f; // ~4.5 meter di atas titik terendah

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float u = (float)x / (resolution - 1);
                float v = (float)y / (resolution - 1);
                float worldX = u * 100f;
                float worldZ = v * 100f;

                // 1. Tanah bergelombang mikro (bumpy ground)
                float bump1 = (Mathf.PerlinNoise(worldX * 0.15f, worldZ * 0.15f) - 0.5f) * 0.04f;
                float bump2 = (Mathf.PerlinNoise(worldX * 0.35f, worldZ * 0.35f) - 0.5f) * 0.015f;

                // 2. Bukit kecil (rolling mounds)
                float hillNoise = Mathf.PerlinNoise(worldX * 0.035f, worldZ * 0.035f) * 0.12f;
                float hill1 = Mathf.Max(0f, 1f - (Vector2.Distance(new Vector2(worldX, worldZ), new Vector2(72f, 75f)) / 25f)) * 0.22f;
                float hill2 = Mathf.Max(0f, 1f - (Vector2.Distance(new Vector2(worldX, worldZ), new Vector2(25f, 78f)) / 22f)) * 0.18f;
                float hill3 = Mathf.Max(0f, 1f - (Vector2.Distance(new Vector2(worldX, worldZ), new Vector2(80f, 28f)) / 20f)) * 0.20f;

                // 3. Jurang kecil (winding ravine) membelah hutan
                // Persamaan garis jurang dari sekitar (35, 10) ke (65, 90)
                float ravineCenterDist = Mathf.Abs((worldX - (35f + worldZ * 0.35f + Mathf.Sin(worldZ * 0.08f) * 6f)));
                float ravineDepth = 0f;
                float ravineWidth = 7f;
                if (ravineCenterDist < ravineWidth)
                {
                    float factor = 1f - (ravineCenterDist / ravineWidth);
                    ravineDepth = factor * factor * 0.14f; // jurang sekitar 3.5 meter dalamnya
                }

                // 4. Area start pemain (ujung hutan sekitar x=12, z=12) dibuat landai
                float spawnDist = Vector2.Distance(new Vector2(worldX, worldZ), new Vector2(12f, 12f));
                float spawnSmoothing = Mathf.Clamp01(spawnDist / 15f);

                float finalHeight = baseHeight + (bump1 + bump2 + hillNoise + hill1 + hill2 + hill3) * spawnSmoothing - ravineDepth;
                heights[y, x] = Mathf.Clamp(finalHeight, 0.02f, 0.95f);
            }
        }
        terrainData.SetHeights(0, 0, heights);

        // Pasang Tekstur Terrain (Terrain Layers)
        SetupTerrainLayers(terrainData, resolution);

        // Buat GameObject Terrain
        GameObject terrainGO = Terrain.CreateTerrainGameObject(terrainData);
        terrainGO.name = "Forest_Terrain";
        Terrain terrain = terrainGO.GetComponent<Terrain>();
        terrain.heightmapPixelError = 5;
        terrain.basemapDistance = 100;
        terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // Hemat mobile

        return terrainGO;
    }

    private static void SetupTerrainLayers(TerrainData terrainData, int resolution)
    {
        Texture2D forestFloorTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/Texture/forest-floor-terrain_0043_01_S_enl.jpg");
        Texture2D mudTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/Texture/ground.jpg");
        Texture2D rockTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/Texture/rock_cave_0031_01_s.jpg");

        TerrainLayer layer0 = CreateOrGetLayer("ForestFloor_Layer", forestFloorTex, new Vector2(4f, 4f));
        TerrainLayer layer1 = CreateOrGetLayer("Mud_Layer", mudTex, new Vector2(3f, 3f));
        TerrainLayer layer2 = CreateOrGetLayer("Rock_Layer", rockTex, new Vector2(5f, 5f));

        terrainData.terrainLayers = new TerrainLayer[] { layer0, layer1, layer2 };

        // Cat Alphamaps
        int alphaRes = resolution;
        terrainData.alphamapResolution = alphaRes;
        float[,,] alphamap = new float[alphaRes, alphaRes, 3];

        for (int y = 0; y < alphaRes; y++)
        {
            for (int x = 0; x < alphaRes; x++)
            {
                float u = (float)x / (alphaRes - 1);
                float v = (float)y / (alphaRes - 1);
                float steepness = terrainData.GetSteepness(u, v);
                float height = terrainData.GetHeight(x, y);

                float rockWeight = Mathf.Clamp01((steepness - 20f) / 15f);
                float mudWeight = (height < 4.2f) ? Mathf.Clamp01((4.2f - height) / 1.5f) : 0f;
                float grassWeight = Mathf.Max(0f, 1f - rockWeight - mudWeight);

                float total = rockWeight + mudWeight + grassWeight;
                if (total > 0f)
                {
                    alphamap[y, x, 0] = grassWeight / total;
                    alphamap[y, x, 1] = mudWeight / total;
                    alphamap[y, x, 2] = rockWeight / total;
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

    private static void SpawnForestTrees(Terrain terrain, Transform parent)
    {
        Transform treesParent = new GameObject("Trees").transform;
        treesParent.SetParent(parent);

        string[] treePaths = new string[]
        {
            "Assets/CUSTOM/prefab/Accesories/TREE/tree/source/tree2.fbx",
            "Assets/CUSTOM/kampung gajah/TREE/psxps1-style-pine-tree/source/PineTreeFull.fbx",
            "Assets/CUSTOM/kampung gajah/TREE/birch-trees/source/brich-2.fbx",
            "Assets/CUSTOM/kampung gajah/TREE/leaf-tree-ps1-low-poly (1)/source/tree_leaf.fbx"
        };

        GameObject[] treePrefabs = new GameObject[treePaths.Length];
        for (int i = 0; i < treePaths.Length; i++)
        {
            treePrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(treePaths[i]);
        }

        Random.InitState(12345);
        int targetTreeCount = 75; // Optimal mobile: rimbun tapi ringan

        for (int i = 0; i < targetTreeCount; i++)
        {
            float x = Random.Range(6f, 94f);
            float z = Random.Range(6f, 94f);

            // Hindari area spawn awal pemain
            if (x < 18f && z < 18f) continue;

            // Hindari dasar jurang paling dalam
            float ravineCenterDist = Mathf.Abs((x - (35f + z * 0.35f + Mathf.Sin(z * 0.08f) * 6f)));
            if (ravineCenterDist < 2.5f) continue;

            float y = terrain.SampleHeight(new Vector3(x, 0, z));

            GameObject prefab = treePrefabs[Random.Range(0, treePrefabs.Length)];
            if (prefab == null) continue;

            GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, treesParent);
            tree.transform.position = new Vector3(x, y, z);
            tree.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            float scale = Random.Range(0.85f, 1.25f);
            tree.transform.localScale = Vector3.one * scale;

            // Tambahkan CapsuleCollider di batang pohon jika belum ada collider
            if (tree.GetComponentInChildren<Collider>() == null)
            {
                CapsuleCollider col = tree.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 2f, 0f);
                col.radius = 0.45f;
                col.height = 4.5f;
            }
        }
    }

    private static void SpawnForestRocks(Terrain terrain, Transform parent)
    {
        Transform rocksParent = new GameObject("Rocks").transform;
        rocksParent.SetParent(parent);

        GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/rock3.prefab");
        if (rockPrefab == null)
        {
            rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/ROCK/LP_ROCKS_Norm.fbx");
        }

        if (rockPrefab == null) return;

        Random.InitState(67890);
        int rockCount = 30;

        for (int i = 0; i < rockCount; i++)
        {
            float z = Random.Range(15f, 85f);
            // Tempatkan sebagian besar batu di sepanjang lereng jurang
            float ravineX = 35f + z * 0.35f + Mathf.Sin(z * 0.08f) * 6f;
            float sideOffset = (Random.value > 0.5f ? 1 : -1) * Random.Range(3.5f, 7f);
            float x = Mathf.Clamp(ravineX + sideOffset, 5f, 95f);

            float y = terrain.SampleHeight(new Vector3(x, 0, z));

            GameObject rock = (GameObject)PrefabUtility.InstantiatePrefab(rockPrefab, rocksParent);
            rock.transform.position = new Vector3(x, y - 0.2f, z);
            rock.transform.rotation = Random.rotation;
            float scale = Random.Range(1.2f, 2.5f);
            rock.transform.localScale = new Vector3(scale, scale * Random.Range(0.7f, 1.3f), scale);

            if (rock.GetComponentInChildren<Collider>() == null)
            {
                rock.AddComponent<BoxCollider>();
            }
        }
    }

    private static void SpawnForestFoliage(Terrain terrain, Transform parent)
    {
        Transform foliageParent = new GameObject("Foliage").transform;
        foliageParent.SetParent(parent);

        GameObject fernPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/Accesories/TREE/fern/Plane.002.prefab");
        if (fernPrefab == null) return;

        Random.InitState(54321);
        int fernCount = 40;

        for (int i = 0; i < fernCount; i++)
        {
            float x = Random.Range(8f, 92f);
            float z = Random.Range(8f, 92f);
            float y = terrain.SampleHeight(new Vector3(x, 0, z));

            GameObject fern = (GameObject)PrefabUtility.InstantiatePrefab(fernPrefab, foliageParent);
            fern.transform.position = new Vector3(x, y, z);
            fern.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            fern.transform.localScale = Vector3.one * Random.Range(0.8f, 1.4f);
        }
    }

    private static void CreateBoundaries(Transform parent)
    {
        Transform boundsParent = new GameObject("Boundaries").transform;
        boundsParent.SetParent(parent);

        float size = 100f;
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

    private static void SpawnPlayerAndUI(Terrain terrain)
    {
        // 1. Letakkan Player di Ujung Hutan (x=12, z=12)
        GameObject playerInstance = null;
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HorrorEyes/HE Project/Resources/Player.prefab");
        if (playerPrefab != null)
        {
            Vector3 spawnPos = new Vector3(12f, 0f, 12f);
            spawnPos.y = terrain.SampleHeight(spawnPos) + 1.2f;

            playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInstance.name = "Player";
            playerInstance.transform.position = spawnPos;
            // Arahkan pandangan player ke arah dalam hutan (menghadap diagonal ke tengah)
            playerInstance.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
        }
        else
        {
            Debug.LogError("[ForestSceneGenerator] Player.prefab tidak ditemukan!");
        }

        // 2. Pasang GameManager (UI Controller, Joystick, Pause Menu)
        GameObject gmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HorrorEyes/HE Project/Resources/GameManager.prefab");
        if (gmPrefab != null)
        {
            GameObject gmInstance = (GameObject)PrefabUtility.InstantiatePrefab(gmPrefab);
            gmInstance.name = "GameManager";

            GameControll gc = gmInstance.GetComponentInChildren<GameControll>();
            PlayerController pc = (playerInstance != null) ? playerInstance.GetComponent<PlayerController>() : null;
            if (gc != null)
            {
                if (pc != null)
                {
                    gc.player = pc;
                    pc.gameControll = gc;
                }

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
                    else if (child.name == "RunArrows" && pc != null && pc.m_runArrownImage == null)
                    {
                        pc.m_runArrownImage = child.gameObject;
                    }
                    else if (child.name == "RunBar" && pc != null && pc.m_staminaBar == null)
                    {
                        pc.m_staminaBar = child.GetComponent<UnityEngine.UI.Image>();
                    }
                }

                if (pc != null)
                {
                    pc.m_stamina = 100f;
                    pc.m_maxStamina = 100f;
                    pc.m_staminaConsumptionSpeed = 40f;
                    pc.m_staminaRecoverySpeed = 5f;
                    pc.baseStaminaRecoverySpeed = 100f;
                    EditorUtility.SetDirty(pc);
                }

                EditorUtility.SetDirty(gc);

                // Nonaktifkan cutscene awal agar player langsung bisa bergerak bebas
                gc.m_cutsceneText = "";
                if (gc.m_cutscenePanel != null)
                {
                    gc.m_cutscenePanel.SetActive(false);
                }
            }
        }
        else
        {
            Debug.LogError("[ForestSceneGenerator] GameManager.prefab tidak ditemukan!");
        }
    }
}

public class ForestSceneGeneratorWindow : EditorWindow
{
    // [MenuItem("Nightmare Nusantara/Forest Scene Generator Window")]
    public static void ShowWindow()
    {
        GetWindow<ForestSceneGeneratorWindow>("Forest Generator");
    }

    private void OnGUI()
    {
        GUILayout.Space(10);
        GUILayout.Label("Forest Scene Generator", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Generator Scene Hutan (100x100m) dengan fitur:\n" +
            "• Kontur tanah bergelombang alami\n" +
            "• Bukit-bukit kecil & jurang berliku\n" +
            "• Tekstur tanah hutan, lumpur, dan tebing batu\n" +
            "• Pohon, batu, tanaman pakis, dan pembatas map\n" +
            "• Player di ujung hutan + GameManager UI\n" +
            "• Pencahayaan gelap & kabut tebal horror",
            MessageType.Info
        );

        GUILayout.Space(15);
        if (GUILayout.Button("Buat / Regenerate Scene Hutan", GUILayout.Height(40)))
        {
            ForestSceneGenerator.GenerateForestScene();
        }
    }
}
#endif
