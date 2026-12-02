using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

/// <summary>
/// Mengatur Alur Cerita & Prolog untuk Episode Karthulia:
/// 1. Setelah cutscene pembuka selesai, player LANGSUNG BISA DIKONTROL bergerak bebas.
/// 2. Di dekat shelter awal, terdapat Api Unggun Besar yang membara hangat menerangi hutan.
/// 3. Player berjalan menyusuri jalan setapak menuju Trigger 1 (Cuaca Buruk).
/// 4. Saat Trigger 1 tersentuh:
///    - Kilat menyambar terang (White screen flash + directional light surge)
///    - Suara guntur menggelegar
///    - Hujan tiba-tiba turun deras (Heavy Rain Particle System & Audio aktif seketika!)
///    - Monolog batin badai & pembaruan objektif misi.
/// 5. Player lanjut berlari menuju Trigger 2 di bibir jurang (tebing terjal 13 meter).
/// 6. Saat Trigger 2 tersentuh:
///    - Kontrol terkunci, monolog panik, suara longsor, kamera menunduk ke jurang gelap.
///    - Layar Fade to Black.
///    - Hujan & badai dihentikan.
///    - Terrain berganti dari Hutan ke Desa.
///    - Pencahayaan berganti dari Malam Badai ke Siang Hari Berasap Gambut.
///    - Player terbangun di desa, fade in, monolog baru & objektif desa.
/// </summary>
public class KarhutlaStoryPrologue : MonoBehaviour
{
    [Header("=== PLAYER REFERENCES ===")]
    public PlayerController playerController;
    public Camera playerCamera;
    public Transform playerTransform;

    [Header("=== OBJECTS & TRIGGERS ===")]
    [Tooltip("Placeholder Shelter tempat player berteduh di awal")]
    public GameObject shelterObject;

    [Tooltip("Api unggun besar dengan api berkobar")]
    public GameObject campfireObject;

    [Tooltip("Trigger 1: Di jalan setapak hutan (Memicu kilat & hujan deras)")]
    public Collider stormWeatherTrigger;

    [Tooltip("Trigger 2: Di tepi tebing/jurang (Memicu jatuh & transisi ke desa)")]
    public Collider cliffTrigger;

    [Tooltip("Titik tujuan player terbangun di desa setelah jatuh")]
    public Transform villageSpawnPoint;

    [Header("=== WEATHER & RAIN SYSTEM ===")]
    [Tooltip("Sistem partikel hujan deras")]
    public ParticleSystem rainParticleSystem;

    [Tooltip("Audio source untuk suara hujan deras mengguyur")]
    public AudioSource rainAudioSource;

    [Tooltip("Efek tetesan air hujan pada POV kamera / layar screen player")]
    public CameraRainDropsOverlay cameraRainDrops;

    [Header("=== DUAL TERRAIN SWITCHING ===")]
    [Tooltip("Terrain Hutan (Malam Badai)")]
    public GameObject terrainHutan;

    [Tooltip("Terrain Desa (Siang Asap Gambut)")]
    public GameObject terrainDesa;

    [Header("=== UI REFERENCES (Auto-Created if empty) ===")]
    public Canvas storyCanvas;
    public CanvasGroup lightningFlashPanel;
    public CanvasGroup fadeBlackPanel;
    public Text monologueText;
    public Text objectiveText;

    [Header("=== AUDIO REFERENCES ===")]
    public AudioSource audioSource;
    public AudioClip thunderSound;
    public AudioClip rainLoopSound;
    public AudioClip landslideSound;

    [Header("=== STORY NARRATIVE TEXTS ===")]
    [TextArea(2, 4)]
    public string monologueInitial = "Malam semakin larut... Aku harus segera menyusuri jalan setapak ini mencari jalan keluar.";

    [TextArea(2, 4)]
    public string monologueStorm = "Sial! Petir dan hujan tiba-tiba turun deras sekali! Aku harus cepat mencari tempat berteduh!";

    [TextArea(2, 4)]
    public string monologueCliff = "Tunggu... tanahnya amblas?! JURAANG...!! AARGH!";

    [TextArea(2, 4)]
    public string monologueWakeUpVillage = "Unghh... Di mana... aku...?";

    public string missionObjective1 = "Susuri jalan setapak di hutan";
    public string missionObjectiveStorm = "Cari tempat berteduh dari hujan badai!";
    public string missionObjective2 = "Bangkit dari dipan dan cari pemilik rumah desa ini";

    [Header("=== TIMING & ANIMATION SETTINGS ===")]
    public float flashDuration = 0.25f;
    public float lookDownAngle = 60f;
    public float lookDownDuration = 0.8f;
    public float fadeDuration = 1.0f;

    private bool hasTriggeredStorm = false;
    private bool hasTriggeredCliff = false;
    private Quaternion initialCameraRotation;
    private bool isProloguePlaying = false;
    private Coroutine monologueHideRoutine;

    private readonly List<GameObject> cachedHutanObjects = new List<GameObject>();
    private readonly List<GameObject> cachedDesaObjects = new List<GameObject>();
    private bool hasCachedZoneObjects = false;
    private bool currentZoneIsHutan = true;
    private Material cachedNightSkybox;
    private Material cachedDaySkybox;

    public bool IsProloguePlaying() => isProloguePlaying;

    private void Awake()
    {
        if (RenderSettings.skybox != null && !RenderSettings.skybox.name.Contains("day") && !RenderSettings.skybox.name.Contains("Day"))
        {
            cachedNightSkybox = RenderSettings.skybox;
        }

        EnsurePlayerReferences();
        EnsureUIReferences();
        EnsureWeatherSystem();
        EnsureTerrainReferences();
        CacheZoneObjects();

        bool startInHutan = playerTransform == null || playerTransform.position.x < 250f;
        SetZoneActive(startInHutan);
    }

