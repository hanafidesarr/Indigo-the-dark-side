#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public static class NPCChildBuilder
{
    private const string PREFAB_PATH = "Assets/CUSTOM/prefab/NPC/NPC_Child_Wanderer.prefab";
    private const string CONTROLLER_PATH = "Assets/CUSTOM/prefab/NPC/NPC_Child_Controller.controller";
    private const string MAN_FBX_PATH = "Assets/CUSTOM/prefab/Man/man.fbx";
    private const string GIGGLE_AUDIO_PATH = "Assets/CUSTOM/SCHOOLL/Voice/hehe-smile-girl-calm.mp3";

    [MenuItem("Tools/Nightmare Side/Build NPC Child Prefab", priority = 200)]
    public static GameObject BuildPrefab()
    {
        // 1. Create root GameObject
        GameObject root = new GameObject("NPC_Child_Wanderer");

        // 2. Add CapsuleCollider
        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 0.75f, 0);
        col.radius = 0.4f;
        col.height = 1.5f;
        col.isTrigger = true;

        // 3. Add NavMeshAgent
        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        agent.height = 1.5f;
        agent.radius = 0.35f;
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

        // 5. Add Child Model
        GameObject manPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MAN_FBX_PATH);
        GameObject modelInstance = null;
        if (manPrefab != null)
        {
            modelInstance = Object.Instantiate(manPrefab, root.transform);
            modelInstance.name = "Model_Child";
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.identity;
            modelInstance.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
        }
        else
        {
            // Fallback capsule visual if FBX not loaded
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Model_Child_Placeholder";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0, 0.75f, 0);
            body.transform.localScale = new Vector3(0.5f, 0.75f, 0.5f);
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
        wanderer.triggerOnProximity = true;
        wanderer.triggerOnTouch = true;
        wanderer.triggerOnClick = true;
        wanderer.dialogueCooldown = 4f;
        wanderer.leaveDistanceToResume = 4.5f;
        wanderer.lookAtPlayerWhileTalking = true;
        wanderer.lookAtTurnSpeed = 6f;
        wanderer.audioSource = audio;
        wanderer.sequenceMode = NPCWandererDialogue.DialogueSequence.Sequential;

        AudioClip voiceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(GIGGLE_AUDIO_PATH);

        wanderer.dialogues = new List<NPCWandererDialogue.DialogueLine>
        {
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Anak Kecil",
                speechText = "Kakak... kenapa kamarku gelap sekali? Di mana Ibu...?",
                playerThought = "Anak kecil? Kenapa ada anak kecil di tempat terkutuk seperti ini...?",
                voiceClip = voiceClip
            },
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Anak Kecil",
                speechText = "Jangan lihat ke sudut ruangan... ada yang tidak bernapas terus memperhatikan kita...",
                playerThought = "Bulu kudukku merinding... dia melihat sesuatu yang tidak kulihat.",
                voiceClip = voiceClip
            },
            new NPCWandererDialogue.DialogueLine
            {
                speakerName = "Anak Kecil",
                speechText = "Tolong temani aku mencari bonekaku... jangan tinggalkan aku sendirian...",
                playerThought = "Aku harus segera mencari jalan keluar dari sini.",
                voiceClip = voiceClip
            }
        };

        // 8. Save as Prefab
        System.IO.Directory.CreateDirectory("Assets/CUSTOM/prefab/NPC");
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[NPCChildBuilder] Sukses membuat Prefab NPC di: {PREFAB_PATH}");
        return savedPrefab;
    }

    [MenuItem("Tools/Nightmare Side/Deploy NPC Anak Kecil to Base & Sleep Paralysis", priority = 201)]
    public static void DeployNPCToScenes()
    {
        // 1. Ensure Prefab exists
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        if (prefab == null)
        {
            prefab = BuildPrefab();
        }

        // 2. Deploy to Base_Horror_Template
        string baseScenePath = "Assets/CUSTOM/Scenes/Templates/Base_Horror_Template.unity";
        DeployToSpecificScene(baseScenePath, new Vector3(0f, 0f, 2f), true);

        // 3. Deploy to Sleep_Paralysis
        string sleepScenePath = "Assets/CUSTOM/Scenes/Sleep_Paralysis/Sleep_Paralysis.unity";
        DeployToSpecificScene(sleepScenePath, new Vector3(-1f, 0.1f, -4f), false);

        Debug.Log("[NPCChildBuilder] Selesai mendeploy NPC Anak Kecil ke Base Scene dan Sleep Paralysis!");
    }

    [MenuItem("GameObject/Nightmare Side/NPC Anak Kecil (Wanderer & Dialog)", false, 10)]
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
        instance.name = "NPC_Anak_Kecil";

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

        Undo.RegisterCreatedObjectUndo(instance, "Create NPC Anak Kecil");
        Selection.activeObject = instance;
    }

    private static void DeployToSpecificScene(string scenePath, Vector3 localSpawnPos, bool createWaypoints)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[NPCChildBuilder] Gagal membuka scene: {scenePath}");
            return;
        }

        // Find [5. INTERACTION & PROPS] or root
        Transform parentFolder = null;
        GameObject[] rootObjects = scene.GetRootGameObjects();
        foreach (var go in rootObjects)
        {
            if (go.name.Contains("[5. INTERACTION & PROPS]") || go.name.Contains("PROPS") || go.name.Contains("INTERACTION"))
            {
                parentFolder = go.transform;
                break;
            }
        }

        // Check if NPC already exists
        NPCWandererDialogue existingNPC = Object.FindFirstObjectByType<NPCWandererDialogue>();
        if (existingNPC != null)
        {
            Debug.Log($"[NPCChildBuilder] NPC Anak Kecil sudah ada di scene {scene.name}. Memperbarui konfigurasi...");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        if (prefab == null) return;

        GameObject npcInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        npcInstance.name = "NPC_Anak_Kecil";
        if (parentFolder != null)
        {
            npcInstance.transform.SetParent(parentFolder);
        }
        npcInstance.transform.position = localSpawnPos;

        NPCWandererDialogue wanderer = npcInstance.GetComponent<NPCWandererDialogue>();

        if (createWaypoints && wanderer != null)
        {
            // Create Waypoints Container
            GameObject wpParent = new GameObject("Waypoints_Anak_Kecil");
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
        Debug.Log($"[NPCChildBuilder] Sukses menambahkan NPC Anak Kecil ke {scene.name}");
    }
}
#endif
