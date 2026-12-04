#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class KarhutlaStorySetupEditor
{
    public static void SetupKarhutlaPrologue()
    {
        // 1. Cari atau buat root GameObject Story Bagian 1
        GameObject storyRoot = GameObject.Find("=== STORY_KARHUTLA_BAGIAN_1_PROLOGUE ===");
        if (storyRoot == null)
        {
            storyRoot = GameObject.Find("=== STORY_KARHUTLA_PROLOGUE ===");
            if (storyRoot == null)
            {
                storyRoot = new GameObject("=== STORY_KARHUTLA_BAGIAN_1_PROLOGUE ===");
            }
            else
            {
                storyRoot.name = "=== STORY_KARHUTLA_BAGIAN_1_PROLOGUE ===";
            }
        }

        KarhutlaStoryPrologue prologue = storyRoot.GetComponent<KarhutlaStoryPrologue>();
        if (prologue == null)
        {
            prologue = storyRoot.AddComponent<KarhutlaStoryPrologue>();
        }

        // 2. Cari Player & Posisi Shelter (Terrain Hutan 200x200m)
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        Vector3 playerPos = player != null ? player.transform.position : new Vector3(100f, 18f, 40f);

        // 3. Buat Shelter Placeholder (Cube)
        GameObject shelter = GameObject.Find("Cube_Shelter_Placeholder");
        if (shelter == null)
        {
            shelter = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shelter.name = "Cube_Shelter_Placeholder";
            shelter.transform.position = playerPos + new Vector3(0f, 2.5f, 0f);
            shelter.transform.localScale = new Vector3(4.5f, 0.2f, 4.5f);
            shelter.transform.SetParent(storyRoot.transform, true);

            // Tiang shelter
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    post.name = $"Tiang_Shelter_{x}_{z}";
                    post.transform.position = playerPos + new Vector3(x * 2.0f, 1.25f, z * 2.0f);
                    post.transform.localScale = new Vector3(0.16f, 1.25f, 0.16f);
                    post.transform.SetParent(shelter.transform, true);
                }
            }
        }
        prologue.shelterObject = shelter;

        // 4. Bangun Api Unggun Besar di depan shelter (x: 100, z: 48)
        Vector3 campfirePos = new Vector3(100f, playerPos.y - 1.15f, 48f);
        GameObject campfire = KarthuliaCampfireBuilder.BuildOrUpdateLargeCampfire(campfirePos, storyRoot.transform);
        prologue.campfireObject = campfire;

        // 5. Bangun Sistem Hujan Deras Mendadak
        Vector3 rainCenterPos = new Vector3(100f, 28f, 55f);
        GameObject rainSystem = KarthuliaCampfireBuilder.BuildOrUpdateHeavyRainSystem(rainCenterPos, storyRoot.transform);
        if (rainSystem != null)
        {
            prologue.rainParticleSystem = rainSystem.GetComponent<ParticleSystem>();
            prologue.rainAudioSource = rainSystem.GetComponent<AudioSource>();
        }

        // 6. Buat Trigger 1: Cuaca Buruk (Kilat & Hujan Deras) di jalan setapak (x: 100, z: 65)
        GameObject stormTriggerObj = GameObject.Find("Cube_Storm_Trigger");
        if (stormTriggerObj == null)
        {
            stormTriggerObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stormTriggerObj.name = "Cube_Storm_Trigger";
            stormTriggerObj.transform.position = new Vector3(100f, playerPos.y, 65f);
            stormTriggerObj.transform.localScale = new Vector3(20f, 5f, 5f);
            stormTriggerObj.transform.SetParent(storyRoot.transform, true);
        }
        BoxCollider stormBc = stormTriggerObj.GetComponent<BoxCollider>();
        if (stormBc != null) stormBc.isTrigger = true;
        StormWeatherTrigger stormTriggerComp = stormTriggerObj.GetComponent<StormWeatherTrigger>();
        if (stormTriggerComp == null) stormTriggerComp = stormTriggerObj.AddComponent<StormWeatherTrigger>();
        stormTriggerComp.prologueManager = prologue;
        prologue.stormWeatherTrigger = stormBc;

        MeshRenderer stormMr = stormTriggerObj.GetComponent<MeshRenderer>();
        if (stormMr != null)
        {
            stormMr.enabled = true;
            stormMr.sharedMaterial = KarthuliaCampfireBuilder.GetOrCreateTriggerMaterial("M_Trigger_Storm_Visual", new Color(0.15f, 0.70f, 1.0f, 0.40f));
        }

        // 7. Buat Trigger 2: Jurang Tebing Terjal (x: 100, z: 86)
        GameObject cliffTriggerObj = GameObject.Find("Cube_Jurang_Trigger");
        if (cliffTriggerObj == null)
        {
            cliffTriggerObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cliffTriggerObj.name = "Cube_Jurang_Trigger";
            cliffTriggerObj.transform.position = new Vector3(100f, playerPos.y, 86f);
            cliffTriggerObj.transform.localScale = new Vector3(24f, 5f, 5f);
            cliffTriggerObj.transform.SetParent(storyRoot.transform, true);
        }
        BoxCollider cliffBc = cliffTriggerObj.GetComponent<BoxCollider>();
        if (cliffBc != null) cliffBc.isTrigger = true;
        CliffFallTrigger fallTrigger = cliffTriggerObj.GetComponent<CliffFallTrigger>();
        if (fallTrigger == null) fallTrigger = cliffTriggerObj.AddComponent<CliffFallTrigger>();
        fallTrigger.prologueManager = prologue;
        prologue.cliffTrigger = cliffBc;

        MeshRenderer cliffMr = cliffTriggerObj.GetComponent<MeshRenderer>();
        if (cliffMr != null)
        {
            cliffMr.enabled = true;
            cliffMr.sharedMaterial = KarthuliaCampfireBuilder.GetOrCreateTriggerMaterial("M_Trigger_Jurang_Visual", new Color(1.0f, 0.22f, 0.15f, 0.45f));
        }

        // 8. Buat Titik Bangkit di Desa (Village Spawn Point) (x: 400, z: 85)
        GameObject villageSpawn = GameObject.Find("Target_DesaSpawnPoint");
        if (villageSpawn == null)
        {
            villageSpawn = new GameObject("Target_DesaSpawnPoint");
            villageSpawn.transform.position = new Vector3(400f, 6.8f, 85f);
            villageSpawn.transform.rotation = Quaternion.identity;
            villageSpawn.transform.SetParent(storyRoot.transform, true);
        }
        prologue.villageSpawnPoint = villageSpawn.transform;

        // 9. Pasang tata cahaya dramatis dan realistis Karthulia
        KarthuliaLightingSetupEditor.SetupLightingInScene();

        // 10. Konfigurasi 2 Terrain Luas (Hutan Malam & Desa Siang)
        KarthuliaTerrainDualZoneBuilder.GenerateAndSetupInScene();

        // 11. Pastikan Pijakan Player, Shelter, Api Unggun, dan Seluruh Objek menempel sempurna di atas Terrain
        KarthuliaGroundingUtility.SnapAllSceneObjectsToTerrain();

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
        Debug.Log("[KarhutlaStorySetupEditor] Storyline Baru Karthulia (Kontrol langsung, Api Unggun Besar, Trigger Cuaca Kilat & Hujan Deras, Trigger Jurang) berhasil dikonfigurasi!");
    }

    [MenuItem("Horror Tools/Storyline/Setup Opening HT (Fears to Fathom Style) in Karthulia")]
    public static void SetupOpeningHTInActiveScene()
    {
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>();
        if (prologue == null)
        {
            GameObject storyRoot = GameObject.Find("=== STORY_KARHUTLA_BAGIAN_1_PROLOGUE ===");
            if (storyRoot == null)
            {
                storyRoot = new GameObject("=== STORY_KARHUTLA_BAGIAN_1_PROLOGUE ===");
            }
            prologue = storyRoot.GetComponent<KarhutlaStoryPrologue>();
            if (prologue == null) prologue = storyRoot.AddComponent<KarhutlaStoryPrologue>();
        }

        prologue.enableOpeningHTCutscene = true;
        GlobalCutsceneController htCtrl = prologue.EnsureOpeningHTCutscene();
        if (htCtrl != null)
        {
            prologue.ConfigureDefaultOpeningHTCutscene(htCtrl);
            EditorUtility.SetDirty(htCtrl);
        }

        prologue.missionObjectiveFlashlight = "Ambil senter dinas di atas box Pos Blok 2";
        prologue.missionObjective1 = "Susuri jalan setapak menuju Blok Timur";
        prologue.monologueInitial = "Tunggu... suara tangisan wanita dari arah Blok Timur? Jangan-jangan ada warga tersesat... Sebagai petugas aku harus memeriksanya!";

        if (prologue.flashlightItemObject == null)
        {
            prologue.flashlightItemObject = GameObject.Find("Flashlight Item");
        }
        if (prologue.weepingSound == null)
        {
            prologue.weepingSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HorrorEyes/HE Project/Sounds/Interact/Other/female-crying-softly-268484.mp3");
        }
        if (prologue.distantKuntilanakSprite == null)
        {
            prologue.distantKuntilanakSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CUSTOM/Image/kuntilanak-2d.png");
        }

        // Perbarui teks cutscene pembuka (StartCutscenePrint) agar sesuai cerita Petugas Perhutani Karhutla
        GameControll gc = Object.FindFirstObjectByType<GameControll>(FindObjectsInactive.Include);
        if (gc != null)
        {
            gc.m_cutsceneText = "karhutla_opening_cutscene";
            EditorUtility.SetDirty(gc);
        }

        // Bersihkan embedded procedural AudioClip agar tidak membebani ukuran scene & RAM AssetBundle
        if (prologue.thunderSound != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(prologue.thunderSound)))
            prologue.thunderSound = null;
        if (prologue.rainLoopSound != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(prologue.rainLoopSound)))
            prologue.rainLoopSound = null;
        if (prologue.landslideSound != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(prologue.landslideSound)))
            prologue.landslideSound = null;
        if (prologue.rainAudioSource != null && prologue.rainAudioSource.clip != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(prologue.rainAudioSource.clip)))
            prologue.rainAudioSource.clip = null;

        // Pindahkan Senter ke atas box, pindahkan KuntiMerangkak 3D ke Desa dekat Rumah, & pasang Event Hutan (Tangisan + Pak Bayu & Longsor)
        prologue.showKuntilanakTriggerVisual = false;
        prologue.EnsureFlashlightOnBox();
        prologue.MoveKuntiMerangkakToVillage();
        EventStartStopTrigger weepEvent = prologue.EnsureIntersectionWeepingEvent();
        if (weepEvent != null) EditorUtility.SetDirty(weepEvent);
        GameObject partnerEvent = prologue.EnsurePartnerShiftLandslideEvent();
        if (partnerEvent != null) EditorUtility.SetDirty(partnerEvent);
        EditorUtility.SetDirty(prologue);

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        Selection.activeGameObject = htCtrl != null ? htCtrl.gameObject : prologue.gameObject;
        Debug.Log("[KarhutlaStorySetupEditor] Opening HT + Event_Rekan_Shift_Longsor (Pak Bayu) berhasil dipasang di scene aktif! Silakan tekan Cmd+S / Ctrl+S untuk menyimpan scene.");
    }

    [MenuItem("Horror Tools/Storyline/Setup Pak Bayu & Longsor Pertigaan (Karthulia)")]
    public static void SetupPartnerShiftLandslideOnly()
    {
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>();
        if (prologue == null)
        {
            Debug.LogWarning("[KarhutlaStorySetupEditor] KarhutlaStoryPrologue tidak ditemukan di scene aktif! Pastikan scene Karthulia.unity sedang terbuka.");
            return;
        }

        GameObject partnerEvent = prologue.EnsurePartnerShiftLandslideEvent();
        if (partnerEvent != null)
        {
            EditorUtility.SetDirty(partnerEvent);
            EditorUtility.SetDirty(prologue);
            Transform npcT = partnerEvent.transform.Find("NPC_Pak_Bayu");
            Selection.activeGameObject = npcT != null ? npcT.gameObject : partnerEvent;
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.FrameSelected();
            }
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }
            Debug.Log("[KarhutlaStorySetupEditor] Event_Rekan_Shift_Longsor (NPC_Pak_Bayu, Target_Area_Tong_Longsor, Gundukan_Longsor_Area_Tong, Trigger_Cek_PakBayu_Longsor) siap! Geser posisinya di Scene View lalu tekan Cmd+S.");
        }
    }
}
#endif