    public void EnsureTerrainReferences()
    {
        if (terrainHutan == null || terrainDesa == null)
        {
            Terrain[] allTerrains = FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in allTerrains)
            {
                if (t.name.Contains("Hutan") && terrainHutan == null) terrainHutan = t.gameObject;
                else if (t.name.Contains("Desa") && terrainDesa == null) terrainDesa = t.gameObject;
            }
        }
    }

    private void CacheZoneObjects()
    {
        if (hasCachedZoneObjects) return;
        hasCachedZoneObjects = true;

        if (villageSpawnPoint == null)
        {
            GameObject spObj = GameObject.Find("Target_DesaSpawnPoint");
            if (spObj != null) villageSpawnPoint = spObj.transform;
        }

        string[] hutanNames = new string[]
        {
            "Perimeter_Gunung_Tinggi",
            "Cube_Shelter_Placeholder",
            "Floor_Shelter_Platform",
            "Cube_Storm_Trigger",
            "Cube_Jurang_Trigger",
            "Pagar_Jalan_Hutan",
            "Campfire",
            "Campfire_ApiUnggun_Besar",
            "Zona1_Basecamp_Shelter",
            "Zona2_Tong_Pembakar_Hutan",
            "Zona3_Puncak_Jurang_Amblas",
            "Pertigaan_Jalan_Bukit"
        };
        foreach (var n in hutanNames)
        {
            GameObject go = GameObject.Find(n);
            if (go != null && !cachedHutanObjects.Contains(go)) cachedHutanObjects.Add(go);
        }

        string[] desaNames = new string[]
        {
            "Rumah_Warga_Desa",
            "Fitur_Air_Desa",
            "Sawah_Berundak_Karthulia",
            "Kolam_Ikan_Warga",
            "Gubuk_Sawah_Petani",
            "NPC_Interactive_Character",
            "Warga Desa",
            "Lentera_Gubuk",
            "Lentera_Jalan",
            "Lentera_Kamar_Warga",
            "Locked_Door_To_Exit",
            "Door",
            "Interact_Cupboard",
            "Key_School_Exit",
            "EnemyWayPoints",
            "WinTrigger"
        };
        foreach (var n in desaNames)
        {
            GameObject go = GameObject.Find(n);
            if (go != null && !cachedDesaObjects.Contains(go)) cachedDesaObjects.Add(go);
        }

        // Pastikan seluruh karakter NPC masuk ke cachedDesaObjects (aktif saat di Terrain_Desa, nonaktif saat di Terrain_Hutan)
        NPCWandererDialogue[] npcs = FindObjectsByType<NPCWandererDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var npc in npcs)
        {
            if (npc != null && !cachedDesaObjects.Contains(npc.gameObject))
            {
                cachedDesaObjects.Add(npc.gameObject);
            }
        }

        OptimizeSceneRuntimeOnce();
    }

    private bool hasOptimizedRuntimeOnce = false;

    private void OptimizeSceneRuntimeOnce()
    {
        if (hasOptimizedRuntimeOnce) return;
        hasOptimizedRuntimeOnce = true;

        // Hapus seluruh objek & komponen Fog / Kabut dari scene
        ForestAreaFogZone.DestroyAllFogObjects();
        ForestAreaFogZone[] fogZones = FindObjectsByType<ForestAreaFogZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var fz in fogZones) { if (fz != null) Destroy(fz.gameObject); }
        PlayerFollowFog[] followFogs = FindObjectsByType<PlayerFollowFog>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var pf in followFogs) { if (pf != null) Destroy(pf.gameObject); }

        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.shadowDistance = 0f;
        QualitySettings.pixelLightCount = 1;

        // 1. Matikan seluruh Shadow Casting & Receive Shadows pada semua Renderer di scene
        Renderer[] allRenderers = FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var r in allRenderers)
        {
            if (r == null) continue;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // 2. Gabungkan (CombineMesh) objek Rumpun Padi jika belum di-bake permanen di Editor
        bool alreadyBaked = GameObject.Find("Combined_Rumpun_Petak_1_Atas") != null;
        GameObject sawahRoot = GameObject.Find("Sawah_Berundak_Karthulia");
        if (!alreadyBaked && sawahRoot != null)
        {
            string[] petakNames = new string[] { "Petak_1_Atas", "Petak_2_Tengah", "Petak_3_Bawah" };
            foreach (var pName in petakNames)
            {
                Transform petak = sawahRoot.transform.Find(pName);
                if (petak != null) CombineChildMeshesByPrefix(petak, "Rumpun_");
            }
        }

        // 3. Gabungkan mesh objek statis dekorasi hutan (Batu_Alam_Hutan, Pagar_Jalan_Hutan, Props_Hutan_Karthulia, Perimeter_Gunung_Tinggi) agar hemat ratusan Draw Calls
        string[] staticGroupsToCombine = new string[]
        {
            "Batu_Alam_Hutan",
            "Pagar_Jalan_Hutan",
            "Perimeter_Gunung_Tinggi"
        };
        foreach (var groupName in staticGroupsToCombine)
        {
            GameObject groupObj = GameObject.Find(groupName);
            if (groupObj != null)
            {
                // Hapus MeshCollider berat pada batu dekorasi pinggiran/hutan
                if (groupName == "Batu_Alam_Hutan" || groupName == "Perimeter_Gunung_Tinggi")
                {
                    MeshCollider[] mcs = groupObj.GetComponentsInChildren<MeshCollider>(true);
                    foreach (var mc in mcs)
                    {
                        if (mc != null) Destroy(mc);
                    }
                }
                CombineStaticGroupByMaterial(groupObj.transform);
            }
        }
    }

    private void CombineChildMeshesByPrefix(Transform parent, string prefix)
    {
        List<MeshFilter> filters = new List<MeshFilter>();
        Material sharedMat = null;
        foreach (Transform child in parent)
        {
            if (child != null && child.name.StartsWith(prefix))
            {
                MeshFilter mf = child.GetComponent<MeshFilter>();
                MeshRenderer mr = child.GetComponent<MeshRenderer>();
                if (mf != null && mf.sharedMesh != null && mr != null)
                {
                    filters.Add(mf);
                    if (sharedMat == null) sharedMat = mr.sharedMaterial;
                }
            }
        }

        if (filters.Count > 1 && sharedMat != null)
        {
            CombineInstance[] combine = new CombineInstance[filters.Count];
            Matrix4x4 parentWorldToLocal = parent.worldToLocalMatrix;
            for (int i = 0; i < filters.Count; i++)
            {
                combine[i].mesh = filters[i].sharedMesh;
                combine[i].transform = parentWorldToLocal * filters[i].transform.localToWorldMatrix;
                filters[i].gameObject.SetActive(false);
            }

            GameObject combinedGo = new GameObject(parent.name + "_Combined");
            combinedGo.transform.SetParent(parent, false);
            combinedGo.transform.localPosition = Vector3.zero;
            combinedGo.transform.localRotation = Quaternion.identity;
            combinedGo.transform.localScale = Vector3.one;

            Mesh combinedMesh = new Mesh();
            combinedMesh.name = parent.name + "_CombinedMesh";
            combinedMesh.indexFormat = IndexFormat.UInt32;
            combinedMesh.CombineMeshes(combine, true, true);

            MeshFilter cmf = combinedGo.AddComponent<MeshFilter>();
            cmf.sharedMesh = combinedMesh;
            MeshRenderer cmr = combinedGo.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = sharedMat;
            cmr.shadowCastingMode = ShadowCastingMode.Off;
            cmr.receiveShadows = false;
        }
    }

    private void CombineStaticGroupByMaterial(Transform groupRoot)
    {
        if (groupRoot == null) return;
        MeshRenderer[] renderers = groupRoot.GetComponentsInChildren<MeshRenderer>(false);
        if (renderers == null || renderers.Length <= 2) return;

        Dictionary<Material, List<MeshFilter>> byMat = new Dictionary<Material, List<MeshFilter>>();
        foreach (var mr in renderers)
        {
            if (mr == null || mr.sharedMaterial == null || mr.sharedMaterials.Length > 1) continue;
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            if (!byMat.TryGetValue(mr.sharedMaterial, out var list))
            {
                list = new List<MeshFilter>();
                byMat[mr.sharedMaterial] = list;
            }
            list.Add(mf);
        }

        Matrix4x4 rootWorldToLocal = groupRoot.worldToLocalMatrix;
        foreach (var kvp in byMat)
        {
            var list = kvp.Value;
            if (list.Count <= 1) continue;

            CombineInstance[] combine = new CombineInstance[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                combine[i].mesh = list[i].sharedMesh;
                combine[i].transform = rootWorldToLocal * list[i].transform.localToWorldMatrix;
                MeshRenderer mr = list[i].GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }

            GameObject combinedGo = new GameObject(groupRoot.name + "_Batch_" + kvp.Key.name);
            combinedGo.transform.SetParent(groupRoot, false);
            combinedGo.transform.localPosition = Vector3.zero;
            combinedGo.transform.localRotation = Quaternion.identity;
            combinedGo.transform.localScale = Vector3.one;

            Mesh combinedMesh = new Mesh();
            combinedMesh.name = combinedGo.name;
            combinedMesh.indexFormat = IndexFormat.UInt32;
            combinedMesh.CombineMeshes(combine, true, true);

            MeshFilter cmf = combinedGo.AddComponent<MeshFilter>();
            cmf.sharedMesh = combinedMesh;
            MeshRenderer cmr = combinedGo.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = kvp.Key;
            cmr.shadowCastingMode = ShadowCastingMode.Off;
            cmr.receiveShadows = false;
        }
    }

    public void SetZoneActive(bool isHutan)
    {
        currentZoneIsHutan = isHutan;
        EnsureTerrainReferences();
        CacheZoneObjects();

        if (terrainHutan != null)
        {
            terrainHutan.SetActive(isHutan);
            if (isHutan)
            {
                Terrain th = terrainHutan.GetComponent<Terrain>();
                if (th != null) { th.drawHeightmap = true; th.enabled = true; }
            }
        }
        if (terrainDesa != null)
        {
            terrainDesa.SetActive(!isHutan);
            if (!isHutan)
            {
                Terrain td = terrainDesa.GetComponent<Terrain>();
                if (td != null) { td.drawHeightmap = true; td.enabled = true; }
            }
        }

        foreach (var go in cachedHutanObjects)
        {
            if (go != null) go.SetActive(isHutan);
        }

        foreach (var go in cachedDesaObjects)
        {
            if (go != null) go.SetActive(!isHutan);
        }

        AssetBundleSkyboxShaderFixer.FixTerrainRuntime();

        if (isHutan)
        {
            ApplyDarkForestLightingRuntime();
        }
        else
        {
            ApplyDayVillageLightingRuntime();
        }
    }

    public void ApplyDarkForestLightingRuntime()
    {
        if (KarthuliaAtmosphereController.Instance != null)
        {
            if (cachedNightSkybox != null && KarthuliaAtmosphereController.Instance.nightSkyboxMaterial == null)
            {
                KarthuliaAtmosphereController.Instance.nightSkyboxMaterial = cachedNightSkybox;
            }
            KarthuliaAtmosphereController.Instance.SwitchToNightMode();
        }

        // 1. Skybox Pegunungan Malam Gelap (Terrain_Hutan = Malam)
        if (cachedNightSkybox != null)
        {
            RenderSettings.skybox = cachedNightSkybox;
        }
        AssetBundleSkyboxShaderFixer.FixSkyboxRuntime();
        if (RenderSettings.skybox != null)
        {
            if (RenderSettings.skybox.HasProperty("_Exposure"))
                RenderSettings.skybox.SetFloat("_Exposure", 0.18f);
            if (RenderSettings.skybox.HasProperty("_Tint"))
                RenderSettings.skybox.SetColor("_Tint", new Color(0.18f, 0.20f, 0.26f, 0.5f));
        }

        // 2. Ambient Trilight Gelap Gulita (Fokus Senter Player)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.015f, 0.018f, 0.025f, 1f);     // Sangat gelap
        RenderSettings.ambientEquatorColor = new Color(0.008f, 0.010f, 0.012f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.002f, 0.002f, 0.002f, 1f); // Tanah hitam pekat
        RenderSettings.ambientIntensity = 0.35f;

        // 3. Kabut (Fog) Dimatikan Total Sesuai Permintaan
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;

        // Nonaktifkan seluruh partikel kabut
        PlayerFollowFog followFog = Object.FindFirstObjectByType<PlayerFollowFog>();
        if (followFog != null)
        {
            followFog.gameObject.SetActive(false);
        }

        // 4. Directional Light (Moonlight) Redup Sangat Minim (0.04f), Tanpa Shadow & Spotlight Senter Terang
        QualitySettings.shadows = ShadowQuality.Disable;
        Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l == null) continue;
            l.shadows = LightShadows.None;
            string lName = l.gameObject.name;
            string pName = l.transform.parent != null ? l.transform.parent.name : "";
            if (lName.Contains("Cliff_PeatEmbers") || lName.Contains("Cahaya_Lentera") || pName.Contains("Lentera_"))
            {
                l.enabled = false;
                continue;
            }
            if (l.type == LightType.Directional)
            {
                l.transform.rotation = Quaternion.Euler(42f, -45f, 0f);
                l.intensity = 0.04f; // Siluet redup samar-samar pada bukit/pohon atas
                l.color = new Color(0.40f, 0.48f, 0.62f, 1f);
                RenderSettings.sun = l;
            }
            else if (l.type == LightType.Spot)
            {
                // Senter Player: Sumber cahaya utama yang menembus kegelapan malam hutan
                l.enabled = true;
                l.renderMode = LightRenderMode.ForcePixel;
                // Pertahankan range & intensity yang diatur user di Inspector (jangan overwrite ke 20f)
                if (l.range <= 0f) l.range = 30f;
                if (l.intensity <= 0f) l.intensity = 2.0f;
            }
            else if (l.type == LightType.Point)
            {
                l.renderMode = LightRenderMode.ForceVertex;
                // Pertahankan range & intensity yang diatur user di Inspector
                if (l.range <= 0f) l.range = 9f;
                if (l.intensity <= 0f) l.intensity = 1.2f;
            }
        }

        // 5. Kamera: Far clip plane di hutan malam (50m sudah sangat jauh untuk jangkauan senter 20m)
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            if (cam == null || cam.gameObject.name.Contains("UI") || cam.gameObject.name.Contains("Overlay")) continue;
            cam.farClipPlane = 50f;
        }

        // 6. Terrain Hutan: 1 TerrainLayer (ForestFloor) & detail rumput ringan sesuai radius senter
        Terrain[] terrains = FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in terrains)
        {
            if (t == null) continue;
            t.shadowCastingMode = ShadowCastingMode.Off;
            t.reflectionProbeUsage = ReflectionProbeUsage.Off;
            t.drawInstanced = true;
            if (t.name.Contains("Hutan"))
            {
                t.detailObjectDistance = 45f;
                t.detailObjectDensity = 1.0f;
                t.treeDistance = 45f;
                t.treeBillboardDistance = 12f;
                t.treeMaximumFullLODCount = 4;
                t.heightmapPixelError = 16f;
                t.basemapDistance = 25f;
            }
        }

        DynamicGI.UpdateEnvironment();
    }

    public void ApplyDayVillageLightingRuntime()
    {
        if (KarthuliaAtmosphereController.Instance != null)
        {
            KarthuliaAtmosphereController.Instance.SetStormFog(false, 0.1f);
            KarthuliaAtmosphereController.Instance.SwitchToDayMode();
        }

        // 1. Skybox Siang Hari (Terrain_Desa = Siang)
        if (cachedDaySkybox == null)
        {
            if (KarthuliaAtmosphereController.Instance != null && KarthuliaAtmosphereController.Instance.daySkyboxMaterial != null)
            {
                cachedDaySkybox = KarthuliaAtmosphereController.Instance.daySkyboxMaterial;
            }
#if UNITY_EDITOR
            if (cachedDaySkybox == null)
            {
                cachedDaySkybox = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/SKY/karthulia_day_sky.mat");
            }
#endif
            if (cachedDaySkybox == null)
            {
                Shader procShader = Shader.Find("Skybox/Procedural");
                if (procShader != null)
                {
                    cachedDaySkybox = new Material(procShader);
                    cachedDaySkybox.name = "M_Runtime_Karthulia_Day_Sky";
                }
            }
        }

        if (cachedDaySkybox != null)
        {
            Shader procShader = Shader.Find("Skybox/Procedural");
            if (procShader != null) cachedDaySkybox.shader = procShader;

            cachedDaySkybox.EnableKeyword("_SUNDISK_HIGH_QUALITY");
            if (cachedDaySkybox.HasProperty("_SunDisk")) cachedDaySkybox.SetFloat("_SunDisk", 2f);
            if (cachedDaySkybox.HasProperty("_SunSize")) cachedDaySkybox.SetFloat("_SunSize", 0.04f);
            if (cachedDaySkybox.HasProperty("_SunSizeConvergence")) cachedDaySkybox.SetFloat("_SunSizeConvergence", 5f);
            if (cachedDaySkybox.HasProperty("_AtmosphereThickness")) cachedDaySkybox.SetFloat("_AtmosphereThickness", 1.35f);
            if (cachedDaySkybox.HasProperty("_SkyTint")) cachedDaySkybox.SetColor("_SkyTint", new Color(0.70f, 0.65f, 0.58f, 1f));
            if (cachedDaySkybox.HasProperty("_GroundColor")) cachedDaySkybox.SetColor("_GroundColor", new Color(0.32f, 0.28f, 0.22f, 1f));
            if (cachedDaySkybox.HasProperty("_Exposure")) cachedDaySkybox.SetFloat("_Exposure", 0.95f);

            RenderSettings.skybox = cachedDaySkybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            AssetBundleSkyboxShaderFixer.FixSkyboxRuntime();
        }

        // 2. Ambient Trilight Siang Terang (Terrain_Desa)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.70f, 0.64f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.52f, 0.50f, 0.45f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.20f, 1f);
        RenderSettings.ambientIntensity = 1.0f;

        // 3. Fog Siang Dimatikan
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;

        // 4. Directional Light (Sunlight Siang Terik Tanpa Shadow) & Matikan Senter Malam
        QualitySettings.shadows = ShadowQuality.Disable;
        Light[] allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l == null) continue;
            l.shadows = LightShadows.None;
            if (l.type == LightType.Directional)
            {
                l.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
                l.intensity = 1.05f;
                l.color = new Color(1.0f, 0.95f, 0.85f, 1f);
                RenderSettings.sun = l;
            }
            else if (l.type == LightType.Spot || l.type == LightType.Point)
            {
                // Siang hari di desa tidak memerlukan senter malam maupun lampu lentera
                l.intensity = 0f;
                l.enabled = false;
            }
        }

        // 5. Kamera: FarClipPlane 120m untuk pemandangan desa siang
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            if (cam == null || cam.gameObject.name.Contains("UI") || cam.gameObject.name.Contains("Overlay")) continue;
            cam.farClipPlane = 120f;
        }

        DynamicGI.UpdateEnvironment();
    }

    private void Start()
    {
        bool startInHutan = playerTransform == null || playerTransform.position.x < 250f;
        SetZoneActive(startInHutan);
        if (startInHutan)
        {
            StartCoroutine(PlayPrologueSequence());
        }
    }

    private void Update()
    {
        if (playerTransform == null) return;

        bool isNowInHutan = playerTransform.position.x < 250f;
        if (isNowInHutan != currentZoneIsHutan)
        {
            SetZoneActive(isNowInHutan);
        }

        // Jika menu / pause / option muncul, sembunyikan storyCanvas agar menu selalu berada di paling atas
        if (storyCanvas != null)
        {
            bool isPaused = Time.timeScale == 0f || (GameControll.Instance != null && GameControll.Instance.pausePanel != null && GameControll.Instance.pausePanel.activeInHierarchy);
            if (isPaused && storyCanvas.enabled)
            {
                storyCanvas.enabled = false;
            }
            else if (!isPaused && !storyCanvas.enabled)
            {
                storyCanvas.enabled = true;
            }
        }
    }

    private void EnsurePlayerReferences()
    {
        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        if (playerController != null)
        {
            if (playerTransform == null) playerTransform = playerController.transform;
            if (playerCamera == null) playerCamera = playerController.GetComponentInChildren<Camera>(true);
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (thunderSound == null) thunderSound = CreateProceduralThunderClip();
        if (rainLoopSound == null) rainLoopSound = CreateProceduralRainClip();
        if (landslideSound == null) landslideSound = CreateProceduralLandslideClip();

        // Cari atau pastikan Trigger 1 (Cuaca Buruk) dengan Cube yang terlihat
        if (stormWeatherTrigger == null)
        {
            GameObject stormObj = GameObject.Find("Cube_Storm_Trigger");
            if (stormObj != null)
            {
                stormWeatherTrigger = stormObj.GetComponent<Collider>();
            }
            else if (playerTransform != null)
            {
                Vector3 stormPos = playerTransform.position + new Vector3(0f, 0.5f, 15f);
                GameObject stObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stObj.name = "Cube_Storm_Trigger";
                stObj.transform.position = stormPos;
                stObj.transform.localScale = new Vector3(14f, 4f, 4f);
                BoxCollider bc = stObj.GetComponent<BoxCollider>();
                if (bc != null) bc.isTrigger = true;
                StormWeatherTrigger swt = stObj.AddComponent<StormWeatherTrigger>();
                swt.prologueManager = this;
                stormWeatherTrigger = bc;
            }
        }

        if (stormWeatherTrigger != null)
        {
            MeshRenderer mr = stormWeatherTrigger.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = !Application.isPlaying;
        }

        // Cari Trigger 2 (Jurang) dengan Cube yang terlihat
        if (cliffTrigger == null)
        {
            GameObject cliffObj = GameObject.Find("Cube_Jurang_Trigger");
            if (cliffObj != null)
            {
                cliffTrigger = cliffObj.GetComponent<Collider>();
                CliffFallTrigger cft = cliffObj.GetComponent<CliffFallTrigger>();
                if (cft == null) cft = cliffObj.AddComponent<CliffFallTrigger>();
                cft.prologueManager = this;
            }
        }

        if (cliffTrigger != null)
        {
            MeshRenderer mr = cliffTrigger.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = !Application.isPlaying;
        }

        // Cari Api Unggun
        if (campfireObject == null)
        {
            campfireObject = GameObject.Find("Campfire_ApiUnggun_Besar");
        }

        // Pastikan pijakan awal player tepat menapak di atas permukaan tanah/lantai
        EnsureGroundedFooting();
    }

    private void EnsureGroundedFooting()
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null)
        {
            Terrain[] allT = FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allT != null)
            {
                foreach (var ter in allT)
                {
                    if (ter.gameObject.activeInHierarchy) { t = ter; break; }
                }
            }
        }

        if (t != null && playerTransform != null)
        {
            float groundY = t.SampleHeight(playerTransform.position) + t.transform.position.y;
            float footY = playerTransform.position.y - 1.0f;

            // Jika kaki player berada di bawah tanah atau melayang terlalu tinggi
            if (footY < groundY - 0.05f || footY > groundY + 2.0f)
            {
                CharacterController cc = playerController != null ? playerController.GetComponent<CharacterController>() : null;
                if (cc != null) cc.enabled = false;

                playerTransform.position = new Vector3(playerTransform.position.x, groundY + 1.15f, playerTransform.position.z);

                if (cc != null) cc.enabled = true;
            }
        }
    }

    private void EnsureWeatherSystem()
    {
        // Pastikan rain particle system & audio tersedia
        if (rainParticleSystem == null)
        {
            GameObject rainObj = GameObject.Find("Environment_HeavyRainSystem");
            if (rainObj == null)
            {
                rainObj = new GameObject("Environment_HeavyRainSystem");
                rainObj.transform.position = playerTransform != null ? playerTransform.position + new Vector3(0f, 20f, 15f) : new Vector3(70f, 26f, 50f);
                ParticleSystem ps = rainObj.AddComponent<ParticleSystem>();
                ParticleSystemRenderer psRenderer = rainObj.GetComponent<ParticleSystemRenderer>();
                psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                psRenderer.lengthScale = 4.0f;
                psRenderer.velocityScale = 0.015f;

                var main = ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.startLifetime = 0.8f;
                main.startSpeed = 28f;
                main.startSize = 0.08f;
                main.startColor = new Color(0.75f, 0.85f, 0.95f, 0.55f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 60;

                var emission = ps.emission;
                emission.rateOverTime = 45;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(45f, 1f, 55f);

                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.x = -3.0f;
                vel.y = -28.0f;
                vel.z = 2.0f;

                AudioSource rainAudio = rainObj.AddComponent<AudioSource>();
                rainAudio.loop = true;
                rainAudio.playOnAwake = false;
                rainAudio.volume = 0.85f;
            }
            rainParticleSystem = rainObj.GetComponent<ParticleSystem>();
            rainAudioSource = rainObj.GetComponent<AudioSource>();
        }

        // Pastikan partikel hujan yang sudah ada di scene dirampingkan agar tidak memicu 1200 partikel/detik di mobile
        if (rainParticleSystem != null)
        {
            var rMain = rainParticleSystem.main;
            if (rMain.maxParticles > 60) rMain.maxParticles = 60;
            var rEm = rainParticleSystem.emission;
            rEm.rateOverTime = 45f;
        }

        // Pastikan sistem hujan mengikuti player & rintikan mengarah ke POV kamera
        if (rainParticleSystem != null)
        {
            RainFollowPlayer follow = rainParticleSystem.GetComponent<RainFollowPlayer>();
            if (follow == null) follow = rainParticleSystem.gameObject.AddComponent<RainFollowPlayer>();
            follow.playerTransform = playerTransform;
            follow.playerCamera = playerCamera;
            follow.EnsureReferences();
        }

        // Awalnya matikan hujan sampai trigger 1 tersentuh
        if (rainParticleSystem != null)
        {
            rainParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (rainAudioSource != null)
        {
            rainAudioSource.loop = true;
            rainAudioSource.playOnAwake = false;
            if (rainAudioSource.clip == null) rainAudioSource.clip = rainLoopSound;
            rainAudioSource.Stop();
        }

        // Hapus seluruh sistem kabut/fog sesuai permintaan user
        ForestAreaFogZone.DestroyAllFogObjects();
    }

    private void EnsureUIReferences()
    {
        if (storyCanvas == null)
        {
            GameObject canvasObj = GameObject.Find("CANVAS_STORY_PROLOGUE");
            if (canvasObj == null)
            {
                Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in allCanvases)
                {
                    if (c != null && c.gameObject.name == "CANVAS_STORY_PROLOGUE")
                    {
                        canvasObj = c.gameObject;
                        break;
                    }
                }
            }
            if (canvasObj == null)
            {
                canvasObj = new GameObject("CANVAS_STORY_PROLOGUE");
                storyCanvas = canvasObj.AddComponent<Canvas>();
                storyCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                storyCanvas.sortingOrder = 10; // Sorting order rendah agar selalu berada di bawah PauseMenu / Options
                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                canvasObj.AddComponent<GraphicRaycaster>();
            }
            else
            {
                storyCanvas = canvasObj.GetComponent<Canvas>();
                if (!canvasObj.activeSelf) canvasObj.SetActive(true);
            }
        }

        // 1. Panel Flash Putih Petir
        if (lightningFlashPanel == null)
        {
            Transform flashTrans = storyCanvas.transform.Find("Panel_LightningFlash");
            if (flashTrans == null)
            {
                GameObject flashObj = new GameObject("Panel_LightningFlash");
                flashObj.transform.SetParent(storyCanvas.transform, false);
                Image img = flashObj.AddComponent<Image>();
                img.color = Color.white;
                RectTransform rt = flashObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                lightningFlashPanel = flashObj.AddComponent<CanvasGroup>();
                lightningFlashPanel.alpha = 0f;
                lightningFlashPanel.blocksRaycasts = false;
            }
            else
            {
                lightningFlashPanel = flashTrans.GetComponent<CanvasGroup>();
            }
        }

        // 2. Panel Fade Hitam
        if (fadeBlackPanel == null)
        {
            Transform blackTrans = storyCanvas.transform.Find("Panel_FadeBlack");
            if (blackTrans == null)
            {
                GameObject blackObj = new GameObject("Panel_FadeBlack");
                blackObj.transform.SetParent(storyCanvas.transform, false);
                Image img = blackObj.AddComponent<Image>();
                img.color = Color.black;
                RectTransform rt = blackObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                fadeBlackPanel = blackObj.AddComponent<CanvasGroup>();
                fadeBlackPanel.alpha = 0f;
                fadeBlackPanel.blocksRaycasts = false;
            }
            else
            {
                fadeBlackPanel = blackTrans.GetComponent<CanvasGroup>();
            }
        }

        // 3. Teks Misi Atas Tengah (Hanya buat default jika belum ada di scene; jika sudah ada, pertahankan editan Editor!)
        if (objectiveText == null)
        {
            Transform objTrans = storyCanvas.transform.Find("Text_ObjectiveMisi");
            if (objTrans == null)
            {
                GameObject textObj = new GameObject("Text_ObjectiveMisi");
                textObj.transform.SetParent(storyCanvas.transform, false);
                objectiveText = textObj.AddComponent<Text>();
                objectiveText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                objectiveText.fontSize = 36;
                objectiveText.fontStyle = FontStyle.Bold;
                objectiveText.alignment = TextAnchor.UpperCenter;
                objectiveText.color = new Color(1f, 0.88f, 0.45f, 1f);
                objectiveText.raycastTarget = false;

                RectTransform rt = objectiveText.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -64f);
                rt.sizeDelta = new Vector2(820f, 96f);

                Shadow shadow = textObj.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
                shadow.effectDistance = new Vector2(2f, -2f);

                Outline outline = textObj.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
                outline.effectDistance = new Vector2(1.2f, -1.2f);

                textObj.SetActive(false);
            }
            else
            {
                objectiveText = objTrans.GetComponent<Text>();
            }
        }

        // 4. Hapus Text_MonologueSubtitle lama jika masih ada (monolog player kini terpadu di UnifiedSubtitleUI / CANVAS_NPC_SUBTITLE)
        Transform oldMonoTrans = storyCanvas.transform.Find("Text_MonologueSubtitle");
        if (oldMonoTrans != null)
        {
            if (monologueText != null && monologueText.transform == oldMonoTrans) monologueText = null;
            oldMonoTrans.gameObject.SetActive(false);
        }

        // 5. Hapus Panel Efek Tetesan Air Hujan di POV Kamera (Camera Rain Drops) jika ada
        cameraRainDrops = null;
        Transform dropsTrans = storyCanvas.transform.Find("Panel_CameraRainDrops");
        if (dropsTrans != null)
        {
            Destroy(dropsTrans.gameObject);
        }
    }

    private IEnumerator PlayPrologueSequence()
    {
        // 1. Jika ada cutscene teks pembuka yang aktif, tunggu sampai selesai
        while (GameControll.Instance != null && !GameControll.IsGameStarted)
        {
            yield return null;
        }

        // 2. SETELAH CUTSCENE SELESAI: Player LANGSUNG BISA DIKONTROL!
        SetPlayerMovementActive(true);

        // Tampilkan Objektif Awal
        ShowObjective("[!] " + missionObjective1);

        // Tampilkan Monolog Batin Pembuka sambil player berjalan bebas (auto-hide setelah 4 detik)
        ShowMonologueAuto(monologueInitial, 4.0f);
    }

    /// <summary>
    /// Dipanggil oleh Trigger 1 (StormWeatherTrigger) saat disentuh player di jalan setapak.
    /// Menyebabkan kilat menyambar, guntur menggelegar, dan hujan deras tiba-tiba mengguyur!
    /// </summary>
    public void TriggerStormWeather()
    {
        if (hasTriggeredStorm) return;
        hasTriggeredStorm = true;

        StartCoroutine(PlayStormWeatherSequence());
    }

    private IEnumerator PlayStormWeatherSequence()
    {
        // 1. Kilatan Petir Terang
        yield return StartCoroutine(DoLightningFlash());

        // 2. Suara Guntur Menggelegar
        if (thunderSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(thunderSound, 1.0f);
        }

        // 3. Hujan Tiba-Tiba Turun Deras!
        if (rainParticleSystem != null)
        {
            rainParticleSystem.Play(true);
        }

        if (rainAudioSource != null)
        {
            rainAudioSource.volume = 0f;
            rainAudioSource.Play();
            StartCoroutine(FadeAudio(rainAudioSource, 0f, 0.85f, 1.2f));
        }

        // Fog tetap dimatikan total
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;

        // 4. Monolog Batin Cuaca Buruk
        ShowMonologueAuto(monologueStorm, 4.5f);

        // 5. Perbarui Objektif Misi
        ShowObjective("[!] " + missionObjectiveStorm);
    }

    private IEnumerator DoLightningFlash()
    {
        Light dirLight = RenderSettings.sun;
        if (dirLight == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional) { dirLight = l; break; }
            }
        }

        float originalIntensity = dirLight != null ? dirLight.intensity : 0.45f;
        Color originalColor = dirLight != null ? dirLight.color : Color.white;

        if (dirLight != null)
        {
            dirLight.intensity = 4.0f;
            dirLight.color = new Color(0.88f, 0.94f, 1.0f);
        }

        if (lightningFlashPanel != null)
        {
            lightningFlashPanel.alpha = 1f;
            float elapsed = 0f;
            while (elapsed < flashDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / flashDuration;
                lightningFlashPanel.alpha = Mathf.Lerp(1f, 0f, t);
                if (dirLight != null)
                {
                    dirLight.intensity = Mathf.Lerp(4.0f, originalIntensity, t);
                }
                yield return null;
            }
            lightningFlashPanel.alpha = 0f;
        }

        if (dirLight != null)
        {
            dirLight.intensity = originalIntensity;
            dirLight.color = originalColor;
        }
    }

    /// <summary>
    /// Dipanggil oleh Trigger 2 (CliffFallTrigger) saat disentuh player di bibir jurang.
    /// Mengunci kontrol, kamera menunduk lambat, guncangan kamera jatuh hebat dan lama ke jurang dalam,
    /// pingsan dalam kegelapan total, lalu terbangun di atas dipan kamar rumah warga desa dengan efek
    /// kedipan mata perlahan (slow eye blinks) dan monolog "Di mana aku?".
    /// </summary>
    public void TriggerCliffFall()
    {
        if (hasTriggeredCliff) return;
        hasTriggeredCliff = true;
        StartCoroutine(PlayCliffFallSequence());
    }

    private IEnumerator PlayCliffFallSequence()
    {
        // 1. Kunci kontrol player
        SetPlayerMovementActive(false);

        // 2. Monolog panik saat tahu pijakan tanah amblas ke jurang
        ShowMonologue(monologueCliff);

        // Suara gemuruh tanah & bebatuan longsor
        if (landslideSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(landslideSound, 1.0f);
        }

        Vector3 camOriginalLocalPos = playerCamera != null ? playerCamera.transform.localPosition : Vector3.zero;

        // 3. Kamera menunduk ke bawah jurang secara lebih lambat dan menegangkan (1.6 detik)
        if (playerCamera != null)
        {
            initialCameraRotation = playerCamera.transform.localRotation;
            Quaternion targetLookDown = Quaternion.Euler(lookDownAngle, initialCameraRotation.eulerAngles.y, 0f);

            float lookElapsed = 0f;
            float slowLookDuration = 1.6f;
            while (lookElapsed < slowLookDuration)
            {
                lookElapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, lookElapsed / slowLookDuration);
                playerCamera.transform.localRotation = Quaternion.Slerp(initialCameraRotation, targetLookDown, t);
                yield return null;
            }
        }

        // 4. Goyangan Kamera Jatuh Cukup Lama (Terjatuh ke jurang yang tinggi: ~4.8 detik)
        float fallDuration = 4.8f;
        float fallElapsed = 0f;
        Quaternion baseFallRot = playerCamera != null ? playerCamera.transform.localRotation : Quaternion.identity;

        while (fallElapsed < fallDuration)
        {
            fallElapsed += Time.deltaTime;
            float tFall = fallElapsed / fallDuration;

            // Karakter meluncur terperosok ke bawah jurang
            if (playerTransform != null)
            {
                playerTransform.position += (Vector3.down * 6.5f + playerTransform.forward * 2.2f) * Time.deltaTime;
            }

            // Guncangan & putaran kamera jatuh hebat (seperti berguling/terhempas di bebatuan jurang)
            if (playerCamera != null)
            {
                float shakePitch = Mathf.Sin(fallElapsed * 24f) * 7.5f;
                float shakeYaw = Mathf.Cos(fallElapsed * 19f) * 5.0f;
                float shakeRoll = Mathf.Sin(fallElapsed * 13f) * (12f + tFall * 8f); // Berguling miring hingga 20 derajat

                playerCamera.transform.localRotation = Quaternion.Euler(
                    baseFallRot.eulerAngles.x + shakePitch,
                    baseFallRot.eulerAngles.y + shakeYaw,
                    shakeRoll
                );

                // Getaran posisi kamera (tremor benturan tebing)
                float jitterX = (Mathf.PerlinNoise(fallElapsed * 28f, 0f) - 0.5f) * 0.22f;
                float jitterY = (Mathf.PerlinNoise(0f, fallElapsed * 28f) - 0.5f) * 0.32f;
                float jitterZ = (Mathf.PerlinNoise(fallElapsed * 28f, fallElapsed * 28f) - 0.5f) * 0.22f;
                playerCamera.transform.localPosition = camOriginalLocalPos + new Vector3(jitterX, jitterY, jitterZ);
            }

            // Mulai meredup gelap secara halus di detik ke 3.0 hingga hitam pekat total di detik 4.8
            if (fallElapsed >= 3.0f && fadeBlackPanel != null)
            {
                fadeBlackPanel.alpha = Mathf.Clamp01((fallElapsed - 3.0f) / 1.8f);
            }

            yield return null;
        }

        // 5. Layar Gelap Gulita Total (Pingsan tidak sadarkan diri)
        if (fadeBlackPanel != null) fadeBlackPanel.alpha = 1f;
        if (playerCamera != null) playerCamera.transform.localPosition = camOriginalLocalPos;
        HideMonologue();

        // Hentikan Hujan & Suara Badai
        if (rainParticleSystem != null)
        {
            rainParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (rainAudioSource != null)
        {
            rainAudioSource.Stop();
        }

        // Jeda hening dalam kegelapan total (1.8 detik)
        yield return new WaitForSeconds(1.8f);

        // 6. Ganti Terrain & Suasana ke Siang Hari Desa saat layar masih gelap gulita
        SetZoneActive(false); // Nonaktifkan Hutan total, aktifkan Desa & props desa

        if (villageSpawnPoint == null)
        {
            GameObject spObj = GameObject.Find("Target_DesaSpawnPoint");
            if (spObj != null) villageSpawnPoint = spObj.transform;
        }

        // Matikan kabut khusus hutan total saat berpindah ke desa
        try
        {
            if (ForestAreaFogZone.Instance != null)
            {
                ForestAreaFogZone.Instance.DisableFogForVillage(0.1f);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Prologue] DisableFogForVillage warning: " + ex.Message);
        }
        RenderSettings.fog = false;

        try
        {
            ApplyDayVillageLightingRuntime();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Prologue] SwitchToDayMode warning: " + ex.Message);
        }

        // 7. Pindahkan Player berbaring di atas Dipan Kayu di dalam Rumah Warga Desa
        if (villageSpawnPoint != null && playerTransform != null)
        {
            CharacterController cc = playerController != null ? playerController.GetComponent<CharacterController>() : null;
            if (cc != null) cc.enabled = false;

            // Dapatkan posisi aman menapak kokoh di atas lantai kayu rumah warga
            Vector3 targetSpawnPos = villageSpawnPoint.position;
            GameObject rumahObj = GameObject.Find("Rumah_Warga_Desa");
            if (rumahObj != null)
            {
                // Lantai panggung berada di Y = rumahObj.position.y + 0.40m.
                // CharacterController center = 0 height = 2, sehingga posisi Y player harus minimal +1.42m
                float safeFloorY = rumahObj.transform.position.y + 1.42f;
                if (targetSpawnPos.y < safeFloorY - 0.15f)
                {
                    targetSpawnPos.y = safeFloorY;
                }
            }

            playerTransform.position = targetSpawnPos;
            playerTransform.rotation = villageSpawnPoint.rotation;

            if (cc != null)
            {
                cc.enabled = true;
                cc.Move(Vector3.down * 0.05f); // Lekatkan controller ke lantai
            }

            // Kamera awal dalam posisi berbaring miring di atas bantal/dipan menatap langit-langit kayu & jendela
            if (playerCamera != null)
            {
                playerCamera.transform.localRotation = Quaternion.Euler(-18f, 25f, 14f);
            }
        }

        yield return new WaitForSeconds(0.8f);

        // 8. Efek Berkedip Perlahan (Slow Eye Blinks) & Monolog "Di mana... aku...?"
        // --- KEDIPAN 1: Mata sayu perlahan membuka sedikit lalu terpejam lagi ---
        yield return StartCoroutine(FadeBlack(1f, 0.45f, 1.5f)); // Membuka sayu
        yield return new WaitForSeconds(0.35f);
        yield return StartCoroutine(FadeBlack(0.45f, 0.92f, 0.8f)); // Terpejam lagi karena pusing

        ShowMonologue(monologueWakeUpVillage);
        yield return new WaitForSeconds(0.6f);

        // --- KEDIPAN 2: Mata membuka lebih lebar, ruangan kamar rumah warga mulai terlihat jelas ---
        yield return StartCoroutine(FadeBlack(0.92f, 0.22f, 1.5f));
        ShowMonologue("Kepalaku sakit sekali... Ini di dalam rumah warga...?");
        yield return StartCoroutine(FadeBlack(0.22f, 0.50f, 0.6f)); // Flutter kedip cepat
        yield return new WaitForSeconds(0.3f);

        // --- KEDIPAN 3 & BANGKIT PERLAHAN: Mata membuka penuh dan kamera tegak secara lembut ---
        Coroutine camRiseRoutine = StartCoroutine(SmoothCameraRise(2.2f));
        yield return StartCoroutine(FadeBlack(0.50f, 0f, 1.8f)); // Terbuka jernih sempurna!
        yield return camRiseRoutine;

        ShowMonologueAuto("Seseorang pasti telah menolongku dari jurang itu... Aku harus mencari tahu.", 4.5f);

        // 9. Buka kontrol kembali secara lembut & tampilkan objektif baru
        SetPlayerMovementActive(true);
        ShowObjective("[!] " + missionObjective2);
    }

    private IEnumerator SmoothCameraRise(float duration)
    {
        if (playerCamera == null) yield break;
        Quaternion startRot = playerCamera.transform.localRotation;
        Quaternion endRot = Quaternion.identity;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            playerCamera.transform.localRotation = Quaternion.Slerp(startRot, endRot, t);
            yield return null;
        }

        playerCamera.transform.localRotation = endRot;
    }

    private IEnumerator FadeBlack(float from, float to, float duration)
    {
        if (fadeBlackPanel != null)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                fadeBlackPanel.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            fadeBlackPanel.alpha = to;
        }
    }

    private IEnumerator FadeAudio(AudioSource source, float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            source.volume = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        source.volume = to;
    }

    private void SetPlayerMovementActive(bool active)
    {
        if (playerController != null)
        {
            playerController.enabled = active;
            playerController.locked = !active;
        }

        if (active)
        {
            isProloguePlaying = false;
            if (GameControll.Instance != null)
            {
                GameControll.Instance.StartGameGameplay();
            }
        }
        else
        {
            isProloguePlaying = true;
            if (GameControll.Instance != null)
            {
                GameControll.Instance.LockGameplayForCutscene();
            }
        }
    }

    private void ShowMonologue(string text)
    {
        if (monologueHideRoutine != null)
        {
            StopCoroutine(monologueHideRoutine);
            monologueHideRoutine = null;
        }

        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.ShowPlayerMonologueImmediate(text);
            return;
        }

        if (monologueText != null)
        {
            monologueText.text = text;
            monologueText.gameObject.SetActive(true);
        }
    }

    public void ShowMonologueAuto(string text, float duration)
    {
        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.EnqueuePlayerSubtitle(text, duration);
            return;
        }

        ShowMonologue(text);
        monologueHideRoutine = StartCoroutine(AutoHideMonologue(duration));
    }

    private IEnumerator AutoHideMonologue(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideMonologue();
        monologueHideRoutine = null;
    }

    private void HideMonologue()
    {
        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.HidePlayerMonologueImmediate();
            return;
        }

        if (monologueText != null)
        {
            monologueText.text = "";
            monologueText.gameObject.SetActive(false);
        }
    }

    private void ShowObjective(string text)
    {
        if (objectiveText != null)
        {
            objectiveText.text = text;
            objectiveText.gameObject.SetActive(true);
        }
    }

    #region Procedural Audio Generators
    private AudioClip CreateProceduralThunderClip()
    {
        int sampleRate = 8000;
        int lengthSamples = sampleRate * 2; // 2 seconds @ 8kHz (ringan & instan di CPU mobile)
        float[] samples = new float[lengthSamples];

        System.Random rnd = new System.Random(42);
        float lowPass = 0f;

        for (int i = 0; i < lengthSamples; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);

            // Filter frekuensi rendah (gemuruh guntur)
            lowPass = Mathf.Lerp(lowPass, white, 0.14f);

            // Envelope: Ledakan tajam awal lalu meluruh bergelombang
            float env = 0f;
            if (t < 0.15f)
            {
                env = t / 0.15f * 1.0f;
            }
            else
            {
                float decay = Mathf.Exp(-(t - 0.15f) * 1.4f);
                float rumble = 0.7f + 0.3f * Mathf.Sin(t * 14f);
                env = decay * rumble;
            }

            samples[i] = Mathf.Clamp(lowPass * env * 1.4f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ProceduralThunder", lengthSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateProceduralRainClip()
    {
        int sampleRate = 8000;
        int lengthSamples = sampleRate * 2; // 2 seconds loop @ 8kHz
        float[] samples = new float[lengthSamples];

        System.Random rnd = new System.Random(101);
        float filter = 0f;

        for (int i = 0; i < lengthSamples; i++)
        {
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            filter = Mathf.Lerp(filter, white, 0.30f);

            // Suara rintik hujan deras
            float rainWave = 0.85f + 0.15f * Mathf.Sin((float)i / sampleRate * 4f);
            samples[i] = filter * 0.35f * rainWave;
        }

        AudioClip clip = AudioClip.Create("ProceduralHeavyRain", lengthSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateProceduralLandslideClip()
    {
        int sampleRate = 8000;
        int lengthSamples = (int)(sampleRate * 1.5f); // 1.5 seconds @ 8kHz
        float[] samples = new float[lengthSamples];

        System.Random rnd = new System.Random(999);
        float filter = 0f;

        for (int i = 0; i < lengthSamples; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            filter = Mathf.Lerp(filter, white, 0.10f);

            float env = Mathf.Sin(t / 1.5f * Mathf.PI);
            samples[i] = filter * env * 0.8f;
        }

        AudioClip clip = AudioClip.Create("ProceduralLandslide", lengthSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
    #endregion
}
