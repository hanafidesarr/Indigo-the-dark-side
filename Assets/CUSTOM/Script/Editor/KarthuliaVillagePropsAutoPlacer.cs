#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Otomatis menempatkan aset ringan dari Assets/CUSTOM/Scenes/Karthulia/VillageProps/
/// ke atas Terrain_Desa_Karthulia tanpa menambah menu baru di Unity Editor.
/// Idempoten: hanya berjalan sekali jika 'Desa_VillageProps_Group' belum ada di scene Karthulia.
/// </summary>
[InitializeOnLoad]
public static class KarthuliaVillagePropsAutoPlacer
{
    private const string RootName = "Desa_VillageProps_Group";
    private const string BasePath = "Assets/CUSTOM/Scenes/Karthulia/VillageProps";

    static KarthuliaVillagePropsAutoPlacer()
    {
        EditorApplication.delayCall += TryAutoPlaceVillageProps;
    }

    private static void TryAutoPlaceVillageProps()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating)
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.name.Contains("Karthulia"))
            return;

        // Jika sudah pernah ditempatkan -> tetap bersihkan kamera/light nyasar (misal skp_camera dari FBX SketchUp)
        GameObject existingGroup = GameObject.Find(RootName);
        if (existingGroup != null)
        {
            bool cleaned = CleanupImportedCamerasAndLights(existingGroup);
            if (cleaned)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
                Debug.Log("[KarthuliaVillageProps] Kamera bawaan FBX SketchUp (skp_camera) berhasil dihapus dari Desa_VillageProps_Group!");
            }
            return;
        }

        // Pastikan seluruh FBX di VillageProps tidak meng-import Camera/Light bawaan
        DisableImportedCamerasInVillageProps();

        Terrain desaTerrain = FindDesaTerrain();
        if (desaTerrain == null)
            return;

        // Pastikan aset sudah selesai di-import oleh Unity
        GameObject housePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Buildings/Building_Indo_SimpleHouse_268tris.glb");
        if (housePrefab == null)
        {
            // Aset mungkin masih dalam proses import awal; coba lagi singkat setelah refresh
            AssetDatabase.Refresh();
            housePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Buildings/Building_Indo_SimpleHouse_268tris.glb");
            if (housePrefab == null)
            {
                Debug.LogWarning("[KarthuliaVillageProps] Menunggu Unity menyelesaikan import VillageProps (.glb).");
                return;
            }
        }

        // Optimasi kompresi audio desa ke Vorbis 50% agar hemat ukuran APK
        OptimizeVillageAudio($"{BasePath}/Audio/Audio_VillageAmbience.wav");

        // Parent ke hierarki standar [7. ENVIRONMENT (EDIT HERE)]
        GameObject envRoot = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        if (envRoot == null) envRoot = GameObject.Find("--- [7. ENVIRONMENT] ---");

        GameObject group = new GameObject(RootName);
        if (envRoot != null)
            group.transform.SetParent(envRoot.transform, true);

        int placedCount = 0;

        // ---------------------------------------------------------------------
        // 1. RUMAH KAMPUNG SEDERHANA (268 tris) — Mengelilingi jalan & kolam desa
        //    Existing: Rumah_Warga_Desa (400,85), Rumah_Warga_Desa (1) (386.6,85),
        //              Kolam_Ikan_Warga (422,73.89), Sawah (335-375, 55-95)
        // ---------------------------------------------------------------------
        Transform housesParent = CreateSubFolder("Rumah_Kampung_LowPoly", group.transform);
        placedCount += PlaceAsset(housePrefab, "Rumah_Kampung_Utara_1", housesParent, desaTerrain, 391f, 108f, 180f, 4.2f, true, 0.12f);
        placedCount += PlaceAsset(housePrefab, "Rumah_Kampung_Utara_2", housesParent, desaTerrain, 412f, 108f, 175f, 4.2f, true, 0.12f);
        placedCount += PlaceAsset(housePrefab, "Rumah_Kampung_Timur_1", housesParent, desaTerrain, 439f, 92f, 255f, 4.2f, true, 0.12f);
        placedCount += PlaceAsset(housePrefab, "Rumah_Kampung_Selatan_1", housesParent, desaTerrain, 404f, 58f, 8f, 4.2f, true, 0.12f);

        // ---------------------------------------------------------------------
        // 2. PAGAR KAYU DESA (36 faces) — Pembatas halaman rumah & tepi jalan
        // ---------------------------------------------------------------------
        GameObject fencePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Props/Prop_Village_WoodFence_36faces/fence.obj");
        if (fencePrefab != null)
        {
            Transform fenceParent = CreateSubFolder("Pagar_Halaman_Desa", group.transform);
            placedCount += PlaceAsset(fencePrefab, "Pagar_Desa_Utara_1", fenceParent, desaTerrain, 384f, 101f, 0f, 1.15f, true, 0.05f);
            placedCount += PlaceAsset(fencePrefab, "Pagar_Desa_Utara_2", fenceParent, desaTerrain, 398f, 101f, 0f, 1.15f, true, 0.05f);
            placedCount += PlaceAsset(fencePrefab, "Pagar_Desa_Utara_3", fenceParent, desaTerrain, 418f, 101f, 0f, 1.15f, true, 0.05f);
            placedCount += PlaceAsset(fencePrefab, "Pagar_Desa_Selatan_1", fenceParent, desaTerrain, 396f, 65f, 5f, 1.15f, true, 0.05f);
            placedCount += PlaceAsset(fencePrefab, "Pagar_Desa_Selatan_2", fenceParent, desaTerrain, 412f, 65f, -5f, 1.15f, true, 0.05f);
        }

        // ---------------------------------------------------------------------
        // 3. PROPS KEHIDUPAN WARGA (Galon, Kursi Lipat, Mangkuk)
        // ---------------------------------------------------------------------
        Transform propsParent = CreateSubFolder("Props_Teras_Warga", group.transform);

        GameObject galonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Props/Prop_Village_GalonAir_4k.glb");
        if (galonPrefab != null)
        {
            placedCount += PlaceAsset(galonPrefab, "Galon_Teras_1", propsParent, desaTerrain, 396.5f, 89.2f, 25f, 0.50f, false, 0.01f);
            placedCount += PlaceAsset(galonPrefab, "Galon_Teras_2", propsParent, desaTerrain, 389.5f, 103.5f, 140f, 0.50f, false, 0.01f);
            placedCount += PlaceAsset(galonPrefab, "Galon_Teras_3", propsParent, desaTerrain, 434.5f, 90.5f, 210f, 0.50f, false, 0.01f);
        }

        GameObject chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Props/Prop_Village_ChairFolding.fbx");
        if (chairPrefab != null)
        {
            placedCount += PlaceAsset(chairPrefab, "Kursi_Teras_1", propsParent, desaTerrain, 398.5f, 89.5f, 195f, 0.85f, false, 0.01f);
            placedCount += PlaceAsset(chairPrefab, "Kursi_Kolam_1", propsParent, desaTerrain, 415.5f, 76.0f, 95f, 0.85f, false, 0.01f);
            placedCount += PlaceAsset(chairPrefab, "Kursi_Teras_Utara", propsParent, desaTerrain, 410.5f, 103.2f, 15f, 0.85f, false, 0.01f);
        }

        GameObject bowlPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Props/Prop_Village_Bowl.fbx");
        if (bowlPrefab != null)
        {
            placedCount += PlaceAsset(bowlPrefab, "Mangkuk_Teras_1", propsParent, desaTerrain, 397.2f, 89.6f, 0f, 0.14f, false, 0.0f);
        }

        // ---------------------------------------------------------------------
        // 4. ALAM LOW-POLY (Batu & Rumput sekitar kolam, sawah, & jalan desa)
        // ---------------------------------------------------------------------
        Transform natureParent = CreateSubFolder("Alam_Desa_LowPoly", group.transform);

        GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Nature/Nature_Rocks_LowPoly_650tris.glb");
        if (rockPrefab != null)
        {
            placedCount += PlaceAsset(rockPrefab, "Batu_Desa_1", natureParent, desaTerrain, 414f, 70f, 20f, 0.9f, true, 0.15f);
            placedCount += PlaceAsset(rockPrefab, "Batu_Desa_2", natureParent, desaTerrain, 430f, 81f, 110f, 1.1f, true, 0.18f);
            placedCount += PlaceAsset(rockPrefab, "Batu_Desa_3", natureParent, desaTerrain, 378f, 96f, 65f, 0.85f, true, 0.15f);
            placedCount += PlaceAsset(rockPrefab, "Batu_Desa_4", natureParent, desaTerrain, 428f, 105f, 240f, 1.25f, true, 0.2f);
        }

        GameObject grassPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Nature/Nature_Grass_LowPoly.fbx");
        if (grassPrefab != null)
        {
            Vector2[] grassCoords =
            {
                new Vector2(382f, 92f), new Vector2(394f, 99f), new Vector2(409f, 98f),
                new Vector2(416f, 82f), new Vector2(429f, 75f), new Vector2(402f, 67f)
            };
            for (int i = 0; i < grassCoords.Length; i++)
            {
                placedCount += PlaceAsset(grassPrefab, $"Rumput_Desa_{i + 1}", natureParent, desaTerrain,
                    grassCoords[i].x, grassCoords[i].y, i * 57f, 0.55f, false, 0.04f);
            }
        }

        // ---------------------------------------------------------------------
        // 5. ENVIRONMENTAL HORROR STORYTELLING (Pinggir gelap desa)
        // ---------------------------------------------------------------------
        Transform horrorParent = CreateSubFolder("Horror_Props_PinggirDesa", group.transform);
        GameObject skelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Horror/Horror_PSX_Skeleton_878tris.glb");
        if (skelPrefab != null)
        {
            placedCount += PlaceAsset(skelPrefab, "PSX_Skeleton_PinggirHutan", horrorParent, desaTerrain, 446f, 114f, 225f, 1.6f, false, 0.05f);
        }
        GameObject skullPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BasePath}/Horror/Horror_Skull_LowPoly_1.4k.glb");
        if (skullPrefab != null)
        {
            placedCount += PlaceAsset(skullPrefab, "Skull_PinggirDesa", horrorParent, desaTerrain, 444.5f, 112.8f, 195f, 0.28f, false, 0.02f);
        }

        // ---------------------------------------------------------------------
        // 6. AUDIO AMBIENCE DESA (3D Spatial di pusat desa)
        // ---------------------------------------------------------------------
        AudioClip villageAmbience = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/Audio_VillageAmbience.wav");
        if (villageAmbience != null)
        {
            GameObject audioGO = new GameObject("Audio_Desa_Ambience");
            audioGO.transform.SetParent(group.transform, true);
            float groundY = desaTerrain.SampleHeight(new Vector3(405f, 0f, 88f)) + desaTerrain.transform.position.y;
            audioGO.transform.position = new Vector3(405f, groundY + 2f, 88f);

            AudioSource src = audioGO.AddComponent<AudioSource>();
            src.clip = villageAmbience;
            src.loop = true;
            src.playOnAwake = true;
            src.spatialBlend = 1.0f;
            src.minDistance = 20f;
            src.maxDistance = 115f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.volume = 0.42f;
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log($"[KarthuliaVillageProps] Berhasil menempatkan {placedCount} objek ringan + Audio Ambience ke Terrain_Desa_Karthulia dan menyimpan scene!");
    }

    private static Terrain FindDesaTerrain()
    {
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Terrain t in terrains)
        {
            if (t.name.Contains("Desa")) return t;
        }
        return null;
    }

    private static Transform CreateSubFolder(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.localPosition = Vector3.zero;
        return go.transform;
    }

    private static int PlaceAsset(
        GameObject prefab,
        string instanceName,
        Transform parent,
        Terrain terrain,
        float worldX,
        float worldZ,
        float rotY,
        float targetHeightMeters,
        bool addCollider,
        float sinkOffset)
    {
        if (prefab == null) return 0;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (go == null) go = Object.Instantiate(prefab);

        go.name = instanceName;
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(worldX, 0f, worldZ);
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.isStatic = true;

        // Pastikan seluruh child memakai shader Built-in RP (anti pink URP) dan Static
        EnsureBuiltInMaterialsAndStatic(go);

        // Normalisasi skala ke tinggi dunia nyata (targetHeightMeters)
        if (TryGetHierarchyBounds(go, out Bounds b) && b.size.y > 0.0001f)
        {
            float scaleFactor = targetHeightMeters / b.size.y;
            go.transform.localScale *= scaleFactor;
        }

        // Grounding presisi ke kontur Terrain_Desa_Karthulia
        float groundY = terrain.SampleHeight(new Vector3(worldX, 0f, worldZ)) + terrain.transform.position.y;
        if (TryGetHierarchyBounds(go, out Bounds scaledBounds))
        {
            float bottomOffset = go.transform.position.y - scaledBounds.min.y;
            go.transform.position = new Vector3(worldX, groundY + bottomOffset - sinkOffset, worldZ);

            if (addCollider && go.GetComponentInChildren<Collider>() == null && TryGetHierarchyBounds(go, out Bounds finalBounds))
            {
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.center = go.transform.InverseTransformPoint(finalBounds.center);
                Vector3 lossy = go.transform.lossyScale;
                bc.size = new Vector3(
                    finalBounds.size.x / Mathf.Max(0.001f, Mathf.Abs(lossy.x)),
                    finalBounds.size.y / Mathf.Max(0.001f, Mathf.Abs(lossy.y)),
                    finalBounds.size.z / Mathf.Max(0.001f, Mathf.Abs(lossy.z))
                );
            }
        }
        else
        {
            go.transform.position = new Vector3(worldX, groundY - sinkOffset, worldZ);
        }

        // Pastikan tidak ada Camera / AudioListener nyasar bawaan FBX/GLB (misal skp_camera dari SketchUp)
        CleanupImportedCamerasAndLights(go);

        return 1;
    }

    private static void DisableImportedCamerasInVillageProps()
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { BasePath });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) continue;
            if (mi.importCameras || mi.importLights)
            {
                mi.importCameras = false;
                mi.importLights = false;
                mi.SaveAndReimport();
            }
        }
    }

    private static bool CleanupImportedCamerasAndLights(GameObject root)
    {
        DisableImportedCamerasInVillageProps();
        bool changed = false;
        foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
        {
            cam.enabled = false;
            cam.gameObject.SetActive(false);
            changed = true;
        }
        foreach (AudioListener al in root.GetComponentsInChildren<AudioListener>(true))
        {
            al.enabled = false;
            changed = true;
        }
        return changed;
    }

    private static bool TryGetHierarchyBounds(GameObject go, out Bounds bounds)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = new Bounds(go.transform.position, Vector3.one);
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return true;
    }

    private static void EnsureBuiltInMaterialsAndStatic(GameObject root)
    {
        Shader standardShader = Shader.Find("Standard");
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.isStatic = true;
        }

        if (standardShader == null) return;

        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null) continue;

                string shaderName = m.shader != null ? m.shader.name : "";
                if (string.IsNullOrEmpty(shaderName) ||
                    shaderName.Contains("Universal Render Pipeline") ||
                    shaderName.Contains("Hidden/InternalErrorShader"))
                {
                    Material fixedMat = new Material(standardShader);
                    if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null)
                        fixedMat.mainTexture = m.GetTexture("_BaseMap");
                    else if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null)
                        fixedMat.mainTexture = m.GetTexture("_MainTex");

                    if (m.HasProperty("_BaseColor"))
                        fixedMat.color = m.GetColor("_BaseColor");
                    else if (m.HasProperty("_Color"))
                        fixedMat.color = m.GetColor("_Color");

                    fixedMat.SetFloat("_Glossiness", 0.15f);
                    mats[i] = fixedMat;
                    changed = true;
                }
            }
            if (changed)
                r.sharedMaterials = mats;
        }
    }

    private static void OptimizeVillageAudio(string assetPath)
    {
        AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
        if (importer == null) return;

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        if (settings.compressionFormat != AudioCompressionFormat.Vorbis || settings.quality > 0.55f)
        {
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.50f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
#endif
