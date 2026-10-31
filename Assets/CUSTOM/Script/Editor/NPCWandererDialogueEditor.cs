#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NPCWandererDialogue))]
public class NPCWandererDialogueEditor : Editor
{
    public override void OnInspectorGUI()
    {
        NPCWandererDialogue npc = (NPCWandererDialogue)target;

        serializedObject.Update();

        EditorGUILayout.Space(5);
        EditorGUILayout.HelpBox("Sistem NPC Patroli & Dialog Dinamis.\nCentang 'useWaypoints' untuk rute tetap, atau matikan untuk jalan acak.", MessageType.Info);
        EditorGUILayout.Space(5);

        // Movement Mode
        EditorGUILayout.LabelField("Mode Pergerakan", EditorStyles.boldLabel);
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
#endif
