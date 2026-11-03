#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Editor Tool untuk menyetel pencahayaan dramatis, realistis, dan atmosferik pada scene Karthulia:
/// 1. Skybox Malam HDR (night_sky.mat) dengan rotasi & tint awan badai pedalaman Kalimantan.
/// 2. Directional Light (Moonlight Perak) dengan sudut bayangan pohon panjang dramatis.
/// 3. Volumetric Fog (Kabut Asap/Hujan Malam) ExponentialSquared.
/// 4. Trilight Ambient Lighting (Sky/Equator/Ground) untuk kedalaman bayangan realistis.
/// 5. Lentera Hangat Shelter (Kerosene Flame Flicker) di pos berteduh awal.
/// 6. Bara Api Gambut (Peat Embers Glow) di tepi tebing jurang.
/// 7. Tuning PBR material pohon, daun, rumput, dan batu agar berkilau basah terkena hujan & cahaya bulan.
/// 8. Konfigurasi Terrain Layers (Forest Floor, Mud, Trail, Burned Ash, Rock).
/// </summary>
public static class KarthuliaLightingSetupEditor
{
    private const string SkyboxPath = "Assets/CUSTOM/SKY/night_sky.mat";
    private const string MatDir = "Assets/CUSTOM/Material";
    private const string TerrainLayerDir = "Assets/CUSTOM/Terrain";

    [InitializeOnLoadMethod]
    private static void AutoEnsureLighting()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
                return;

