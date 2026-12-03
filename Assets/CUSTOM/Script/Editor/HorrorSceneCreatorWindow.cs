#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.AI;

public class HorrorSceneCreatorWindow : EditorWindow
{
    public enum GhostTemplateType
    {
        Kuntilanak,
        Genderuwo,
        Pocong,
        DeadWoman_Bawaan
    }

    public enum AtmosphereType
    {
        SleepParalysis_Indoor,
        HauntedForest_Foggy,
        PitchBlack
    }

    private int selectedTab = 0;
    private readonly string[] tabTitles = new string[] { "Buat Scene Baru", "Kelola / Hapus Scene", "Upgrade Scene Aktif" };

    // Settings Buat Scene Baru
    private string sceneName = "Level_Baru_01";
    private GhostTemplateType selectedGhost = GhostTemplateType.Kuntilanak;
    private AtmosphereType selectedAtmosphere = AtmosphereType.SleepParalysis_Indoor;

    // Settings Upgrade Scene Aktif
    private bool triggerUpgradeScene = false;
    private bool triggerUpgradeAllScenes = false;
    private bool upgradeBackupScene = true;
    private bool upgradeOrganizeHierarchy = true;
    private bool upgradeInjectCutsceneCanvas = true;
    private bool upgradeInjectUIObjectPopup = true;
    private bool upgradeInjectJumpscare = true;
    private bool upgradeWirePlayerAndGhost = true;
    private bool upgradeApplyUITheme = true;
    private bool upgradeApplyModernHUD = true;
    private bool upgradeInjectNPCInteractive = true;
    private static bool upgradeEnsureTerrain = true;

    // Gameplay Objectives
    private int requiredPapersCount = 5;
    private int paperSpawnCount = 12;
    private bool includeLockedDoor = true;
    private bool includeKey = true;
    private bool includeCupboard = true;
    private bool includeWinTrigger = true;
    private bool includeJumpscareTemplate = true;
    private bool includeInspectableExample = true;
    private bool includeNPCInteractive = true;
    private bool includePillsSpawnPoints = true;
    private int pillsSpawnCount = 3;
    private bool includeStarterFloor = true;
    private bool useTerrainInsteadOfPlane = true;
    private bool autoBakeNavMesh = true;
    private bool includeModernHUD = true;

    // Intro Cutscene (Default: lorem ipsum)
    private bool setStartCutsceneText = true;
    private string cutsceneIntroText = "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.";

    // Base Folder Custom & Template
    private const string CustomScenesRoot = "Assets/CUSTOM/Scenes";
    private const string MasterScenePath = "Assets/CUSTOM/Scenes/Sleep_Paralysis/Sleep_Paralysis.unity";
    public const string BaseTemplateScenePath = "Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity";

    // Prefab & Asset Paths
    private const string DoorPrefabPath = "Assets/HorrorEyes/HE Project/Prefabs/Interact/Interact_AutomaticDoor_School.prefab";
    private const string KeyPrefabPath = "Assets/HorrorEyes/HE Project/Prefabs/Items/KeySchool.prefab";
    private const string CupboardPrefabPath = "Assets/HorrorEyes/HE Project/Prefabs/Interact/Interact_Cupboard.prefab";
    private const string NavmeshPlanePrefabPath = "Assets/HorrorEyes/HE Project/Prefabs/Systems/NavmeshPlane.prefab";
    private const string PillsSpawnPointPrefabPath = "Assets/HorrorEyes/HE Project/Prefabs/Systems/PillsSpawnPoint.prefab";
    private const string DeadWomanPrefabPath = "Assets/HorrorEyes/HE Project/Prefabs/Enemies/DeadWoman.prefab";

    private const int GeneratedDoorKeyID = 5;

    private Vector2 scrollPos;
    private bool triggerCreateScene = false;
    private bool triggerBuildBaseTemplate = false;
    private bool triggerApplyModernHUD = false;
    private string sceneToDeletePath = null;
    private string folderToDeletePath = null;

    [MenuItem("Horror Tools/Scene/Horror Scene Creator")]
    public static void ShowWindow()
    {
        var window = GetWindow<HorrorSceneCreatorWindow>("Horror Scene Creator");
        window.minSize = new Vector2(490, 640);
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Space(10);
        GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleCenter
        };
        EditorGUILayout.LabelField("HORROR SCENE CREATOR & MANAGER", titleStyle);
        EditorGUILayout.LabelField("Pengelola Level Bersih & Terstruktur di Assets/CUSTOM/Scenes/", EditorStyles.centeredGreyMiniLabel);

        GUILayout.Space(8);
        selectedTab = GUILayout.Toolbar(selectedTab, tabTitles, GUILayout.Height(30));

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        if (selectedTab == 0)
        {
            DrawCreateSceneTab();
        }
        else if (selectedTab == 1)
        {
            DrawManageScenesTab();
        }
        else
        {
            DrawUpgradeSceneTab();
        }

        EditorGUILayout.EndScrollView();

        // Handle Trigger Operasi Scene di luar siklus frame IMGUI untuk mencegah error layout
        if (triggerCreateScene)
        {
            triggerCreateScene = false;
            EditorApplication.delayCall += () =>
            {
                ExecuteCreateNewScene();
            };
            GUIUtility.ExitGUI();
        }

        if (triggerUpgradeScene)
        {
            triggerUpgradeScene = false;
            EditorApplication.delayCall += () =>
            {
                ExecuteUpgradeCurrentScene();
            };
            GUIUtility.ExitGUI();
        }

        if (triggerUpgradeAllScenes)
        {
            triggerUpgradeAllScenes = false;
            EditorApplication.delayCall += () =>
            {
                UpgradeAllGameplayScenesBatch();
            };
            GUIUtility.ExitGUI();
        }

        if (triggerBuildBaseTemplate)
        {
            triggerBuildBaseTemplate = false;
            EditorApplication.delayCall += () =>
            {
                BuildBaseTemplateScene();
            };
            GUIUtility.ExitGUI();
        }

        if (triggerApplyModernHUD)
        {
            triggerApplyModernHUD = false;
            EditorApplication.delayCall += () =>
            {
                HorrorModernHUDGenerator.ApplyToActiveScene(true);
            };
            GUIUtility.ExitGUI();
        }

