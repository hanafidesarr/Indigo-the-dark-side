#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public static class NPCSystemBuilder
{
    public const string PREFAB_PATH = "Assets/CUSTOM/prefab/NPC/NPC_Interactive_Wanderer.prefab";
    public const string CONTROLLER_PATH = "Assets/CUSTOM/prefab/NPC/NPC_Humanoid_Controller.controller";
    private const string MAN_FBX_PATH = "Assets/CUSTOM/prefab/Man/man.fbx";
    private const string SFX_AUDIO_PATH = "Assets/CUSTOM/SCHOOLL/Voice/hehe-smile-girl-calm.mp3";

    [MenuItem("Tools/Nightmare Side/Build NPC Interactive Prefab", priority = 200)]
    public static GameObject BuildPrefab()
    {
        // 1. Create root GameObject
        GameObject root = new GameObject("NPC_Interactive_Wanderer");

        // 2. Add CapsuleCollider
        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 0.85f, 0);
        col.radius = 0.45f;
        col.height = 1.7f;
        col.isTrigger = true;

        // 3. Add NavMeshAgent
        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        agent.height = 1.7f;
        agent.radius = 0.4f;
        agent.speed = 1.5f;
        agent.angularSpeed = 360f;
        agent.stoppingDistance = 0.6f;
        agent.acceleration = 8f;

        // 4. Add AudioSource
        AudioSource audio = root.AddComponent<AudioSource>();
        audio.spatialBlend = 1f; // 3D sound
        audio.minDistance = 1f;
        audio.maxDistance = 14f;
        audio.playOnAwake = false;

        // 5. Add Visual Model
        GameObject manPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MAN_FBX_PATH);
        GameObject modelInstance = null;
        if (manPrefab != null)
        {
            modelInstance = Object.Instantiate(manPrefab, root.transform);
            modelInstance.name = "Model_Character";
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.identity;
            modelInstance.transform.localScale = Vector3.one;
        }
        else
        {
            // Fallback capsule visual if FBX not loaded
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Model_Character_Placeholder";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0, 0.85f, 0);
            body.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
        }

        // 6. Setup Animator
        Animator anim = root.GetComponentInChildren<Animator>();
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CONTROLLER_PATH);
        if (anim != null && controller != null)
        {
            anim.runtimeAnimatorController = controller;
        }

        // 7. Add & Configure NPCWandererDialogue
        NPCWandererDialogue wanderer = root.AddComponent<NPCWandererDialogue>();
        wanderer.useWaypoints = false;
        wanderer.wanderRadius = 6f;
        wanderer.moveSpeed = 1.5f;
        wanderer.waitTimeAtPoint = 2.5f;
        wanderer.animator = anim;
        wanderer.walkBoolParameter = "Walk";
        wanderer.triggerDistance = 2.8f;
        wanderer.triggerOnProximity = false;
        wanderer.triggerOnTouch = false;
        wanderer.triggerOnClick = true;
        wanderer.dialogueCooldown = 4f;
        wanderer.leaveDistanceToResume = 4.5f;
        wanderer.lookAtPlayerWhileTalking = true;
        wanderer.lookAtTurnSpeed = 6f;
        wanderer.audioSource = audio;
        wanderer.sequenceMode = NPCWandererDialogue.DialogueSequence.Sequential;

        AudioClip voiceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SFX_AUDIO_PATH);

        wanderer.dialogues = new List<NPCWandererDialogue.DialogueLine>
        {
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Sosok Misterius",
                speechText = "Tolong... tempat ini sangat dingin dan membingungkan... jangan tinggalkan aku...",
                playerThought = "Ada orang di sini? Siapa dia sebenarnya...?",
                voiceClip = voiceClip
            },
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Sosok Misterius",
                speechText = "Jangan lihat ke sudut ruangan... ada yang tidak bernapas terus memperhatikan kita...",
                playerThought = "Bulu kudukku merinding... dia melihat sesuatu yang tidak kulihat.",
                voiceClip = voiceClip
            },
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Sosok Misterius",
                speechText = "Kumpulkan semua petunjuk dan kunci... sebelum makhluk itu menemukan kita...",
                playerThought = "Aku harus segera mencari jalan keluar dari sini secepatnya.",
                voiceClip = voiceClip
            }
        };

        // 8. Save as Prefab
        System.IO.Directory.CreateDirectory("Assets/CUSTOM/prefab/NPC");
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[NPCSystemBuilder] Sukses membuat Prefab NPC Interaktif di: {PREFAB_PATH}");
        return savedPrefab;
    }

    [MenuItem("Tools/Nightmare Side/Deploy NPC Interactive to Base & Sleep Paralysis", priority = 201)]
    public static void DeployNPCToScenes()
    {
        // 1. Ensure Prefab exists
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        if (prefab == null)
        {
            prefab = BuildPrefab();
        }

        // 2. Deploy to Base_Horror_Template (di depan player (-307.88, 1.08, -99.3))
        string baseScenePath = "Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity";
        DeployToSpecificScene(baseScenePath, new Vector3(-305.38f, 1.08f, -99.3f), false);

        // 3. Deploy to Sleep_Paralysis (di depan player (-307.88, 1.08, -99.3))
        string sleepScenePath = "Assets/CUSTOM/Scenes/Sleep_Paralysis/Sleep_Paralysis.unity";
        DeployToSpecificScene(sleepScenePath, new Vector3(-305.38f, 1.08f, -99.3f), false);

        Debug.Log("[NPCSystemBuilder] Selesai mendeploy NPC Interaktif ke Base Scene dan Sleep Paralysis!");
    }

    [MenuItem("GameObject/Nightmare Side/NPC Interactive (Wanderer & Dialog)", false, 10)]
    public static void SpawnNPCInCurrentScene(MenuCommand menuCommand)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        if (prefab == null)
        {
            prefab = BuildPrefab();
        }

        if (prefab == null) return;

        GameObject context = menuCommand.context as GameObject;
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = "NPC_Interactive_Character";

        if (context != null)
        {
            GameObjectUtility.SetParentAndAlign(instance, context);
        }
        else
        {
            if (SceneView.lastActiveSceneView != null)
            {
                instance.transform.position = SceneView.lastActiveSceneView.pivot;
            }
        }

        Undo.RegisterCreatedObjectUndo(instance, "Create NPC Interactive");
        Selection.activeObject = instance;
    }

    private static void DeployToSpecificScene(string scenePath, Vector3 localSpawnPos, bool createWaypoints)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[NPCSystemBuilder] Gagal membuka scene: {scenePath}");
            return;
        }

        // Find [2. CHARACTERS & ENEMIES] or [5. INTERACTION & PROPS] or root
        Transform parentFolder = null;
        GameObject[] rootObjects = scene.GetRootGameObjects();
        foreach (var go in rootObjects)
        {
            if (go.name.Contains("CHARACTERS") || go.name.Contains("INTERACTION") || go.name.Contains("PROPS"))
            {
                parentFolder = go.transform;
                break;
            }
        }

        // Check if NPC already exists
        NPCWandererDialogue existingNPC = Object.FindFirstObjectByType<NPCWandererDialogue>();
        if (existingNPC != null)
        {
            Debug.Log($"[NPCSystemBuilder] NPC Interaktif sudah ada di scene {scene.name}. Memperbarui konfigurasi...");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        if (prefab == null) return;

        GameObject npcInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        npcInstance.name = "NPC_Interactive_Character";
        if (parentFolder != null)
        {
            npcInstance.transform.SetParent(parentFolder);
        }
        npcInstance.transform.position = localSpawnPos;

        NPCWandererDialogue wanderer = npcInstance.GetComponent<NPCWandererDialogue>();

        if (createWaypoints && wanderer != null)
        {
            // Create Waypoints Container
            GameObject wpParent = new GameObject("Waypoints_NPC");
            if (parentFolder != null) wpParent.transform.SetParent(parentFolder);
            wpParent.transform.position = localSpawnPos;

            Transform[] wps = new Transform[3];
            Vector3[] offsets = new Vector3[]
            {
                new Vector3(0, 0, 0),
                new Vector3(3f, 0, 2f),
                new Vector3(-2f, 0, 3f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject wp = new GameObject($"Waypoint_{i + 1}");
                wp.transform.SetParent(wpParent.transform);
                wp.transform.position = localSpawnPos + offsets[i];
                wps[i] = wp.transform;
            }

            wanderer.useWaypoints = true;
            wanderer.waypoints = wps;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[NPCSystemBuilder] Sukses menambahkan NPC Interaktif ke {scene.name}");
    }
}
#endif
