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
    private const string MovePlayerPetaniGubukPrefKey = "NSN_Karthulia_MovePlayerBackToPetaniGubuk_v1";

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

        if (!needRegularDoors && kepalaDesaTr == null && !needMovePlayer)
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

        // 3. One-shot: Kembalikan Player ke dekat Gubuk Sawah Petani
        if (needMovePlayer && TryMovePlayerNearPetaniGubuk(allTransforms))
        {
            EditorPrefs.SetBool(MovePlayerPetaniGubukPrefKey, true);
            modified = true;
        }

        if (modified)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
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

        // Cari Gubuk_Sawah_Petani / NPC_Interactive_Character_petani untuk arah hadap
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

        Undo.RecordObject(playerTr, "Move Player Back Near Petani Gubuk");
        playerTr.position = targetPos;

        Vector3 lookDir = lookTarget - targetPos;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f)
            playerTr.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);

        EditorUtility.SetDirty(playerTr);
        Debug.Log(LogPrefix + $"Player berhasil dikembalikan ke dekat gubuk petani di {targetPos} & scene disimpan!");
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
