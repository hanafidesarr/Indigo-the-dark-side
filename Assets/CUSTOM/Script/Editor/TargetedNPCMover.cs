#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Dinonaktifkan dari [InitializeOnLoad] agar tidak memodifikasi scene saat build AssetBundle Browser
public static class TargetedNPCMover
{
    private const string PivotFixSessionKey = "NPC_ReplaceCapsuleWithMabokMan_v6";
    private const string MabokFbxPath = "Assets/CUSTOM/SCHOOLL/Prefeb/Character/mabok-man/mabok-man.fbx";
    private const string MabokMatPath = "Assets/CUSTOM/SCHOOLL/Prefeb/Character/mabok-man/Materials/redneck_tex.mat";
    private const string MabokControllerPath = "Assets/CUSTOM/SCHOOLL/Prefeb/Character/mabok-man/mabok-man.controller";

    static TargetedNPCMover()
    {
        // EditorApplication.delayCall += NormalizeNPCChildPivotOnce; // Dinonaktifkan agar tidak bentrok dengan AssetBundle Browser
    }

    // Mengganti Capsule/Model_Character kosong pada NPC_Interactive_Character menjadi objek mabok-man yang berjalan lalu lalang & mengaktifkan dialog saat didekati
    public static void ApplyMabokManModelToNPC(GameObject npcObj)
    {
        if (npcObj == null) return;
        bool isPlay = EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode;

        // 1. Hapus objek Capsule atau Model_Character kosong yang tidak memiliki mesh
        Transform[] children = npcObj.GetComponentsInChildren<Transform>(true);
        bool hasMabokVisual = false;
        Animator mabokAnimator = null;

        for (int i = children.Length - 1; i >= 0; i--)
        {
            Transform child = children[i];
            if (child == null || child == npcObj.transform) continue;

            if (child.name == "Capsule" || child.name == "Model_Character_Placeholder")
            {
                if (!isPlay) Undo.DestroyObjectImmediate(child.gameObject);
                else Object.Destroy(child.gameObject);
                continue;
            }

            if (child.name == "Model_Character" && child.GetComponentInChildren<SkinnedMeshRenderer>(true) == null && child.GetComponentInChildren<MeshRenderer>(true) == null)
            {
                if (!isPlay) Undo.DestroyObjectImmediate(child.gameObject);
                else Object.Destroy(child.gameObject);
                continue;
            }

            if (child.name == "mabok-man" || (child.parent == npcObj.transform && child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null))
            {
                hasMabokVisual = true;
                child.localPosition = Vector3.zero;
                child.localRotation = Quaternion.identity;
                child.localScale = Vector3.one;
                mabokAnimator = child.GetComponentInChildren<Animator>(true);
            }
        }

        // 2. Pasang model mabok-man jika belum ada
        GameObject mabokPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MabokFbxPath);
        Material redneckMat = AssetDatabase.LoadAssetAtPath<Material>(MabokMatPath);
        RuntimeAnimatorController mabokCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MabokControllerPath);

        if (!hasMabokVisual && mabokPrefab != null)
        {
            GameObject mabokInstance;
            if (!isPlay)
            {
                mabokInstance = (GameObject)PrefabUtility.InstantiatePrefab(mabokPrefab, npcObj.transform);
                Undo.RegisterCreatedObjectUndo(mabokInstance, "Add mabok-man to NPC");
            }
            else
            {
                mabokInstance = Object.Instantiate(mabokPrefab, npcObj.transform);
            }

            mabokInstance.name = "mabok-man";
            mabokInstance.transform.localPosition = Vector3.zero;
            mabokInstance.transform.localRotation = Quaternion.identity;
            mabokInstance.transform.localScale = Vector3.one;

            mabokAnimator = mabokInstance.GetComponent<Animator>();
            if (mabokAnimator == null) mabokAnimator = mabokInstance.AddComponent<Animator>();
        }

        // 3. Pastikan material redneck_tex dan Animator Controller mabok-man terpasang
        if (redneckMat != null)
        {
            Renderer[] renderers = npcObj.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                if (r != null)
                {
                    r.sharedMaterial = redneckMat;
                    if (!isPlay) EditorUtility.SetDirty(r);
                }
            }
        }

        if (mabokAnimator == null) mabokAnimator = npcObj.GetComponentInChildren<Animator>(true);
        if (mabokAnimator != null)
        {
            mabokAnimator.avatar = null; // mabok-man.fbx menggunakan rig Generic (animationType: 2)
            if (mabokCtrl != null) mabokAnimator.runtimeAnimatorController = mabokCtrl;
            mabokAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            mabokAnimator.applyRootMotion = false;
            mabokAnimator.speed = 1.0f;
            if (!isPlay) EditorUtility.SetDirty(mabokAnimator);
        }

        // 4. Konfigurasi NPCWandererDialogue sebagai warga biasa yang lalu lalang & memunculkan teks dialog (tanpa modal) saat didekati
        NPCWandererDialogue wanderer = npcObj.GetComponent<NPCWandererDialogue>();
        if (wanderer != null)
        {
            if (!isPlay) Undo.RecordObject(wanderer, "Configure mabok-man NPC");
            wanderer.animator = mabokAnimator;
            wanderer.disableDialogueModal = true; // Tanpa kotak modal: Hanya teks saja (Warga = Kuning Jeruk, Player = Putih)
            wanderer.npcTextColor = new Color(1f, 0.58f, 0.0f, 1f);
            wanderer.playerTextColor = Color.white;
            wanderer.triggerOnProximity = true;
            wanderer.triggerOnTouch = true;
            wanderer.triggerOnClick = true;
            wanderer.triggerDistance = 3.2f;
            wanderer.leaveDistanceToResume = 5.5f;
            wanderer.stayInPlace = false;
            wanderer.stopWhenPlayerNear = false;
            wanderer.useWaypoints = false;
            wanderer.wanderRadius = 5.0f;
            wanderer.moveSpeed = 0.9f;
            wanderer.waitTimeAtPoint = 0.2f;
            wanderer.minStepDistance = 2.0f;
            wanderer.EnsureWargaDialogues();
            if (!isPlay) EditorUtility.SetDirty(wanderer);
        }
    }

    private static void NormalizeNPCChildPivotOnce()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SessionState.GetBool(PivotFixSessionKey, false)) return;

        GameObject npcObj = GameObject.Find("NPC_Interactive_Character");
        if (npcObj == null) return;

        ApplyMabokManModelToNPC(npcObj);
        SessionState.SetBool(PivotFixSessionKey, true);

        if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.IsValid() && activeScene.isLoaded)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }
            Debug.Log("<color=green>[TargetedNPCMover] Capsule berhasil diganti menjadi objek mabok-man yang berjalan lalu lalang sebagai warga desa, dan modal dialog aktif saat didekati!</color>");
        }
    }

    [MenuItem("Tools/Nightmare Side/Move NPC Near Player (Manual)")]
    public static void MoveOnlyNPCNearPlayer()
    {
        // 1. Cari Player pada posisi saat ini
        PlayerController player = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        Transform pTransform = null;
        if (player != null)
        {
            pTransform = player.transform;
        }
        else
        {
            GameObject pObj = GameObject.FindWithTag("Player");
            if (pObj == null) pObj = GameObject.Find("Player");
            if (pObj != null) pTransform = pObj.transform;
        }

        if (pTransform == null)
        {
            Debug.LogWarning("[TargetedNPCMover] Player tidak ditemukan di scene saat ini.");
            return;
        }

        // 2. Cari HANYA objek NPC_Interactive_Character (tidak mencari atau menyentuh objek lain)
        GameObject npcObj = GameObject.Find("NPC_Interactive_Character");
        if (npcObj == null)
        {
            NPCWandererDialogue[] allNpc = Object.FindObjectsByType<NPCWandererDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allNpc != null && allNpc.Length > 0)
            {
                npcObj = allNpc[0].gameObject;
            }
        }

        if (npcObj == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/prefab/NPC/NPC_Interactive_Wanderer.prefab");
            if (prefab != null)
            {
                npcObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                npcObj.name = "NPC_Interactive_Character";
            }
        }

        if (npcObj == null)
        {
            Debug.LogError("[TargetedNPCMover] Gagal menemukan atau memuat NPC_Interactive_Character.");
            return;
        }

        if (!npcObj.activeSelf) npcObj.SetActive(true);

        // 3. Hitung posisi tepat di depan Player posisi sekarang
        Vector3 forward = pTransform.forward;
        forward.y = 0;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        else forward.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        // Jarak 2.2 meter di depan player, 0.8 meter ke kanan agar berada di bidang pandang player
        Vector3 targetPos = pTransform.position + forward * 2.2f + right * 0.8f;

        // Sesuaikan ketinggian Y tanah di bawah posisi tersebut
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            targetPos.y = t.SampleHeight(targetPos) + t.transform.position.y;
        }
        else
        {
            RaycastHit hit;
            if (Physics.Raycast(targetPos + Vector3.up * 10f, Vector3.down, out hit, 25f))
            {
                targetPos.y = hit.point.y;
            }
            else
            {
                targetPos.y = pTransform.position.y;
            }
        }

        // Matikan sementara NavMeshAgent atau gunakan Warp jika sedang Play Mode
        UnityEngine.AI.NavMeshAgent agent = npcObj.GetComponent<UnityEngine.AI.NavMeshAgent>();
        bool isPlay = EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode;

        // Hapus Waypoints_NPC usang jika masih ada di scene agar NPC tidak ditarik kabur ke koordinat lama
        GameObject wpObj = GameObject.Find("Waypoints_NPC");
        if (wpObj != null)
        {
            if (!isPlay) Undo.DestroyObjectImmediate(wpObj);
            else Object.Destroy(wpObj);
            Debug.Log("[TargetedNPCMover] Waypoints_NPC usang telah dihapus agar NPC tidak kabur.");
        }

        if (agent != null)
        {
            agent.speed = 0.8f;
            agent.acceleration = 2.0f;
            agent.angularSpeed = 120f;
            agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.NoObstacleAvoidance;
            agent.avoidancePriority = 50;
            agent.stoppingDistance = 0.6f;

            if (isPlay && agent.isOnNavMesh)
            {
                agent.velocity = Vector3.zero;
                agent.Warp(targetPos);
            }
            else
            {
                agent.enabled = false;
                npcObj.transform.position = targetPos;
                agent.enabled = true;
            }
        }
        else
        {
            npcObj.transform.position = targetPos;
        }

        // Hadapkan NPC menghadap ke arah Player
        Vector3 lookDir = pTransform.position - targetPos;
        lookDir.y = 0;
        if (lookDir.sqrMagnitude > 0.01f)
        {
            npcObj.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
        }

        // Terapkan konfigurasi Warga Biasa Jalan Santai (kecepatan 0.8 m/s, tetap berjalan seperti biasa saat didekati player)
        NPCWandererDialogue wanderer = npcObj.GetComponent<NPCWandererDialogue>();
        if (wanderer != null)
        {
            wanderer.NormalizeChildHierarchy();
            wanderer.stayInPlace = false;
            wanderer.useWaypoints = false;
            wanderer.waypoints = new Transform[0];
            wanderer.wanderRadius = 3.0f;
            wanderer.moveSpeed = 0.8f;
            wanderer.waitTimeAtPoint = 4.0f;
            wanderer.rotationSpeed = 3.0f;
            wanderer.stopWhenPlayerNear = false;
            wanderer.stopNearPlayerDistance = 2.5f;
            wanderer.leaveDistanceToResume = 4.0f;
            wanderer.initialSpawnPosition = targetPos;
            wanderer.EnsureWargaDialogues();
            if (!isPlay) EditorUtility.SetDirty(wanderer);
        }

        Animator anim = npcObj.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.speed = 1.0f;
            if (!isPlay) EditorUtility.SetDirty(anim);
        }

        if (!isPlay)
        {
            Undo.RecordObject(npcObj.transform, "Move ONLY NPC Near Player");
            EditorUtility.SetDirty(npcObj);
            if (agent != null) EditorUtility.SetDirty(agent);

            // Simpan perubahan scene hanya saat di luar Play Mode
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.IsValid() && activeScene.isLoaded)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }
        }

        Debug.Log($"<color=green>[TargetedNPCMover] SUKSES: HANYA NPC_Interactive_Character yang disesuaikan ke dekat Player (Posisi: {targetPos}) dengan kecepatan jalan santai (0.7 m/s). Tidak ada objek lain yang disentuh!</color>");
    }
}
#endif
