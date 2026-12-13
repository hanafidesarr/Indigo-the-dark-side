#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu 1-Klik Reusable Fitur di bawah "Horror Tools/Fitur/" berdasarkan seluruh dokumentasi docs/fitur/.
/// Setiap spawner otomatis menempatkan objek di depan kamera Scene View, menautkan referensi Player/Camera,
/// dan mendukung Undo (Cmd+Z / Ctrl+Z).
/// </summary>
public static class HorrorReusableFeatureSpawner
{
    // =========================================================================
    // KATEGORI A — UI, DIALOG & INTERAKSI
    // =========================================================================

    [MenuItem("Horror Tools/Fitur/A. UI, Dialog & Interaksi/1. Inspectable Object (Surat / Objek)", false, 10)]
    public static void SpawnInspectableObject()
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Inspectable_Surat_Baru";
        PlaceAtSceneViewOrParent(go, new Vector3(0.35f, 0.04f, 0.48f));
        SetTagSafe(go, "Interact");

        InspectableObject inspectable = go.AddComponent<InspectableObject>();
        inspectable.title = "Catatan Misterius";
        inspectable.hasDescription = true;
        inspectable.description = "Tulis isi surat atau informasi dokumen di sini...";
        inspectable.playerDialog = "Apa maksud tulisan ini...?";

