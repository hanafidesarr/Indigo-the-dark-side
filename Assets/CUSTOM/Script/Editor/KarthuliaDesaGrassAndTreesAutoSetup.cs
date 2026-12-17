#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor auto-setup untuk scene Karthulia:
/// 1. Memastikan semua rumah warga biasa (Rumah_Warga_Desa*) memiliki pintu kayu otomatis kustom.
/// 2. Mengubah "Rumah_Warga_Kepala_Desa" menjadi rumah kepala desa 4x lebih luas (30m x 14.5m = 435m2)
///    dengan 1 Ruang Tamu Besar, 2 Kamar (pintu tidak terkunci), dan 1 Kamar Misterius Besar
///    (pintu terkunci dengan keyID=8, kunci diletakkan di atas Interact_Cupboard di dalam Ruang Tamu).
/// </summary>
[InitializeOnLoad]
public static class KarthuliaDesaGrassAndTreesAutoSetup
{
    private const string LogPrefix = "[KarthuliaDesaSetup] ";
    private const string DoorGroupName = "Pintu_Rumah_Warga";
    private const string KepalaDesaHouseName = "Rumah_Warga_Kepala_Desa";
    private const string KepalaDesaMarkerName = "Struktur_Rumah_KepalaDesa_4x_v2";
    private const string MovePlayerPetaniGubukPrefKey = "NSN_Karthulia_MovePlayerToPetaniGubuk_v2";
    private const string SyncInspectorDialoguesPrefKey = "NSN_Karthulia_SyncInspectorDialogues_v1";
    private const string SyncEditorDrivenStoryPrefKey = "NSN_Karthulia_SyncEditorDrivenStory_v1";
    private const string SyncPostMonologuePrefKey = "NSN_Karthulia_SyncPostDialogueMonologue_v1";
    private const string EnableTypingPrefKey = "NSN_Karthulia_EnableTypingEffect_v2";
    private const string SyncVillageHeadStoryV2PrefKey = "NSN_Karthulia_SyncVillageHeadStoryV2_v1";
    private const string CreateDinnerPrintCutscenePrefKey = "NSN_Karthulia_CreateDinnerPrintCutscene_v1";
    private const string SetupNightLanternAndHTPrefKey = "NSN_Karthulia_SetupNightLanternAndHT_v3";
    private const string AddVillageNightLampsPrefKey = "NSN_Karthulia_AddVillageNightPoleLamps_v2";
    private const string MovePlayerToForestStartPrefKey = "NSN_Karthulia_MovePlayerToForestStart_v1";
    private const string FixSceneAudioReverbPrefKey = "NSN_Karthulia_FixSceneAudioReverb_v1";
    private const string PlaceCigaretteOnCampfireBoxPrefKey = "NSN_Karthulia_PlaceCigaretteOnCampfireBox_v1";
    private const string PlaceArmyBackpackInTentPrefKey = "NSN_Karthulia_PlaceArmyBackpackInTent_v1";
    private const string FixBush01ShaderPrefKey = "NSN_Karthulia_FixBush01FoliageShader_v2";
    private const string SetupForestSignsPrefKey = "NSN_Karthulia_SetupForestDirectionAndWarningSigns_v1";
    private const string FixCutterMeshPrefKey = "NSN_Karthulia_FixCutterKemahMesh_v1";
    private const string FixJalur3CollidersPrefKey = "NSN_Karthulia_FixJalurWaypointHutan3Colliders_v1";

    // Key ID 8 sudah terdaftar di ItemsDatabase scene Karthulia ("Key Secret Home" + icon kunci)
    private const int MysteriousRoomKeyId = 8;

    private const string AnimDir = "Assets/HorrorEyes/HE Project/Animation/Interact/Doors/";
    private const string OpenSoundPath = "Assets/HorrorEyes/HE Project/Sounds/Interact/Doors/OpenSounds/door_open01.wav";
    private const string CloseSoundPath = "Assets/HorrorEyes/HE Project/Sounds/Interact/Doors/CloseSounds/door_close04.wav";
    private const string UnlockSoundPath = "Assets/HorrorEyes/HE Project/Sounds/Interact/Doors/Unlock/door_unlock01.wav";

    private const string CupboardPrefabPath = "Assets/HorrorEyes/HE Project/Prefabs/Interact/Interact_Cupboard.prefab";
    private const string KeyPrefabPath = "Assets/HorrorEyes/HE Project/Prefabs/Items/Key01.prefab";

    private const string MatWallPath = "Assets/CUSTOM/Material/Wood light.mat";
    private const string MatRoofPath = "Assets/CUSTOM/Material/Wood light 1.mat";
    private const string MatPlankPath = "Assets/CUSTOM/Material/dipan kayu.mat";
    private const string MatFramePath = "Assets/CUSTOM/Scenes/Karthulia/Nature/Trees/Materials/M_Gapura_Kayu_Tua.mat";
    private const string MatIronPath = "Assets/CUSTOM/Material/Black.mat";
    private const string MatBloodPath = "Assets/CUSTOM/Material/floor-blood.mat";

    private struct DoorAssets
    {
        public AnimationClip openA;
        public AnimationClip openB;
        public AnimationClip closeA;
        public AnimationClip closeB;
        public AudioClip openSound;
        public AudioClip closeSound;
        public AudioClip unlockSound;
        public Material matWall;
        public Material matRoof;
        public Material matPlank;
        public Material matFrame;
        public Material matIron;
        public Material matBlood;
    }