            // Jika directional moonlight belum ada di scene, pasang otomatis
            if (GameObject.Find("Directional Light (Moonlight)") == null)
            {
                SetupLightingInScene();
            }
        };
    }

    [MenuItem("Horror Tools/Lighting/Setup Dramatic & Realistic Lighting for Karthulia", priority = 200)]
    public static void SetupKarthuliaLightingMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        SetupLightingInScene();

        EditorUtility.DisplayDialog("Sukses!",
            "Pencahayaan dramatis & realistis untuk Karthulia berhasil dipasang!\n\n" +
            "• Skybox: Panorama Pegunungan Tinggi Malam (Bebas Perkotaan)\n" +
            "• Directional Light: Moonlight sudut 42° dengan bayangan dahan pohon lembut\n" +
            "• Fog: Kabut khusus hutan 0.038 (ExponentialSquared)\n" +
            "• Ambient: Trilight Realistis (Sky-Equator-Ground)\n" +
            "• Shelter: Lentera minyak tanah hangat (Flicker Effect)\n" +
            "• Jurang: Bara api gambut merah menyala (Peat Embers)\n" +
            "• Material: PBR kilau basah hujan pada daun, batang, dan bebatuan\n" +
            "• Terrain: 5 Lapisan Tanah Hutan Gambut & Jarak Pandang Optimal", "Mantap!");
    }

    [MenuItem("Horror Tools/Atmosphere/Terapkan Kabut Khusus Hutan & Skybox Gunung", priority = 205)]
    public static void ApplyForestFogAndMountainSkyMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            return;

        SetupLightingInScene();

        EditorUtility.DisplayDialog("Sukses!",
            "Kabut Khusus Hutan & Skybox Gunung Tinggi berhasil diterapkan!\n\n" +
            "• Skybox: Panorama pegunungan tinggi malam hari terpasang (100% bebas gedung perkotaan).\n" +
            "• Perimeter Mountains: 3D puncak pegunungan raksasa 50-70m memagari lembah hutan.\n" +
            "• Kabut Khusus Hutan: Kabut atmosferik pekat (0.038 - 0.055) + Ground mist partikel melayang di lantai hutan.\n" +
            "• Otomatis Mati di Desa: Saat player masuk ke desa siang hari, seluruh kabut hutan otomatis dinonaktifkan.", "Mantap!");
    }

    public static void SetupLightingInScene()
    {
        // 1. Dapatkan atau Buat Folder Hierarchy
        GameObject lightFolder = GameObject.Find("--- [6. LIGHTING & ATMOSPHERE] ---");
        if (lightFolder == null)
        {
            lightFolder = GameObject.Find("--- [6. LIGHTING] ---");
            if (lightFolder == null)
            {
                lightFolder = new GameObject("--- [6. LIGHTING & ATMOSPHERE] ---");
            }
            else
            {
                lightFolder.name = "--- [6. LIGHTING & ATMOSPHERE] ---";
            }
        }

        // 2. Setup Skybox Material (Pemandangan Gunung Tinggi Malam Hari)
        Material skyboxMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxPath);
        if (skyboxMat != null)
        {
            Cubemap mountainCube = AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/CUSTOM/SKY/mountain_night_sky.png");
            if (mountainCube == null)
            {
                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/CUSTOM/SKY/mountain_night_sky.png");
                if (subAssets != null)
                {
                    foreach (var sub in subAssets)
                    {
                        if (sub is Cubemap cb)
                        {
                            mountainCube = cb;
                            break;
                        }
                    }
                }
            }

            if (mountainCube != null)
            {
                if (skyboxMat.HasProperty("_Tex"))
                {
                    skyboxMat.SetTexture("_Tex", mountainCube);
                }
            }
            else
            {
                Texture2D mountainTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CUSTOM/SKY/mountain_night_sky.png");
                if (mountainTex != null)
                {
                    if (skyboxMat.HasProperty("_MainTex"))
                    {
                        skyboxMat.SetTexture("_MainTex", mountainTex);
                    }
                    else if (skyboxMat.HasProperty("_Tex"))
                    {
                        // Fallback jika material memakai shader cubemap tapi tekstur belum di-import sebagai cubemap
                        Shader panShader = Shader.Find("Skybox/Panoramic");
                        if (panShader != null)
                        {
                            skyboxMat.shader = panShader;
                            skyboxMat.SetTexture("_MainTex", mountainTex);
                        }
                    }
                }
            }
            skyboxMat.SetFloat("_Exposure", 0.22f); // Langit malam mendung gelap pekat
            skyboxMat.SetColor("_Tint", new Color(0.25f, 0.28f, 0.35f, 0.5f));
            skyboxMat.SetFloat("_Rotation", 0f);
            EditorUtility.SetDirty(skyboxMat);

            RenderSettings.skybox = skyboxMat;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        }

        // 3. Setup Directional Light (Moonlight - Redup Sangat Minim, Fokus ke Senter Player)
        GameObject moonGO = GameObject.Find("Directional Light (Moonlight)");
        if (moonGO == null)
        {
            // Cek apakah ada directional light lama
            Light[] existingLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var l in existingLights)
            {
                if (l.type == LightType.Directional)
                {
                    moonGO = l.gameObject;
                    break;
                }
            }

            if (moonGO == null)
            {
                moonGO = new GameObject("Directional Light (Moonlight)");
            }
            else
            {
                moonGO.name = "Directional Light (Moonlight)";
            }
        }

        moonGO.transform.SetParent(lightFolder.transform, true);
        moonGO.transform.rotation = Quaternion.Euler(42f, -45f, 0f);

        Light moonLight = moonGO.GetComponent<Light>();
        if (moonLight == null) moonLight = moonGO.AddComponent<Light>();

        moonLight.type = LightType.Directional;
        moonLight.color = new Color(0.40f, 0.48f, 0.62f, 1f); // Cahaya rembulan dingin redup
        moonLight.intensity = 0.08f; // Diredupkan agar Spotlight senter player menjadi cahaya utama!
        moonLight.shadows = LightShadows.Soft; // Soft shadows lembut khusus karakter pemain, NPC & ghost
        moonLight.shadowStrength = 0.35f; // Bayangan lembut samar, tidak hitam legam
        moonLight.shadowBias = 0.08f;
        moonLight.shadowNormalBias = 0.4f;
        moonLight.shadowResolution = LightShadowResolution.Low;

        RenderSettings.sun = moonLight;

        // 4. Setup RenderSettings Atmosphere (Deep Dark Fog & Near-Black Ambient)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.020f, 0.024f, 0.035f, 1f);     // Pantulan langit mendung gelap pekat
        RenderSettings.ambientEquatorColor = new Color(0.010f, 0.012f, 0.016f, 1f); // Kabut cakrawala gelap pekat
        RenderSettings.ambientGroundColor = new Color(0.003f, 0.003f, 0.003f, 1f); // Tanah gambut basah hitam
        RenderSettings.ambientIntensity = 0.40f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.075f; // Kabut sangat tebal terlihat jelas di depan pandangan player
        RenderSettings.fogColor = new Color(0.040f, 0.048f, 0.062f, 1f); // Kabut abu-indigo malam atmosferik

        // 4b. Setup Kabut Khusus Hutan & Puncak Gunung Mengelilingi Lembah
        GameObject hutanGO = GameObject.Find("Terrain_Hutan_Karthulia");
        Transform parentMtn = hutanGO != null ? hutanGO.transform : lightFolder.transform;
        KarthuliaTerrainDualZoneBuilder.BuildPerimeterMountains(parentMtn);
        KarthuliaTerrainDualZoneBuilder.BuildOrUpdateForestGroundMist(parentMtn);

        GameObject zoneFog = GameObject.Find("Zone_ForestAreaFog");
        if (zoneFog == null) zoneFog = new GameObject("Zone_ForestAreaFog");
        if (zoneFog.GetComponent<ForestAreaFogZone>() == null) zoneFog.AddComponent<ForestAreaFogZone>();
        zoneFog.transform.SetParent(lightFolder.transform, true);

        // 5. Setup Lentera Hangat di Pos Shelter
        GameObject shelter = GameObject.Find("Cube_Shelter_Placeholder");
        Vector3 shelterPos = shelter != null ? shelter.transform.position : new Vector3(0f, 2.5f, 0f);

        GameObject lanternGO = GameObject.Find("Shelter_Lantern_Light");
        if (lanternGO == null)
        {
            lanternGO = new GameObject("Shelter_Lantern_Light");
        }

        if (shelter != null)
        {
            lanternGO.transform.SetParent(shelter.transform, true);
            lanternGO.transform.position = shelterPos + new Vector3(0f, -0.2f, 0f);
        }
        else
        {
            lanternGO.transform.SetParent(lightFolder.transform, true);
            lanternGO.transform.position = shelterPos + new Vector3(0f, 2.2f, 0f);
        }

        Light lanternLight = lanternGO.GetComponent<Light>();
        if (lanternLight == null) lanternLight = lanternGO.AddComponent<Light>();

        lanternLight.type = LightType.Point;
        lanternLight.color = new Color(1.0f, 0.70f, 0.32f, 1f); // Api minyak tanah kuning keemasan
        lanternLight.intensity = 1.8f;
        lanternLight.range = 9.5f;
        lanternLight.shadows = LightShadows.None; // Bebas overhead cubemap shadow di mobile

        FireLightFlicker lanternFlicker = lanternGO.GetComponent<FireLightFlicker>();
        if (lanternFlicker == null) lanternFlicker = lanternGO.AddComponent<FireLightFlicker>();
        lanternFlicker.minIntensity = 1.3f;
        lanternFlicker.maxIntensity = 2.2f;
        lanternFlicker.flickerSpeed = 6.0f;

        // Visual prop lentera kecil (Cylinder) jika belum ada
        Transform lanternMeshChild = lanternGO.transform.Find("Mesh_LenteraProp");
        if (lanternMeshChild == null)
        {
            GameObject lMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lMesh.name = "Mesh_LenteraProp";
            lMesh.transform.SetParent(lanternGO.transform, false);
            lMesh.transform.localPosition = Vector3.zero;
            lMesh.transform.localScale = new Vector3(0.2f, 0.25f, 0.2f);
            Collider col = lMesh.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            MeshRenderer mr = lMesh.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Material m = new Material(Shader.Find("Standard"));
                m.color = new Color(0.9f, 0.65f, 0.3f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.8f, 0.5f, 0.2f));
                mr.sharedMaterial = m;
            }
        }

        // 6. Setup Bara Api Gambut di Tepi Jurang
        GameObject cliffTrigger = GameObject.Find("Cube_Jurang_Trigger");
        Vector3 cliffPos = cliffTrigger != null ? cliffTrigger.transform.position : shelterPos + new Vector3(0f, 0f, 10f);

        GameObject embersGO = GameObject.Find("Cliff_PeatEmbers_Light");
        if (embersGO == null)
        {
            embersGO = new GameObject("Cliff_PeatEmbers_Light");
        }

        if (cliffTrigger != null)
        {
            embersGO.transform.SetParent(cliffTrigger.transform, true);
            embersGO.transform.position = cliffPos + new Vector3(0f, 0.5f, 0f);
        }
        else
        {
            embersGO.transform.SetParent(lightFolder.transform, true);
            embersGO.transform.position = cliffPos + new Vector3(0f, 0.5f, 0f);
        }

        Light embersLight = embersGO.GetComponent<Light>();
        if (embersLight == null) embersLight = embersGO.AddComponent<Light>();

        embersLight.type = LightType.Point;
        embersLight.color = new Color(1.0f, 0.35f, 0.12f, 1f); // Bara gambut merah menyala
        embersLight.intensity = 0.9f;
        embersLight.range = 6.0f;
        embersLight.shadows = LightShadows.None;

        FireLightFlicker embersFlicker = embersGO.GetComponent<FireLightFlicker>();
        if (embersFlicker == null) embersFlicker = embersGO.AddComponent<FireLightFlicker>();
        embersFlicker.minIntensity = 0.5f;
        embersFlicker.maxIntensity = 1.2f;
        embersFlicker.flickerSpeed = 4.0f;

        // 7. Pasang KarthuliaAtmosphereController pada Folder Lighting
        KarthuliaAtmosphereController atmos = lightFolder.GetComponent<KarthuliaAtmosphereController>();
        if (atmos == null) atmos = lightFolder.AddComponent<KarthuliaAtmosphereController>();
        atmos.nightSkyboxMaterial = skyboxMat;
        atmos.mainLight = moonLight;
        atmos.nightFogDensity = 0.020f;
        atmos.nightFogColor = RenderSettings.fogColor;
        atmos.ApplyNightAtmosphere();

        // 8. Tuning Material Alam PBR (Wet Rain Sheen)
        TuneNatureMaterials();

        // 9. Konfigurasi Terrain Layers & Lighting
        ConfigureTerrainLayersAndSettings();

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        Debug.Log("[KarthuliaLightingSetupEditor] Tata cahaya dramatis & realistis berhasil diterapkan pada scene!");
    }

    private static void TuneNatureMaterials()
    {
        TuneMaterial("M_Leaves_Beringin", new Color(0.18f, 0.36f, 0.14f), 0.38f);
        TuneMaterial("M_Leaves_Mahoni", new Color(0.24f, 0.46f, 0.16f), 0.35f);
        TuneMaterial("M_Bark_Beringin", new Color(0.40f, 0.36f, 0.32f), 0.22f);
        TuneMaterial("M_Bark_Mahoni", new Color(0.44f, 0.32f, 0.22f), 0.20f);
        TuneMaterial("M_Bark_DeadTree", new Color(0.32f, 0.30f, 0.28f), 0.15f);
        TuneMaterial("M_Burnt_Bark_Full", new Color(0.08f, 0.07f, 0.06f), 0.25f);
        TuneMaterial("M_Rock_Forest", new Color(0.38f, 0.38f, 0.36f), 0.32f);
        TuneMaterial("M_Grass_Forest", new Color(0.26f, 0.48f, 0.18f), 0.30f);
    }

    private static void TuneMaterial(string matName, Color color, float smoothness)
    {
        string p = $"{MatDir}/{matName}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m != null)
        {
            m.color = color;
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", 0.0f);
            m.SetFloat("_SpecularHighlights", 1f);
            m.SetFloat("_GlossyReflections", 1f);
            m.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(m);
        }
    }

    private static void ConfigureTerrainLayersAndSettings()
    {
        Terrain terrain = Object.FindFirstObjectByType<Terrain>(FindObjectsInactive.Include);
        if (terrain == null || terrain.terrainData == null) return;

        Undo.RecordObject(terrain.terrainData, "Configure Terrain Layers");
        Undo.RecordObject(terrain, "Configure Terrain Settings");

        string[] layerNames = new string[]
        {
            "ForestFloor_Layer",
            "Mud_Layer",
            "TrailRoad_Layer",
            "BurnedAsh_Layer",
            "Rock_Layer"
        };

        var layers = new System.Collections.Generic.List<TerrainLayer>();
        foreach (var lName in layerNames)
        {
            string p = $"{TerrainLayerDir}/{lName}.terrainlayer";
            TerrainLayer tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
            if (tl != null)
            {
                layers.Add(tl);
            }
        }

        if (layers.Count > 0)
        {
            terrain.terrainData.terrainLayers = layers.ToArray();
            EditorUtility.SetDirty(terrain.terrainData);
        }

        terrain.drawTreesAndFoliage = true;
        terrain.treeDistance = 250f;
        terrain.treeBillboardDistance = 50f;
        terrain.treeCrossFadeLength = 20f;
        terrain.detailObjectDistance = 60f;
        terrain.heightmapPixelError = 5f;
        terrain.basemapDistance = 100f;
        terrain.Flush();

        EditorUtility.SetDirty(terrain);
    }
}
#endif
