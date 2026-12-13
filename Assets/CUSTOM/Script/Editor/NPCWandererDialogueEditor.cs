#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NPCWandererDialogue))]
public class NPCWandererDialogueEditor : Editor
{
    public override void OnInspectorGUI()
    {
        if (target == null || serializedObject == null) return;

        NPCWandererDialogue npc = (NPCWandererDialogue)target;
        if (npc == null) return;

        serializedObject.Update();

        EditorGUILayout.Space(5);
        EditorGUILayout.HelpBox("Sistem NPC Patroli & Dialog Dinamis.\nCentang 'Tanpa Modal (Hanya Teks Subtitle)' agar dialog tampil sebagai teks saja (Warga = Kuning Jeruk, Player = Putih).", MessageType.Info);
        EditorGUILayout.Space(5);

        // Modal / Subtitle Toggle
        EditorGUILayout.LabelField("Pengaturan Tampilan Dialog", EditorStyles.boldLabel);
        SerializedProperty disableModalProp = serializedObject.FindProperty("disableDialogueModal");
        if (disableModalProp != null)
        {
            EditorGUILayout.PropertyField(disableModalProp, new GUIContent("Tanpa Modal / Hanya Teks Subtitle (Checkbox)"));
        }
        SerializedProperty enableTypingProp = serializedObject.FindProperty("enableTypingEffect");
        if (enableTypingProp != null)
        {
            EditorGUILayout.PropertyField(enableTypingProp, new GUIContent("Efek Mengetik / Typing (Checkbox)"));
            if (enableTypingProp.boolValue)
            {
                SerializedProperty typingSpeedProp = serializedObject.FindProperty("typingSpeed");
                if (typingSpeedProp != null)
                {
                    EditorGUILayout.PropertyField(typingSpeedProp, new GUIContent("Kecepatan Typing (detik/huruf)"));
                }
            }
        }
        SerializedProperty npcColorProp = serializedObject.FindProperty("npcTextColor");
        if (npcColorProp != null)
        {
            EditorGUILayout.PropertyField(npcColorProp, new GUIContent("Warna Teks Warga / Lawan Bicara"));
        }
        SerializedProperty playerColorProp = serializedObject.FindProperty("playerTextColor");
        if (playerColorProp != null)
        {
            EditorGUILayout.PropertyField(playerColorProp, new GUIContent("Warna Teks Player"));
        }

        EditorGUILayout.Space(5);

        // Movement Mode
        EditorGUILayout.LabelField("Mode Pergerakan", EditorStyles.boldLabel);
        SerializedProperty stayInPlaceProp = serializedObject.FindProperty("stayInPlace");
        if (stayInPlaceProp != null)
        {
            EditorGUILayout.PropertyField(stayInPlaceProp, new GUIContent("Diam di Tempat (Stay In Place)"));
        }
        SerializedProperty skipSnapProp = serializedObject.FindProperty("skipSnapToGround");
        if (skipSnapProp != null)
        {
            EditorGUILayout.PropertyField(skipSnapProp, new GUIContent("Jangan Tarik ke Tanah (Duduk di Gubuk/Kursi)"));
        }

        SerializedProperty useWaypointsProp = serializedObject.FindProperty("useWaypoints");
        EditorGUILayout.PropertyField(useWaypointsProp, new GUIContent("Gunakan Waypoints? (Checkbox)"));

        if (useWaypointsProp.boolValue)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("waypoints"), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("loopWaypoints"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("waypointStoppingDistance"));
        }
        else
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("wanderRadius"), new GUIContent("Radius Jalan Acak (Wander)"));
        }

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Kecepatan & Perilaku", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("moveSpeed"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("waitTimeAtPoint"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("rotationSpeed"));

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Animasi & Model", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("animator"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("walkBoolParameter"));
        SerializedProperty walkAnimSpeedProp = serializedObject.FindProperty("walkAnimSpeed");
        if (walkAnimSpeedProp != null)
        {
            EditorGUILayout.PropertyField(walkAnimSpeedProp, new GUIContent("Kecepatan Animasi Jalan"));
        }

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Deteksi Pemain & Trigger", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("triggerDistance"), new GUIContent("Jarak Deteksi Otomatis"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("triggerOnProximity"), new GUIContent("Trigger Dekat"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("triggerOnTouch"), new GUIContent("Trigger Sentuh (Collider)"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("triggerOnClick"), new GUIContent("Trigger Klik / Tap"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("dialogueCooldown"), new GUIContent("Cooldown Dialog (detik)"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("leaveDistanceToResume"), new GUIContent("Jarak Menjauh"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("playerTransform"));

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Menatap Pemain", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("lookAtPlayerWhileTalking"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("lookAtTurnSpeed"));

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Dialog Dinamis (UIObjectPopup)", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("sequenceMode"), new GUIContent("Mode Urutan Dialog"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("dialogues"), true);

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Audio & Event", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("audioSource"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("onDialogueStart"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("onDialogueEnd"));

        serializedObject.ApplyModifiedProperties();

        if (Application.isPlaying)
        {
            EditorGUILayout.Space(10);
            if (GUILayout.Button("Uji Coba Dialog Sekarang (Play Mode)", GUILayout.Height(30)))
            {
                npc.TriggerDialogue();
            }
        }
    }
}

[InitializeOnLoad]
public static class KarhutlaEditorVillageNPCSync
{
    static KarhutlaEditorVillageNPCSync()
    {
        EditorApplication.delayCall += RunSync;
        UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += RunSync;
    }

    private static void RunSync()
    {
        if (Application.isPlaying) return;
        KarhutlaStoryPrologue[] instances = Object.FindObjectsByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < instances.Length; i++)
        {
            if (instances[i] != null && instances[i].gameObject.scene.IsValid() && instances[i].gameObject.scene.isLoaded)
            {
                instances[i].EnsureAllVillageNPCsInEditor();
            }
        }
    }
}
#endif