    static KarthuliaDesaGrassAndTreesAutoSetup()
    {
        EditorApplication.delayCall += RunAllSetups;
        EditorSceneManager.sceneOpened += OnSceneOpened;
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.IsValid() && scene.name.Contains("Karthulia"))
        {
            EditorApplication.delayCall += RunAllSetups;
        }
    }

    private static void RunAllSetups()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || !activeScene.name.Contains("Karthulia"))
            return;

        Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        bool needRegularDoors = false;
        Transform kepalaDesaTr = null;

        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;

            if (tr.name == KepalaDesaHouseName)
            {
                if (tr.Find(KepalaDesaMarkerName) == null)
                    kepalaDesaTr = tr;
            }
            else if (tr.name.StartsWith("Rumah_Warga_Desa") && tr.Find(DoorGroupName) == null)
            {
                needRegularDoors = true;
            }
        }

        bool needMovePlayer = !EditorPrefs.GetBool(MovePlayerPetaniGubukPrefKey, false);
        bool needSyncDialogues = !EditorPrefs.GetBool(SyncInspectorDialoguesPrefKey, false);
        bool needSyncEditorStory = !EditorPrefs.GetBool(SyncEditorDrivenStoryPrefKey, false);
        bool needSyncPostMonologue = !EditorPrefs.GetBool(SyncPostMonologuePrefKey, false);
        bool needEnableTyping = !EditorPrefs.GetBool(EnableTypingPrefKey, false);
        bool needSyncHeadStoryV2 = !EditorPrefs.GetBool(SyncVillageHeadStoryV2PrefKey, false);
        bool needCreateDinnerPrint = !EditorPrefs.GetBool(CreateDinnerPrintCutscenePrefKey, false);
        bool needSetupLanternHT = !EditorPrefs.GetBool(SetupNightLanternAndHTPrefKey, false);
        bool needVillageNightLamps = !EditorPrefs.GetBool(AddVillageNightLampsPrefKey, false);
        bool needMovePlayerForest = !EditorPrefs.GetBool(MovePlayerToForestStartPrefKey, false);
        bool needFixAudioReverb = !EditorPrefs.GetBool(FixSceneAudioReverbPrefKey, false);
        bool needPlaceCigarette = !EditorPrefs.GetBool(PlaceCigaretteOnCampfireBoxPrefKey, false);
        bool needPlaceBackpack = !EditorPrefs.GetBool(PlaceArmyBackpackInTentPrefKey, false);
        bool needFixBush01Shader = !EditorPrefs.GetBool(FixBush01ShaderPrefKey, false);
        bool needSetupForestSigns = !EditorPrefs.GetBool(SetupForestSignsPrefKey, false);
        bool needFixCutterMesh = !EditorPrefs.GetBool(FixCutterMeshPrefKey, false);
        bool needFixJalur3Colliders = !EditorPrefs.GetBool(FixJalur3CollidersPrefKey, false);

        if (!needRegularDoors && kepalaDesaTr == null && !needMovePlayer && !needSyncDialogues && !needSyncEditorStory && !needSyncPostMonologue && !needEnableTyping && !needSyncHeadStoryV2 && !needCreateDinnerPrint && !needSetupLanternHT && !needVillageNightLamps && !needMovePlayerForest && !needFixAudioReverb && !needPlaceCigarette && !needPlaceBackpack && !needFixBush01Shader && !needSetupForestSigns && !needFixCutterMesh && !needFixJalur3Colliders)
            return;

        bool modified = false;

        if (needRegularDoors || kepalaDesaTr != null)
        {
            if (!TryLoadAssets(out DoorAssets assets))
                return;

            // 1. Pasang pintu pada rumah warga biasa yang belum punya pintu
            if (needRegularDoors)
            {
                int regularCount = 0;
                for (int i = 0; i < allTransforms.Length; i++)
                {
                    Transform houseTr = allTransforms[i];
                    if (houseTr == null) continue;
                    if (!houseTr.name.StartsWith("Rumah_Warga_Desa")) continue;
                    if (houseTr.name == KepalaDesaHouseName) continue;
                    if (houseTr.Find(DoorGroupName) != null) continue;

                    BuildCustomAutomaticDoor(
                        parent: houseTr,
                        groupName: DoorGroupName,
                        doorCenterPos: new Vector3(0f, 0.40f, -3.20f),
                        yawDegrees: 0f,
                        openingWidth: 1.90f,
                        openingHeight: 2.15f,
                        wallThickness: 0.15f,
                        isLocked: false,
                        keyId: -1,
                        isMysteriousStyle: false,
                        assets: assets);

                    EditorUtility.SetDirty(houseTr.gameObject);
                    regularCount++;
                }

                if (regularCount > 0)
                {
                    modified = true;
                    Debug.Log(LogPrefix + $"Berhasil memasang pintu kayu otomatis pada {regularCount} rumah warga biasa.");
                }
            }

            // 2. Bangun ulang Rumah_Warga_Kepala_Desa menjadi 4x lebih luas (4 ruangan + Cupboard + Kunci)
            if (kepalaDesaTr != null)
            {
                RebuildKepalaDesaHouse4x(kepalaDesaTr, assets);
                modified = true;
                Debug.Log(LogPrefix + "Rumah_Warga_Kepala_Desa berhasil diubah menjadi 4x lipat (1 Ruang Tamu Besar, 2 Kamar, 1 Kamar Misterius Terkunci + Kunci di atas Cupboard) & scene disimpan!");
            }
        }

        // 3. One-shot: Pindahkan Player ke dekat Petani & Gubuk Sawah di Terrain_Desa
        if (needMovePlayer && TryMovePlayerNearPetaniGubuk(allTransforms))
        {
            EditorPrefs.SetBool(MovePlayerPetaniGubukPrefKey, true);
            modified = true;
        }

        // 4. One-shot: Isi field dialog yang kosong (Size = 0) di Inspector KarhutlaStoryPrologue & NPC Petani/Kepala Desa
        if (needSyncDialogues && TrySyncInspectorDialogues(allTransforms))
        {
            EditorPrefs.SetBool(SyncInspectorDialoguesPrefKey, true);
            modified = true;
        }

        // 5. One-shot: Tempatkan 5 StoryCollectibleItem di Scene View & isi Event Dialogue Sets pada 4 NPC Warga + Kepala Desa
        if (needSyncEditorStory && TrySyncEditorDrivenStoryObjects(allTransforms))
        {
            EditorPrefs.SetBool(SyncEditorDrivenStoryPrefKey, true);
            modified = true;
        }

        // 6. One-shot: Isi Suara Dalam Hati (postDialogueMonologue) langsung di Inspector Petani & Kepala Desa
        if (needSyncPostMonologue && TrySyncNpcPostDialogueMonologues(allTransforms))
        {
            EditorPrefs.SetBool(SyncPostMonologuePrefKey, true);
            modified = true;
        }

        // 7. One-shot: Aktifkan kembali efek typing pada semua NPCWandererDialogue & GlobalCutsceneController di scene
        if (needEnableTyping && TryEnableTypingEffectInScene())
        {
            EditorPrefs.SetBool(EnableTypingPrefKey, true);
            modified = true;
        }

        // 8. One-shot: Sinkronkan alur cerita baru Kepala Desa (Dialog 1: bersih-bersih & makan -> Cutscene -> Dialog 2 Malam: tidur di Kamar 1)
        if (needSyncHeadStoryV2 && TrySyncVillageHeadDinnerStoryV2(allTransforms))
        {
            EditorPrefs.SetBool(SyncVillageHeadStoryV2PrefKey, true);
            modified = true;
        }

        // 9. One-shot: Duplikat StartCutscenePrint menjadi StartCutscenePrint_MakanKepalaDesa (editable teks & gambar background di Inspector)
        if (needCreateDinnerPrint && TryCreateDinnerPrintCutsceneObject(allTransforms))
        {
            EditorPrefs.SetBool(CreateDinnerPrintCutscenePrefKey, true);
            modified = true;
        }

        // 10. One-shot: Tempatkan Lentera (di luar rumah) & HT Terjatuh (di titik spawn desa) + update dialog malam Kepala Desa
        if (needSetupLanternHT && TrySetupNightLanternAndDroppedHT(allTransforms))
        {
            EditorPrefs.SetBool(SetupNightLanternAndHTPrefKey, true);
            modified = true;
        }

        // 11. One-shot: Tambahkan beberapa Lentera TIANG (sama seperti Terrain Hutan) di sepanjang jalan & rumah desa agar malam terang
        if (needVillageNightLamps && TryPlaceVillageNightPoleLamps(allTransforms))
        {
            EditorPrefs.SetBool(AddVillageNightLampsPrefKey, true);
            modified = true;
        }

        // 12. One-shot: Kembalikan posisi Player ke tenda/api unggun awal di Terrain Hutan (testing step selanjutnya cukup pakai Start Story Step)
        if (needMovePlayerForest && TryMovePlayerToForestStart(allTransforms))
        {
            EditorPrefs.SetBool(MovePlayerToForestStartPrefKey, true);
            modified = true;
        }

        // 13. One-shot: Nonaktifkan Audio Reverb Zone (preset Psychotic 7.56 detik di Main Camera) yang membuat semua suara bergema/aneh
        if (needFixAudioReverb && TryDisableBrokenCameraReverbZone())
        {
            EditorPrefs.SetBool(FixSceneAudioReverbPrefKey, true);
            modified = true;
        }

        // 14. One-shot: Tempatkan PS1 Low-Poly Cigarette & Lighter di atas Box dekat api unggun (Box_Senter_PosBlok2)
        if (needPlaceCigarette && TryPlaceCigaretteAndLighterOnCampfireBox(allTransforms))
        {
            EditorPrefs.SetBool(PlaceCigaretteOnCampfireBoxPrefKey, true);
            modified = true;
        }

        // 15. One-shot: Tempatkan Army Backpack (Prop_Village_ArmyBackpack.glb) di dalam tenda Hutan Karthulia
        if (needPlaceBackpack && TryPlaceArmyBackpackInTent(allTransforms))
        {
            EditorPrefs.SetBool(PlaceArmyBackpackInTentPrefKey, true);
            modified = true;
        }

        // 16. One-shot: Ganti shader M_Detail_Bush01.mat ke Custom/Karthulia Foliage Cutout (2-sisi + GPU Instancing) agar tidak hitam saat disorot senter
        if (needFixBush01Shader && TryFixDetailBush01MaterialShader())
        {
            EditorPrefs.SetBool(FixBush01ShaderPrefKey, true);
        }

        // 17. One-shot: Tambahkan papan & teks terlokalisasi pada 'Tanda petunjuk' & 'Papan_Peringatan_Dilarang_Masuk'
        if (needSetupForestSigns && TrySetupForestDirectionAndWarningSigns(allTransforms))
        {
            EditorPrefs.SetBool(SetupForestSignsPrefKey, true);
            modified = true;
        }

        // 18. One-shot: Perbaiki missing mesh pada Item_Cutter_Kemah memakai mesh & material dari Cutter.prefab
        if (needFixCutterMesh && TryFixCutterKemahMesh(allTransforms))
        {
            EditorPrefs.SetBool(FixCutterMeshPrefKey, true);
            modified = true;
        }

        // 19. One-shot: Bangun ulang & rapatkan semua collider pada 'Jalur_Waypoint_Hutan 3*' agar player tidak bisa jatuh/tembus
        if (needFixJalur3Colliders && TryRebuildJalurWaypointHutan3Colliders())
        {
            EditorPrefs.SetBool(FixJalur3CollidersPrefKey, true);
            modified = true;
        }

        if (modified)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
        }
    }

    private static bool TrySyncInspectorDialogues(Transform[] allTransforms)
    {
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue == null)
            return false;

        Undo.RecordObject(prologue, "Populate Inspector Dialogues");
        prologue.PopulateEmptyInspectorDialogues();
        EditorUtility.SetDirty(prologue);

        // Sinkronkan juga ke komponen NPCWandererDialogue di NPC_Interactive_Character_petani & NPC_Pak_Kepala_Desa
        // agar langsung terlihat & bisa diedit baik di Story Prologue maupun di Inspector NPC masing-masing!
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;
            if (tr.name == "NPC_Interactive_Character_petani")
            {
                NPCWandererDialogue npc = tr.GetComponent<NPCWandererDialogue>();
                if (npc != null && prologue.farmerDialogues != null && prologue.farmerDialogues.Count > 0)
                {
                    Undo.RecordObject(npc, "Sync Farmer Inspector Dialogues");
                    npc.dialogues = new System.Collections.Generic.List<NPCWandererDialogue.DialogueLine>(prologue.farmerDialogues);
                    EditorUtility.SetDirty(npc);
                }
            }
            else if (tr.name == "NPC_Pak_Kepala_Desa")
            {
                NPCWandererDialogue npc = tr.GetComponent<NPCWandererDialogue>();
                if (npc != null && prologue.villageHeadDialogues != null && prologue.villageHeadDialogues.Count > 0)
                {
                    Undo.RecordObject(npc, "Sync Village Head Inspector Dialogues");
                    npc.dialogues = new System.Collections.Generic.List<NPCWandererDialogue.DialogueLine>(prologue.villageHeadDialogues);
                    EditorUtility.SetDirty(npc);
                }
            }
        }

        Debug.Log(LogPrefix + "Seluruh dialog Inspector (termasuk dialog 'Ratih' Petani) berhasil diisi & disinkronkan ke scene Karthulia!");
        return true;
    }

    private static bool TrySyncNpcPostDialogueMonologues(Transform[] allTransforms)
    {
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue == null) return false;

        bool any = false;
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;

            if (tr.name == "NPC_Interactive_Character_petani")
            {
                NPCWandererDialogue npc = tr.GetComponent<NPCWandererDialogue>();
                if (npc != null && string.IsNullOrEmpty(npc.postDialogueMonologue))
                {
                    Undo.RecordObject(npc, "Set Farmer Post-Dialogue Monologue");
                    npc.postDialogueMonologue = !string.IsNullOrEmpty(prologue.monologueAfterFarmerDialogue)
                        ? prologue.monologueAfterFarmerDialogue
                        : "Ratih...? Siapa dia? Lebih baik aku ikuti Bapak petani ini ke rumah Pak Kepala Desa.";
                    npc.postDialogueMonologueDuration = 4.5f;
                    EditorUtility.SetDirty(npc);
                    any = true;
                }
            }
            else if (tr.name == "NPC_Pak_Kepala_Desa")
            {
                NPCWandererDialogue npc = tr.GetComponent<NPCWandererDialogue>();
                if (npc != null && string.IsNullOrEmpty(npc.postDialogueMonologue))
                {
                    Undo.RecordObject(npc, "Set Village Head Post-Dialogue Monologue");
                    npc.postDialogueMonologue = !string.IsNullOrEmpty(prologue.monologueAfterVillageHeadDialogue)
                        ? prologue.monologueAfterVillageHeadDialogue
                        : "Aneh... kenapa Pak Kepala Desa begitu yakin Pak Bayu akan selamat? Lebih baik aku istirahat dulu di dipan dalam rumah.";
                    npc.postDialogueMonologueDuration = 5.0f;
                    EditorUtility.SetDirty(npc);
                    any = true;
                }
            }
        }

        if (any)
            Debug.Log(LogPrefix + "Teks Suara Dalam Hati (postDialogueMonologue) berhasil diisi di Inspector NPC Petani & Kepala Desa!");
        return true;
    }

    private static bool TryEnableTypingEffectInScene()
    {
        int updated = 0;
        const float targetTypingSpeed = 0.055f;

        NPCWandererDialogue[] npcs = Object.FindObjectsByType<NPCWandererDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < npcs.Length; i++)
        {
            if (npcs[i] != null && (!npcs[i].enableTypingEffect || npcs[i].typingSpeed < targetTypingSpeed - 0.001f))
            {
                Undo.RecordObject(npcs[i], "Configure Typing Speed");
                npcs[i].enableTypingEffect = true;
                npcs[i].typingSpeed = targetTypingSpeed;
                EditorUtility.SetDirty(npcs[i]);
                updated++;
            }
        }

        GlobalCutsceneController[] cutscenes = Object.FindObjectsByType<GlobalCutsceneController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < cutscenes.Length; i++)
        {
            if (cutscenes[i] != null)
            {
                bool dirty = false;
                if (!cutscenes[i].enableTypingEffect || cutscenes[i].defaultTypingSpeed < targetTypingSpeed - 0.001f)
                {
                    Undo.RecordObject(cutscenes[i], "Configure Cutscene Typing Speed");
                    cutscenes[i].enableTypingEffect = true;
                    cutscenes[i].defaultTypingSpeed = targetTypingSpeed;
                    dirty = true;
                }
                if (cutscenes[i].steps != null)
                {
                    for (int s = 0; s < cutscenes[i].steps.Count; s++)
                    {
                        if (cutscenes[i].steps[s] != null && cutscenes[i].steps[s].typingSpeed > 0f && cutscenes[i].steps[s].typingSpeed < targetTypingSpeed - 0.001f)
                        {
                            if (!dirty) Undo.RecordObject(cutscenes[i], "Configure Cutscene Step Typing Speed");
                            cutscenes[i].steps[s].typingSpeed = targetTypingSpeed;
                            dirty = true;
                        }
                    }
                }
                if (dirty)
                {
                    EditorUtility.SetDirty(cutscenes[i]);
                    updated++;
                }
            }
        }

        if (updated > 0)
            Debug.Log(LogPrefix + $"Efek typing (0.055 dtk/huruf) diterapkan pada {updated} komponen dialog/cutscene di scene Karthulia!");
        return true;
    }

    private static bool TrySyncVillageHeadDinnerStoryV2(Transform[] allTransforms)
    {
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue == null) return false;

        // 1. Isi slide narasi layar hitam di Inspector KarhutlaStoryPrologue (karena field List baru di scene lama awalnya Size = 0)
        Undo.RecordObject(prologue, "Populate Village Dinner Cutscene Lines");
        if (prologue.villageDinnerCutsceneLines == null || prologue.villageDinnerCutsceneLines.Count == 0)
        {
            prologue.villageDinnerCutsceneLines = new System.Collections.Generic.List<string>
            {
                "Anwar masuk ke dalam rumah Pak Kepala Desa, membersihkan diri dari debu dan lumpur hutan...",
                "Sambil menyantap hidangan hangat, Anwar menceritakan seluruh kejadian yang dialaminya di rimba...",
                "Tentang sinyal HT yang terputus, Pak Bayu yang tertimbun longsor, tangisan anak kecil di bibir jurang, hingga dirinya terbangun di desa ini.",
                "Tak terasa waktu berlalu... malam pun menyelimuti Desa Sei Gambut."
            };
        }
        prologue.missionObjectiveGoToSleep = "Istirahat dan tidur di dipan kamar sebelah kiri (Kamar 1)";
        EditorUtility.SetDirty(prologue);

        // 2. Perbarui dialog NPC_Pak_Kepala_Desa di Inspector:
        //    - Dialogues (Default / Pertemuan 1): menyuruh membersihkan diri, makan & bercerita di dalam rumah
        //    - Event Dialogue Sets (HasFinishedVillageDinner / Pertemuan 2 Malam): menyuruh tidur di kamar kiri
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null || tr.name != "NPC_Pak_Kepala_Desa") continue;

            NPCWandererDialogue npc = tr.GetComponent<NPCWandererDialogue>();
            if (npc != null)
            {
                Undo.RecordObject(npc, "Update Village Head Dialogues V2");
                npc.dialogues = new System.Collections.Generic.List<NPCWandererDialogue.DialogueLine>
                {
                    new NPCWandererDialogue.DialogueLine
                    {
                        speakerName = "Pak Kepala Desa",
                        speechText = "Selamat datang di Desa Sei Gambut, Nak. Saya Pak Suro, Kepala Desa di sini. Tadi petani kami sudah menceritakan sedikit tentangmu...",
                        hasChoices = true,
                        choiceAText = "Pak Suro, nama saya Anwar. Bagaimana jalan keluar dari sini? Rekan saya, Pak Bayu, sedang tertimbun longsor di atas!",
                        choiceAReply = "Tenanglah, Nak Anwar... Tentang rekanmu, Pak Bayu... percayalah, dia akan selamat.",
                        choiceBText = "Pak, saya harus segera cari jalan keluar! Teman shift saya Pak Bayu tertimbun longsor di jalur utama!",
                        choiceBReply = "Jangan khawatirkan rekanmu itu, Nak Anwar... Pak Bayu akan selamat. Saya tahu pasti soal itu..."
                    },
                    new NPCWandererDialogue.DialogueLine
                    {
                        speakerName = "Pak Kepala Desa",
                        speechText = "Kamu terlihat sangat lelah dan penuh debu setelah terjatuh. Ayo masuk dulu ke rumah saya, bersihkan dirimu dan makan secukupnya. Di dalam nanti ceritakan semua kejadiannya pada saya.",
                        hasChoices = true,
                        choiceAText = "Baik Pak Suro, terima kasih banyak. Saya ikut masuk.",
                        choiceAReply = "Mari masuk, Nak Anwar. Jangan sungkan.",
                        choiceBText = "Terima kasih Pak... saya memang perlu membersihkan diri sebentar.",
                        choiceBReply = "Ayo masuk ke rumah saya, Nak."
                    }
                };

                npc.eventDialogueSets = new System.Collections.Generic.List<NPCWandererDialogue.ConditionalDialogueSet>
                {
                    new NPCWandererDialogue.ConditionalDialogueSet
                    {
                        setName = "Dialog Malam di Dalam Rumah (Suruh Tidur)",
                        priority = 20,
                        requiredFlag = "HasFinishedVillageDinner",
                        playOnce = false,
                        dialogues = new System.Collections.Generic.List<NPCWandererDialogue.DialogueLine>
                        {
                            new NPCWandererDialogue.DialogueLine
                            {
                                speakerName = "Pak Kepala Desa",
                                speechText = "Terima kasih sudah menceritakan semuanya, Nak Anwar. Hari sudah larut malam, desa ini tidak aman jika kamu keluar sekarang.",
                                hasChoices = true,
                                choiceAText = "Jadi besok pagi baru bisa cari jalan keluar, Pak?",
                                choiceAReply = "Benar, Nak. Istirahatlah dulu malam ini agar tenagamu pulih.",
                                choiceBText = "Baik Pak, saya mengerti...",
                                choiceBReply = "Bagus, Nak. Kamu juga butuh istirahat setelah kejadian berat tadi."
                            },
                            new NPCWandererDialogue.DialogueLine
                            {
                                speakerName = "Pak Kepala Desa",
                                speechText = "Saya sudah siapkan dipan di kamar sebelah kiri untukmu tidur. Saya mau masuk ke kamar sebelah dulu. Selamat malam, Nak Anwar.",
                                playerThought = "Baik Pak Suro, terima kasih banyak.",
                                hasChoices = false
                            }
                        }
                    }
                };

                EditorUtility.SetDirty(npc);
            }
            break;
        }

        Debug.Log(LogPrefix + "Alur cerita baru Pak Kepala Desa (bersih-bersih/makan -> cutscene narasi -> malam hari & tidur di Kamar 1) berhasil disinkronkan!");
        return true;
    }

    private static bool TryCreateDinnerPrintCutsceneObject(Transform[] allTransforms)
    {
        const string dinnerCutsceneName = "StartCutscenePrint_MakanKepalaDesa";

        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        GameObject existingObj = null;
        GameObject templateObj = null;

        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] == null) continue;
            if (allTransforms[i].name == dinnerCutsceneName) existingObj = allTransforms[i].gameObject;
            else if (allTransforms[i].name == "StartCutscenePrint") templateObj = allTransforms[i].gameObject;
        }

        if (existingObj == null)
        {
            if (templateObj == null)
            {
                Debug.LogWarning(LogPrefix + "StartCutscenePrint tidak ditemukan sebagai template!");
                return false;
            }

            existingObj = Object.Instantiate(templateObj, templateObj.transform.parent);
            Undo.RegisterCreatedObjectUndo(existingObj, "Create " + dinnerCutsceneName);
            existingObj.name = dinnerCutsceneName;
            existingObj.SetActive(false);
        }

        StoryPrintCutscene comp = existingObj.GetComponent<StoryPrintCutscene>();
        if (comp == null)
            comp = existingObj.AddComponent<StoryPrintCutscene>();

        Undo.RecordObject(comp, "Configure StartCutscenePrint_MakanKepalaDesa");

        comp.backgroundImageUI = existingObj.GetComponent<UnityEngine.UI.Image>();
        Transform pt = existingObj.transform.Find("PrintText");
        if (pt != null) comp.printTextArea = pt.GetComponent<UnityEngine.UI.Text>();
        Transform skipBtn = existingObj.transform.Find("SkipCutsceneButton");
        if (skipBtn != null) comp.continueButton = skipBtn.GetComponent<UnityEngine.UI.Button>();
        Transform skipTypeBtn = existingObj.transform.Find("Button_SkipTyping");
        if (skipTypeBtn != null) comp.skipTypingButton = skipTypeBtn.GetComponent<UnityEngine.UI.Button>();

        // Salin audio ketik bawaan dari GameControll
        GameControll gc = Object.FindFirstObjectByType<GameControll>(FindObjectsInactive.Include);
        if (gc != null)
        {
            if (comp.printSounds == null || comp.printSounds.Length == 0)
                comp.printSounds = gc.m_printSound;
            if (comp.printSpaceSound == null)
                comp.printSpaceSound = gc.m_printSpaceSound;
        }

        EditorUtility.SetDirty(comp);
        EditorUtility.SetDirty(existingObj);

        if (prologue != null)
        {
            Undo.RecordObject(prologue, "Assign villageDinnerPrintCutscene");
            prologue.villageDinnerPrintCutscene = comp;
            EditorUtility.SetDirty(prologue);
        }

        Debug.Log(LogPrefix + "Object 'StartCutscenePrint_MakanKepalaDesa' berhasil dibuat & dihubungkan ke KarhutlaStoryPrologue (siap edit teks & gambar background di Inspector)!");
        return true;
    }

    private static bool TrySetupNightLanternAndDroppedHT(Transform[] allTransforms)
    {
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue == null) return false;

        Terrain desaT = FindDesaTerrain();
        Transform headHouseTr = null;
        Transform desaSpawnTr = null;
        GameObject existingLantern = null;
        GameObject existingHT = null;

        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;
            if (tr.name == KepalaDesaHouseName) headHouseTr = tr;
            else if (tr.name == "Target_DesaSpawnPoint") desaSpawnTr = tr;
            else if (tr.name == "Item_Lentera_Malam_Desa") existingLantern = tr.gameObject;
            else if (tr.name == "Item_HT_Terjatuh_Desa") existingHT = tr.gameObject;
        }

        // 1. Buat / Upgrade Object Lentera di LUAR Rumah_Warga_Kepala_Desa memakai model & mekanisme SAMA PERSIS dengan Gua_Jepang
        //    (Lantern.fbx + Red Eye.mat & Lampu.mat + Tag "Interact" + BoxCollider + Item itemID=6 "Latern" + KeyPickup.wav)
        //    Diletakkan di atas meja/kotak kecil tepat di samping tangga depan rumah agar langsung terlihat jelas saat keluar pintu!
        if (existingLantern != null)
        {
            Undo.DestroyObjectImmediate(existingLantern);
            existingLantern = null;
        }

        {
            Vector3 pedestalWorldPos = headHouseTr != null
                ? headHouseTr.TransformPoint(new Vector3(-2.6f, 0.0f, -9.2f))
                : new Vector3(434.66f, 6.2f, 73.0f);
            if (desaT != null)
                pedestalWorldPos.y = desaT.SampleHeight(pedestalWorldPos) + desaT.transform.position.y;

            // Buat dudukan/meja kecil tempat lentera diletakkan di luar pintu depan (tinggi 0.72m)
            GameObject pedestalObj = GameObject.Find("Meja_Lentera_Depan_KepalaDesa");
            if (pedestalObj == null)
            {
                Material matWood = AssetDatabase.LoadAssetAtPath<Material>(MatPlankPath);
                pedestalObj = CreateBox("Meja_Lentera_Depan_KepalaDesa", prologue.transform,
                    pedestalWorldPos + Vector3.up * 0.36f, new Vector3(0.65f, 0.72f, 0.65f), matWood, withCollider: true);
                Undo.RegisterCreatedObjectUndo(pedestalObj, "Create Meja_Lentera_Depan_KepalaDesa");
            }
            else
            {
                pedestalObj.transform.position = pedestalWorldPos + Vector3.up * 0.36f;
            }

            Vector3 lanternWorldPos = pedestalWorldPos + Vector3.up * 0.96f;

            GameObject lanternPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/Prefab/Accesories/Lantern.fbx");
            if (lanternPrefab != null)
            {
                existingLantern = (GameObject)PrefabUtility.InstantiatePrefab(lanternPrefab, prologue.transform);
                existingLantern.name = "Item_Lentera_Malam_Desa";
                existingLantern.transform.position = lanternWorldPos;
                existingLantern.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // Tegak berdiri
                existingLantern.transform.localScale = Vector3.one * 1.35f;

                // Terapkan material yang sama persis seperti Lantern Item di scene Gua_Jepang
                Material matBody = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Red Eye.mat");
                Material matLamp = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Lampu.mat");
                MeshRenderer mr = existingLantern.GetComponentInChildren<MeshRenderer>(true);
                if (mr != null && matBody != null && matLamp != null)
                {
                    mr.sharedMaterials = new Material[] { matBody, matLamp };
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }
            else
            {
                existingLantern = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                existingLantern.name = "Item_Lentera_Malam_Desa";
                existingLantern.transform.SetParent(prologue.transform, true);
                existingLantern.transform.position = lanternWorldPos;
                existingLantern.transform.localScale = new Vector3(0.24f, 0.32f, 0.24f);
            }

            Undo.RegisterCreatedObjectUndo(existingLantern, "Create Item_Lentera_Malam_Desa (Gua_Jepang Lantern)");

            // Pastikan Tag, Layer, BoxCollider, dan komponen Item sama persis seperti Lantern Item di Gua_Jepang & Flashlight Item
            existingLantern.layer = 0;
            if (TagExists("Interact"))
                existingLantern.tag = "Interact";

            BoxCollider bc = existingLantern.GetComponent<BoxCollider>();
            if (bc == null) bc = existingLantern.AddComponent<BoxCollider>();
            bc.isTrigger = false;
            bc.size = new Vector3(0.32f, 0.32f, 0.55f);
            bc.center = new Vector3(0f, 0f, -0.22f);

            Item lanternItem = existingLantern.GetComponent<Item>();
            if (lanternItem == null) lanternItem = existingLantern.AddComponent<Item>();
            lanternItem.itemID = 6;
            lanternItem.itemCount = 1;
            lanternItem.itemName = "Latern";
            lanternItem.pickupSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HorrorEyes/HE Project/Sounds/Interact/Pickup/KeyPickup.wav");

            // Cahaya hangat agar lentera langsung terlihat mencolok di luar pintu rumah saat malam
            GameObject glowObj = new GameObject("Lantern_WarmGlow");
            glowObj.transform.SetParent(existingLantern.transform, false);
            glowObj.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            Light gl = glowObj.AddComponent<Light>();
            gl.type = LightType.Point;
            gl.color = new Color(1.0f, 0.78f, 0.36f);
            gl.intensity = 2.6f;
            gl.range = 9.0f;
            gl.shadows = LightShadows.None;

            // Biarkan aktif di Edit Mode agar mudah dilihat & digeser di Scene View (otomatis disembunyikan saat siang di Play Mode)
            existingLantern.SetActive(true);
            EditorUtility.SetDirty(existingLantern);
        }

        // 2. Buat Object HT Terjatuh di titik spawn desa (tempat jatuh dari tebing)
        if (existingHT == null)
        {
            Vector3 htWorldPos = desaSpawnTr != null
                ? desaSpawnTr.position
                : new Vector3(464.35f, 6.2f, 104.84f);
            if (desaT != null)
                htWorldPos.y = desaT.SampleHeight(htWorldPos) + desaT.transform.position.y + 0.08f;

            existingHT = new GameObject("Item_HT_Terjatuh_Desa");
            Undo.RegisterCreatedObjectUndo(existingHT, "Create Item_HT_Terjatuh_Desa");
            existingHT.transform.SetParent(prologue.transform, true);
            existingHT.transform.position = htWorldPos;
            existingHT.transform.rotation = Quaternion.Euler(82f, 25f, 12f);

            Material matBlack = AssetDatabase.LoadAssetAtPath<Material>(MatIronPath);

            // Badan HT + Antena + Layar LED hijau samar
            CreateBox("Body_HT", existingHT.transform, Vector3.zero, new Vector3(0.11f, 0.24f, 0.06f), matBlack, withCollider: false);
            CreateBox("Antena_HT", existingHT.transform, new Vector3(0.03f, 0.22f, 0f), new Vector3(0.018f, 0.22f, 0.018f), matBlack, withCollider: false);
            CreateBox("Tombol_HT", existingHT.transform, new Vector3(0f, 0.04f, 0.035f), new Vector3(0.075f, 0.06f, 0.01f), null, withCollider: false);

            GameObject ledObj = new GameObject("HT_Signal_LED");
            ledObj.transform.SetParent(existingHT.transform, false);
            ledObj.transform.localPosition = new Vector3(0f, 0.12f, 0.12f);
            Light led = ledObj.AddComponent<Light>();
            led.type = LightType.Point;
            led.color = new Color(0.25f, 1.0f, 0.45f);
            led.intensity = 1.6f;
            led.range = 4.5f;
            led.shadows = LightShadows.None;

            existingHT.SetActive(false); // Aktif otomatis saat misi mencari HT dimulai
            EditorUtility.SetDirty(existingHT);
        }

        Undo.RecordObject(prologue, "Assign Night Lantern & Dropped HT");
        prologue.villageNightLanternObject = existingLantern;
        prologue.villageDroppedHTObject = existingHT;
        EditorUtility.SetDirty(prologue);

        // 3. Perbarui Event Dialogue Set Malam pada NPC_Pak_Kepala_Desa agar mengarah ke pencarian HT & Lentera di luar
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null || tr.name != "NPC_Pak_Kepala_Desa") continue;
            NPCWandererDialogue npc = tr.GetComponent<NPCWandererDialogue>();
            if (npc != null)
            {
                Undo.RecordObject(npc, "Update Village Head Night Dialogue for HT Quest");
                npc.eventDialogueSets = new System.Collections.Generic.List<NPCWandererDialogue.ConditionalDialogueSet>
                {
                    new NPCWandererDialogue.ConditionalDialogueSet
                    {
                        setName = "Dialog Malam di Dalam Rumah (Cari HT & Lentera)",
                        priority = 20,
                        requiredFlag = "HasFinishedVillageDinner",
                        playOnce = false,
                        dialogues = new System.Collections.Generic.List<NPCWandererDialogue.DialogueLine>
                        {
                            new NPCWandererDialogue.DialogueLine
                            {
                                speakerName = "Pak Kepala Desa",
                                speechText = "Terima kasih sudah menceritakan semuanya, Nak Anwar. Hari sudah malam sekali... Kamu bilang tadi HT dinasmu terjatuh di bawah tebing?",
                                hasChoices = true,
                                choiceAText = "Benar Pak, saya harus mencari HT itu sekarang sebelum rusak atau hilang!",
                                choiceAReply = "Di luar sangat gelap dan semua warga sudah masuk ke rumah masing-masing. Ambil lentera yang ada di luar rumah ini dulu supaya kamu bisa melihat jalan.",
                                choiceBText = "Iya Pak, tanpa HT saya tidak bisa menghubungi Pos Induk untuk minta bantuan.",
                                choiceBReply = "Kalau begitu ambillah lentera yang saya taruh di luar depan rumah. Hati-hati, semua warga sudah tidak keluar malam ini."
                            },
                            new NPCWandererDialogue.DialogueLine
                            {
                                speakerName = "Pak Kepala Desa",
                                speechText = "Saya sudah tua dan harus istirahat dulu di kamar sebelah. Hati-hati di luar, Nak Anwar...",
                                playerThought = "Baik Pak Suro, saya cari lentera di luar dulu lalu ambil HT saya.",
                                hasChoices = false
                            }
                        }
                    }
                };
                EditorUtility.SetDirty(npc);
            }
            break;
        }

        Debug.Log(LogPrefix + "Object 'Item_Lentera_Malam_Desa' (di luar rumah) & 'Item_HT_Terjatuh_Desa' (di titik jatuh) berhasil dibuat & dialog malam Kepala Desa diperbarui!");
        return true;
    }

    private static bool TryPlaceVillageNightPoleLamps(Transform[] allTransforms)
    {
        GameObject polePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/Prefab/Accesories/Lentera TIANG 1.prefab");
        if (polePrefab == null)
        {
            Debug.LogWarning(LogPrefix + "Prefab 'Assets/CUSTOM/Prefab/Accesories/Lentera TIANG 1.prefab' tidak ditemukan.");
            return false;
        }

        // Jika grup sudah ada, jangan duplikasi
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null && allTransforms[i].name == "Lentera_Tiang_Desa")
                return true;
        }

        Terrain desaT = FindDesaTerrain();
        Transform headHouseTr = null;
        Transform desaSpawnTr = null;
        Transform gubukTr = null;
        var regularHouses = new System.Collections.Generic.List<Transform>();

        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;
            if (tr.name == KepalaDesaHouseName) headHouseTr = tr;
            else if (tr.name == "Target_DesaSpawnPoint") desaSpawnTr = tr;
            else if (tr.name == "Gubuk_Sawah_Petani") gubukTr = tr;
            else if (tr.name.StartsWith("Rumah_Warga_Desa") && tr.position.x >= 250f) regularHouses.Add(tr);
        }

        GameObject groupObj = new GameObject("Lentera_Tiang_Desa");
        Undo.RegisterCreatedObjectUndo(groupObj, "Create Lentera_Tiang_Desa");

        var lampPositions = new System.Collections.Generic.List<Vector3>();

        // 1. 2 Lentera Tiang mengapit halaman depan Rumah_Warga_Kepala_Desa
        if (headHouseTr != null)
        {
            lampPositions.Add(headHouseTr.TransformPoint(new Vector3(-10.5f, 0f, -11.5f)));
            lampPositions.Add(headHouseTr.TransformPoint(new Vector3(1.5f, 0f, -11.5f)));
        }

        // 2. 1 Lentera Tiang di halaman depan masing-masing Rumah_Warga_Desa*
        for (int i = 0; i < regularHouses.Count; i++)
        {
            Transform h = regularHouses[i];
            Vector3 frontPos = h.TransformPoint(new Vector3(3.2f, 0f, -5.8f));
            lampPositions.Add(frontPos);
        }

        // 3. Lentera Tiang di dekat Gubuk Petani
        if (gubukTr != null)
        {
            lampPositions.Add(gubukTr.position + new Vector3(3.5f, 0f, -2.5f));
        }

        // 4. Deretan Lentera Tiang sepanjang jalur dari Rumah Kepala Desa menuju titik jatuh HT (Target_DesaSpawnPoint)
        if (headHouseTr != null && desaSpawnTr != null)
        {
            Vector3 startPt = headHouseTr.TransformPoint(new Vector3(-5.0f, 0f, -14.0f));
            Vector3 endPt = desaSpawnTr.position;
            float totalDist = Vector3.Distance(new Vector3(startPt.x, 0f, startPt.z), new Vector3(endPt.x, 0f, endPt.z));
            int steps = Mathf.Clamp(Mathf.FloorToInt(totalDist / 24f), 3, 7);
            for (int s = 1; s <= steps; s++)
            {
                float frac = (float)s / (steps + 1);
                Vector3 pt = Vector3.Lerp(startPt, endPt, frac);
                // Geser sedikit ke sisi jalan agar tidak menghalangi tengah jalan
                Vector3 perp = Vector3.Cross((endPt - startPt).normalized, Vector3.up);
                pt += perp * (s % 2 == 0 ? 3.5f : -3.5f);
                lampPositions.Add(pt);
            }
            // 1 Lentera Tiang di dekat area jatuh HT agar terlihat dari jauh saat malam
            lampPositions.Add(endPt + new Vector3(-4.0f, 0f, -3.5f));
        }

        int placed = 0;
        for (int i = 0; i < lampPositions.Count; i++)
        {
            Vector3 pos = lampPositions[i];
            // Skip jika terlalu dekat (< 9m) dengan tiang lain yang sudah ditempatkan
            bool tooClose = false;
            for (int j = 0; j < groupObj.transform.childCount; j++)
            {
                Vector3 other = groupObj.transform.GetChild(j).position;
                if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(other.x, other.z)) < 9.0f)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            if (desaT != null)
            {
                pos.y = desaT.SampleHeight(pos) + desaT.transform.position.y;
            }

            GameObject poleObj = (GameObject)PrefabUtility.InstantiatePrefab(polePrefab, groupObj.transform);
            poleObj.name = "Lentera_Tiang_Desa_" + (placed + 1);
            poleObj.transform.position = pos;
            poleObj.transform.rotation = Quaternion.Euler(0f, (placed * 47f) % 360f, 0f);

            // Pastikan memiliki PointLight hangat yang menyala saat malam (dimatikan otomatis saat siang oleh ApplyDayVillageLightingRuntime)
            Light existingLight = poleObj.GetComponentInChildren<Light>(true);
            if (existingLight != null)
            {
                existingLight.gameObject.SetActive(true);
                existingLight.enabled = true;
                existingLight.type = LightType.Point;
                existingLight.color = new Color(1.0f, 0.76f, 0.40f);
                existingLight.intensity = 2.8f;
                existingLight.range = 18f;
                existingLight.shadows = LightShadows.None;
            }
            else
            {
                GameObject lightObj = new GameObject("Cahaya_Lentera_Tiang");
                lightObj.transform.SetParent(poleObj.transform, false);
                lightObj.transform.localPosition = new Vector3(0f, 2.5f, 0f);
                Light nl = lightObj.AddComponent<Light>();
                nl.type = LightType.Point;
                nl.color = new Color(1.0f, 0.76f, 0.40f);
                nl.intensity = 2.8f;
                nl.range = 18f;
                nl.shadows = LightShadows.None;
            }

            placed++;
        }

        EditorUtility.SetDirty(groupObj);
        Debug.Log(LogPrefix + $"Berhasil menambahkan {placed} buah Lentera TIANG di Terrain Desa (grup 'Lentera_Tiang_Desa') agar malam hari lebih terang!");
        return true;
    }

    private static bool TryMovePlayerToForestStart(Transform[] allTransforms)
    {
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        Transform playerTr = prologue != null ? prologue.playerTransform : null;
        if (playerTr == null)
        {
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (pc != null) playerTr = pc.transform;
        }
        if (playerTr == null) return false;

        Transform campfireTr = prologue != null && prologue.campfireObject != null ? prologue.campfireObject.transform : null;
        if (campfireTr == null)
        {
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && allTransforms[i].name == "Campfire_ApiUnggun_Besar")
                {
                    campfireTr = allTransforms[i];
                    break;
                }
            }
        }

        Terrain hutanT = prologue != null && prologue.terrainHutan != null
            ? prologue.terrainHutan.GetComponent<Terrain>()
            : null;
        if (hutanT == null)
        {
            Terrain[] allTerrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTerrains.Length; i++)
            {
                if (allTerrains[i] != null && allTerrains[i].name.Contains("Hutan"))
                {
                    hutanT = allTerrains[i];
                    break;
                }
            }
        }

        Vector3 targetPos = campfireTr != null
            ? campfireTr.position + new Vector3(2.8f, 0f, -1.8f)
            : new Vector3(59.1f, 1.0f, 6.95f);

        CharacterController cc = playerTr.GetComponent<CharacterController>();
        float footOffset = cc != null ? Mathf.Max(0f, (cc.height * 0.5f) - cc.center.y) : 1.0f;
        if (hutanT != null)
        {
            targetPos.y = hutanT.SampleHeight(targetPos) + hutanT.transform.position.y + footOffset + 0.12f;
        }
        else
        {
            targetPos.y = (campfireTr != null ? campfireTr.position.y : 0f) + footOffset + 0.15f;
        }

        Undo.RecordObject(playerTr, "Move Player Back To Forest Start");
        playerTr.position = targetPos;

        if (campfireTr != null)
        {
            Vector3 lookDir = campfireTr.position - targetPos;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                playerTr.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            }
        }

        EditorUtility.SetDirty(playerTr);
        Debug.Log(LogPrefix + $"Player berhasil dikembalikan ke posisi awal Terrain Hutan ({targetPos}) menghadap api unggun!");
        return true;
    }

    private static bool TryDisableBrokenCameraReverbZone()
    {
        AudioReverbZone[] zones = Object.FindObjectsByType<AudioReverbZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int disabled = 0;
        for (int i = 0; i < zones.Length; i++)
        {
            AudioReverbZone rz = zones[i];
            if (rz == null) continue;
            if (rz.reverbPreset == AudioReverbPreset.Psychotic || rz.reverbPreset == AudioReverbPreset.Dizzy || rz.decayTime > 3.0f)
            {
                Undo.RecordObject(rz, "Disable Broken Audio Reverb Zone");
                Undo.RecordObject(rz.gameObject, "Deactivate Broken Audio Reverb Zone");
                rz.enabled = false;
                rz.gameObject.SetActive(false);
                EditorUtility.SetDirty(rz);
                EditorUtility.SetDirty(rz.gameObject);
                disabled++;
            }
        }
        if (disabled > 0)
        {
            Debug.Log(LogPrefix + $"Berhasil menonaktifkan {disabled} AudioReverbZone preset Psychotic/ekstrem yang membuat audio bergema aneh!");
        }
        return true;
    }

    private static bool TryPlaceCigaretteAndLighterOnCampfireBox(Transform[] allTransforms)
    {
        const string propFolder = "Assets/CUSTOM/Scenes/Karthulia/VillageProps/Props/Prop_Village_CigaretteAndLighter_PS1/";
        const string fbxPath = propFolder + "cigarette.fbx";

        GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbxPrefab == null)
        {
            // Jika Unity belum selesai import asset baru, tunda sampai domain reload berikutnya
            return false;
        }

        // Jangan duplikasi jika sudah ada di scene
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null && allTransforms[i].name == "Prop_Rokok_Dan_Korek")
                return true;
        }

        Transform boxTr = null;
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null && allTransforms[i].name == "Box_Senter_PosBlok2")
            {
                boxTr = allTransforms[i];
                break;
            }
        }
        if (boxTr == null) return false;

        // Pastikan material tekstur PS1 tersedia di folder yang sama (Built-in RP Standard)
        Material matCig = GetOrCreatePropMaterial(propFolder + "M_PS1_Cigarette.mat", propFolder + "cigarette.png");
        Material matLighter = GetOrCreatePropMaterial(propFolder + "M_PS1_Lighter.mat", propFolder + "lighter.png");
        Material matWood = GetOrCreatePropMaterial(propFolder + "M_PS1_Wood.mat", propFolder + "wood_01.png");

        GameObject propObj = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, boxTr.parent);
        propObj.name = "Prop_Rokok_Dan_Korek";
        Undo.RegisterCreatedObjectUndo(propObj, "Place Cigarette & Lighter on Campfire Box");

        // Terapkan material sesuai nama mesh/material & matikan shadow demi performa Mobile
        Renderer[] rends = propObj.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            Renderer r = rends[i];
            if (r == null) continue;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            Material[] mats = r.sharedMaterials;
            bool changedMat = false;
            string objName = r.gameObject.name.ToLowerInvariant();
            for (int m = 0; m < mats.Length; m++)
            {
                string matName = mats[m] != null ? mats[m].name.ToLowerInvariant() : "";
                if ((matName.Contains("lighter") || objName.Contains("lighter")) && matLighter != null)
                {
                    mats[m] = matLighter;
                    changedMat = true;
                }
                else if ((matName.Contains("wood") || objName.Contains("wood") || objName.Contains("table")) && matWood != null)
                {
                    mats[m] = matWood;
                    changedMat = true;
                }
                else if (matCig != null)
                {
                    mats[m] = matCig;
                    changedMat = true;
                }
            }
            if (changedMat) r.sharedMaterials = mats;
        }

        // Hitung permukaan atas Box_Senter_PosBlok2
        Renderer boxRend = boxTr.GetComponent<Renderer>();
        Bounds boxBounds = boxRend != null ? boxRend.bounds : new Bounds(boxTr.position, boxTr.lossyScale);
        float boxTopY = boxBounds.max.y;

        // Normalisasi ukuran agar pas & proporsional di atas box (~0.24m)
        propObj.transform.position = new Vector3(boxBounds.center.x + 0.16f, boxTopY + 0.05f, boxBounds.center.z - 0.14f);
        propObj.transform.rotation = Quaternion.Euler(0f, 32f, 0f);
        propObj.transform.localScale = Vector3.one;

        if (rends.Length > 0)
        {
            Bounds pb = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) pb.Encapsulate(rends[i].bounds);
            float maxHoriz = Mathf.Max(pb.size.x, pb.size.z);
            if (maxHoriz > 0.001f && (maxHoriz > 0.36f || maxHoriz < 0.08f))
            {
                float scaleFactor = 0.24f / maxHoriz;
                propObj.transform.localScale = Vector3.one * scaleFactor;
            }

            // Tempelkan alas objek tepat di atas permukaan atas box
            Bounds finalB = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) finalB.Encapsulate(rends[i].bounds);
            float deltaY = boxTopY - finalB.min.y;
            propObj.transform.position += Vector3.up * (deltaY + 0.003f);
        }

        EditorUtility.SetDirty(propObj);
        Debug.Log(LogPrefix + "Prop 'Prop_Rokok_Dan_Korek' (PS1 Low-Poly Cigarette & Lighter) berhasil ditempatkan di atas Box_Senter_PosBlok2 dekat api unggun!");
        return true;
    }

    private static Material GetOrCreatePropMaterial(string matAssetPath, string texAssetPath)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(matAssetPath);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texAssetPath);
        if (existing != null)
        {
            if (tex != null && existing.mainTexture == null)
            {
                existing.mainTexture = tex;
                EditorUtility.SetDirty(existing);
            }
            return existing;
        }

        Shader sh = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
        if (sh == null) return null;

        Material mat = new Material(sh);
        mat.color = Color.white;
        if (tex != null) mat.mainTexture = tex;
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.15f);
        AssetDatabase.CreateAsset(mat, matAssetPath);
        return mat;
    }

    private static bool TryPlaceArmyBackpackInTent(Transform[] allTransforms)
    {
        const string glbPath = "Assets/CUSTOM/Scenes/Karthulia/VillageProps/Props/Prop_Village_ArmyBackpack.glb";
        GameObject backpackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
        if (backpackPrefab == null)
        {
            // Tunggu sampai Unity selesai import file .glb baru
            return false;
        }

        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null && allTransforms[i].name == "Prop_Tas_Ransel_Tenda")
                return true;
        }

        // Cari objek tenda di Terrain Hutan (x < 250) atau Zona1_Basecamp_Shelter
        Transform tentTr = null;
        Transform basecampTr = null;
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;
            if (tr.name == "Zona1_Basecamp_Shelter") basecampTr = tr;
            else if (tr.position.x < 250f && tr.name.IndexOf("tenda", System.StringComparison.OrdinalIgnoreCase) >= 0
                && !tr.name.Contains("Cutscene"))
            {
                tentTr = tr;
            }
        }

        Vector3 targetPos = tentTr != null
            ? tentTr.position + tentTr.right * 0.55f + tentTr.forward * 0.35f
            : new Vector3(61.9f, 4.02f, 12.6f);

        // Grounding ke Terrain_Hutan
        Terrain hutanT = null;
        Terrain[] allTerrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTerrains.Length; i++)
        {
            if (allTerrains[i] != null && allTerrains[i].name.Contains("Hutan"))
            {
                hutanT = allTerrains[i];
                break;
            }
        }
        float floorY = hutanT != null
            ? hutanT.SampleHeight(targetPos) + hutanT.transform.position.y
            : (tentTr != null ? tentTr.position.y : 4.02f);

        Transform parentTr = basecampTr != null ? basecampTr : (tentTr != null ? tentTr.parent : null);
        GameObject backpackObj = (GameObject)PrefabUtility.InstantiatePrefab(backpackPrefab, parentTr);
        backpackObj.name = "Prop_Tas_Ransel_Tenda";
        Undo.RegisterCreatedObjectUndo(backpackObj, "Place Army Backpack In Forest Tent");

        backpackObj.transform.position = new Vector3(targetPos.x, floorY + 0.05f, targetPos.z);
        backpackObj.transform.rotation = Quaternion.Euler(0f, -125f, 0f);
        backpackObj.transform.localScale = Vector3.one;

        Renderer[] rends = backpackObj.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] == null) continue;
            rends[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rends[i].receiveShadows = false;
        }

        // Normalisasi tinggi tas ransel ke ~0.58m agar proporsional di dalam tenda & tempelkan alasnya ke tanah
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float h = b.size.y;
            if (h > 0.001f && (h > 0.85f || h < 0.30f))
            {
                float ratio = 0.58f / h;
                backpackObj.transform.localScale = Vector3.one * ratio;
            }

            Bounds finalB = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) finalB.Encapsulate(rends[i].bounds);
            float deltaY = floorY - finalB.min.y;
            backpackObj.transform.position += Vector3.up * (deltaY + 0.01f);
        }

        EditorUtility.SetDirty(backpackObj);
        Debug.Log(LogPrefix + $"Prop 'Prop_Tas_Ransel_Tenda' (Army Backpack) berhasil ditempatkan di dalam tenda Hutan ({backpackObj.transform.position})!");
        return true;
    }

    private static bool TryFixDetailBush01MaterialShader()
    {
        Shader foliageShader = Shader.Find("Custom/Karthulia Foliage Cutout");
        if (foliageShader == null) return false;

        string[] bushMats =
        {
            "Assets/CUSTOM/Material/TerrainDetails/M_Detail_Bush01.mat",
            "Assets/CUSTOM/Material/TerrainDetails/M_Detail_Bush02.mat",
            "Assets/CUSTOM/Material/TerrainDetails/M_Detail_Bush03.mat",
            "Assets/CUSTOM/Material/TerrainDetails/M_Detail_Bush04.mat",
            "Assets/CUSTOM/Material/TerrainDetails/M_Detail_Bush05.mat",
            "Assets/CUSTOM/Material/TerrainDetails/M_Detail_Semak.mat"
        };

        int updated = 0;
        for (int i = 0; i < bushMats.Length; i++)
        {
            Material bushMat = AssetDatabase.LoadAssetAtPath<Material>(bushMats[i]);
            if (bushMat == null) continue;

            Texture mainTex = bushMat.HasProperty("_MainTex") ? bushMat.GetTexture("_MainTex") : null;
            float cutoff = bushMat.HasProperty("_Cutoff") ? bushMat.GetFloat("_Cutoff") : 0.35f;

            Undo.RecordObject(bushMat, "Switch Bush Material to Karthulia Foliage Cutout");
            bushMat.shader = foliageShader;
            bushMat.color = Color.white;
            if (mainTex != null) bushMat.SetTexture("_MainTex", mainTex);
            bushMat.SetFloat("_Cutoff", cutoff);
            bushMat.enableInstancing = true;
            EditorUtility.SetDirty(bushMat);
            updated++;
        }

        if (updated > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log(LogPrefix + $"Shader {updated} material semak (M_Detail_Bush01..05 & Semak) berhasil diganti ke 'Custom/Karthulia Foliage Cutout'!");
        }
        return updated > 0;
    }

    private static bool TrySetupForestDirectionAndWarningSigns(Transform[] allTransforms)
    {
        Transform tandaPetunjukTr = null;
        Transform papanDilarangTr = null;
        Transform tentTr = null;

        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;

            if (string.Equals(tr.name.Trim(), "Tanda petunjuk", System.StringComparison.OrdinalIgnoreCase))
                tandaPetunjukTr = tr;
            else if (string.Equals(tr.name.Trim(), "Papan_Peringatan_Dilarang_Masuk", System.StringComparison.OrdinalIgnoreCase))
                papanDilarangTr = tr;
            else if (tr.position.x < 250f && tr.name.IndexOf("tenda", System.StringComparison.OrdinalIgnoreCase) >= 0 && !tr.name.Contains("Cutscene"))
                tentTr = tr;
        }

        if (tandaPetunjukTr == null && papanDilarangTr == null)
        {
            // Tunggu sampai object ditemukan di scene yang sedang terbuka
            return false;
        }

        Material matPlank = AssetDatabase.LoadAssetAtPath<Material>(MatPlankPath);
        Material matPost = AssetDatabase.LoadAssetAtPath<Material>(MatFramePath);
        Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // 1. Setup 'Tanda petunjuk':
        //    Dari arah tenda: KIRI = Jalan Keluar, KANAN = Dilarang Masuk
        if (tandaPetunjukTr != null && tandaPetunjukTr.Find("Papan_Petunjuk_Arah") == null)
        {
            Vector3 tentPos = tentTr != null ? tentTr.position : new Vector3(61.54f, 4.02f, 12.33f);
            Vector3 fromTentToSign = tandaPetunjukTr.position - tentPos;
            fromTentToSign.y = 0f;
            if (fromTentToSign.sqrMagnitude < 0.01f) fromTentToSign = Vector3.forward;

            // Tentukan tinggi tiang/objek yang sudah ada pada Tanda petunjuk
            Renderer[] existingRends = tandaPetunjukTr.GetComponentsInChildren<Renderer>(true);
            float baseTopY = tandaPetunjukTr.position.y + 1.85f;
            if (existingRends.Length > 0)
            {
                Bounds b = existingRends[0].bounds;
                for (int i = 1; i < existingRends.Length; i++) b.Encapsulate(existingRends[i].bounds);
                baseTopY = Mathf.Max(tandaPetunjukTr.position.y + 1.25f, b.max.y);
            }

            GameObject signRoot = new GameObject("Papan_Petunjuk_Arah");
            Undo.RegisterCreatedObjectUndo(signRoot, "Create Papan_Petunjuk_Arah");
            signRoot.transform.SetParent(tandaPetunjukTr, false);
            signRoot.transform.position = new Vector3(tandaPetunjukTr.position.x, baseTopY - 0.35f, tandaPetunjukTr.position.z);
            // Forward = arah dari tenda -> papan, sehingga dari pandangan Player di tenda:
            //   local -X = KIRI, local +X = KANAN, dan Canvas menghadap -Z menghadap langsung ke Player!
            signRoot.transform.rotation = Quaternion.LookRotation(fromTentToSign.normalized, Vector3.up);

            // Jika Tanda petunjuk masih kosong tanpa mesh tiang, buatkan tiang kayu
            if (existingRends.Length == 0)
            {
                CreateBox("Tiang_Petunjuk_Kayu", signRoot.transform,
                    new Vector3(0f, -0.75f, 0f), new Vector3(0.14f, 2.2f, 0.14f), matPost, withCollider: true);
            }

            // Papan Atas (KIRI dari tenda: JALAN KELUAR)
            GameObject leftBoard = CreateBox("Papan_Kiri_JalanKeluar", signRoot.transform,
                new Vector3(-0.22f, 0.24f, -0.09f), new Vector3(1.18f, 0.28f, 0.05f), matPlank, withCollider: false);
            CreateLocalizedSignCanvas(
                parent: leftBoard.transform,
                canvasName: "Canvas_Teks_JalanKeluar",
                localPos: new Vector3(0f, 0f, -0.56f),
                localRot: Quaternion.identity,
                canvasWidthMeters: 1.12f,
                canvasHeightMeters: 0.24f,
                textId: "← JALAN KELUAR",
                textEn: "← EXIT ROAD",
                textJa: "← 出口の道",
                textColor: new Color(0.98f, 0.95f, 0.84f, 1f),
                fontSize: 42,
                font: uiFont);

            // Papan Bawah (KANAN dari tenda: DILARANG MASUK)
            GameObject rightBoard = CreateBox("Papan_Kanan_DilarangMasuk", signRoot.transform,
                new Vector3(0.22f, -0.14f, -0.09f), new Vector3(1.26f, 0.28f, 0.05f), matPlank, withCollider: false);
            CreateLocalizedSignCanvas(
                parent: rightBoard.transform,
                canvasName: "Canvas_Teks_DilarangMasuk",
                localPos: new Vector3(0f, 0f, -0.56f),
                localRot: Quaternion.identity,
                canvasWidthMeters: 1.20f,
                canvasHeightMeters: 0.24f,
                textId: "DILARANG MASUK →",
                textEn: "DO NOT ENTER →",
                textJa: "立入禁止 →",
                textColor: new Color(1.0f, 0.34f, 0.28f, 1f),
                fontSize: 40,
                font: uiFont);

            EditorUtility.SetDirty(tandaPetunjukTr.gameObject);
            Debug.Log(LogPrefix + "Papan petunjuk terlokalisasi (Kiri: Jalan Keluar, Kanan: Dilarang Masuk) berhasil ditambahkan ke 'Tanda petunjuk'!");
        }

        // 2. Setup 'Papan_Peringatan_Dilarang_Masuk':
        //    Tambahkan teks 'DILARANG MASUK' (ID/EN/JA) di permukaan depan & belakang papan
        if (papanDilarangTr != null && papanDilarangTr.Find("Teks_Papan_Dilarang_Masuk") == null)
        {
            Renderer[] rends = papanDilarangTr.GetComponentsInChildren<Renderer>(true);
            float boardWidth = 1.25f;
            float boardHeight = 0.55f;
            float halfThickness = 0.06f;
            Vector3 boardCenterWorld = papanDilarangTr.position + Vector3.up * 1.45f;

            // Cari child renderer terlebar (bagian papan kayunya, bukan tiang)
            Renderer bestBoard = null;
            float bestWidth = 0f;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null) continue;
                Vector3 sz = rends[i].bounds.size;
                float horiz = Mathf.Max(sz.x, sz.z);
                if (horiz > bestWidth)
                {
                    bestWidth = horiz;
                    bestBoard = rends[i];
                }
            }

            if (bestBoard != null)
            {
                Bounds bb = bestBoard.bounds;
                boardCenterWorld = bb.center;
                boardWidth = Mathf.Clamp(Mathf.Max(bb.size.x, bb.size.z) * 0.92f, 0.7f, 2.2f);
                boardHeight = Mathf.Clamp(bb.size.y * 0.82f, 0.28f, 1.0f);
                halfThickness = Mathf.Clamp(Mathf.Min(bb.size.x, bb.size.z) * 0.5f, 0.03f, 0.15f);
            }

            GameObject textHolder = new GameObject("Teks_Papan_Dilarang_Masuk");
            Undo.RegisterCreatedObjectUndo(textHolder, "Create Teks_Papan_Dilarang_Masuk");
            textHolder.transform.SetParent(papanDilarangTr, false);
            textHolder.transform.position = boardCenterWorld;
            textHolder.transform.rotation = papanDilarangTr.rotation;

            // Depan papan (-Z)
            CreateLocalizedSignCanvas(
                parent: textHolder.transform,
                canvasName: "Canvas_DilarangMasuk_Depan",
                localPos: new Vector3(0f, 0f, -(halfThickness + 0.025f)),
                localRot: Quaternion.identity,
                canvasWidthMeters: boardWidth,
                canvasHeightMeters: boardHeight,
                textId: "DILARANG MASUK",
                textEn: "DO NOT ENTER",
                textJa: "立入禁止",
                textColor: new Color(1.0f, 0.28f, 0.24f, 1f),
                fontSize: 52,
                font: uiFont);

            // Belakang papan (+Z) agar tetap terbaca dari sisi sebaliknya
            CreateLocalizedSignCanvas(
                parent: textHolder.transform,
                canvasName: "Canvas_DilarangMasuk_Belakang",
                localPos: new Vector3(0f, 0f, halfThickness + 0.025f),
                localRot: Quaternion.Euler(0f, 180f, 0f),
                canvasWidthMeters: boardWidth,
                canvasHeightMeters: boardHeight,
                textId: "DILARANG MASUK",
                textEn: "DO NOT ENTER",
                textJa: "立入禁止",
                textColor: new Color(1.0f, 0.28f, 0.24f, 1f),
                fontSize: 52,
                font: uiFont);

            EditorUtility.SetDirty(papanDilarangTr.gameObject);
            Debug.Log(LogPrefix + "Teks terlokalisasi 'DILARANG MASUK' (ID/EN/JA) berhasil ditambahkan ke 'Papan_Peringatan_Dilarang_Masuk'!");
        }

        return true;
    }

    private static void CreateLocalizedSignCanvas(
        Transform parent,
        string canvasName,
        Vector3 localPos,
        Quaternion localRot,
        float canvasWidthMeters,
        float canvasHeightMeters,
        string textId,
        string textEn,
        string textJa,
        Color textColor,
        int fontSize,
        Font font)
    {
        GameObject canvasObj = new GameObject(canvasName);
        canvasObj.transform.SetParent(parent, false);
        canvasObj.transform.localPosition = localPos;
        canvasObj.transform.localRotation = localRot;

        // Kompensasi non-uniform scale dari parent (misal CreateBox Cube) agar teks tidak melar/gepeng
        Vector3 pScale = parent.lossyScale;
        float invX = Mathf.Abs(pScale.x) > 0.0001f ? 1f / pScale.x : 1f;
        float invY = Mathf.Abs(pScale.y) > 0.0001f ? 1f / pScale.y : 1f;
        float invZ = Mathf.Abs(pScale.z) > 0.0001f ? 1f / pScale.z : 1f;

        const float pixelsPerMeter = 400f;
        canvasObj.transform.localScale = new Vector3(invX / pixelsPerMeter, invY / pixelsPerMeter, invZ / pixelsPerMeter);

        Canvas c = canvasObj.AddComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;

        RectTransform cRt = canvasObj.GetComponent<RectTransform>();
        cRt.sizeDelta = new Vector2(canvasWidthMeters * pixelsPerMeter, canvasHeightMeters * pixelsPerMeter);

        GameObject textObj = new GameObject("Text_Sign");
        textObj.transform.SetParent(canvasObj.transform, false);
        RectTransform tRt = textObj.AddComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = new Vector2(10f, 4f);
        tRt.offsetMax = new Vector2(-10f, -4f);

        UnityEngine.UI.Text txt = textObj.AddComponent<UnityEngine.UI.Text>();
        txt.text = textId;
        txt.font = font;
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = textColor;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 18;
        txt.resizeTextMaxSize = fontSize;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;

        UnityEngine.UI.Outline outline = textObj.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.92f);
        outline.effectDistance = new Vector2(2.5f, -2.5f);

        LocalizedWorldSignText loc = textObj.AddComponent<LocalizedWorldSignText>();
        loc.textIndonesian = textId;
        loc.textEnglish = textEn;
        loc.textJapanese = textJa;
        loc.RefreshText();
    }

    private static bool TryFixCutterKemahMesh(Transform[] allTransforms)
    {
        GameObject cutterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HorrorEyes/HE Project/Prefabs/Items/Cutter.prefab");
        if (cutterPrefab == null) return false;

        MeshFilter srcMf = cutterPrefab.GetComponentInChildren<MeshFilter>(true);
        MeshRenderer srcMr = cutterPrefab.GetComponentInChildren<MeshRenderer>(true);
        if (srcMf == null || srcMf.sharedMesh == null) return false;

        Transform cutterTr = null;
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null && allTransforms[i].name == "Item_Cutter_Kemah")
            {
                cutterTr = allTransforms[i];
                break;
            }
        }
        if (cutterTr == null) return false;

        MeshFilter dstMf = cutterTr.GetComponent<MeshFilter>();
        if (dstMf == null) dstMf = cutterTr.gameObject.AddComponent<MeshFilter>();
        Undo.RecordObject(dstMf, "Fix Item_Cutter_Kemah Mesh");
        dstMf.sharedMesh = srcMf.sharedMesh;
        EditorUtility.SetDirty(dstMf);

        MeshRenderer dstMr = cutterTr.GetComponent<MeshRenderer>();
        if (dstMr == null) dstMr = cutterTr.gameObject.AddComponent<MeshRenderer>();
        if (srcMr != null && srcMr.sharedMaterials != null && srcMr.sharedMaterials.Length > 0)
        {
            Undo.RecordObject(dstMr, "Fix Item_Cutter_Kemah Material");
            dstMr.sharedMaterials = srcMr.sharedMaterials;
            dstMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dstMr.receiveShadows = false;
            EditorUtility.SetDirty(dstMr);
        }

        Debug.Log(LogPrefix + "Missing mesh & material pada 'Item_Cutter_Kemah' berhasil diperbaiki menggunakan 'Cutter.prefab'!");
        return true;
    }

    private static bool TryRebuildJalurWaypointHutan3Colliders()
    {
        TrailWaypointPath[] paths = Object.FindObjectsByType<TrailWaypointPath>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int rebuilt = 0;
        for (int i = 0; i < paths.Length; i++)
        {
            TrailWaypointPath p = paths[i];
            if (p == null) continue;
            if (p.name.IndexOf("Jalur_Waypoint_Hutan 3", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Undo.RecordObject(p, "Seal Jalur_Waypoint_Hutan 3 Colliders");
                if (p.colliderThickness < 0.85f) p.colliderThickness = 0.85f;
                if (p.wallColliderHeight < 4.0f) p.wallColliderHeight = 4.0f;
                p.GenerateBoundaries();
                EditorUtility.SetDirty(p);
                rebuilt++;
            }
        }

        if (rebuilt > 0)
        {
            Debug.Log(LogPrefix + $"Berhasil merapatkan seluruh collider pada {rebuilt} objek 'Jalur_Waypoint_Hutan 3*' (overlap +0.75m, tebal >=0.85m, tinggi penuh anti jatuh)!");
            return true;
        }
        return false;
    }

    private static bool TrySyncEditorDrivenStoryObjects(Transform[] allTransforms)
    {
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue == null)
            return false;

        // 1. Buat 5 StoryCollectibleItem sebagai objek nyata di Scene View (agar posisi, model 3D, dan pickupMonologue bisa diedit di Unity Editor)
        Transform itemsParent = prologue.transform.Find("Desa_Part3_StoryItems");
        if (itemsParent == null)
        {
            GameObject parentObj = new GameObject("Desa_Part3_StoryItems");
            Undo.RegisterCreatedObjectUndo(parentObj, "Create Desa_Part3_StoryItems");
            parentObj.transform.SetParent(prologue.transform, false);
            itemsParent = parentObj.transform;
        }

        Vector3 villageCenter = new Vector3(400f, 6.3f, 85f);
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null && allTransforms[i].name == "Rumah_Warga_Desa")
            {
                villageCenter = allTransforms[i].position;
                break;
            }
        }
        Terrain desaT = FindDesaTerrain();

        EnsureSceneCollectibleItem(allTransforms, itemsParent, desaT,
            "Item_CincinKawin", "cincin_kawin", "Cincin Kawin",
            "Ini Cincin Kawin milik Ibu Siti! Semoga beliau bisa tenang sekarang.",
            villageCenter + new Vector3(11.5f, 0f, -15.5f),
            PrimitiveType.Cylinder, new Vector3(0.22f, 0.06f, 0.22f), new Color(1.0f, 0.84f, 0.25f), new Color(1.0f, 0.88f, 0.35f), false);

        EnsureSceneCollectibleItem(allTransforms, itemsParent, desaT,
            "Item_Obat", "obat", "Obat",
            "Ini Obat yang dicari Pak Darma! Satu urusan warga lagi sudah selesai.",
            villageCenter + new Vector3(-22.0f, 0f, 2.0f),
            PrimitiveType.Cube, new Vector3(0.28f, 0.32f, 0.20f), new Color(0.92f, 0.96f, 0.95f), new Color(0.45f, 1.0f, 0.72f), false);

        EnsureSceneCollectibleItem(allTransforms, itemsParent, desaT,
            "Item_Sepeda", "sepeda", "Sepeda",
            "Ini Sepeda milik Budi! Akhirnya ketemu juga.",
            villageCenter + new Vector3(18.0f, 0f, 12.0f),
            PrimitiveType.Cube, new Vector3(0.95f, 0.65f, 0.28f), new Color(0.25f, 0.55f, 0.85f), new Color(0.45f, 0.78f, 1.0f), false);

        EnsureSceneCollectibleItem(allTransforms, itemsParent, desaT,
            "Item_SuratWasiat", "surat_wasiat", "Surat Wasiat",
            "Ini Surat Wasiat milik Mbah Karto! Semoga beliau tenang sekarang.",
            villageCenter + new Vector3(-14.0f, 0f, 19.0f),
            PrimitiveType.Cube, new Vector3(0.36f, 0.04f, 0.48f), new Color(0.96f, 0.91f, 0.76f), new Color(1.0f, 0.86f, 0.52f), false);

        EnsureSceneCollectibleItem(allTransforms, itemsParent, desaT,
            "Item_BonekaIbuRatih", "boneka_ibu_ratih", "Boneka dari Ibu Ratih",
            "Ini Boneka dari Ibu Ratih! Aku harus segera menemui Ratih dan menyadarkannya!",
            villageCenter + new Vector3(2.5f, 0f, 22.0f),
            PrimitiveType.Capsule, new Vector3(0.28f, 0.36f, 0.28f), new Color(0.88f, 0.65f, 0.78f), new Color(0.65f, 0.85f, 1.0f), true);

        // 2. Sinkronkan dialog default + Event Dialogue Sets (GlobalStoryFlags) langsung pada 4 NPC Warga & Pak Kepala Desa
        SyncQuestNpcEventDialogue(allTransforms, "NPC_Warga_IbuSiti", "ItemCollected_cincin_kawin", prologue.ibuSitiDialogue, prologue);
        SyncQuestNpcEventDialogue(allTransforms, "NPC_Warga_PakDarma", "ItemCollected_obat", prologue.pakDarmaDialogue, prologue);
        SyncQuestNpcEventDialogue(allTransforms, "NPC_Warga_Budi", "ItemCollected_sepeda", prologue.budiDialogue, prologue);
        SyncQuestNpcEventDialogue(allTransforms, "NPC_Warga_MbahKarto", "ItemCollected_surat_wasiat", prologue.mbahKartoDialogue, prologue);

        // Tambahkan juga Event Dialogue Set "Setelah Bicara Pertama" pada NPC_Pak_Kepala_Desa
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null || tr.name != "NPC_Pak_Kepala_Desa") continue;
            NPCWandererDialogue npc = tr.GetComponent<NPCWandererDialogue>();
            if (npc != null && (npc.eventDialogueSets == null || npc.eventDialogueSets.Count == 0)
                && prologue.villageHeadAfterTalkDialogues != null && prologue.villageHeadAfterTalkDialogues.Count > 0)
            {
                Undo.RecordObject(npc, "Add Village Head Event Dialogue Set");
                npc.eventDialogueSets = new System.Collections.Generic.List<NPCWandererDialogue.ConditionalDialogueSet>
                {
                    new NPCWandererDialogue.ConditionalDialogueSet
                    {
                        setName = "Setelah Bicara Pertama (Suruh Istirahat)",
                        priority = 10,
                        requiredFlag = GlobalStoryFlags.HasTalkedToVillageHead,
                        playOnce = false,
                        dialogues = new System.Collections.Generic.List<NPCWandererDialogue.DialogueLine>(prologue.villageHeadAfterTalkDialogues)
                    }
                };
                EditorUtility.SetDirty(npc);
            }
            break;
        }

        Debug.Log(LogPrefix + "5 StoryCollectibleItem ditempatkan di Scene View (Desa_Part3_StoryItems) & Event Dialogue Sets 4 NPC Warga + Kepala Desa disinkronkan!");
        return true;
    }

    private static void EnsureSceneCollectibleItem(
        Transform[] allTransforms,
        Transform parent,
        Terrain desaT,
        string objName,
        string itemId,
        string displayName,
        string pickupMonologue,
        Vector3 worldPos,
        PrimitiveType shape,
        Vector3 scale,
        Color matColor,
        Color beaconColor,
        bool isFinalLocked)
    {
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null && allTransforms[i].name == objName)
                return; // Sudah ada di scene, jangan timpa posisi/model user
        }

        if (desaT != null)
            worldPos.y = desaT.SampleHeight(worldPos) + desaT.transform.position.y + scale.y * 0.5f + 0.15f;

        GameObject go = GameObject.CreatePrimitive(shape);
        Undo.RegisterCreatedObjectUndo(go, "Create " + objName);
        go.name = objName;
        go.transform.SetParent(parent, true);
        go.transform.position = worldPos;
        go.transform.localScale = scale;

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Shader sh = Shader.Find("Standard");
            Material mat = new Material(sh != null ? sh : Shader.Find("Diffuse"));
            mat.color = matColor;
            mr.sharedMaterial = mat;
        }

        Collider col = go.GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        StoryCollectibleItem item = go.AddComponent<StoryCollectibleItem>();
        item.itemId = itemId;
        item.displayName = displayName;
        item.pickupMonologue = pickupMonologue;
        item.isFinalLockedObject = isFinalLocked;
        item.isUsableObject = isFinalLocked;
        item.enableSoftBeaconLight = true;
        item.beaconColor = beaconColor;
        item.autoPickupOnProximity = true;
        item.interactDistance = 2.5f;

        // Nonaktifkan default di Edit Mode (akan otomatis diaktifkan saat Bagian 3 dimulai di Play Mode)
        go.SetActive(false);
        EditorUtility.SetDirty(go);
    }

    private static void SyncQuestNpcEventDialogue(
        Transform[] allTransforms,
        string npcObjName,
        string itemCollectedFlag,
        KarhutlaStoryPrologue.VillageQuestNpcDialogueConfig cfg,
        KarhutlaStoryPrologue prologue)
    {
        if (cfg == null) return;
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null || tr.name != npcObjName) continue;
            NPCWandererDialogue npc = tr.GetComponent<NPCWandererDialogue>();
            if (npc == null) break;

            Undo.RecordObject(npc, "Sync Quest NPC Inspector Dialogues");

            if (npc.dialogues == null || npc.dialogues.Count == 0)
            {
                npc.dialogues = new System.Collections.Generic.List<NPCWandererDialogue.DialogueLine>
                {
                    new NPCWandererDialogue.DialogueLine
                    {
                        speakerName = cfg.speakerName,
                        speechText = cfg.speechText,
                        hasChoices = true,
                        choiceAText = cfg.choiceAText,
                        choiceAReply = cfg.choiceAReply,
                        choiceBText = cfg.choiceBText,
                        choiceBReply = cfg.choiceBReply
                    }
                };
            }

            if (npc.eventDialogueSets == null || npc.eventDialogueSets.Count == 0)
            {
                npc.eventDialogueSets = new System.Collections.Generic.List<NPCWandererDialogue.ConditionalDialogueSet>
                {
                    new NPCWandererDialogue.ConditionalDialogueSet
                    {
                        setName = "Setelah Barang Ditemukan",
                        priority = 10,
                        requiredFlag = itemCollectedFlag,
                        playOnce = false,
                        dialogues = new System.Collections.Generic.List<NPCWandererDialogue.DialogueLine>
                        {
                            new NPCWandererDialogue.DialogueLine
                            {
                                speakerName = cfg.speakerName,
                                speechText = cfg.gratefulSpeechText,
                                hasChoices = true,
                                choiceAText = prologue.npcGratefulChoiceAText,
                                choiceAReply = prologue.npcGratefulChoiceAReply,
                                choiceBText = prologue.npcGratefulChoiceBText,
                                choiceBReply = prologue.npcGratefulChoiceBReply
                            }
                        }
                    }
                };
            }

            EditorUtility.SetDirty(npc);
            break;
        }
    }

    private static bool TryMovePlayerNearPetaniGubuk(Transform[] allTransforms)
    {
        Transform playerTr = null;
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue != null && prologue.playerTransform != null)
            playerTr = prologue.playerTransform;
        if (playerTr == null)
        {
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (pc != null) playerTr = pc.transform;
        }
        if (playerTr == null)
        {
            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null) playerTr = tagged.transform;
        }
        if (playerTr == null)
            return false;

        Vector3 lookTarget = new Vector3(464.35f, 6.56f, 109.46f);
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;
            if (tr.name == "NPC_Interactive_Character_petani" || tr.name.StartsWith("Gubuk_Sawah_Petani"))
            {
                lookTarget = tr.position;
                if (tr.name == "NPC_Interactive_Character_petani")
                    break;
            }
        }

        Vector3 targetPos = new Vector3(464.35f, 7.2489014f, 104.84f);

        Terrain desaTerrain = FindDesaTerrain();
        if (desaTerrain != null)
        {
            float groundY = desaTerrain.SampleHeight(targetPos) + desaTerrain.transform.position.y;
            CharacterController cc = playerTr.GetComponent<CharacterController>();
            float footOffset = cc != null ? Mathf.Max(0f, (cc.height * 0.5f) - cc.center.y) : 1.0f;
            targetPos.y = groundY + footOffset + 0.15f;
        }

        Undo.RecordObject(playerTr, "Move Player Near Petani Gubuk");
        playerTr.position = targetPos;

        Vector3 lookDir = lookTarget - targetPos;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f)
            playerTr.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);

        EditorUtility.SetDirty(playerTr);
        Debug.Log(LogPrefix + $"Player berhasil dipindahkan ke dekat petani & gubuk di {targetPos} & scene disimpan!");
        return true;
    }

    private static bool TryLoadAssets(out DoorAssets assets)
    {
        assets = new DoorAssets
        {
            openA = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "Door_OpenA.anim"),
            openB = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "Door_OpenB.anim"),
            closeA = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "Door_CloseA.anim"),
            closeB = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "Door_CloseB.anim"),
            openSound = AssetDatabase.LoadAssetAtPath<AudioClip>(OpenSoundPath),
            closeSound = AssetDatabase.LoadAssetAtPath<AudioClip>(CloseSoundPath),
            unlockSound = AssetDatabase.LoadAssetAtPath<AudioClip>(UnlockSoundPath),
            matWall = AssetDatabase.LoadAssetAtPath<Material>(MatWallPath),
            matRoof = AssetDatabase.LoadAssetAtPath<Material>(MatRoofPath),
            matPlank = AssetDatabase.LoadAssetAtPath<Material>(MatPlankPath),
            matFrame = AssetDatabase.LoadAssetAtPath<Material>(MatFramePath),
            matIron = AssetDatabase.LoadAssetAtPath<Material>(MatIronPath),
            matBlood = AssetDatabase.LoadAssetAtPath<Material>(MatBloodPath)
        };

        if (assets.openA == null || assets.openB == null || assets.closeA == null || assets.closeB == null)
        {
            Debug.LogError(LogPrefix + "Gagal memuat AnimationClip Door_OpenA/B atau Door_CloseA/B.");
            return false;
        }

        if (assets.matPlank == null) assets.matPlank = assets.matWall;
        if (assets.matFrame == null) assets.matFrame = assets.matPlank;
        if (assets.matRoof == null) assets.matRoof = assets.matWall;
        if (assets.matIron == null) assets.matIron = assets.matFrame;
        if (assets.matBlood == null) assets.matBlood = assets.matFrame;
        return true;
    }

    // =========================================================================
    //  RUMAH KEPALA DESA 4X LIPAT (30.0m x 14.5m = 435 m2)
    // =========================================================================
    private static void RebuildKepalaDesaHouse4x(Transform houseTr, DoorAssets assets)
    {
        Undo.RegisterFullObjectHierarchyUndo(houseTr.gameObject, "Rebuild Rumah_Warga_Kepala_Desa 4x");

        // Hapus semua child lama dari rumah 1-ruangan
        for (int i = houseTr.childCount - 1; i >= 0; i--)
        {
            Undo.DestroyObjectImmediate(houseTr.GetChild(i).gameObject);
        }

        // Gunakan skala 1:1 (meter asli) agar Cupboard, Key, dan pintu proporsional alami
        houseTr.localScale = Vector3.one;

        // Jika masih di posisi lama (386.6, *, 85.0), geser sedikit ke Barat (378.0, y, 86.5)
        // agar tidak menabrak Rumah_Warga_Desa (x=400), jembatan Barat (x=355), maupun Sungai (z=94.3)
        Vector3 pos = houseTr.position;
        if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(386.6f, 85.0f)) < 3.5f)
        {
            pos.x = 378.0f;
            pos.z = 86.5f;
            Terrain desaTerrain = FindDesaTerrain();
            if (desaTerrain != null)
            {
                pos.y = desaTerrain.SampleHeight(pos) + desaTerrain.transform.position.y;
            }
            houseTr.position = pos;
        }

        // Dimensi rumah kepala desa (lokal, skala 1:1):
        //   Lebar (X): 30.0m (-15.0 .. +15.0)
        //   Panjang (Z): 14.5m (-7.25 .. +7.25) -> luas 435 m2 (~4x rumah biasa 110.25 m2)
        //   Lantai top: y = 0.60, Plafon: y = 4.80 (tinggi ruangan 4.20m)
        //
        // Denah TIDAK sejajar (masuk pintu depan langsung Ruang Tamu Besar):
        //   - Pintu Utama Depan di x = -5.0, z = -7.25 -> langsung masuk Ruang Tamu Besar (x: -15..+5, z: -7.25..+0.5)
        //   - 2 Kamar sejajar tanpa kunci di belakang kiri-tengah:
        //       * Kamar 1: x: -15.0..-7.5, z: +0.5..+7.25 (pintu di x = -11.25, z = +0.5)
        //       * Kamar 2: x:  -7.5.. 0.0, z: +0.5..+7.25 (pintu di x =  -3.75, z = +0.5)
        //   - Lorong kanan menuju ujung kanan (x: 0.0..+5.0, z: +0.5..+7.25)
        //   - Kamar Misterius Besar (TERKUNCI, keyID = 8) di sebelah kanan dari pintu masuk & di ujung:
        //       * x: +5.0..+15.0, z: -7.25..+7.25 (10m x 14.5m = 145 m2!)
        //       * Pintu di dinding samping x = +5.0, z = +3.80 (yaw = 90 deg, di ujung lorong kanan)
        const float halfW = 15.0f;
        const float halfD = 7.25f;
        const float floorTopY = 0.60f;
        const float wallH = 4.20f;
        const float wallMidY = floorTopY + wallH * 0.5f; // 2.70
        const float wallT = 0.22f;
        const float divZ = 0.50f;
        const float mainDoorX = -5.0f;
        const float mysteryWallX = 5.0f;
        const float mysteryDoorZ = 3.80f;

        // Marker idempoten v2
        GameObject structureRoot = new GameObject(KepalaDesaMarkerName);
        structureRoot.transform.SetParent(houseTr, false);

        // ---------------------------------------------------------------------
        // 1. FONDASI, LANTAI PANGGUNG & TANGGA DEPAN (di depan Pintu Utama x = -5.0)
        // ---------------------------------------------------------------------
        GameObject fondasiGroup = new GameObject("Fondasi_Dan_Lantai");
        fondasiGroup.transform.SetParent(structureRoot.transform, false);

        CreateBox("Lantai_Kayu_Panggung", fondasiGroup.transform,
            new Vector3(0f, 0.30f, 0f), new Vector3(30.4f, 0.60f, 14.9f), assets.matWall, withCollider: true);

        float[] pillarXs = { -14.5f, -7.25f, 0f, 7.25f, 14.5f };
        float[] pillarZs = { -6.8f, 0f, 6.8f };
        int pIdx = 1;
        for (int ix = 0; ix < pillarXs.Length; ix++)
        {
            for (int iz = 0; iz < pillarZs.Length; iz++)
            {
                CreateBox($"Tiang_Kolong_{pIdx++}", fondasiGroup.transform,
                    new Vector3(pillarXs[ix], -0.45f, pillarZs[iz]), new Vector3(0.42f, 1.50f, 0.42f), assets.matFrame, withCollider: true);
            }
        }

        // Teras & Tangga Depan sejajar dengan Pintu Utama (x = -5.0)
        CreateBox("Teras_Depan", fondasiGroup.transform,
            new Vector3(mainDoorX, 0.30f, -8.05f), new Vector3(4.6f, 0.60f, 1.6f), assets.matFrame, withCollider: true);
        CreateBox("Tangga_Trap_1", fondasiGroup.transform,
            new Vector3(mainDoorX, 0.10f, -9.45f), new Vector3(3.6f, 0.20f, 0.65f), assets.matPlank, withCollider: true);
        CreateBox("Tangga_Trap_2", fondasiGroup.transform,
            new Vector3(mainDoorX, 0.25f, -9.05f), new Vector3(3.6f, 0.30f, 0.65f), assets.matPlank, withCollider: true);
        CreateBox("Tangga_Trap_3", fondasiGroup.transform,
            new Vector3(mainDoorX, 0.42f, -8.65f), new Vector3(3.6f, 0.36f, 0.65f), assets.matPlank, withCollider: true);

        // ---------------------------------------------------------------------
        // 2. DINDING LUAR (dengan bukaan pintu utama & jendela)
        // ---------------------------------------------------------------------
        GameObject outerWalls = new GameObject("Dinding_Luar");
        outerWalls.transform.SetParent(structureRoot.transform, false);

        // Dinding Belakang (Utara, z = +7.25)
        CreateBox("Dinding_Belakang", outerWalls.transform,
            new Vector3(0f, wallMidY, halfD), new Vector3(30.2f, wallH, wallT), assets.matWall, withCollider: true);

        // Dinding Kiri (Barat, x = -15.0): jendela Kamar 1 & Ruang Tamu
        BuildWallAlongZWithWindow("Dinding_Kiri_Kamar1", outerWalls.transform, -halfW, divZ, halfD, 3.85f, 2.0f, floorTopY, wallH, wallT, assets.matWall, assets.matFrame);
        BuildWallAlongZWithWindow("Dinding_Kiri_RuangTamu", outerWalls.transform, -halfW, -halfD, divZ, -3.4f, 2.2f, floorTopY, wallH, wallT, assets.matWall, assets.matFrame);

        // Dinding Kanan (Timur, x = +15.0): dinding solid penuh untuk Kamar Misterius Besar (gelap & tertutup)
        CreateBox("Dinding_Kanan_Misterius", outerWalls.transform,
            new Vector3(halfW, wallMidY, 0f), new Vector3(wallT, wallH, halfD * 2f + 0.2f), assets.matWall, withCollider: true);

        // Dinding Depan (Selatan, z = -7.25):
        //   - Pintu Utama di x = -5.0 (lebar 2.30m, tinggi 2.85m)
        //   - Jendela Ruang Tamu di x = -11.0 dan x = +0.8 (sisi kanan x = +5..+15 solid untuk Kamar Misterius)
        BuildWallAlongXWithDoorAndWindows("Dinding_Depan", outerWalls.transform, -halfD,
            -halfW, halfW,
            doorCenterX: mainDoorX, doorWidth: 2.30f, doorHeight: 2.85f,
            windowXs: new[] { -11.0f, 0.8f }, windowWidth: 2.2f,
            floorTopY: floorTopY, wallH: wallH, wallT: wallT,
            matWall: assets.matWall, matFrame: assets.matFrame);

        // ---------------------------------------------------------------------
        // 3. DINDING SEKAT DALAM (TIDAK SEJAJAR)
        // ---------------------------------------------------------------------
        GameObject innerWalls = new GameObject("Dinding_Sekat");
        innerWalls.transform.SetParent(structureRoot.transform, false);

        // 3a. Sekat melintang untuk 2 kamar sejajar (z = +0.50, x = -15.0 .. 0.0):
        //     * Kamar 1 (-15.0..-7.5), pintu di x = -11.25
        //     * Kamar 2 (-7.5..0.0),   pintu di x =  -3.75
        BuildWallAlongXWithDoor("Sekat_Kamar_1", innerWalls.transform, divZ, -15.0f, -7.5f, -11.25f, 1.90f, 2.60f, floorTopY, wallH, 0.20f, assets.matWall);
        BuildWallAlongXWithDoor("Sekat_Kamar_2", innerWalls.transform, divZ, -7.5f, 0.0f, -3.75f, 1.90f, 2.60f, floorTopY, wallH, 0.20f, assets.matWall);

        // 3b. Sekat vertikal pemisah Kamar 1 & Kamar 2 (x = -7.5) dan sisi kanan Kamar 2 (x = 0.0, membentuk lorong kanan)
        float backRoomDepth = halfD - divZ; // 6.75m
        float backRoomCenterZ = (divZ + halfD) * 0.5f; // 3.875m
        CreateBox("Sekat_Pemisah_Kamar1_Kamar2", innerWalls.transform,
            new Vector3(-7.5f, wallMidY, backRoomCenterZ), new Vector3(0.20f, wallH, backRoomDepth), assets.matWall, withCollider: true);
        CreateBox("Sekat_Kanan_Kamar2_Lorong", innerWalls.transform,
            new Vector3(0.0f, wallMidY, backRoomCenterZ), new Vector3(0.20f, wallH, backRoomDepth), assets.matWall, withCollider: true);

        // 3c. Sekat vertikal Kamar Misterius Besar di x = +5.0 (z = -7.25 .. +7.25)
        //     dengan bukaan pintu di ujung lorong kanan (z = +3.80, lebar 2.10m, tinggi 2.75m)
        BuildWallAlongZWithDoor("Sekat_Kamar_Misterius", innerWalls.transform, mysteryWallX,
            -halfD, halfD, mysteryDoorZ, 2.10f, 2.75f, floorTopY, wallH, 0.22f, assets.matWall);

        // ---------------------------------------------------------------------
        // 4. PLAFON & ATAP PELANA BESAR
        // ---------------------------------------------------------------------
        GameObject roofGroup = new GameObject("Atap_Dan_Plafon");
        roofGroup.transform.SetParent(structureRoot.transform, false);

        CreateBox("Plafon_Kayu", roofGroup.transform,
            new Vector3(0f, floorTopY + wallH, 0f), new Vector3(30.4f, 0.16f, 14.9f), assets.matPlank, withCollider: true);

        GameObject atapDepan = CreateBox("Atap_Pelana_Depan", roofGroup.transform,
            new Vector3(0f, 6.35f, -4.1f), new Vector3(32.2f, 0.18f, 9.2f), assets.matRoof, withCollider: false);
        atapDepan.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);

        GameObject atapBelakang = CreateBox("Atap_Pelana_Belakang", roofGroup.transform,
            new Vector3(0f, 6.35f, 4.1f), new Vector3(32.2f, 0.18f, 9.2f), assets.matRoof, withCollider: false);
        atapBelakang.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);

        CreateBox("Bubungan_Atap", roofGroup.transform,
            new Vector3(0f, 7.98f, 0f), new Vector3(32.4f, 0.28f, 0.45f), assets.matFrame, withCollider: false);
        CreateBox("Atap_Gable_Kiri", roofGroup.transform,
            new Vector3(-halfW, 5.75f, 0f), new Vector3(0.22f, 1.90f, 11.5f), assets.matWall, withCollider: false);
        CreateBox("Atap_Gable_Kanan", roofGroup.transform,
            new Vector3(halfW, 5.75f, 0f), new Vector3(0.22f, 1.90f, 11.5f), assets.matWall, withCollider: false);

        // ---------------------------------------------------------------------
        // 5. SEMUA PINTU (4 PINTU OTOMATIS KUSTOM)
        // ---------------------------------------------------------------------
        GameObject doorsGroup = new GameObject("Pintu_Semua_Ruangan");
        doorsGroup.transform.SetParent(structureRoot.transform, false);

        // 5a. Pintu Utama Depan (x = -5.0, z = -7.25, tidak terkunci)
        BuildCustomAutomaticDoor(
            parent: doorsGroup.transform,
            groupName: "Pintu_Utama_Depan",
            doorCenterPos: new Vector3(mainDoorX, floorTopY, -halfD),
            yawDegrees: 0f,
            openingWidth: 2.30f,
            openingHeight: 2.85f,
            wallThickness: wallT,
            isLocked: false,
            keyId: -1,
            isMysteriousStyle: false,
            assets: assets);

        // 5b. Pintu Kamar 1 (sejajar kiri, tidak terkunci)
        BuildCustomAutomaticDoor(
            parent: doorsGroup.transform,
            groupName: "Pintu_Kamar_1",
            doorCenterPos: new Vector3(-11.25f, floorTopY, divZ),
            yawDegrees: 0f,
            openingWidth: 1.90f,
            openingHeight: 2.60f,
            wallThickness: 0.20f,
            isLocked: false,
            keyId: -1,
            isMysteriousStyle: false,
            assets: assets);

        // 5c. Pintu Kamar 2 (sejajar tengah, tidak terkunci)
        BuildCustomAutomaticDoor(
            parent: doorsGroup.transform,
            groupName: "Pintu_Kamar_2",
            doorCenterPos: new Vector3(-3.75f, floorTopY, divZ),
            yawDegrees: 0f,
            openingWidth: 1.90f,
            openingHeight: 2.60f,
            wallThickness: 0.20f,
            isLocked: false,
            keyId: -1,
            isMysteriousStyle: false,
            assets: assets);

        // 5d. Pintu Kamar Misterius Besar (di sebelah kanan dari pintu masuk & di ujung lorong, TERKUNCI keyID = 8!)
        //     yaw = 90 deg -> local -Z menghadap lorong (-X), local +Z menghadap dalam Kamar Misterius (+X)
        BuildCustomAutomaticDoor(
            parent: doorsGroup.transform,
            groupName: "Pintu_Kamar_Misterius",
            doorCenterPos: new Vector3(mysteryWallX, floorTopY, mysteryDoorZ),
            yawDegrees: 90f,
            openingWidth: 2.10f,
            openingHeight: 2.75f,
            wallThickness: 0.22f,
            isLocked: true,
            keyId: MysteriousRoomKeyId,
            isMysteriousStyle: true,
            assets: assets);

        // ---------------------------------------------------------------------
        // 6. INTERIOR RUANG TAMU BESAR + CUPBOARD + KUNCI DI ATAS CUPBOARD
        // ---------------------------------------------------------------------
        BuildLivingRoomInterior(structureRoot.transform, floorTopY, mysteryWallX, assets);

        // ---------------------------------------------------------------------
        // 7. INTERIOR 2 KAMAR SEJAJAR (TIDAK TERKUNCI)
        // ---------------------------------------------------------------------
        BuildBedroomInterior("Interior_Kamar_1", structureRoot.transform, -11.25f, floorTopY, 3.85f, -1f, assets);
        BuildBedroomInterior("Interior_Kamar_2", structureRoot.transform, -3.75f, floorTopY, 3.85f, 1f, assets);

        // ---------------------------------------------------------------------
        // 8. INTERIOR KAMAR MISTERIUS BESAR (DI UJUNG KANAN, TERKUNCI)
        // ---------------------------------------------------------------------
        BuildMysteriousRoomInterior(structureRoot.transform, floorTopY, 10.0f, 0.0f, assets);

        EditorUtility.SetDirty(houseTr.gameObject);
    }

    private static void BuildLivingRoomInterior(Transform parent, float floorTopY, float mysteryWallX, DoorAssets assets)
    {
        GameObject living = new GameObject("Interior_Ruang_Tamu_Besar");
        living.transform.SetParent(parent, false);

        // Set Meja Tamu Panjang & Bangku Kayu di sisi kiri Ruang Tamu (x = -10.5, z = -3.4)
        CreateBox("Meja_Tamu_Utama", living.transform,
            new Vector3(-10.5f, floorTopY + 0.42f, -3.4f), new Vector3(3.4f, 0.84f, 1.5f), assets.matPlank, withCollider: true);
        CreateBox("Bangku_Tamu_Depan", living.transform,
            new Vector3(-10.5f, floorTopY + 0.28f, -5.0f), new Vector3(3.0f, 0.56f, 0.65f), assets.matFrame, withCollider: true);
        CreateBox("Bangku_Tamu_Belakang", living.transform,
            new Vector3(-10.5f, floorTopY + 0.28f, -1.8f), new Vector3(3.0f, 0.56f, 0.65f), assets.matFrame, withCollider: true);

        // Meja & Kursi sisi kanan Ruang Tamu (x = 0.0, z = -3.4)
        CreateBox("Meja_Tamu_Kanan", living.transform,
            new Vector3(0.0f, floorTopY + 0.42f, -3.4f), new Vector3(2.2f, 0.84f, 1.3f), assets.matPlank, withCollider: true);
        CreateBox("Kursi_Tamu_Kanan_1", living.transform,
            new Vector3(0.0f, floorTopY + 0.28f, -4.7f), new Vector3(0.85f, 0.56f, 0.85f), assets.matFrame, withCollider: true);
        CreateBox("Kursi_Tamu_Kanan_2", living.transform,
            new Vector3(0.0f, floorTopY + 0.28f, -2.1f), new Vector3(0.85f, 0.56f, 0.85f), assets.matFrame, withCollider: true);

        // Lampu/Lentera hangat di Ruang Tamu Besar & lorong kanan
        CreateRoomLight("Lentera_RuangTamu_Tengah", living.transform, new Vector3(-5.0f, floorTopY + 3.65f, -3.3f),
            new Color(1.0f, 0.78f, 0.48f), intensity: 2.2f, range: 16f);
        CreateRoomLight("Lentera_RuangTamu_Kiri", living.transform, new Vector3(-11.5f, floorTopY + 3.55f, -3.3f),
            new Color(1.0f, 0.74f, 0.42f), intensity: 1.4f, range: 12f);
        CreateRoomLight("Lentera_Lorong_Kanan", living.transform, new Vector3(2.5f, floorTopY + 3.55f, 2.8f),
            new Color(1.0f, 0.68f, 0.36f), intensity: 1.5f, range: 11f);

        // ---------------------------------------------------------------------
        // CUPBOARD DI DALAM RUANG TAMU + KUNCI KAMAR MISTERIUS DI ATASNYA
        // Diletakkan di dinding kanan Ruang Tamu (x = +4.25, z = -3.4), menghadap ke Ruang Tamu (-X)
        // ---------------------------------------------------------------------
        GameObject cupboardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CupboardPrefabPath);
        GameObject keyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyPrefabPath);

        Vector3 cupboardLocalPos = new Vector3(mysteryWallX - 0.72f, floorTopY, -3.4f);
        GameObject cupboardObj;

        if (cupboardPrefab != null)
        {
            cupboardObj = (GameObject)PrefabUtility.InstantiatePrefab(cupboardPrefab, living.transform);
            cupboardObj.name = "Interact_Cupboard_RuangTamu";
            cupboardObj.transform.localPosition = cupboardLocalPos;
            cupboardObj.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); // Menghadap Ruang Tamu (-X)
            cupboardObj.transform.localScale = Vector3.one;
        }
        else
        {
            cupboardObj = CreateBox("Interact_Cupboard_RuangTamu", living.transform,
                cupboardLocalPos + new Vector3(0f, 0.65f, 0f), new Vector3(0.7f, 1.30f, 1.4f), assets.matFrame, withCollider: true);
        }

        // Hitung tinggi permukaan atas Cupboard secara presisi dari Renderer bounds
        float keyWorldY = cupboardObj.transform.position.y + 1.32f;
        Renderer[] cupRenderers = cupboardObj.GetComponentsInChildren<Renderer>(true);
        if (cupRenderers != null && cupRenderers.Length > 0)
        {
            float maxY = float.MinValue;
            for (int r = 0; r < cupRenderers.Length; r++)
            {
                if (cupRenderers[r] != null && cupRenderers[r].bounds.max.y > maxY)
                    maxY = cupRenderers[r].bounds.max.y;
            }
            if (maxY > float.MinValue)
                keyWorldY = maxY + 0.03f;
        }

        // Pasang Kunci Kamar Misterius tepat di atas Cupboard
        if (keyPrefab != null)
        {
            GameObject keyObj = (GameObject)PrefabUtility.InstantiatePrefab(keyPrefab, living.transform);
            keyObj.name = "Kunci_Kamar_Misterius";

            Vector3 keyWorldPos = new Vector3(cupboardObj.transform.position.x, keyWorldY, cupboardObj.transform.position.z);
            keyObj.transform.position = keyWorldPos;
            keyObj.transform.localRotation = Quaternion.Euler(90f, 25f, 0f);
            keyObj.transform.localScale = Vector3.one * 1.35f;
            keyObj.layer = 8;
            if (TagExists("Interact"))
                keyObj.tag = "Interact";

            Item keyItem = keyObj.GetComponent<Item>();
            if (keyItem != null)
            {
                keyItem.itemID = MysteriousRoomKeyId;
                keyItem.itemCount = 1;
                keyItem.itemName = "Key Secret Home";
            }

            BoxCollider keyCol = keyObj.GetComponent<BoxCollider>();
            if (keyCol != null)
            {
                keyCol.size = new Vector3(0.32f, 0.22f, 0.14f);
            }
        }
        else
        {
            Debug.LogWarning(LogPrefix + "Key01.prefab tidak ditemukan di " + KeyPrefabPath);
        }
    }

    private static void BuildBedroomInterior(
        string groupName,
        Transform parent,
        float centerX,
        float floorTopY,
        float centerZ,
        float sideSign,
        DoorAssets assets)
    {
        GameObject room = new GameObject(groupName);
        room.transform.SetParent(parent, false);

        // Dipan kayu + kasur
        float bedX = centerX + sideSign * 1.75f;
        CreateBox("Dipan_Kayu", room.transform,
            new Vector3(bedX, floorTopY + 0.26f, centerZ + 1.5f), new Vector3(2.4f, 0.52f, 1.6f), assets.matPlank, withCollider: true);
        CreateBox("Kasur_Kamar", room.transform,
            new Vector3(bedX, floorTopY + 0.58f, centerZ + 1.5f), new Vector3(2.25f, 0.16f, 1.45f), assets.matWall, withCollider: false);

        // Meja & Kursi kamar
        float deskX = centerX - sideSign * 1.9f;
        CreateBox("Meja_Kamar", room.transform,
            new Vector3(deskX, floorTopY + 0.42f, centerZ + 2.0f), new Vector3(1.4f, 0.84f, 0.85f), assets.matPlank, withCollider: true);
        CreateBox("Kursi_Kamar", room.transform,
            new Vector3(deskX, floorTopY + 0.28f, centerZ + 0.95f), new Vector3(0.75f, 0.56f, 0.75f), assets.matFrame, withCollider: true);

        // Lemari kecil kamar
        CreateBox("Lemari_Kayu_Kamar", room.transform,
            new Vector3(centerX, floorTopY + 1.10f, centerZ + 2.85f), new Vector3(1.6f, 2.20f, 0.70f), assets.matFrame, withCollider: true);

        // Lampu redup kamar
        CreateRoomLight($"Lentera_{groupName}", room.transform, new Vector3(centerX, floorTopY + 3.55f, centerZ),
            new Color(1.0f, 0.72f, 0.40f), intensity: 1.35f, range: 11f);
    }

    private static void BuildMysteriousRoomInterior(
        Transform parent,
        float floorTopY,
        float centerX,
        float centerZ,
        DoorAssets assets)
    {
        GameObject room = new GameObject("Interior_Kamar_Misterius_Besar");
        room.transform.SetParent(parent, false);

        // Meja ritual / misterius besar di tengah kamar (x = +10.0, z = -0.8)
        CreateBox("Meja_Misterius_Tengah", room.transform,
            new Vector3(centerX, floorTopY + 0.48f, centerZ - 0.8f), new Vector3(2.2f, 0.96f, 4.2f), assets.matFrame, withCollider: true);
        CreateBox("Kain_Noda_Meja", room.transform,
            new Vector3(centerX, floorTopY + 0.975f, centerZ - 0.8f), new Vector3(1.5f, 0.03f, 3.0f), assets.matBlood, withCollider: false);

        // Rak/Lemari tua gelap di dinding kanan (x = +14.4) & dinding depan selatan (z = -6.7)
        CreateBox("Rak_Misterius_Kanan_1", room.transform,
            new Vector3(centerX + 4.35f, floorTopY + 1.35f, centerZ + 2.5f), new Vector3(0.8f, 2.70f, 2.8f), assets.matFrame, withCollider: true);
        CreateBox("Rak_Misterius_Kanan_2", room.transform,
            new Vector3(centerX + 4.35f, floorTopY + 1.35f, centerZ - 3.0f), new Vector3(0.8f, 2.70f, 2.8f), assets.matFrame, withCollider: true);
        CreateBox("Altar_Kayu_Selatan", room.transform,
            new Vector3(centerX, floorTopY + 0.65f, centerZ - 6.3f), new Vector3(4.2f, 1.30f, 1.1f), assets.matFrame, withCollider: true);

        // Peti-peti kayu tua di sudut ruangan
        CreateBox("Peti_Kayu_Misterius_1", room.transform,
            new Vector3(centerX - 3.6f, floorTopY + 0.45f, centerZ - 5.4f), new Vector3(1.2f, 0.90f, 1.2f), assets.matPlank, withCollider: true);
        CreateBox("Peti_Kayu_Misterius_2", room.transform,
            new Vector3(centerX - 3.5f, floorTopY + 1.25f, centerZ - 5.4f), new Vector3(0.85f, 0.70f, 0.85f), assets.matFrame, withCollider: true);
        CreateBox("Peti_Kayu_Misterius_3", room.transform,
            new Vector3(centerX + 3.4f, floorTopY + 0.50f, centerZ + 5.8f), new Vector3(1.2f, 1.00f, 1.2f), assets.matPlank, withCollider: true);

        // Pencahayaan merah-oranye redup penuh misteri
        CreateRoomLight("Lampu_Kamar_Misterius_Utara", room.transform, new Vector3(centerX, floorTopY + 3.45f, centerZ + 2.5f),
            new Color(0.95f, 0.28f, 0.18f), intensity: 1.6f, range: 14f);
        CreateRoomLight("Lampu_Kamar_Misterius_Selatan", room.transform, new Vector3(centerX, floorTopY + 3.45f, centerZ - 3.5f),
            new Color(0.85f, 0.22f, 0.14f), intensity: 1.4f, range: 13f);
    }

    // =========================================================================
    //  PEMBANGUN DINDING BERBUKAAN (PINTU & JENDELA)
    // =========================================================================
    private static void BuildWallAlongZWithDoor(
        string namePrefix,
        Transform parent,
        float x,
        float zStart,
        float zEnd,
        float doorCenterZ,
        float doorWidth,
        float doorHeight,
        float floorTopY,
        float wallH,
        float wallT,
        Material matWall)
    {
        float wallMidY = floorTopY + wallH * 0.5f;
        float doorL = doorCenterZ - doorWidth * 0.5f;
        float doorR = doorCenterZ + doorWidth * 0.5f;

        if (doorL > zStart + 0.01f)
        {
            CreateBox(namePrefix + "_Depan", parent,
                new Vector3(x, wallMidY, (zStart + doorL) * 0.5f), new Vector3(wallT, wallH, doorL - zStart), matWall, withCollider: true);
        }

        if (zEnd > doorR + 0.01f)
        {
            CreateBox(namePrefix + "_Belakang", parent,
                new Vector3(x, wallMidY, (doorR + zEnd) * 0.5f), new Vector3(wallT, wallH, zEnd - doorR), matWall, withCollider: true);
        }

        float topH = wallH - doorHeight;
        if (topH > 0.01f)
        {
            CreateBox(namePrefix + "_AtasPintu", parent,
                new Vector3(x, floorTopY + doorHeight + topH * 0.5f, doorCenterZ), new Vector3(wallT, topH, doorWidth), matWall, withCollider: true);
        }
    }
    private static void BuildWallAlongXWithDoor(
        string namePrefix,
        Transform parent,
        float z,
        float xStart,
        float xEnd,
        float doorCenterX,
        float doorWidth,
        float doorHeight,
        float floorTopY,
        float wallH,
        float wallT,
        Material matWall)
    {
        float wallMidY = floorTopY + wallH * 0.5f;
        float doorL = doorCenterX - doorWidth * 0.5f;
        float doorR = doorCenterX + doorWidth * 0.5f;

        if (doorL > xStart + 0.01f)
        {
            float w = doorL - xStart;
            CreateBox(namePrefix + "_Kiri", parent,
                new Vector3((xStart + doorL) * 0.5f, wallMidY, z), new Vector3(w, wallH, wallT), matWall, withCollider: true);
        }

        if (xEnd > doorR + 0.01f)
        {
            float w = xEnd - doorR;
            CreateBox(namePrefix + "_Kanan", parent,
                new Vector3((doorR + xEnd) * 0.5f, wallMidY, z), new Vector3(w, wallH, wallT), matWall, withCollider: true);
        }

        float topH = wallH - doorHeight;
        if (topH > 0.01f)
        {
            CreateBox(namePrefix + "_AtasPintu", parent,
                new Vector3(doorCenterX, floorTopY + doorHeight + topH * 0.5f, z), new Vector3(doorWidth, topH, wallT), matWall, withCollider: true);
        }
    }

    private static void BuildWallAlongXWithDoorAndWindows(
        string namePrefix,
        Transform parent,
        float z,
        float xStart,
        float xEnd,
        float doorCenterX,
        float doorWidth,
        float doorHeight,
        float[] windowXs,
        float windowWidth,
        float floorTopY,
        float wallH,
        float wallT,
        Material matWall,
        Material matFrame)
    {
        // Urutkan bukaan sepanjang X: jendela dan pintu utama
        float wallMidY = floorTopY + wallH * 0.5f;
        float winBot = 1.15f; // tinggi ambang jendela dari lantai
        float winH = 1.35f;

        // Kumpulkan semua interval bukaan terurut
        System.Collections.Generic.List<(float l, float r, bool isDoor)> openings =
            new System.Collections.Generic.List<(float, float, bool)>();
        openings.Add((doorCenterX - doorWidth * 0.5f, doorCenterX + doorWidth * 0.5f, true));
        for (int i = 0; i < windowXs.Length; i++)
        {
            openings.Add((windowXs[i] - windowWidth * 0.5f, windowXs[i] + windowWidth * 0.5f, false));
        }
        openings.Sort((a, b) => a.l.CompareTo(b.l));

        float cursor = xStart;
        int segIdx = 1;
        for (int i = 0; i < openings.Count; i++)
        {
            var op = openings[i];
            if (op.l > cursor + 0.01f)
            {
                float w = op.l - cursor;
                CreateBox($"{namePrefix}_Seg_{segIdx++}", parent,
                    new Vector3((cursor + op.l) * 0.5f, wallMidY, z), new Vector3(w, wallH, wallT), matWall, withCollider: true);
            }

            float opCenter = (op.l + op.r) * 0.5f;
            float opW = op.r - op.l;
            if (op.isDoor)
            {
                float topH = wallH - doorHeight;
                if (topH > 0.01f)
                {
                    CreateBox($"{namePrefix}_AtasPintu", parent,
                        new Vector3(opCenter, floorTopY + doorHeight + topH * 0.5f, z), new Vector3(opW, topH, wallT), matWall, withCollider: true);
                }
            }
            else
            {
                // Bagian bawah & atas jendela
                CreateBox($"{namePrefix}_JendelaBawah_{i}", parent,
                    new Vector3(opCenter, floorTopY + winBot * 0.5f, z), new Vector3(opW, winBot, wallT), matWall, withCollider: true);
                float topStart = winBot + winH;
                float topH = wallH - topStart;
                CreateBox($"{namePrefix}_JendelaAtas_{i}", parent,
                    new Vector3(opCenter, floorTopY + topStart + topH * 0.5f, z), new Vector3(opW, topH, wallT), matWall, withCollider: true);
                // Teralis/bingkai kayu tengah jendela
                CreateBox($"{namePrefix}_KusenJendela_{i}", parent,
                    new Vector3(opCenter, floorTopY + winBot + winH * 0.5f, z), new Vector3(0.08f, winH, wallT + 0.04f), matFrame, withCollider: true);
            }

            cursor = op.r;
        }

        if (xEnd > cursor + 0.01f)
        {
            float w = xEnd - cursor;
            CreateBox($"{namePrefix}_Seg_{segIdx}", parent,
                new Vector3((cursor + xEnd) * 0.5f, wallMidY, z), new Vector3(w, wallH, wallT), matWall, withCollider: true);
        }
    }

    private static void BuildWallAlongZWithWindow(
        string namePrefix,
        Transform parent,
        float x,
        float zStart,
        float zEnd,
        float winCenterZ,
        float winWidth,
        float floorTopY,
        float wallH,
        float wallT,
        Material matWall,
        Material matFrame)
    {
        float wallMidY = floorTopY + wallH * 0.5f;
        float winBot = 1.15f;
        float winH = 1.35f;
        float winL = winCenterZ - winWidth * 0.5f;
        float winR = winCenterZ + winWidth * 0.5f;

        if (winL > zStart + 0.01f)
        {
            CreateBox(namePrefix + "_Depan", parent,
                new Vector3(x, wallMidY, (zStart + winL) * 0.5f), new Vector3(wallT, wallH, winL - zStart), matWall, withCollider: true);
        }
        if (zEnd > winR + 0.01f)
        {
            CreateBox(namePrefix + "_Belakang", parent,
                new Vector3(x, wallMidY, (winR + zEnd) * 0.5f), new Vector3(wallT, wallH, zEnd - winR), matWall, withCollider: true);
        }

        CreateBox(namePrefix + "_JendelaBawah", parent,
            new Vector3(x, floorTopY + winBot * 0.5f, winCenterZ), new Vector3(wallT, winBot, winWidth), matWall, withCollider: true);
        float topStart = winBot + winH;
        float topH = wallH - topStart;
        CreateBox(namePrefix + "_JendelaAtas", parent,
            new Vector3(x, floorTopY + topStart + topH * 0.5f, winCenterZ), new Vector3(wallT, topH, winWidth), matWall, withCollider: true);
        CreateBox(namePrefix + "_KusenJendela", parent,
            new Vector3(x, floorTopY + winBot + winH * 0.5f, winCenterZ), new Vector3(wallT + 0.04f, winH, 0.08f), matFrame, withCollider: true);
    }

    // =========================================================================
    //  PINTU KAYU OTOMATIS KUSTOM (MEKANISME SAMA DENGAN Interact_AutomaticDoor_School)
    // =========================================================================
    private static void BuildCustomAutomaticDoor(
        Transform parent,
        string groupName,
        Vector3 doorCenterPos,
        float yawDegrees,
        float openingWidth,
        float openingHeight,
        float wallThickness,
        bool isLocked,
        int keyId,
        bool isMysteriousStyle,
        DoorAssets assets)
    {
        GameObject rootGroup = new GameObject(groupName);
        Undo.RegisterCreatedObjectUndo(rootGroup, "Create Custom Automatic Door");
        rootGroup.transform.SetParent(parent, false);
        rootGroup.transform.localPosition = doorCenterPos;
        rootGroup.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
        rootGroup.transform.localScale = Vector3.one;

        float frameW = 0.08f;
        float frameDepth = wallThickness + 0.05f;
        float clearWidth = openingWidth - frameW * 2f;
        float clearHeight = openingHeight - frameW;
        float leafWidth = clearWidth - 0.02f;
        float leafHeight = clearHeight - 0.03f;

        Material frameMat = isMysteriousStyle ? assets.matIron : assets.matFrame;
        Material plankMat = isMysteriousStyle ? assets.matFrame : assets.matPlank;
        Material trimMat = isMysteriousStyle ? assets.matIron : assets.matFrame;

        // 1. Kusen Kayu Statis (lokal terhadap rootGroup di (0, 0, 0))
        GameObject kusenGroup = new GameObject("Kusen_Pintu_Kayu");
        kusenGroup.transform.SetParent(rootGroup.transform, false);

        float halfOpenW = openingWidth * 0.5f;

        CreateVisualBox("Kusen_Kiri", kusenGroup.transform,
            new Vector3(-halfOpenW + frameW * 0.5f, openingHeight * 0.5f, 0f),
            new Vector3(frameW, openingHeight, frameDepth), frameMat);
        CreateVisualBox("Kusen_Kanan", kusenGroup.transform,
            new Vector3(halfOpenW - frameW * 0.5f, openingHeight * 0.5f, 0f),
            new Vector3(frameW, openingHeight, frameDepth), frameMat);
        CreateVisualBox("Kusen_Atas", kusenGroup.transform,
            new Vector3(0f, openingHeight - frameW * 0.5f, 0f),
            new Vector3(openingWidth, frameW, frameDepth), frameMat);
        CreateVisualBox("Ambang_Bawah", kusenGroup.transform,
            new Vector3(0f, 0.015f, 0f),
            new Vector3(clearWidth, 0.03f, frameDepth - 0.01f), frameMat);

        // 2. Root AutomaticDoor di engsel kanan (x = +clearWidth/2, y = 0, z = 0)
        // Rotasi Euler(-90, 0, 0) sehingga:
        //   Local -X = kiri melintasi bukaan pintu
        //   Local +Y = -Z (sisi depan/luar), Local -Y = +Z (sisi dalam)
        //   Local +Z = +Y (ke atas — sumbu rotasi Door_OpenA/B)
        GameObject autoDoorRoot = new GameObject("Interact_AutomaticDoor_RumahDesa");
        autoDoorRoot.transform.SetParent(rootGroup.transform, false);
        autoDoorRoot.transform.localPosition = new Vector3(clearWidth * 0.5f, 0f, 0f);
        autoDoorRoot.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        autoDoorRoot.transform.localScale = Vector3.one;

        // 3. DoorCenter (animasi + AutomaticDoor + collider solid)
        GameObject doorCenter = new GameObject("DoorCenter");
        doorCenter.transform.SetParent(autoDoorRoot.transform, false);
        doorCenter.transform.localPosition = Vector3.zero;
        doorCenter.transform.localRotation = Quaternion.identity;
        doorCenter.transform.localScale = Vector3.one;
        doorCenter.layer = 8;
        if (TagExists("Interact"))
            doorCenter.tag = "Interact";

        Animation anim = doorCenter.AddComponent<Animation>();
        anim.playAutomatically = false;
        anim.AddClip(assets.openA, assets.openA.name);
        anim.AddClip(assets.openB, assets.openB.name);
        anim.AddClip(assets.closeA, assets.closeA.name);
        anim.AddClip(assets.closeB, assets.closeB.name);

        BoxCollider doorCollider = doorCenter.AddComponent<BoxCollider>();
        doorCollider.isTrigger = false;
        doorCollider.center = new Vector3(-clearWidth * 0.5f, 0f, 0.03f + leafHeight * 0.5f);
        doorCollider.size = new Vector3(leafWidth, 0.08f, leafHeight);

        // 4. Visual Daun Pintu Kayu Kustom (proporsional dengan lebar & tinggi bukaan)
        BuildCustomWoodenDoorLeaf(doorCenter.transform, clearWidth, leafWidth, leafHeight, plankMat, trimMat, assets.matIron);

        // 5. Triggers (TriggerA sisi -Y/dalam -> Door_OpenA ke luar; TriggerB sisi +Y/luar -> Door_OpenB ke dalam)
        GameObject triggersParent = new GameObject("triggers");
        triggersParent.transform.SetParent(autoDoorRoot.transform, false);
        triggersParent.transform.localPosition = Vector3.zero;
        triggersParent.transform.localRotation = Quaternion.identity;
        triggersParent.transform.localScale = Vector3.one;

        AutomaticDoor autoDoor = doorCenter.AddComponent<AutomaticDoor>();

        DoorTrigger triggerA = CreateDoorTrigger(
            "TriggerA",
            triggersParent.transform,
            triggerId: 0,
            door: autoDoor,
            localCenter: new Vector3(-clearWidth * 0.5f, -0.85f, leafHeight * 0.5f + 0.05f),
            localSize: new Vector3(openingWidth, 1.50f, openingHeight));

        DoorTrigger triggerB = CreateDoorTrigger(
            "TriggerB",
            triggersParent.transform,
            triggerId: 1,
            door: autoDoor,
            localCenter: new Vector3(-clearWidth * 0.5f, 0.85f, leafHeight * 0.5f + 0.05f),
            localSize: new Vector3(openingWidth, 1.50f, openingHeight));

        autoDoor.m_doorAnimation = anim;
        autoDoor.m_triggerA = triggerA;
        autoDoor.m_triggerB = triggerB;
        autoDoor.m_triggersParent = triggersParent;
        autoDoor.m_open_A_Name = assets.openA.name;
        autoDoor.m_open_B_Name = assets.openB.name;
        autoDoor.m_close_A_Name = assets.closeA.name;
        autoDoor.m_close_B_Name = assets.closeB.name;
        autoDoor.m_locked = isLocked;
        autoDoor.m_jamned = false;
        autoDoor.m_needPower = false;
        autoDoor.m_keyId = isLocked ? keyId : -1;
        autoDoor.m_openSound = assets.openSound;
        autoDoor.m_closeSound = assets.closeSound;
        autoDoor.m_unlockSound = assets.unlockSound;
    }

    private static void BuildCustomWoodenDoorLeaf(
        Transform doorCenter,
        float clearWidth,
        float leafWidth,
        float leafHeight,
        Material matPlank,
        Material matTrim,
        Material matIron)
    {
        GameObject leafGroup = new GameObject("Daun_Pintu_Kayu_Desa");
        leafGroup.transform.SetParent(doorCenter, false);
        leafGroup.transform.localPosition = Vector3.zero;
        leafGroup.transform.localRotation = Quaternion.identity;
        leafGroup.transform.localScale = Vector3.one;

        float zCenter = 0.03f + leafHeight * 0.5f;
        const int plankCount = 5;
        float gap = 0.012f;
        float plankWidth = (leafWidth - gap * (plankCount - 1)) / plankCount;
        float startX = -0.01f;

        for (int p = 0; p < plankCount; p++)
        {
            float px = startX - (p * (plankWidth + gap) + plankWidth * 0.5f);
            CreateVisualBox($"Papan_Pintu_{p + 1}", leafGroup.transform,
                new Vector3(px, 0f, zCenter), new Vector3(plankWidth, 0.055f, leafHeight), matPlank);
        }

        float midX = -clearWidth * 0.5f;
        float railW = leafWidth - 0.06f;

        // Lis samping
        CreateVisualBox("Lis_Engsel", leafGroup.transform,
            new Vector3(-0.045f, 0f, zCenter), new Vector3(0.07f, 0.07f, leafHeight), matTrim);
        CreateVisualBox("Lis_Ujung", leafGroup.transform,
            new Vector3(-clearWidth + 0.045f, 0f, zCenter), new Vector3(0.07f, 0.07f, leafHeight), matTrim);

        // Palang horizontal atas, tengah, bawah
        float topZ = 0.03f + leafHeight - 0.16f;
        float botZ = 0.03f + 0.19f;
        CreateVisualBox("Palang_Atas", leafGroup.transform,
            new Vector3(midX, 0f, topZ), new Vector3(railW, 0.085f, 0.14f), matTrim);
        CreateVisualBox("Palang_Tengah", leafGroup.transform,
            new Vector3(midX, 0f, zCenter), new Vector3(railW, 0.085f, 0.13f), matTrim);
        CreateVisualBox("Palang_Bawah", leafGroup.transform,
            new Vector3(midX, 0f, botZ), new Vector3(railW, 0.085f, 0.14f), matTrim);

        // Palang diagonal Z-brace di sisi dalam (-Y)
        float diagLen = railW * 0.94f;
        GameObject braceTop = CreateVisualBox("Palang_Diagonal_Atas", leafGroup.transform,
            new Vector3(midX, -0.036f, (topZ + zCenter) * 0.5f), new Vector3(diagLen, 0.025f, 0.11f), matTrim);
        braceTop.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);

        GameObject braceBot = CreateVisualBox("Palang_Diagonal_Bawah", leafGroup.transform,
            new Vector3(midX, -0.036f, (botZ + zCenter) * 0.5f), new Vector3(diagLen, 0.025f, 0.11f), matTrim);
        braceBot.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);

        // 2 Engsel besi
        CreateVisualBox("Engsel_Atas", leafGroup.transform,
            new Vector3(-0.08f, 0f, 0.03f + leafHeight * 0.82f), new Vector3(0.18f, 0.095f, 0.07f), matIron);
        CreateVisualBox("Engsel_Bawah", leafGroup.transform,
            new Vector3(-0.08f, 0f, 0.03f + leafHeight * 0.18f), new Vector3(0.18f, 0.095f, 0.07f), matIron);

        // Gagang pintu dua sisi
        float handleX = -clearWidth + 0.20f;
        float handleZ = 0.03f + Mathf.Min(1.05f, leafHeight * 0.48f);
        CreateDoorHandle("Gagang_Luar", leafGroup.transform, handleX, 0.065f, handleZ, 1f, matIron);
        CreateDoorHandle("Gagang_Dalam", leafGroup.transform, handleX, -0.065f, handleZ, -1f, matIron);
    }

    private static void CreateDoorHandle(
        string name,
        Transform parent,
        float x,
        float baseY,
        float z,
        float sideSign,
        Material matIron)
    {
        GameObject handleRoot = new GameObject(name);
        handleRoot.transform.SetParent(parent, false);

        CreateVisualBox("Plat", handleRoot.transform,
            new Vector3(x, baseY - sideSign * 0.025f, z), new Vector3(0.07f, 0.02f, 0.24f), matIron);
        CreateVisualBox("Pegangan", handleRoot.transform,
            new Vector3(x, baseY + sideSign * 0.03f, z), new Vector3(0.035f, 0.035f, 0.20f), matIron);
        CreateVisualBox("Kaki_Atas", handleRoot.transform,
            new Vector3(x, baseY, z + 0.085f), new Vector3(0.035f, 0.055f, 0.03f), matIron);
        CreateVisualBox("Kaki_Bawah", handleRoot.transform,
            new Vector3(x, baseY, z - 0.085f), new Vector3(0.035f, 0.055f, 0.03f), matIron);
    }

    private static DoorTrigger CreateDoorTrigger(
        string name,
        Transform parent,
        int triggerId,
        AutomaticDoor door,
        Vector3 localCenter,
        Vector3 localSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = 2; // Ignore Raycast

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = localCenter;
        box.size = localSize;

        DoorTrigger trigger = go.AddComponent<DoorTrigger>();
        trigger.triggerID = triggerId;
        trigger.m_automaticDoor = door;
        trigger.m_actorOnTrigger = false;
        return trigger;
    }

    private static GameObject CreateBox(
        string name,
        Transform parent,
        Vector3 localPos,
        Vector3 localScale,
        Material mat,
        bool withCollider)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = localPos;
        cube.transform.localRotation = Quaternion.identity;
        cube.transform.localScale = localScale;

        if (!withCollider)
        {
            Collider col = cube.GetComponent<Collider>();
            if (col != null)
                Object.DestroyImmediate(col);
        }

        MeshRenderer mr = cube.GetComponent<MeshRenderer>();
        if (mr != null && mat != null)
            mr.sharedMaterial = mat;

        return cube;
    }

    private static GameObject CreateVisualBox(
        string name,
        Transform parent,
        Vector3 localPos,
        Vector3 localScale,
        Material mat)
    {
        return CreateBox(name, parent, localPos, localScale, mat, withCollider: false);
    }

    private static void CreateRoomLight(
        string name,
        Transform parent,
        Vector3 localPos,
        Color color,
        float intensity,
        float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;

        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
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

    private static bool TagExists(string tagName)
    {
        string[] tags = UnityEditorInternal.InternalEditorUtility.tags;
        for (int i = 0; i < tags.Length; i++)
        {
            if (tags[i] == tagName)
                return true;
        }
        return false;
    }
}
#endif