        FinalizeSpawn(go, "InspectableObject siap dipakai (Tag: Interact). Edit title, description & playerDialog di Inspector.");
    }

    [MenuItem("Horror Tools/Fitur/A. UI, Dialog & Interaksi/2. NPC Interaktif (Dialog Pilihan 2 Opsi)", false, 11)]
    public static void SpawnNPCInteractive()
    {
        GameObject go = new GameObject("NPC_Interaktif_Baru");
        PlaceAtSceneViewOrParent(go, Vector3.one);

        CapsuleCollider col = go.AddComponent<CapsuleCollider>();
        col.height = 1.8f;
        col.center = new Vector3(0f, 0.9f, 0f);
        col.radius = 0.4f;

        AudioSource audio = go.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        NPCWandererDialogue npc = go.AddComponent<NPCWandererDialogue>();
        npc.stayInPlace = true;
        npc.useCutsceneDialogueSystem = true;
        npc.disableDialogueModal = true;
        npc.enableTypingEffect = false;
        npc.audioSource = audio;
        AttachDefaultPSXModel(go, npc, "Assets/CUSTOM/Character Global/Characters_PSX_Library/Models/Male/Character_12.fbx");

        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player != null) npc.playerTransform = player.transform;

        npc.dialogues = new List<NPCWandererDialogue.DialogueLine>
        {
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Warga",
                speechText = "Halo... kamu orang baru di sini, ya?",
                hasChoices = true,
                choiceAText = "Iya, saya sedang mencari jalan keluar.",
                choiceAReply = "Hati-hati, jalan di depan sangat gelap dan berbahaya.",
                choiceBText = "Apa yang sebenarnya terjadi di tempat ini?",
                choiceBReply = "Sebaiknya kamu tidak terlalu banyak bertanya dan segera pergi."
            },
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Warga",
                speechText = "Semoga kamu selamat sampai tujuan.",
                playerThought = "Terima kasih atas peringatannya.",
                hasChoices = false
            }
        };

        FinalizeSpawn(go, "NPC Interaktif (GlobalCutsceneController 2-Opsi) siap dipakai!");
    }

    [MenuItem("Horror Tools/Fitur/A. UI, Dialog & Interaksi/3. Interact Object (Pakai Item / Gembok)", false, 12)]
    public static void SpawnInteractObject()
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Interact_Objek_Terkunci";
        PlaceAtSceneViewOrParent(go, new Vector3(0.4f, 0.4f, 0.4f));
        SetTagSafe(go, "Interact");

        InteractObject io = go.AddComponent<InteractObject>();
        io.m_itemToInteractId = -1; // -1 = bebas klik, isi ID item (misal 4 = Cutter) jika butuh item
        io.m_useOneTime = true;
        io.m_removeItemAfterUse = false;

        FinalizeSpawn(go, "InteractObject siap dipakai. Isi m_itemToInteractId & Interact_Event di Inspector.");
    }

    [MenuItem("Horror Tools/Fitur/A. UI, Dialog & Interaksi/4. NPC 1 Mengantar ke NPC 2 (Escort & Meet)", false, 13)]
    public static void SpawnNPCEscortMeetFeature()
    {
        GameObject root = new GameObject("NPC_Escort_Meet_Event");
        PlaceAtSceneViewOrParent(root, Vector3.one);

        NPCEscortMeetController ctrl = root.AddComponent<NPCEscortMeetController>();
        ctrl.completionFlagKey = "HasTalkedToNPC2";
        ctrl.faceNPC2WhileWaiting = true;
        ctrl.unlockNPC2OnArrival = true;
        ctrl.npc1LeavesAfterNPC2Dialogue = true;
        ctrl.returnToStartViaWaypoints = true;
        ctrl.arrivalReportText = "[NPC 1] \"Pak, saya antar orang baru ini kemari.\"";

        PlayerController player = Object.FindFirstObjectByType<PlayerController>();

        // Helper lokal membuat NPC dasar
        NPCWandererDialogue CreateNpcNode(string nodeName, Vector3 localPos, float yaw, string speaker, string speech, string replyThought, bool isTarget)
        {
            GameObject npcObj = new GameObject(nodeName);
            npcObj.transform.SetParent(root.transform, false);
            npcObj.transform.localPosition = localPos;
            npcObj.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            CapsuleCollider col = npcObj.AddComponent<CapsuleCollider>();
            col.height = 1.8f;
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = 0.4f;
            col.isTrigger = true;

            AudioSource audio = npcObj.AddComponent<AudioSource>();
            audio.playOnAwake = false;

            NPCWandererDialogue npc = npcObj.AddComponent<NPCWandererDialogue>();
            npc.stayInPlace = true;
            npc.useCutsceneDialogueSystem = true;
            npc.disableDialogueModal = true;
            npc.enableTypingEffect = false;
            npc.lookAtPlayerWhileTalking = true;
            npc.audioSource = audio;
            if (player != null) npc.playerTransform = player.transform;
            if (isTarget)
            {
                npc.triggerOnProximity = false;
                npc.triggerOnTouch = false;
                npc.triggerOnClick = false;
            }

            npc.dialogues = new List<NPCWandererDialogue.DialogueLine>
            {
                new NPCWandererDialogue.DialogueLine
                {
                    speakerName = speaker,
                    speechText = speech,
                    playerThought = replyThought,
                    hasChoices = false
                }
            };
            string modelPath = isTarget
                ? "Assets/CUSTOM/Character Global/Characters_PSX_Library/Models/Male/Character_32.fbx"
                : "Assets/CUSTOM/Character Global/Characters_PSX_Library/Models/Male/Character_12.fbx";
            AttachDefaultPSXModel(npcObj, npc, modelPath);
            return npc;
        }

        ctrl.npc1 = CreateNpcNode(
            "NPC_1_Pengantar",
            Vector3.zero,
            0f,
            "NPC 1",
            "Sebaiknya saya antar kamu bertemu dengannya sekarang.",
            "Baik, saya ikut.",
            false
        );

        ctrl.npc2 = CreateNpcNode(
            "NPC_2_Tujuan",
            new Vector3(0f, 0f, 8f),
            180f,
            "NPC 2",
            "Selamat datang. Ada hal penting yang perlu saya sampaikan kepadamu.",
            "Baik, silakan jelaskan.",
            true
        );

        // Waypoints jalur NPC 1 -> NPC 2
        GameObject wpRoot = new GameObject("Waypoints_NPC1_Ke_NPC2");
        wpRoot.transform.SetParent(root.transform, false);
        ctrl.escortWaypoints = new List<Transform>();
        Vector3[] defaultWps = { new Vector3(0f, 0f, 2.5f), new Vector3(0.8f, 0f, 5.2f) };
        for (int i = 0; i < defaultWps.Length; i++)
        {
            GameObject wp = new GameObject("WP_" + (i + 1));
            wp.transform.SetParent(wpRoot.transform, false);
            wp.transform.localPosition = defaultWps[i];
            ctrl.escortWaypoints.Add(wp.transform);
        }

        // Titik pergi NPC 1 setelah dialog NPC 2 & Player selesai
        GameObject leaveObj = new GameObject("Titik_Pergi_NPC1");
        leaveObj.transform.SetParent(root.transform, false);
        leaveObj.transform.localPosition = new Vector3(8f, 0f, 4f);
        ctrl.leaveTargetPoint = leaveObj.transform;

        FinalizeSpawn(root, "Fitur NPC 1 Mengantar ke NPC 2 siap dipakai! Geser Waypoints, NPC 1/NPC 2, atau ganti slot NPC di Inspector.");
    }

    private static void AttachDefaultPSXModel(GameObject npcObj, NPCWandererDialogue npc, string fbxPath)
    {
        if (npcObj == null) return;
        GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbxPrefab == null) return;

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, npcObj.transform);
        if (model == null) model = Object.Instantiate(fbxPrefab, npcObj.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = new Vector3(0.35363078f, 0.35363078f, 0.35363078f);

        Animator anim = model.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = model.AddComponent<Animator>();
        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/CUSTOM/Scenes/Karthulia/Character/PSX_NPCs/PSX_NPC_Humanoid.controller");
        if (ctrl != null) anim.runtimeAnimatorController = ctrl;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.applyRootMotion = false;
        if (npc != null) npc.animator = anim;
    }

    // =========================================================================
    // KATEGORI B — CUTSCENE, TRIGGER & TRANSISI
    // =========================================================================

    [MenuItem("Horror Tools/Fitur/B. Cutscene, Trigger & Transisi/4. Cutscene Global + Area Trigger", false, 20)]
    public static void SpawnGlobalCutsceneWithTrigger()
    {
        GameObject root = new GameObject("Cutscene_Event_Baru");
        PlaceAtSceneViewOrParent(root, Vector3.one);

        AudioSource audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        GlobalCutsceneController ctrl = root.AddComponent<GlobalCutsceneController>();
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            ctrl.playerController = player;
            ctrl.playerCamera = player.GetComponentInChildren<Camera>(true);
        }
        GameObject mc = GameObject.Find("MobileControll");
        if (mc != null) ctrl.mobileController = mc;
        ctrl.audioSource = audio;
        ctrl.lockPlayer = true;
        ctrl.allowLookAround = false;
        ctrl.useFade = false;
        ctrl.restoreCameraAfterCutscene = false;

        GameObject lookTarget = new GameObject("Target_Kamera");
        lookTarget.transform.SetParent(root.transform, false);
        lookTarget.transform.localPosition = new Vector3(0f, 1.5f, 4f);

        ctrl.steps = new List<CutsceneStep>
        {
            new CutsceneStep
            {
                delay = 0.2f,
                cameraTarget = lookTarget.transform,
                cameraMoveDuration = 0.8f,
                message = "[Lawan Bicara]\n\"Tulis teks percakapan cutscene di sini...\"",
                isNpcSpeaker = true,
                typingSpeed = 0.03f,
                hasChoices = true,
                isChoiceReplyNpc = true,
                choiceAText = "Pilihan jawaban A",
                choiceAReply = "[Lawan Bicara]\n\"Balasan untuk pilihan A.\"",
                choiceBText = "Pilihan jawaban B",
                choiceBReply = "[Lawan Bicara]\n\"Balasan untuk pilihan B.\"",
                choiceReplyHoldDuration = 2.4f,
                clearText = true
            }
        };

        GameObject trigObj = CreateTriggerCube("Trigger_Cutscene", root.transform, new Vector3(4f, 3f, 2f), new Color(0.2f, 0.7f, 1f, 0.3f));
        CutsceneTrigger trig = trigObj.AddComponent<CutsceneTrigger>();
        trig.cutsceneController = ctrl;
        trig.playOnce = true;

        FinalizeSpawn(root, "Cutscene Global + Area Trigger siap dipakai! Geser Trigger_Cutscene & Target_Kamera di Scene View.");
    }

    [MenuItem("Horror Tools/Fitur/B. Cutscene, Trigger & Transisi/5. Event Start-Stop Trigger (Audio / Objek)", false, 21)]
    public static void SpawnEventStartStopTrigger()
    {
        GameObject root = new GameObject("Event_StartStop_Baru");
        PlaceAtSceneViewOrParent(root, Vector3.one);

        AudioSource audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        GameObject startObj = CreateTriggerCube("Trigger_Start", root.transform, new Vector3(5f, 3.5f, 2f), new Color(0.2f, 0.9f, 0.3f, 0.3f));
        GameObject stopObj = CreateTriggerCube("Trigger_Stop", root.transform, new Vector3(5f, 3.5f, 2f), new Color(0.95f, 0.25f, 0.25f, 0.3f));
        stopObj.transform.localPosition = new Vector3(0f, 0f, 8f);

        EventStartStopTrigger ev = root.AddComponent<EventStartStopTrigger>();
        ev.startTrigger = startObj.GetComponent<BoxCollider>();
        ev.stopTrigger = stopObj.GetComponent<BoxCollider>();
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player != null) ev.player = player.transform;
        ev.eventAudioSource = audio;
        ev.triggerOnce = true;
        ev.loopAudio = true;
        ev.stopAudioOnStop = true;

        FinalizeSpawn(root, "EventStartStopTrigger siap dipakai! Masukkan AudioClip atau daftar Objects di Inspector.");
    }

    [MenuItem("Horror Tools/Fitur/B. Cutscene, Trigger & Transisi/6. Scene Transition Trigger (Teleport Area)", false, 22)]
    public static void SpawnSceneTransitionTrigger()
    {
        GameObject root = new GameObject("SceneTransition_Baru");
        PlaceAtSceneViewOrParent(root, Vector3.one);

        GameObject trigObj = CreateTriggerCube("Trigger_Transisi", root.transform, new Vector3(4f, 3f, 2f), new Color(1f, 0.65f, 0.1f, 0.32f));
        GameObject targetSpawn = new GameObject("Target_SpawnPoint");
        targetSpawn.transform.SetParent(root.transform, false);
        targetSpawn.transform.localPosition = new Vector3(0f, 0f, 10f);

        SceneTransitionTrigger st = trigObj.AddComponent<SceneTransitionTrigger>();
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            st.playerController = player;
            st.player = player.transform;
        }
        st.targetPosition = targetSpawn.transform;

        FinalizeSpawn(root, "SceneTransitionTrigger siap dipakai! Geser Target_SpawnPoint ke lokasi tujuan.");
    }

    [MenuItem("Horror Tools/Fitur/B. Cutscene, Trigger & Transisi/7. Trail Waypoint Path (Jalur & Pagar Modular)", false, 23)]
    public static void SpawnTrailWaypointPath()
    {
        GameObject go = new GameObject("Trail_Waypoint_Path_Baru");
        PlaceAtSceneViewOrParent(go, Vector3.one);
        go.AddComponent<TrailWaypointPath>();

        FinalizeSpawn(go, "TrailWaypointPath siap dipakai! Tambahkan titik waypoint & klik Generate di Inspector.");
    }

    // =========================================================================
    // KATEGORI C — HOROR, AI & LINGKUNGAN
    // =========================================================================

    [MenuItem("Horror Tools/Fitur/C. Horor, AI & Lingkungan/8. Jumpscare 2D (GhostFade2D)", false, 30)]
    public static void SpawnGhostFade2D()
    {
        GameObject root = new GameObject("GhostFade2D_Baru");
        PlaceAtSceneViewOrParent(root, Vector3.one);

        GameObject sprObj = new GameObject("Ghost_Sprite");
        sprObj.transform.SetParent(root.transform, false);
        SpriteRenderer sr = sprObj.AddComponent<SpriteRenderer>();
        Sprite defaultSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CUSTOM/Image/kuntilanak-2d.png");
        if (defaultSprite != null)
        {
            sr.sprite = defaultSprite;
            float h = defaultSprite.bounds.size.y;
            if (h > 0.01f)
            {
                float s = 1.9f / h;
                sprObj.transform.localScale = new Vector3(s, s, s);
            }
            if (defaultSprite.pivot.y > defaultSprite.rect.height * 0.25f)
            {
                sprObj.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            }
        }
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
        sprObj.AddComponent<BillboardFaceCamera>();

        GhostFade2D gf = root.AddComponent<GhostFade2D>();
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player != null) gf.player = player.transform;
        gf.disappearWhenLooked = true;
        gf.lookDotThreshold = 0.85f;
        gf.lookDisappearDelay = 0.6f;
        gf.fadeMode = GhostFade2D.FadeMode.ToRight;

        FinalizeSpawn(root, "GhostFade2D siap dipakai! Akan menghilang bergeser ke kanan saat dilihat pemain.");
    }

    [MenuItem("Horror Tools/Fitur/C. Horor, AI & Lingkungan/9. Jumpscare 3D + CameraShake (AdvancedGhostJumpScare)", false, 31)]
    public static void SpawnAdvancedGhostJumpScare()
    {
        GameObject go = new GameObject("Jumpscare3D_Advanced_Baru");
        PlaceAtSceneViewOrParent(go, Vector3.one);

        AudioSource audio = go.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        AdvancedGhostJumpScare js = go.AddComponent<AdvancedGhostJumpScare>();
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            js.pemain = player.transform;
            Camera cam = player.GetComponentInChildren<Camera>(true);
            if (cam != null) js.kameraPemain = cam.transform;
        }

        FinalizeSpawn(go, "AdvancedGhostJumpScare siap dipakai! Masukkan model hantu sebagai child & atur suara di Inspector.");
    }

    [MenuItem("Horror Tools/Fitur/C. Horor, AI & Lingkungan/10. Kertas Misi (PicturePaper)", false, 32)]
    public static void SpawnPicturePaper()
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "PicturePaper_Misi_Baru";
        PlaceAtSceneViewOrParent(go, new Vector3(0.32f, 0.42f, 1f));
        SetTagSafe(go, "Interact");

        if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>();
        go.AddComponent<PicturePaper>();

        FinalizeSpawn(go, "PicturePaper (Kertas Misi 0/10) siap dipakai!");
    }

    [MenuItem("Horror Tools/Fitur/C. Horor, AI & Lingkungan/11. Cahaya Api / Lentera Berkedip (FireLightFlicker)", false, 33)]
    public static void SpawnFireLightFlicker()
    {
        GameObject go = new GameObject("Light_Flicker_Baru");
        PlaceAtSceneViewOrParent(go, Vector3.one);

        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.65f, 0.25f, 1f);
        l.range = 9f;
        l.intensity = 1.6f;
        l.shadows = LightShadows.None;

        FireLightFlicker fl = go.AddComponent<FireLightFlicker>();
        fl.minIntensity = 1.2f;
        fl.maxIntensity = 2.0f;
        fl.flickerSpeed = 6f;

        FinalizeSpawn(go, "Point Light + FireLightFlicker siap dipakai (0 Shadow, ramah Mobile 60 FPS).");
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    private static void PlaceAtSceneViewOrParent(GameObject go, Vector3 scale)
    {
        Undo.RegisterCreatedObjectUndo(go, "Create " + go.name);

        if (Selection.activeTransform != null)
        {
            go.transform.SetParent(Selection.activeTransform, false);
            go.transform.localPosition = Vector3.zero;
        }
        else if (SceneView.lastActiveSceneView != null && SceneView.lastActiveSceneView.camera != null)
        {
            Transform camT = SceneView.lastActiveSceneView.camera.transform;
            Vector3 spawnPos = camT.position + camT.forward * 4f;
            Terrain activeT = Terrain.activeTerrain;
            if (activeT != null)
            {
                Vector3 tp = activeT.transform.position;
                Vector3 sz = activeT.terrainData.size;
                if (spawnPos.x >= tp.x && spawnPos.x <= tp.x + sz.x && spawnPos.z >= tp.z && spawnPos.z <= tp.z + sz.z)
                {
                    spawnPos.y = activeT.SampleHeight(spawnPos) + tp.y + 0.5f;
                }
            }
            go.transform.position = spawnPos;
        }

        go.transform.localScale = scale;
    }

    private static GameObject CreateTriggerCube(string objName, Transform parent, Vector3 scale, Color tint)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = objName;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = Vector3.zero;
        cube.transform.localScale = scale;

        BoxCollider bc = cube.GetComponent<BoxCollider>();
        if (bc != null) bc.isTrigger = true;

        MeshRenderer mr = cube.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Shader sh = Shader.Find("Legacy Shaders/Transparent/Diffuse") ?? Shader.Find("Standard");
            Material mat = new Material(sh);
            mat.color = tint;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        return cube;
    }

    private static void SetTagSafe(GameObject go, string tagName)
    {
        try
        {
            go.tag = tagName;
        }
        catch
        {
            // Abaikan jika tag belum terdaftar di TagManager
        }
    }

    private static void FinalizeSpawn(GameObject go, string logMessage)
    {
        Selection.activeGameObject = go;
        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
        Debug.Log("[Horror Tools/Fitur] " + logMessage, go);
    }
}
#endif