        if (!string.IsNullOrEmpty(sceneToDeletePath))
        {
            string delScene = sceneToDeletePath;
            string delFolder = folderToDeletePath;
            sceneToDeletePath = null;
            folderToDeletePath = null;

            EditorApplication.delayCall += () =>
            {
                ExecuteDeleteScene(delScene, delFolder);
            };
            GUIUtility.ExitGUI();
        }
    }

    private void DrawCreateSceneTab()
    {
        GUILayout.Space(10);
        EditorGUILayout.HelpBox(
            "Acuan: 'Base_Horror_Template.unity' (di folder Assets/CUSTOM/Scenes/Templates/).\n" +
            "• Seluruh gameplay, kontrol mobile (Icon Eye, Touchpad, Joystick), menu UI, Jumpscare, " +
            "Panel Show Object, dan Ads Reward akan otomatis siap pakai 100% identik dengan Sleep Paralysis.\n" +
            "• Setiap scene baru akan dibuatkan folder khusus di 'Assets/CUSTOM/Scenes/<NamaScene>/'. " +
            "Semua data level Anda tertata rapi di sana dan tidak bercampur dengan folder sistem!\n" +
            "• Kapan pun Anda ingin menambah fitur baru secara permanen ke generator, cukup buka dan edit Base Template ini.",
            MessageType.Info
        );

        GUILayout.Space(8);
        EditorGUILayout.LabelField("BASE TEMPLATE SCENE (MASTER BLUEPRINT):", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        bool hasBaseTemplate = File.Exists(BaseTemplateScenePath);
        EditorGUILayout.LabelField("Status Template:", hasBaseTemplate ? "Ready (Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity)" : "Belum Dibuat (Menggunakan Sleep_Paralysis)", EditorStyles.miniBoldLabel);

        EditorGUILayout.BeginHorizontal();
        if (hasBaseTemplate)
        {
            GUI.backgroundColor = new Color(0.3f, 0.6f, 0.9f);
            if (GUILayout.Button("Buka Base Template (Untuk Tambah Fitur Baru)", GUILayout.Height(28)))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(BaseTemplateScenePath, OpenSceneMode.Single);
                }
            }
        }

        GUI.backgroundColor = hasBaseTemplate ? Color.white : new Color(0.2f, 0.75f, 0.3f);
        if (GUILayout.Button(hasBaseTemplate ? "Regenerate Base Template (Reset Bersih)" : "Buat Base Template Sekarang", GUILayout.Height(28)))
        {
            triggerBuildBaseTemplate = true;
        }
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        GUILayout.Space(12);
        EditorGUILayout.HelpBox(
            "STANDAR ALUR TEKNIS PEMBUATAN SCENE (BAGIAN PER BAGIAN):\n\n" +
            "1. BAGIAN 1 (PROLOGUE):\n" +
            "   • Awali player di titik awal (shelter/kamar) dengan kontrol terkunci.\n" +
            "   • Tampilkan monolog batin tanpa suara + event cuaca / petir / lampu mati.\n" +
            "   • Buka kontrol & tampilkan Indikator Misi Kiri Atas ('Mencari tempat aman').\n" +
            "   • Pasang Cube Trigger transisi (jurang/pintu) dengan kamera dramatis sebelum Fade to Black.\n\n" +
            "2. BAGIAN 2 (ENTRY AREA & KONTAK PERTAMA):\n" +
            "   • Player memasuki area utama & bertemu petunjuk / NPC pertama.\n\n" +
            "3. BAGIAN 3 (EKSPLORASI & DOKUMEN LORE):\n" +
            "   • Mengumpulkan 5-10 lembar dokumen cerita, mencari kunci lemari/pintu.\n\n" +
            "4. BAGIAN 4 (TEROR HANTU & PINTU KELUAR):\n" +
            "   • Pengejaran hantu utama di map 50x50 dan pelarian menuju pintu keluar.\n\n" +
            "Gunakan panduan di 'Assets/CUSTOM/Story/STORY_PROMPT_TEMPLATE.md'.",
            MessageType.Info);

        GUILayout.Space(10);
        EditorGUILayout.LabelField("1. PENGATURAN SCENE & FOLDER", EditorStyles.boldLabel);
        sceneName = EditorGUILayout.TextField("Nama Scene Baru:", sceneName);
        
        string sanitizedName = sceneName.Trim().Replace(" ", "_");
        string targetFolderPreview = $"{CustomScenesRoot}/{sanitizedName}";
        EditorGUILayout.LabelField("Target Folder:", targetFolderPreview, EditorStyles.miniLabel);

        GUILayout.Space(10);
        EditorGUILayout.LabelField("2. TEMPLATE GHOST / ENEMY (1 Hantu)", EditorStyles.boldLabel);
        selectedGhost = (GhostTemplateType)EditorGUILayout.EnumPopup("Pilihan Hantu Utama:", selectedGhost);
        EditorGUILayout.HelpBox("Scene akan disiapkan dengan 1 hantu ini. Hantu tambahan dapat Anda pasang secara manual.", MessageType.None);

        GUILayout.Space(10);
        EditorGUILayout.LabelField("3. OBJEKTIF & PROPS INTERAKTIF", EditorStyles.boldLabel);
        requiredPapersCount = EditorGUILayout.IntSlider("Target Kertas Dicari:", requiredPapersCount, 1, 20);
        paperSpawnCount = EditorGUILayout.IntSlider("Jumlah Titik Spawn Kertas:", paperSpawnCount, requiredPapersCount, 30);
        
        includeLockedDoor = EditorGUILayout.Toggle("Sertakan 1 Pintu Terkunci", includeLockedDoor);
        includeKey = EditorGUILayout.Toggle("Sertakan 1 Kunci Pintu", includeKey);
        includeCupboard = EditorGUILayout.Toggle("Sertakan 1 Lemari Interaktif", includeCupboard);
        includeWinTrigger = EditorGUILayout.Toggle("Sertakan Win Trigger (Finish)", includeWinTrigger);
        includeJumpscareTemplate = EditorGUILayout.Toggle("Sertakan Trigger Jumpscare (Template)", includeJumpscareTemplate);
        includeInspectableExample = EditorGUILayout.Toggle("Sertakan Contoh Dokumen/Inspectable", includeInspectableExample);
        includeNPCInteractive = EditorGUILayout.Toggle("Sertakan NPC Interaktif (Patroli & Dialog)", includeNPCInteractive);

        includePillsSpawnPoints = EditorGUILayout.Toggle("Sertakan Eye Pills Spawn Points", includePillsSpawnPoints);
        if (includePillsSpawnPoints)
        {
            EditorGUI.indentLevel++;
            pillsSpawnCount = EditorGUILayout.IntSlider("Jumlah Titik Pills:", pillsSpawnCount, 1, 10);
            EditorGUI.indentLevel--;
        }

        GUILayout.Space(10);
        EditorGUILayout.LabelField("4. SUASANA & ENVIRONMENT", EditorStyles.boldLabel);
        selectedAtmosphere = (AtmosphereType)EditorGUILayout.EnumPopup("Preset Suasana:", selectedAtmosphere);
        includeStarterFloor = EditorGUILayout.Toggle("Sertakan Lantai Dasar / Terrain", includeStarterFloor);
        if (includeStarterFloor)
        {
            EditorGUI.indentLevel++;
            useTerrainInsteadOfPlane = EditorGUILayout.Toggle("Gunakan Terrain 50x50 Teroptimasi", useTerrainInsteadOfPlane);
            EditorGUI.indentLevel--;
        }
        autoBakeNavMesh = EditorGUILayout.Toggle("Bake NavMesh Otomatis", autoBakeNavMesh);
        includeModernHUD = EditorGUILayout.Toggle("Terapkan Modern Horror HUD (Minimalis)", includeModernHUD);

        GUILayout.Space(10);
        EditorGUILayout.LabelField("5. INTRO CUTSCENE TEXT", EditorStyles.boldLabel);
        setStartCutsceneText = EditorGUILayout.Toggle("Aktifkan Intro Cutscene", setStartCutsceneText);
        if (setStartCutsceneText)
        {
            EditorGUI.indentLevel++;
            cutsceneIntroText = EditorGUILayout.TextField("Teks Cutscene:", cutsceneIntroText);
            EditorGUI.indentLevel--;
        }

        GUILayout.Space(18);

        // Tombol Buat Scene Baru
        GUI.backgroundColor = new Color(0.2f, 0.75f, 0.3f);
        if (GUILayout.Button("BUAT SCENE BARU BERSIH (DI CUSTOM/SCENES/)", GUILayout.Height(42)))
        {
            triggerCreateScene = true;
        }
        GUI.backgroundColor = Color.white;

        GUILayout.Space(15);
    }

    private void DrawManageScenesTab()
    {
        GUILayout.Space(10);
        EditorGUILayout.HelpBox(
            "Daftar scene yang tersimpan di dalam folder 'Assets/CUSTOM/Scenes/'.\n" +
            "Ketika Anda menghapus scene lewat fitur ini:\n" +
            "• File scene dan folder khusus scene tersebut akan dihapus bersih.\n" +
            "• Pendaftaran di Build Settings otomatis dihapus.\n" +
            "• Asset bersama (model 3D, sound, material umum) TETAP AMAN dan TIDAK akan terhapus!",
            MessageType.Info
        );

        GUILayout.Space(10);
        EditorGUILayout.LabelField("DAFTAR SCENE CUSTOM:", EditorStyles.boldLabel);

        if (!Directory.Exists(CustomScenesRoot))
        {
            EditorGUILayout.HelpBox($"Folder '{CustomScenesRoot}' belum ada. Buat scene baru terlebih dahulu di tab sebelah.", MessageType.Warning);
            return;
        }

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new string[] { CustomScenesRoot });
        if (sceneGuids.Length == 0)
        {
            EditorGUILayout.LabelField("Belum ada scene di dalam folder Assets/CUSTOM/Scenes/.", EditorStyles.miniLabel);
            return;
        }

        for (int i = 0; i < sceneGuids.Length; i++)
        {
            string sPath = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
            string sName = Path.GetFileNameWithoutExtension(sPath);
            string sDir = Path.GetDirectoryName(sPath).Replace("\\", "/");

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField(sName, EditorStyles.boldLabel, GUILayout.Width(180));
            EditorGUILayout.LabelField(sPath, EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = new Color(0.3f, 0.6f, 0.9f);
            if (GUILayout.Button("Buka Scene", GUILayout.Width(100)))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(sPath, OpenSceneMode.Single);
                }
            }

            GUI.backgroundColor = new Color(0.9f, 0.3f, 0.3f);
            if (GUILayout.Button("HAPUS SCENE & FOLDER", GUILayout.Width(180)))
            {
                if (EditorUtility.DisplayDialog("Konfirmasi Hapus Scene",
                    $"Apakah Anda yakin ingin MENGHAPUS scene '{sName}' beserta foldernya?\n\n" +
                    $"Path: {sDir}\n\n" +
                    "Tindakan ini akan menghapus file scene dan folder khusus level ini secara permanen.",
                    "Ya, Hapus Permanen", "Batal"))
                {
                    sceneToDeletePath = sPath;
                    folderToDeletePath = sDir;
                }
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            GUILayout.Space(4);
        }
    }

    private void DrawUpgradeSceneTab()
    {
        GUILayout.Space(10);
        EditorGUILayout.HelpBox(
            "FITUR UPGRADE & PENATAAN SCENE LAMA (Morgue, Hutan, Kampung Gajah, dll.):\n" +
            "• Menata seluruh objek di scene aktif ke dalam 7 Kategori Hierarki Rapi.\n" +
            "• Lingkungan (Environment), dinding, ruangan, furnitur, meja otopsi, pintu, dan kunci " +
            "TIDAK BERUBAH / TIDAK TERHAPUS (World Position terkunci 100%).\n" +
            "• Menginjeksi fitur-fitur baru Sleep Paralysis jika belum ada: Panel Dokumen (UIObjectPopup), " +
            "Cutscene Canvas, Jumpscare Trigger, POV Ghost Camera, dan Horror UI Theme.\n" +
            "• Dilengkapi Auto-Backup otomatis sebelum proses dimulai.",
            MessageType.Info
        );

        GUILayout.Space(10);
        Scene activeScene = SceneManager.GetActiveScene();
        EditorGUILayout.LabelField("SCENE AKTIF SAAT INI:", EditorStyles.boldLabel);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField($"Nama Scene: {activeScene.name}", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"Path File: {(string.IsNullOrEmpty(activeScene.path) ? "(Belum disimpan ke disk)" : activeScene.path)}", EditorStyles.miniLabel);
        EditorGUILayout.EndVertical();

        if (string.IsNullOrEmpty(activeScene.path))
        {
            EditorGUILayout.HelpBox("Scene aktif belum disimpan. Harap simpan scene terlebih dahulu melalui File > Save Scene sebelum melakukan upgrade.", MessageType.Warning);
            return;
        }

        if (activeScene.name.Equals("Sleep_Paralysis", StringComparison.OrdinalIgnoreCase))
        {
            EditorGUILayout.HelpBox("Scene 'Sleep_Paralysis' adalah Master Template acuan. Tidak perlu di-upgrade.", MessageType.Info);
            return;
        }

        GUILayout.Space(12);
        EditorGUILayout.LabelField("PILIHAN MODUL UPGRADE:", EditorStyles.boldLabel);

        upgradeBackupScene = EditorGUILayout.Toggle("Buat Auto-Backup Sebelum Proses", upgradeBackupScene);
        upgradeOrganizeHierarchy = EditorGUILayout.Toggle("Susun Hierarki ke 7 Kategori Rapi", upgradeOrganizeHierarchy);
        upgradeInjectCutsceneCanvas = EditorGUILayout.Toggle("Pasang Cutscene Canvas (Jika Belum Ada)", upgradeInjectCutsceneCanvas);
        upgradeInjectUIObjectPopup = EditorGUILayout.Toggle("Pasang Panel Show Object (UIObjectPopup)", upgradeInjectUIObjectPopup);
        upgradeInjectJumpscare = EditorGUILayout.Toggle("Pasang GhostFade2D Jumpscare (Jika Belum Ada)", upgradeInjectJumpscare);
        upgradeInjectNPCInteractive = EditorGUILayout.Toggle("Pasang NPC Interaktif (Jika Belum Ada)", upgradeInjectNPCInteractive);
        upgradeEnsureTerrain = EditorGUILayout.Toggle("Sertakan Terrain 50x50 Teroptimasi (Jika Belum Ada)", upgradeEnsureTerrain);
        upgradeWirePlayerAndGhost = EditorGUILayout.Toggle("Hubungkan Player & POV Ghost Camera", upgradeWirePlayerAndGhost);
        upgradeApplyUITheme = EditorGUILayout.Toggle("Terapkan Horror UI Theme & Font", upgradeApplyUITheme);
        upgradeApplyModernHUD = EditorGUILayout.Toggle("Terapkan Modern Horror HUD (Visual Only)", upgradeApplyModernHUD);

        GUILayout.Space(12);

        GUI.backgroundColor = new Color(0.2f, 0.6f, 1f);
        if (GUILayout.Button($"UPGRADE & RAPIKAN SCENE '{activeScene.name}' SEKARANG", GUILayout.Height(44)))
        {
            triggerUpgradeScene = true;
        }
        GUI.backgroundColor = Color.white;

        GUILayout.Space(12);
        EditorGUILayout.LabelField("GENERATOR MODERN HORROR HUD (VISUAL ONLY):", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Mengubah tampilan HUD di scene aktif agar minimalis seperti Haunted Forest HUD:\n" +
            "• Inventory pojok kiri atas (slot kotak gelap + panah < >, drag-and-drop tetap utuh)\n" +
            "• Counter kertas + Gear putih di pojok kanan atas\n" +
            "• RunButton (ring stamina tipis + badge ^ + teks %) & CrouchButton diagonal\n" +
            "• Dual Joystick tipis & Ikon Mata tengah\n" +
            "• 100% visual saja — tidak mengubah logic ataupun flow gameplay.",
            MessageType.None
        );
        GUI.backgroundColor = new Color(0.85f, 0.55f, 0.2f);
        if (GUILayout.Button($"✨ TERAPKAN MODERN HORROR HUD KE '{activeScene.name}'", GUILayout.Height(40)))
        {
            triggerApplyModernHUD = true;
        }
        GUI.backgroundColor = Color.white;

        GUILayout.Space(15);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Space(10);

        EditorGUILayout.LabelField("BATCH UPGRADE (SEMUA SCENE GAMEPLAY):", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Upgrade 5 scene gameplay sekaligus:\n" +
            "1. Morgue\n" +
            "2. Kampung Gajah\n" +
            "3. School Demo\n" +
            "4. Gua Jepang\n" +
            "5. Hutan\n\n" +
            "Masing-masing scene akan di-backup otomatis, hierarkinya dirapikan ke 7 kategori, " +
            "dan disuntikkan fitur lengkap Sleep Paralysis tanpa mengubah lingkungan aslinya.",
            MessageType.None
        );

        GUILayout.Space(8);
        GUI.backgroundColor = new Color(0.2f, 0.75f, 0.3f);
        if (GUILayout.Button("⚡ UPGRADE SEMUA SCENE GAMEPLAY SEKALIGUS (5 SCENE)", GUILayout.Height(46)))
        {
            triggerUpgradeAllScenes = true;
        }
        GUI.backgroundColor = Color.white;

        GUILayout.Space(15);
    }

    private void ExecuteCreateNewScene()
    {
        string cleanName = sceneName.Trim().Replace(" ", "_");
        if (string.IsNullOrEmpty(cleanName))
        {
            EditorUtility.DisplayDialog("Error", "Nama scene tidak boleh kosong!", "OK");
            return;
        }

        if (!File.Exists(MasterScenePath))
        {
            EditorUtility.DisplayDialog("Error", $"Master scene acuan '{MasterScenePath}' tidak ditemukan!", "OK");
            return;
        }

        // 1. Buat folder khusus scene di Assets/CUSTOM/Scenes/<cleanName>/
        string sceneDirectory = $"{CustomScenesRoot}/{cleanName}";
        if (!Directory.Exists(sceneDirectory))
        {
            Directory.CreateDirectory(sceneDirectory);
            AssetDatabase.Refresh();
        }

        string fullScenePath = $"{sceneDirectory}/{cleanName}.unity";
        if (File.Exists(fullScenePath))
        {
            if (!EditorUtility.DisplayDialog("Scene Sudah Ada", 
                $"Scene '{cleanName}' sudah ada di '{sceneDirectory}'. Apakah Anda ingin menimpanya?", 
                "Ya, Timpa", "Batal"))
            {
                return;
            }
            AssetDatabase.DeleteAsset(fullScenePath);
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        // 2. Salin template scene (Base_Horror_Template atau fallback Master) ke folder khusus scene baru
        string templateSource = File.Exists(BaseTemplateScenePath) ? BaseTemplateScenePath : MasterScenePath;
        bool copied = AssetDatabase.CopyAsset(templateSource, fullScenePath);
        if (!copied)
        {
            EditorUtility.DisplayDialog("Gagal", $"Gagal menyalin template scene dari '{templateSource}' ke {fullScenePath}", "OK");
            return;
        }

        AssetDatabase.Refresh();

        // 3. Buka scene hasil salinan
        Scene newScene = EditorSceneManager.OpenScene(fullScenePath, OpenSceneMode.Single);
        if (!newScene.IsValid())
        {
            EditorUtility.DisplayDialog("Gagal", "Gagal membuka scene baru.", "OK");
            return;
        }

        // 4. Bersihkan environment lama & susun rapi sistem Sleep_Paralysis
        ProcessAndSanitizeSleepParalysisScene(newScene);

        // 5. Atur Atmosphere Lighting
        SetupAtmosphereAndLighting();

        // 6. Simpan scene
        EditorSceneManager.MarkSceneDirty(newScene);
        EditorSceneManager.SaveScene(newScene);

        // 7. Daftarkan ke Build Settings
        AddSceneToBuildSettings(fullScenePath);

        // 8. Auto bake NavMesh jika dipilih
        if (autoBakeNavMesh)
        {
            TryBakeNavMesh();
        }

        EnsureSceneStoryMarkdown(cleanName);
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Sukses Membuat Scene!", 
            $"Scene '{cleanName}' berhasil dibuat!\n\n" +
            $"• Lokasi Scene: {sceneDirectory}/\n" +
            $"• File Dokumen Cerita: Assets/CUSTOM/Story/Story_{cleanName}.md\n\n" +
            "FLOW TEKNIS PEMBUATAN (BAGIAN PER BAGIAN):\n" +
            "1. Mulai dari BAGIAN 1 (PROLOGUE): Monolog pembuka tanpa suara, indikator misi kiri atas, dan trigger transisi babak.\n" +
            "2. Lanjutkan ke BAGIAN 2 (Kontak Area), BAGIAN 3 (Lore Dokumen Kertas), dan BAGIAN 4 (Pintu Keluar & Hantu).\n" +
            "3. Acuan penulisan naskah tersedia di: Assets/CUSTOM/Story/STORY_PROMPT_TEMPLATE.md", 
            "Siap!");
    }

    private void EnsureSceneStoryMarkdown(string sName)
    {
        string storyDir = "Assets/CUSTOM/Story";
        if (!Directory.Exists(storyDir)) Directory.CreateDirectory(storyDir);

        string filePath = $"{storyDir}/Story_{sName}.md";
        if (!File.Exists(filePath))
        {
            string content = $"# STORYLINE & SCENE SCRIPT: {sName.ToUpper()}\n" +
                $"**Nightmare Side Nusantara**\n\n" +
                $"---\n\n" +
                $"## 1. Premis Utama\n" +
                $"[Tuliskan latar belakang, tragedi masa lalu, dan alasan karakter pemain berada di lokasi {sName}]\n\n" +
                $"---\n\n" +
                $"## 2. Struktur Episode {sName} (Multi-Bagian)\n" +
                $"* **BAGIAN 1: Prologue (Titik Awal, Monolog Batin, & Transisi Masuk)**\n" +
                $"* **BAGIAN 2: Memasuki Area Utama & Pertemuan Karakter/Petunjuk Pertama**\n" +
                $"* **BAGIAN 3: Investigasi & Pengumpulan Dokumen Lore (Kertas 1–5/10)**\n" +
                $"* **BAGIAN 4: Teror Hantu Utama & Pembukaan Pintu Keluar (Klimaks)**\n\n" +
                $"---\n\n" +
                $"## 3. Detail Skenario BAGIAN 1: PROLOGUE\n" +
                $"* **Karakter:** Player (POV First-Person)\n" +
                $"* **Placeholder Objek:** Titik awal (Cube), trigger transisi (Cube_Trigger)\n" +
                $"* **Beat 1.1:** Kontrol terkunci, monolog batin tanpa suara, event pemicu lingkungan.\n" +
                $"* **Beat 1.2:** Kontrol terbuka, HUD Misi Kiri Atas aktif: `[!] ...`\n" +
                $"* **Beat 1.3:** Eksplorasi menuju area pemicu.\n" +
                $"* **Beat 1.4:** Trigger disentuh, kamera bergerak dramatis, layar Fade to Black, transisi ke Bagian 2.\n\n" +
                $"---\n\n" +
                $"*Lihat panduan lengkap dan template prompt di: Assets/CUSTOM/Story/STORY_PROMPT_TEMPLATE.md*\n";

            File.WriteAllText(filePath, content);
            AssetDatabase.ImportAsset(filePath);
        }
    }

    private void ExecuteDeleteScene(string scenePath, string folderPath)
    {
        // Proteksi keamanan: Jangan pernah menghapus scene sistem bawaan
        string sName = Path.GetFileNameWithoutExtension(scenePath);
        if (sName.Equals("Sleep_Paralysis", StringComparison.OrdinalIgnoreCase) ||
            sName.Equals("MainMenu", StringComparison.OrdinalIgnoreCase) ||
            sName.Equals("LoadScene", StringComparison.OrdinalIgnoreCase) ||
            sName.Equals("GameStartScene", StringComparison.OrdinalIgnoreCase))
        {
            EditorUtility.DisplayDialog("Dilarang", $"Scene '{sName}' adalah scene sistem utama dan tidak boleh dihapus!", "OK");
            return;
        }

        // Jika scene yang akan dihapus sedang aktif dibuka, buka master scene terlebih dahulu
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path == scenePath)
        {
            if (File.Exists(MasterScenePath))
            {
                EditorSceneManager.OpenScene(MasterScenePath, OpenSceneMode.Single);
            }
            else
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        // Hapus dari EditorBuildSettings
        RemoveSceneFromBuildSettings(scenePath);

        // Hapus folder khusus scene jika folder berada di dalam Assets/CUSTOM/Scenes/
        if (!string.IsNullOrEmpty(folderPath) && folderPath.StartsWith(CustomScenesRoot) && folderPath != CustomScenesRoot)
        {
            AssetDatabase.DeleteAsset(folderPath);
        }
        else
        {
            AssetDatabase.DeleteAsset(scenePath);
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Sukses Terhapus", $"Scene '{sName}' beserta foldernya berhasil dihapus bersih!", "OK");
    }

    private void ProcessAndSanitizeSleepParalysisScene(Scene scene)
    {
        GameObject[] rootObjects = scene.GetRootGameObjects();

        // Buat 7 Root Groups yang SANGAT RAPI
        GameObject groupSystems = CreateHierarchyFolder("--- [1. SYSTEMS & MANAGERS] ---");
        GameObject groupCharacters = CreateHierarchyFolder("--- [2. CHARACTERS] ---");
        GameObject groupCutsceneUI = CreateHierarchyFolder("--- [3. CUTSCENE & UI POPUP] ---");
        GameObject groupJumpscares = CreateHierarchyFolder("--- [4. JUMPSCARE TRIGGERS] ---");
        GameObject groupPuzzle = CreateHierarchyFolder("--- [5. PUZZLE & OBJECTIVES] ---");
        GameObject groupLighting = CreateHierarchyFolder("--- [6. LIGHTING & ATMOSPHERE] ---");
        GameObject groupEnv = CreateHierarchyFolder("--- [7. ENVIRONMENT (EDIT HERE)] ---");

        GameObject playerObj = null;
        GameObject ghostObj = null;
        GameObject gameManagerObj = null;
        GameObject canvasGlobalObj = null;
        GameObject panelShowObj = null;
        GameObject jumpscareObj = null;
        GameObject winTriggerObj = null;

        string[] deleteKeywords = new string[]
        {
            "HOME AREA", "Klinik", "Mayat", "OTHERWORLD AREA", "RAILS AREA", 
            "TOILET INTRO", "Monster room", "Bed", "Quad", "livre", "meshes", 
            "PINTU UTAMA 1", "PINTU UTAMA 2", "ATAP HAPPY", "Ceil", "Floor", 
            "Wall", "dudukan lampu", "lampu", "Family sad", "Megawati", 
            "S*TAN", "B**ngsek", "Cutter", "mabok-man", "Plank", "wire", 
            "Lentera TIANG", "CLASS ROOM", "Chair", "Desk", "table", "Books",
            "-----CUTSCENE OTHERWORLD", "-----CUTSCENE RAILS", "-----SCENE TRANSITION"
        };

        foreach (GameObject go in rootObjects)
        {
            if (go == null) continue;
            string goName = go.name;

            if (goName.Contains("GameManager") || go.GetComponent<GameControll>() != null)
            {
                gameManagerObj = go;
                gameManagerObj.transform.SetParent(groupSystems.transform);
                gameManagerObj.transform.position = Vector3.zero;
                continue;
            }

            if (goName == "Player" || go.GetComponent<PlayerController>() != null)
            {
                playerObj = go;
                playerObj.transform.SetParent(groupCharacters.transform);
                playerObj.transform.position = new Vector3(0f, 1f, 0f);
                playerObj.transform.rotation = Quaternion.identity;
                continue;
            }

            if (goName.Contains("WinTrigger") || go.GetComponent<GameEndTrigger>() != null)
            {
                winTriggerObj = go;
                winTriggerObj.name = "WinTrigger";
                winTriggerObj.transform.SetParent(groupPuzzle.transform);
                winTriggerObj.transform.position = new Vector3(0f, 1f, 18f);
                continue;
            }

            if (goName.Contains("CANVAS GLOBAL"))
            {
                canvasGlobalObj = go;
                canvasGlobalObj.transform.SetParent(groupCutsceneUI.transform);
                continue;
            }

            if (goName.Contains("Panel Show Object") || go.GetComponent<UIObjectPopup>() != null)
            {
                panelShowObj = go;
                panelShowObj.transform.SetParent(groupCutsceneUI.transform);
                continue;
            }

            if (goName.Contains("JUMPSCARE") || go.GetComponentInChildren<AdvancedGhostJumpScare>() != null)
            {
                if (jumpscareObj == null)
                {
                    jumpscareObj = go;
                    jumpscareObj.name = "GhostFade2D JUMPSCARE (Template)";
                    jumpscareObj.transform.SetParent(groupJumpscares.transform);
                    jumpscareObj.transform.position = new Vector3(0f, 0.89f, 8f);
                    continue;
                }
            }

            if (go.GetComponent<Enemy>() != null || goName.Contains("Kunti") || goName.Contains("Genderwo") || goName.Contains("Suster"))
            {
                bool match = false;
                if (selectedGhost == GhostTemplateType.Kuntilanak && goName.Contains("Kunti")) match = true;
                else if (selectedGhost == GhostTemplateType.Genderuwo && goName.Contains("Genderwo")) match = true;
                else if (selectedGhost == GhostTemplateType.Pocong && goName.Contains("Pocong")) match = true;

                if (ghostObj == null && (match || goName.Contains("Kunti")))
                {
                    ghostObj = go;
                    ghostObj.transform.SetParent(groupCharacters.transform);
                    ghostObj.transform.position = new Vector3(18f, 0f, 18f);
                    ghostObj.transform.rotation = Quaternion.Euler(0f, -135f, 0f);
                    continue;
                }
                else
                {
                    DestroyImmediate(go);
                    continue;
                }
            }

            if (goName.Contains("ADS Interstital") || goName.Contains("Audio Click Button") || goName.Contains("NavMesh Surface"))
            {
                go.transform.SetParent(groupSystems.transform);
                continue;
            }

            if (goName.Contains("CUTSCENE TRIGGER COLLIDER"))
            {
                go.name = "Cutscene Trigger Collider (Template)";
                go.transform.SetParent(groupCutsceneUI.transform);
                go.transform.position = new Vector3(0f, 0f, 4f);
                continue;
            }

            bool shouldDelete = false;
            foreach (string kw in deleteKeywords)
            {
                if (goName.Contains(kw))
                {
                    shouldDelete = true;
                    break;
                }
            }

            if (shouldDelete)
            {
                DestroyImmediate(go);
            }
        }

        // Hapus spawn point lama
        ItemSpawnPlace[] oldSpawns = UnityEngine.Object.FindObjectsByType<ItemSpawnPlace>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var s in oldSpawns)
        {
            if (s != null && s.gameObject != null && !s.transform.IsChildOf(groupPuzzle.transform))
            {
                DestroyImmediate(s.gameObject);
            }
        }

        // Hapus Directional Light lama
        Light[] oldLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in oldLights)
        {
            if (l != null && l.type == LightType.Directional && !l.transform.IsChildOf(groupLighting.transform))
            {
                DestroyImmediate(l.gameObject);
            }
        }

        if (ghostObj == null)
        {
            ghostObj = CreateNewGhostFallback(groupCharacters.transform);
        }

        SetupEnemyWayPoints(groupPuzzle.transform, ghostObj);
        SetupDoorKeyAndCupboard(groupPuzzle.transform);
        SetupPaperAndPillsSpawnPoints(groupPuzzle.transform);

        if (includeInspectableExample)
        {
            SetupInspectableExample(groupPuzzle.transform);
        }

        if (includeNPCInteractive)
        {
            SetupNPCInteractive(groupCharacters.transform);
        }

        if (jumpscareObj != null && playerObj != null)
        {
            WireJumpscareToPlayer(jumpscareObj, playerObj);
        }

        if (includeStarterFloor)
        {
            SetupStarterFloor(groupEnv.transform);
        }

        SetupLightingObjects(groupLighting.transform);

        if (gameManagerObj != null)
        {
            GameControll gc = gameManagerObj.GetComponent<GameControll>();
            if (gc != null)
            {
                gc.m_needPicturesCount = requiredPapersCount;
                if (setStartCutsceneText)
                {
                    gc.m_cutsceneText = cutsceneIntroText;
                }
                if (playerObj != null)
                {
                    gc.player = playerObj.GetComponent<PlayerController>();
                }
                if (ghostObj != null)
                {
                    Enemy enm = ghostObj.GetComponent<Enemy>();
                    if (enm != null)
                    {
                        gc.enemy.Clear();
                        gc.enemy.Add(enm);
                        WireGameManagerEnemyModes(gc, enm);
                    }
                }
            }
        }

        HorrorUIThemeManager.ApplyHorrorThemeToScene();
        if (includeModernHUD)
        {
            HorrorModernHUDGenerator.ApplyToActiveScene(false);
        }

        if (playerObj != null && SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.LookAt(playerObj.transform.position + Vector3.up, Quaternion.Euler(20f, 0f, 0f), 7f);
        }
    }

    private void WireGameManagerEnemyModes(GameControll gc, Enemy mainEnemy)
    {
        if (gc.m_enemyModes == null || gc.m_enemyModes.Count == 0) return;

        for (int i = 0; i < gc.m_enemyModes.Count; i++)
        {
            gc.m_enemyModes[i].m_enemys = mainEnemy != null ? new Enemy[] { mainEnemy } : new Enemy[0];
        }
    }

    private void WireJumpscareToPlayer(GameObject jumpscareGo, GameObject playerGo)
    {
        AdvancedGhostJumpScare js = jumpscareGo.GetComponentInChildren<AdvancedGhostJumpScare>(true);
        if (js != null && playerGo != null)
        {
            js.pemain = playerGo.transform;
            Camera cam = playerGo.GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                js.kameraPemain = cam.transform;
            }
        }
    }

    private void SetupDoorKeyAndCupboard(Transform parent)
    {
        if (includeLockedDoor)
        {
            GameObject doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoorPrefabPath);
            if (doorPrefab != null)
            {
                GameObject doorObj = PrefabUtility.InstantiatePrefab(doorPrefab) as GameObject;
                if (doorObj != null)
                {
                    doorObj.name = "Locked_Door_To_Exit";
                    doorObj.transform.position = new Vector3(0f, 0f, 12f);
                    doorObj.transform.rotation = Quaternion.identity;
                    doorObj.transform.SetParent(parent);

                    AutomaticDoor autoDoor = doorObj.GetComponent<AutomaticDoor>();
                    if (autoDoor != null)
                    {
                        autoDoor.m_locked = true;
                        autoDoor.m_keyId = GeneratedDoorKeyID;
                    }

                    // Tambahkan dinding pembatas di sisi kiri & kanan pintu agar menjadi gerbang keluar yang jelas
                    GameObject leftWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    leftWall.name = "Door_Wall_Left";
                    leftWall.transform.position = new Vector3(-3.2f, 1.5f, 12f);
                    leftWall.transform.localScale = new Vector3(4.5f, 3f, 0.4f);
                    leftWall.transform.SetParent(doorObj.transform);
                    GameObjectUtility.SetStaticEditorFlags(leftWall, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.BatchingStatic);

                    GameObject rightWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rightWall.name = "Door_Wall_Right";
                    rightWall.transform.position = new Vector3(3.2f, 1.5f, 12f);
                    rightWall.transform.localScale = new Vector3(4.5f, 3f, 0.4f);
                    rightWall.transform.SetParent(doorObj.transform);
                    GameObjectUtility.SetStaticEditorFlags(rightWall, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.BatchingStatic);
                }
            }
        }

        if (includeCupboard)
        {
            GameObject cupboardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CupboardPrefabPath);
            if (cupboardPrefab != null)
            {
                GameObject cupboardObj = PrefabUtility.InstantiatePrefab(cupboardPrefab) as GameObject;
                if (cupboardObj != null)
                {
                    cupboardObj.name = "Interact_Cupboard";
                    cupboardObj.transform.position = new Vector3(5f, 0f, 4f);
                    cupboardObj.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                    cupboardObj.transform.SetParent(parent);
                }
            }
        }

        if (includeKey)
        {
            GameObject keyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyPrefabPath);
            if (keyPrefab != null)
            {
                GameObject keyObj = PrefabUtility.InstantiatePrefab(keyPrefab) as GameObject;
                if (keyObj != null)
                {
                    keyObj.name = "Key_School_Exit";
                    // Posisikan kunci tepat di rak lemari pada ketinggian yang mudah dijangkau
                    keyObj.transform.position = new Vector3(4.8f, 0.85f, 4f);
                    keyObj.transform.SetParent(parent);

                    Item itemComp = keyObj.GetComponent<Item>();
                    if (itemComp != null)
                    {
                        itemComp.itemID = GeneratedDoorKeyID;
                        itemComp.itemName = "Kunci Pintu Keluar";
                    }
                }
            }
        }
    }

    private void SetupInspectableExample(Transform parent)
    {
        GameObject docObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        docObj.name = "InspectableDocument_Example";
        docObj.transform.position = new Vector3(4.8f, 0.95f, 3.4f);
        docObj.transform.localScale = new Vector3(0.35f, 0.02f, 0.25f);
        docObj.transform.SetParent(parent);
        docObj.tag = "Interact";

        InspectableObject insp = docObj.AddComponent<InspectableObject>();
        insp.title = "Catatan Rahasia";
        insp.hasDescription = true;
        insp.description = "Pintu keluar di depan terkunci rapat. Kunci disimpan di dekat lemari ini. Kumpulkan juga 5 lembar kertas gambar untuk mematahkan kutukan tempat ini!";
        insp.playerDialog = "Saya harus menemukan kunci dan mengumpulkan semua kertas sebelum terlambat...";
    }

    private static void SetupNPCInteractive(Transform parent)
    {
        NPCWandererDialogue existing = UnityEngine.Object.FindFirstObjectByType<NPCWandererDialogue>();
        if (existing != null) return;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/NPC/NPC_Interactive_Wanderer.prefab");
        if (prefab == null)
        {
            prefab = NPCSystemBuilder.BuildPrefab();
        }

        if (prefab != null)
        {
            GameObject npcInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            npcInstance.name = "NPC_Interactive_Character";
            if (parent != null) npcInstance.transform.SetParent(parent);

            // Letakkan tepat di depan Player dan menghadap Player
            PlayerController player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                npcInstance.transform.position = player.transform.position + player.transform.forward * 2.5f;
                Vector3 lookDir = -player.transform.forward;
                lookDir.y = 0;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    npcInstance.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
                }
            }
            else
            {
                npcInstance.transform.position = new Vector3(-305.38f, 1.08f, -99.3f);
                npcInstance.transform.rotation = Quaternion.Euler(0, 270, 0);
            }

            NPCWandererDialogue wanderer = npcInstance.GetComponent<NPCWandererDialogue>();
            if (wanderer != null)
            {
                wanderer.useWaypoints = false;
                wanderer.waypoints = new Transform[0];
            }
        }
    }

    private void SetupPaperAndPillsSpawnPoints(Transform parent)
    {
        GameObject spawnParent = new GameObject("SpawnPoints_PicturesAndPills");
        spawnParent.transform.SetParent(parent);
        spawnParent.transform.position = Vector3.zero;

        for (int i = 0; i < paperSpawnCount; i++)
        {
            float angle = (i / (float)paperSpawnCount) * Mathf.PI * 2f;
            float radius = UnityEngine.Random.Range(8f, 22f);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0.3f, Mathf.Sin(angle) * radius);

            GameObject pPoint = new GameObject($"PaperSpawnPoint ({i + 1})");
            pPoint.transform.position = pos;
            pPoint.transform.SetParent(spawnParent.transform);
            ItemSpawnPlace isp = pPoint.AddComponent<ItemSpawnPlace>();
            isp.m_paperSpawnPoint = true;
            isp.m_eyePillsSpawnPoint = false;
        }

        if (includePillsSpawnPoints)
        {
            GameObject pillsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PillsSpawnPointPrefabPath);
            for (int i = 0; i < pillsSpawnCount; i++)
            {
                float angle = (i / (float)pillsSpawnCount) * Mathf.PI * 2f + 0.6f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 7f, 0.2f, Mathf.Sin(angle) * 7f);

                GameObject pillObj;
                if (pillsPrefab != null)
                {
                    pillObj = PrefabUtility.InstantiatePrefab(pillsPrefab) as GameObject;
                    pillObj.name = $"PillsSpawnPoint ({i + 1})";
                }
                else
                {
                    pillObj = new GameObject($"PillsSpawnPoint ({i + 1})");
                }
                pillObj.transform.position = pos;
                pillObj.transform.SetParent(spawnParent.transform);

                ItemSpawnPlace isp = pillObj.GetComponent<ItemSpawnPlace>();
                if (isp == null) isp = pillObj.AddComponent<ItemSpawnPlace>();
                isp.m_paperSpawnPoint = false;
                isp.m_eyePillsSpawnPoint = true;
            }
        }
    }

    private void SetupEnemyWayPoints(Transform parent, GameObject ghost)
    {
        GameObject wayPointsParent = new GameObject("EnemyWayPoints");
        wayPointsParent.transform.SetParent(parent);
        wayPointsParent.transform.position = Vector3.zero;
        WayPoints wpScript = wayPointsParent.AddComponent<WayPoints>();
        wpScript.m_sphereDrawRadius = 0.5f;
        wpScript.m_color = new Color32(255, 60, 60, 200);

        Vector3[] wayPointPositions = new Vector3[]
        {
            new Vector3(18f, 0.1f, 18f),
            new Vector3(-18f, 0.1f, 18f),
            new Vector3(-18f, 0.1f, -18f),
            new Vector3(18f, 0.1f, -18f)
        };

        Transform[] wpTransforms = new Transform[wayPointPositions.Length];
        for (int i = 0; i < wayPointPositions.Length; i++)
        {
            GameObject wp = new GameObject($"WayPoint_{i + 1}");
            wp.transform.position = wayPointPositions[i];
            wp.transform.SetParent(wayPointsParent.transform);
            wpTransforms[i] = wp.transform;
        }

        if (ghost != null)
        {
            Enemy enemyComp = ghost.GetComponent<Enemy>();
            if (enemyComp != null)
            {
                enemyComp.wayPoints = wpTransforms;
                enemyComp.wayPointWaitTime = 3f;
            }
        }
    }

    private void SetupStarterFloor(Transform parent)
    {
        if (useTerrainInsteadOfPlane)
        {
            GameObject terrainObj = TerrainOptimizer.CreateLightweightTerrain(sceneName + "_Terrain_50x50", new Vector3(-25f, -0.05f, -25f), TerrainOptimizer.DefaultTerrainSize, TerrainOptimizer.DefaultTerrainHeight);
            if (terrainObj != null)
            {
                terrainObj.transform.SetParent(parent, true);
            }
            return;
        }

        GameObject navPlanePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NavmeshPlanePrefabPath);
        GameObject floorObj;
        if (navPlanePrefab != null)
        {
            floorObj = PrefabUtility.InstantiatePrefab(navPlanePrefab) as GameObject;
            floorObj.name = "NavmeshPlane_StarterFloor";
        }
        else
        {
            floorObj = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floorObj.name = "Starter_Floor_Plane";
            floorObj.transform.localScale = new Vector3(3f, 1f, 3f);
        }
        floorObj.transform.position = new Vector3(0f, 0f, 8f);
        floorObj.transform.SetParent(parent);
        GameObjectUtility.SetStaticEditorFlags(floorObj, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.BatchingStatic);
    }

    private void SetupLightingObjects(Transform parent)
    {
        GameObject dirLightObj = new GameObject("Directional Light");
        dirLightObj.transform.SetParent(parent);
        dirLightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        Light dirLight = dirLightObj.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = new Color(0.35f, 0.42f, 0.55f);
        dirLight.intensity = (selectedAtmosphere == AtmosphereType.PitchBlack) ? 0.01f : 0.08f;
        dirLight.shadows = LightShadows.Soft;

        GameObject starterLightObj = new GameObject("PlayerSpawn_LampGuide");
        starterLightObj.transform.SetParent(parent);
        starterLightObj.transform.position = new Vector3(0f, 2.5f, 0f);
        Light starterLight = starterLightObj.AddComponent<Light>();
        starterLight.type = LightType.Point;
        starterLight.color = new Color(1f, 0.85f, 0.65f);
        starterLight.intensity = 0.8f;
        starterLight.range = 8f;
    }

    private GameObject CreateNewGhostFallback(Transform parent)
    {
        GameObject deadWomanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DeadWomanPrefabPath);
        if (deadWomanPrefab != null)
        {
            GameObject ghost = PrefabUtility.InstantiatePrefab(deadWomanPrefab) as GameObject;
            ghost.name = "Ghost_Main";
            ghost.transform.position = new Vector3(18f, 0f, 18f);
            ghost.transform.rotation = Quaternion.Euler(0f, -135f, 0f);
            ghost.transform.SetParent(parent);
            return ghost;
        }

        GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        fallback.name = "Ghost_Fallback";
        fallback.transform.position = new Vector3(18f, 1f, 18f);
        fallback.transform.rotation = Quaternion.Euler(0f, -135f, 0f);
        fallback.transform.SetParent(parent);
        fallback.AddComponent<NavMeshAgent>();
        fallback.AddComponent<Enemy>();
        return fallback;
    }

    private void SetupAtmosphereAndLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

        if (selectedAtmosphere == AtmosphereType.SleepParalysis_Indoor)
        {
            RenderSettings.ambientSkyColor = new Color(0.12f, 0.12f, 0.14f);
            RenderSettings.fog = false;
        }
        else if (selectedAtmosphere == AtmosphereType.HauntedForest_Foggy)
        {
            RenderSettings.ambientSkyColor = new Color(0.08f, 0.10f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.025f;
            RenderSettings.fogColor = new Color(0.04f, 0.05f, 0.07f);
        }
        else // Pitch Black
        {
            RenderSettings.ambientSkyColor = new Color(0.02f, 0.02f, 0.02f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.04f;
            RenderSettings.fogColor = Color.black;
        }

        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
    }

    private static GameObject CreateHierarchyFolder(string folderName)
    {
        GameObject folder = new GameObject(folderName);
        folder.transform.position = Vector3.zero;
        return folder;
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in buildScenes)
        {
            if (s.path == scenePath) return;
        }
        buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();
    }

    private static void RemoveSceneFromBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        buildScenes.RemoveAll(s => s.path == scenePath);
        EditorBuildSettings.scenes = buildScenes.ToArray();
    }

    public static readonly string[] GameplayScenesToUpgrade = new string[]
    {
        "Assets/CUSTOM/Scenes/Morgue/Morgue.unity",
        "Assets/CUSTOM/Scenes/Kampung_Gajah/Kampung_Gajah.unity",
        "Assets/CUSTOM/Scenes/School_Demo/School_Demo.unity",
        "Assets/CUSTOM/Scenes/Gua_Jepang/Gua_Jepang.unity",
        "Assets/CUSTOM/Scenes/Hutan/Hutan.unity",
        "Assets/CUSTOM/Scenes/Sleep_Paralysis/Sleep_Paralysis.unity"
    };

    [MenuItem("Horror Tools/Scene/Upgrade All Gameplay Scenes")]
    public static void UpgradeAllGameplayScenesBatch()
    {
        if (!EditorUtility.DisplayDialog("Konfirmasi Batch Upgrade",
            "Fitur ini akan meng-upgrade seluruh 5 scene gameplay (Morgue, Kampung Gajah, School Demo, Gua Jepang, Hutan):\n\n" +
            "• Setiap scene akan di-backup otomatis ke Assets/CUSTOM/Scenes/Backups/\n" +
            "• Seluruh hierarki objek dirapikan ke dalam 7 Kategori Rapi\n" +
            "• Posisi ruangan, dinding, pintu, kunci, furnitur 100% AMAN & TIDAK BERUBAH\n" +
            "• Disuntikkan UI Object Popup, Cutscene Canvas, Jumpscare, dan POV Ghost Camera\n\n" +
            "Lanjutkan?",
            "Ya, Upgrade Semua", "Batal"))
        {
            return;
        }

        int successCount = 0;
        foreach (var sPath in GameplayScenesToUpgrade)
        {
            if (File.Exists(sPath))
            {
                if (UpgradeSceneByPath(sPath, true, true, upgradeEnsureTerrain))
                {
                    successCount++;
                }
            }
        }

        EditorUtility.DisplayDialog("Batch Upgrade Selesai!",
            $"Berhasil meng-upgrade & merapikan {successCount} scene gameplay!\n\n" +
            "Semua scene kini telah memiliki fitur lengkap Sleep Paralysis dan hierarki yang rapi.",
            "Selesai");
    }

    private void ExecuteUpgradeCurrentScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || string.IsNullOrEmpty(activeScene.path))
        {
            EditorUtility.DisplayDialog("Gagal", "Scene aktif tidak valid atau belum disimpan ke disk!", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog("Konfirmasi Upgrade Scene",
            $"Apakah Anda yakin ingin meng-upgrade dan merapikan scene '{activeScene.name}'?\n\n" +
            "• Seluruh posisi objek environment / ruangan tetap terkunci 100% di tempatnya.\n" +
            "• Fitur baru (Panel Show Object, Cutscene, Jumpscare, POV Ghost) akan diintegrasikan secara otomatis.",
            "Ya, Upgrade Sekarang", "Batal"))
        {
            return;
        }

        if (UpgradeSceneByPath(activeScene.path, upgradeBackupScene, upgradeInjectNPCInteractive, upgradeEnsureTerrain, upgradeApplyModernHUD))
        {
            EditorUtility.DisplayDialog("Sukses!",
                $"Scene '{activeScene.name}' BERHASIL di-upgrade & dirapikan!\n\n" +
                "• Lingkungan (Environment), posisi pintu, dan kunci tetap terkunci 100% di tempatnya.\n" +
                "• Hierarki objek kini tersusun rapi di dalam 7 Kategori.\n" +
                "• Panel dokumen (UIObjectPopup), Cutscene, Jumpscare, dan POV Ghost Camera siap digunakan.",
                "Selesai");
        }
    }

    public static bool UpgradeSceneByPath(string scenePath, bool autoBackup = true, bool injectNPC = true, bool ensureTerrain = true, bool applyModernHUD = false)
    {
        if (string.IsNullOrEmpty(scenePath) || !File.Exists(scenePath))
        {
            Debug.LogError($"[HorrorSceneCreator] Scene tidak ditemukan di: {scenePath}");
            return false;
        }

        string sName = Path.GetFileNameWithoutExtension(scenePath);

        // 1. Auto Backup
        if (autoBackup)
        {
            try
            {
                string backupFolder = "Assets/CUSTOM/Scenes/Backups";
                if (!Directory.Exists(backupFolder)) Directory.CreateDirectory(backupFolder);
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string backupPath = $"{backupFolder}/{sName}_Backup_{timestamp}.unity";
                AssetDatabase.CopyAsset(scenePath, backupPath);
                AssetDatabase.Refresh();
                Debug.Log($"[HorrorSceneCreator] Auto-backup scene '{sName}' berhasil dibuat di: {backupPath}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[HorrorSceneCreator] Gagal membuat backup '{sName}': {ex.Message}");
            }
        }

        // 2. Buka Scene Target
        Scene targetScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!targetScene.IsValid())
        {
            Debug.LogError($"[HorrorSceneCreator] Gagal membuka scene: {scenePath}");
            return false;
        }

        // 3. Inject missing template systems dari Sleep_Paralysis.unity
        bool hasCutsceneCanvas = UnityEngine.Object.FindObjectsByType<GlobalCutsceneController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0;
        bool hasUIObjectPopup = UnityEngine.Object.FindObjectsByType<UIObjectPopup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0;
        bool hasJumpscare = UnityEngine.Object.FindObjectsByType<AdvancedGhostJumpScare>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0;

        if ((!hasCutsceneCanvas || !hasUIObjectPopup || !hasJumpscare) && File.Exists(MasterScenePath))
        {
            Scene masterScene = EditorSceneManager.OpenScene(MasterScenePath, OpenSceneMode.Additive);
            GameObject[] masterRoots = masterScene.GetRootGameObjects();

            // a. Cutscene Canvas
            if (!hasCutsceneCanvas)
            {
                GameObject cutsceneSrc = null;
                foreach (var mr in masterRoots)
                {
                    if (mr.name.Contains("CANVAS GLOBAL") || mr.GetComponentInChildren<GlobalCutsceneController>(true) != null)
                    {
                        cutsceneSrc = mr;
                        break;
                    }
                }
                if (cutsceneSrc != null)
                {
                    GameObject clone = UnityEngine.Object.Instantiate(cutsceneSrc);
                    clone.name = "-----CANVAS GLOBAL--------------------";
                    SceneManager.MoveGameObjectToScene(clone, targetScene);
                    Debug.Log($"[HorrorSceneCreator] {targetScene.name}: Injected CANVAS GLOBAL");
                }
            }

            // b. UIObjectPopup / Panel Show Object
            if (!hasUIObjectPopup)
            {
                GameObject popupSrc = null;
                foreach (var mr in masterRoots)
                {
                    if (mr.name.Contains("Panel Show Object") || mr.GetComponentInChildren<UIObjectPopup>(true) != null)
                    {
                        popupSrc = mr;
                        break;
                    }
                }
                if (popupSrc != null)
                {
                    GameObject clone = UnityEngine.Object.Instantiate(popupSrc);
                    clone.name = "Panel Show Object";
                    SceneManager.MoveGameObjectToScene(clone, targetScene);
                    Debug.Log($"[HorrorSceneCreator] {targetScene.name}: Injected Panel Show Object");
                }
            }

            // c. Jumpscare Template
            if (!hasJumpscare)
            {
                GameObject jsSrc = null;
                foreach (var mr in masterRoots)
                {
                    if (mr.name.Contains("JUMPSCARE") || mr.GetComponentInChildren<AdvancedGhostJumpScare>(true) != null)
                    {
                        jsSrc = mr;
                        break;
                    }
                }
                if (jsSrc != null)
                {
                    GameObject clone = UnityEngine.Object.Instantiate(jsSrc);
                    clone.name = "GhostFade2D JUMPSCARE (Template)";
                    SceneManager.MoveGameObjectToScene(clone, targetScene);
                    Debug.Log($"[HorrorSceneCreator] {targetScene.name}: Injected GhostFade2D JUMPSCARE");
                }
            }

            EditorSceneManager.CloseScene(masterScene, true);
        }

        // 4. Susun Hierarki ke 7 Kategori Rapi
        GameObject groupSystems = GetOrCreateCategoryRootStatic("--- [1. SYSTEMS & MANAGERS] ---", targetScene);
        GameObject groupCharacters = GetOrCreateCategoryRootStatic("--- [2. CHARACTERS & ENEMIES] ---", targetScene);
        GameObject groupPuzzle = GetOrCreateCategoryRootStatic("--- [3. PUZZLES, KEYS & PICTURES] ---", targetScene);
        GameObject groupCutsceneUI = GetOrCreateCategoryRootStatic("--- [4. CUTSCENES & UI OBJECT POPUP] ---", targetScene);
        GameObject groupJumpscares = GetOrCreateCategoryRootStatic("--- [5. JUMPSCARE TRIGGERS] ---", targetScene);
        GameObject groupLighting = GetOrCreateCategoryRootStatic("--- [6. LIGHTING & ATMOSPHERE] ---", targetScene);
        GameObject groupEnv = GetOrCreateCategoryRootStatic("--- [7. ENVIRONMENT] ---", targetScene);

        HashSet<GameObject> categoryFolders = new HashSet<GameObject>
        {
            groupSystems, groupCharacters, groupPuzzle, groupCutsceneUI, groupJumpscares, groupLighting, groupEnv
        };

        GameObject[] roots = targetScene.GetRootGameObjects();
        foreach (var r in roots)
        {
            if (r == null || categoryFolders.Contains(r)) continue;

            string n = r.name.ToLower();

            // 1. Systems & Managers
            if (r.GetComponent<GameControll>() != null ||
                r.name.Contains("GameManager") ||
                r.name.Contains("ADS") ||
                r.name.Contains("Audio Click") ||
                r.name.Contains("NavMesh Surface") ||
                r.name.Contains("EventSystem") ||
                r.name.Contains("Audio Reverb") ||
                r.name.Contains("Theme") ||
                r.name.Contains("Localization"))
            {
                r.transform.SetParent(groupSystems.transform, true);
                continue;
            }

            // 2. Characters & Enemies
            if (r.GetComponent<PlayerController>() != null ||
                r.GetComponent<Enemy>() != null ||
                n.Contains("player") ||
                n.Contains("kunti") ||
                n.Contains("gender") ||
                n.Contains("suster") ||
                n.Contains("pocong") ||
                n.Contains("ghost") ||
                n.Contains("monster") ||
                n.Contains("enemy") ||
                n.Contains("cannibal") ||
                n.Contains("deadwoman"))
            {
                r.transform.SetParent(groupCharacters.transform, true);
                continue;
            }

            // 4. Cutscene & UI
            if (r.GetComponentInChildren<GlobalCutsceneController>(true) != null ||
                r.GetComponentInChildren<UIObjectPopup>(true) != null ||
                n.Contains("canvas global") ||
                n.Contains("panel show object") ||
                n.Contains("cutscene"))
            {
                r.transform.SetParent(groupCutsceneUI.transform, true);
                continue;
            }

            // 5. Jumpscares
            if (r.GetComponentInChildren<AdvancedGhostJumpScare>(true) != null ||
                n.Contains("jumpscare"))
            {
                r.transform.SetParent(groupJumpscares.transform, true);
                continue;
            }

            // 3. Puzzles, Keys, SpawnPoints, Interactive Doors & Cupboards
            if (r.GetComponent<GameEndTrigger>() != null ||
                r.GetComponent<Item>() != null ||
                r.GetComponent<AutomaticDoor>() != null ||
                r.GetComponent<InspectableObject>() != null ||
                r.GetComponent<ItemSpawnPlace>() != null ||
                n.Contains("wintrigger") ||
                n.Contains("key") ||
                n.Contains("door") ||
                n.Contains("cupboard") ||
                n.Contains("spawnpoint") ||
                n.Contains("itemspawn") ||
                n.Contains("picture") ||
                n.Contains("paper") ||
                n.Contains("inspectable"))
            {
                r.transform.SetParent(groupPuzzle.transform, true);
                continue;
            }

            // 6. Lighting & Atmosphere
            if (r.GetComponent<Light>() != null ||
                r.GetComponent("Volume") != null ||
                r.GetComponent("PostProcessVolume") != null ||
                n.Contains("light") ||
                n.Contains("probe") ||
                n.Contains("skybox") ||
                n.Contains("sun") ||
                n.Contains("fog"))
            {
                r.transform.SetParent(groupLighting.transform, true);
                continue;
            }

            // 7. Environment (Seluruh ruangan, dinding, lantai, furnitur, meja otopsi, dsb.)
            r.transform.SetParent(groupEnv.transform, true);
        }

        // 5. Hubungkan Player, Enemy, POV Ghost & Jumpscares
        PlayerController player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        GameControll gc = UnityEngine.Object.FindFirstObjectByType<GameControll>();
        Enemy[] enemies = UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        if (gc != null && player != null)
        {
            gc.player = player;
        }

        if (enemies != null && enemies.Length > 0)
        {
            Enemy mainEnemy = enemies[0];
            for (int i = 0; i < enemies.Length; i++)
            {
                EnsureEnemyHeadCameraStatic(enemies[i]);
                if (player != null && Vector3.Distance(enemies[i].transform.position, player.transform.position) < 15f)
                {
                    enemies[i].transform.position = new Vector3(18f, 0f, 18f);
                    enemies[i].transform.rotation = Quaternion.Euler(0f, -135f, 0f);
                }
            }

            if (gc != null)
            {
                if (!gc.enemy.Contains(mainEnemy))
                {
                    gc.enemy.Add(mainEnemy);
                }
                WireGameManagerEnemyModesStatic(gc, mainEnemy);
            }
        }

        if (player != null)
        {
            AdvancedGhostJumpScare[] jumpscares = UnityEngine.Object.FindObjectsByType<AdvancedGhostJumpScare>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Camera cam = player.GetComponentInChildren<Camera>(true);
            foreach (var js in jumpscares)
            {
                js.pemain = player.transform;
                if (cam != null) js.kameraPemain = cam.transform;
            }
        }

        // 6. Terapkan UI Horror Theme & Font
        HorrorUIThemeManager.ApplyHorrorThemeToScene();
        if (applyModernHUD)
        {
            HorrorModernHUDGenerator.ApplyToActiveScene(false);
        }

        // 7. Optimalkan seluruh Terrain di scene & pastikan Terrain 50x50 tersedia jika diminta
        if (ensureTerrain)
        {
            TerrainOptimizer.EnsureSceneHasOptimizedTerrain(sName, groupEnv.transform);
        }
        else
        {
            HorrorGraphicsManager.OptimizeAllTerrainsInScene();
        }

        // 8. Injeksi NPC Interaktif (Jika dipilih & belum ada)
        if (injectNPC)
        {
            SetupNPCInteractive(groupCharacters.transform);
        }

        // 8. Simpan Scene
        EditorSceneManager.MarkSceneDirty(targetScene);
        EditorSceneManager.SaveScene(targetScene);

        Debug.Log($"[HorrorSceneCreator] Berhasil meng-upgrade & merapikan: {targetScene.name}");
        return true;
    }

    private static void EnsureEnemyHeadCameraStatic(Enemy enm)
    {
        if (enm == null) return;
        if (enm.m_enemyHeadCamera != null) return;

        Transform camTrans = enm.transform.Find("EyesCamera") ?? enm.transform.Find("EnemyEyesCamera");
        if (camTrans == null)
        {
            Camera[] cams = enm.GetComponentsInChildren<Camera>(true);
            if (cams != null && cams.Length > 0)
            {
                camTrans = cams[0].transform;
            }
        }

        if (camTrans != null)
        {
            enm.m_enemyHeadCamera = camTrans.gameObject;
            return;
        }

        GameObject eyesRes = Resources.Load<GameObject>("Enemy/EnemyEyesCamera");
        if (eyesRes != null)
        {
            GameObject eyesCam = UnityEngine.Object.Instantiate(eyesRes);
            eyesCam.name = "EnemyEyesCamera";
            eyesCam.transform.SetParent(enm.transform, false);
            eyesCam.transform.localPosition = new Vector3(0f, 1.6f, 0.2f);
            eyesCam.transform.localRotation = Quaternion.identity;
            enm.m_enemyHeadCamera = eyesCam;
        }
    }

    private static GameObject GetOrCreateCategoryRootStatic(string name, Scene targetScene)
    {
        GameObject[] roots = targetScene.GetRootGameObjects();
        foreach (var r in roots)
        {
            if (r != null && r.name == name) return r;
        }
        GameObject go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, targetScene);
        return go;
    }

    private static void WireGameManagerEnemyModesStatic(GameControll gc, Enemy mainEnemy)
    {
        if (gc == null || gc.m_enemyModes == null || gc.m_enemyModes.Count == 0) return;

        for (int i = 0; i < gc.m_enemyModes.Count; i++)
        {
            gc.m_enemyModes[i].m_enemys = mainEnemy != null ? new Enemy[] { mainEnemy } : new Enemy[0];
        }
    }

    [MenuItem("Horror Tools/Scene/Create or Rebuild Base Template Scene")]
    public static void BuildBaseTemplateScene()
    {
        if (!File.Exists(MasterScenePath))
        {
            EditorUtility.DisplayDialog("Error", $"Master scene acuan '{MasterScenePath}' tidak ditemukan!", "OK");
            return;
        }

        string templateDir = Path.GetDirectoryName(BaseTemplateScenePath);
        if (!Directory.Exists(templateDir))
        {
            Directory.CreateDirectory(templateDir);
            AssetDatabase.Refresh();
        }

        if (File.Exists(BaseTemplateScenePath))
        {
            if (!EditorUtility.DisplayDialog("Konfirmasi Regenerate Base Template",
                "Scene 'Base_Horror_Template.unity' sudah ada.\n\n" +
                "Apakah Anda ingin membuat ulang dari master Sleep Paralysis?\n\n" +
                "(Objek kustom manual yang pernah Anda tambahkan di Base Template akan direset ke kondisi awal yang bersih).",
                "Ya, Buat Ulang", "Batal"))
            {
                return;
            }
            AssetDatabase.DeleteAsset(BaseTemplateScenePath);
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        bool copied = AssetDatabase.CopyAsset(MasterScenePath, BaseTemplateScenePath);
        if (!copied)
        {
            EditorUtility.DisplayDialog("Error", "Gagal menyalin master scene ke Base Template!", "OK");
            return;
        }

        AssetDatabase.Refresh();

        Scene templateScene = EditorSceneManager.OpenScene(BaseTemplateScenePath, OpenSceneMode.Single);
        if (!templateScene.IsValid())
        {
            EditorUtility.DisplayDialog("Error", "Gagal membuka Base Template Scene hasil salinan!", "OK");
            return;
        }

        var window = GetWindow<HorrorSceneCreatorWindow>("Horror Scene Creator");
        window.ProcessAndSanitizeSleepParalysisScene(templateScene);
        window.SetupAtmosphereAndLighting();

        // Pastikan Base Template memiliki Terrain 50x50 yang teroptimasi
        GameObject envFolder = GameObject.Find("--- [7. ENVIRONMENT (EDIT HERE)] ---");
        TerrainOptimizer.EnsureSceneHasOptimizedTerrain("Base_Template", envFolder != null ? envFolder.transform : null);

        EditorSceneManager.MarkSceneDirty(templateScene);
        EditorSceneManager.SaveScene(templateScene);

        EditorUtility.DisplayDialog("Sukses!",
            "Base Template Scene ('Base_Horror_Template.unity') BERHASIL DIBUAT!\n\n" +
            "Lokasi: Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity\n\n" +
            "• Bersih dari ruangan/rumah lama Sleep Paralysis.\n" +
            "• Tersusun rapi dalam 7 Kategori Root.\n" +
            "• Kapan pun Anda ingin menambah fitur baru, buka scene ini, tambahkan komponennya, dan simpan. " +
            "Semua scene yang digenerate di masa depan akan otomatis mewarisi fitur tersebut!",
            "Mantap!");
    }

    private static void TryBakeNavMesh()
    {
        try
        {
            var nmsType = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation") 
                       ?? Type.GetType("UnityEngine.AI.NavMeshSurface, Unity.AI.Navigation")
                       ?? Type.GetType("NavMeshSurface");

            if (nmsType != null)
            {
                var surfaces = UnityEngine.Object.FindObjectsByType(nmsType, FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (surfaces != null && surfaces.Length > 0)
                {
                    var buildMethod = nmsType.GetMethod("BuildNavMesh", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                    if (buildMethod != null)
                    {
                        foreach (var surface in surfaces)
                        {
                            buildMethod.Invoke(surface, null);
                        }
                        Debug.Log("[HorrorSceneCreator] NavMeshSurface berhasil di-bake otomatis!");
                        return;
                    }
                }
            }

            var navMeshBuilderType = Type.GetType("UnityEditor.AI.NavMeshBuilder, UnityEditor");
            if (navMeshBuilderType != null)
            {
                var buildMethod = navMeshBuilderType.GetMethod("BuildNavMesh", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (buildMethod != null)
                {
                    buildMethod.Invoke(null, null);
                    Debug.Log("[HorrorSceneCreator] NavMesh berhasil di-bake otomatis!");
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[HorrorSceneCreator] NavMesh auto-bake warning: " + ex.Message);
        }
    }
}
#endif
