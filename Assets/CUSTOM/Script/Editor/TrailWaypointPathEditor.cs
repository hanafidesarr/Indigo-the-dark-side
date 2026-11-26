#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

[CustomEditor(typeof(TrailWaypointPath))]
public class TrailWaypointPathEditor : Editor
{
    private TrailWaypointPath path;

    private void OnEnable()
    {
        path = (TrailWaypointPath)target;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        List<Transform> waypoints = path.GetWaypoints();

        // Banner Status
        EditorGUILayout.Space(5);
        EditorGUILayout.HelpBox(
            $"=== WAYPOINT TRAIL PATH GENERATOR ===\n" +
            $"• Jumlah Waypoints: {waypoints.Count} titik\n" +
            $"• Lebar Jalan: {path.pathWidth} meter\n" +
            $"• Status: {(waypoints.Count >= 2 ? "Siap Di-generate!" : "Tambahkan minimal 2 titik waypoint")}",
            waypoints.Count >= 2 ? MessageType.Info : MessageType.Warning);

        EditorGUILayout.Space(5);

        // Properties bawaan
        DrawDefaultInspector();

        EditorGUILayout.Space(10);

        // Tombol Tambah Waypoint
        GUI.backgroundColor = new Color(0.3f, 0.7f, 1.0f);
        if (GUILayout.Button("+ Tambah Titik Waypoint Baru (Di Scene View)", GUILayout.Height(32)))
        {
            Transform newWp = path.AddWaypoint();
            Selection.activeGameObject = newWp.gameObject;
            SceneView.RepaintAll();
        }

        // Tombol Snap Ground
        GUI.backgroundColor = new Color(1.0f, 0.9f, 0.4f);
        if (GUILayout.Button("Snap Semua Titik Waypoint ke Permukaan Tanah", GUILayout.Height(26)))
        {
            path.SnapAllWaypointsToTerrain();
            SceneView.RepaintAll();
        }

        EditorGUILayout.Space(10);

        // Tombol Eksekusi Utama (Generate)
        GUI.backgroundColor = new Color(0.2f, 0.9f, 0.35f);
        if (GUILayout.Button("★ BANGUN PAGAR & COLLIDER KIRI-KANAN ★", GUILayout.Height(40)))
        {
            path.GenerateBoundaries();
            EditorUtility.SetDirty(path);
            SceneView.RepaintAll();
        }

        EditorGUILayout.Space(5);

        // Tombol Clear
        GUI.backgroundColor = new Color(1.0f, 0.35f, 0.35f);
        if (GUILayout.Button("Bersihkan Pagar & Collider Hasil Generate", GUILayout.Height(28)))
        {
            if (EditorUtility.DisplayDialog("Konfirmasi", "Apakah Anda yakin ingin menghapus seluruh pagar dan collider hasil generate pada jalur ini?", "Ya, Hapus", "Batal"))
            {
                path.ClearGeneratedBoundaries();
                EditorUtility.SetDirty(path);
                SceneView.RepaintAll();
            }
        }

        GUI.backgroundColor = Color.white;
        serializedObject.ApplyModifiedProperties();
    }

    private void OnSceneGUI()
    {
        if (path == null) return;

        List<Transform> waypoints = path.GetWaypoints();
        if (waypoints == null) return;

        GUIStyle labelStyle = new GUIStyle();
        labelStyle.normal.textColor = Color.yellow;
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.fontSize = 13;

        for (int i = 0; i < waypoints.Count; i++)
        {
            Transform wp = waypoints[i];
            if (wp == null) continue;

            // Gambar Label Nomor
            Handles.Label(wp.position + Vector3.up * 1.0f, $"WP {i + 1}", labelStyle);

            // Handle Posisi untuk memindah langsung di Scene View
            EditorGUI.BeginChangeCheck();
            Vector3 newTargetPos = Handles.PositionHandle(wp.position, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(wp, $"Move Waypoint {i + 1}");
                wp.position = newTargetPos;
                EditorUtility.SetDirty(wp);
            }
        }
    }
}
#endif
