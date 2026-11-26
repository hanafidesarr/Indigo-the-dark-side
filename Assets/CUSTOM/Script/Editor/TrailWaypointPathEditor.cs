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
            $"=== WAYPOINT TRAIL & BRANCH GENERATOR ===\n" +
            $"• Waypoints Utama: {waypoints.Count} titik\n" +
            $"• Cabang Pertigaan: {path.branches.Count} cabang\n" +
            $"• Lebar Jalur: {path.pathWidth} meter\n" +
            $"• Auto-Hide di Tebing: {(path.autoHideFenceOnHighGround ? $"Aktif (≥ {path.highGroundThreshold:F1}m, pagar hilang & collider tetap)" : "Nonaktif")}\n" +
            $"• Panjang Modul: {path.fenceUnitLength}m (Pagar Rapat Tiled)\n" +
            $"• Status: {(waypoints.Count >= 2 ? "Siap Di-generate!" : "Tambahkan minimal 2 titik waypoint")}",
            waypoints.Count >= 2 ? MessageType.Info : MessageType.Warning);

        EditorGUILayout.Space(5);

        // Properties bawaan
        DrawDefaultInspector();

        EditorGUILayout.Space(10);

        // Section Waypoints
        EditorGUILayout.LabelField("KONTROL WAYPOINT & KETINGGIAN TANAH", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.3f, 0.7f, 1.0f);
        if (GUILayout.Button("+ Tambah Titik Waypoint", GUILayout.Height(30)))
        {
            Transform newWp = path.AddWaypoint();
            Selection.activeGameObject = newWp.gameObject;
            SceneView.RepaintAll();
        }

        GUI.backgroundColor = new Color(1.0f, 0.9f, 0.4f);
        if (GUILayout.Button("Snap Waypoint ke Tanah", GUILayout.Height(30)))
        {
            path.SnapAllWaypointsToTerrain();
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();

        GUI.backgroundColor = new Color(0.6f, 0.95f, 0.7f);
        if (GUILayout.Button("Setel Kaki Pagar Pas Menempel Tanah (+0.55m)", GUILayout.Height(24)))
        {
            path.fenceHeightOffset = 0.55f;
            path.snapToTerrain = true;
            EditorUtility.SetDirty(path);
        }

        EditorGUILayout.Space(10);

        // Section Pertigaan Jalan
        EditorGUILayout.LabelField("SISTEM PERTIGAAN (BRANCH PATH)", EditorStyles.boldLabel);
        GUI.backgroundColor = new Color(1.0f, 0.65f, 0.2f);
        if (GUILayout.Button("+ Buat Jalur Cabang / Pertigaan dari Waypoint Terdekat", GUILayout.Height(32)))
        {
            int selectedIndex = 1;
            if (Selection.activeTransform != null)
            {
                int idx = waypoints.IndexOf(Selection.activeTransform);
                if (idx >= 0) selectedIndex = idx;
            }

            path.CreateBranchAtWaypoint(selectedIndex, TrailWaypointPath.BranchSide.Kanan, $"Cutter_Box_Kemah_{path.branches.Count + 1}", Vector3.zero);
            EditorUtility.SetDirty(path);
            SceneView.RepaintAll();
        }

        EditorGUILayout.Space(12);

        // Tombol Eksekusi Utama (Generate)
        GUI.backgroundColor = new Color(0.2f, 0.9f, 0.35f);
        if (GUILayout.Button("★ BANGUN SEMUA PAGAR (JALUR UTAMA & CABANG) ★", GUILayout.Height(44)))
        {
            path.GenerateAllPathsAndBranches();
            EditorUtility.SetDirty(path);
            SceneView.RepaintAll();
        }

        EditorGUILayout.Space(5);

        // Tombol Clear
        GUI.backgroundColor = new Color(1.0f, 0.35f, 0.35f);
        if (GUILayout.Button("Bersihkan Pagar Hasil Generate", GUILayout.Height(28)))
        {
            if (EditorUtility.DisplayDialog("Konfirmasi", "Apakah Anda yakin ingin menghapus seluruh pagar hasil generate pada jalur ini?", "Ya, Hapus", "Batal"))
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
