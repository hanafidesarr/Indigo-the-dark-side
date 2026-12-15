#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-shot sesuai laporan USER:
/// Menyelaraskan jalur Waypoints_Petani_Ke_KepalaDesa agar melewati tepat di atas Jembatan_Sungai_2_Tengah
/// (sebelumnya garis lurus WP_Petani_2 -> WP_Petani_3 melintasi sungai di X=412.7 yang 11.6m di samping jembatan!).
/// </summary>
[InitializeOnLoad]
public static class KarthuliaDesaGrassAndTreesAutoSetup
{
    private const string LogPrefix = "[AlignPetaniBridgeWP] ";
    private const string DonePrefKey = "NSN_Karthulia_AlignPetaniWaypointsBridge_v1";

    static KarthuliaDesaGrassAndTreesAutoSetup()
    {
        EditorApplication.delayCall += TryAlignPetaniWaypointsOverBridge;
    }

    private static void TryAlignPetaniWaypointsOverBridge()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        if (EditorPrefs.GetBool(DonePrefKey, false))
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || !activeScene.name.Contains("Karthulia"))
            return;

        GameObject wpRoot = FindExactObjectByName("Waypoints_Petani_Ke_KepalaDesa");
        GameObject bridgeObj = FindExactObjectByName("Jembatan_Sungai_2_Tengah")
            ?? FindExactObjectByName("Jembatan_Sungai_1_Utama");

        if (wpRoot == null || bridgeObj == null)
        {
            Debug.LogWarning(LogPrefix + "Waypoints_Petani_Ke_KepalaDesa atau Jembatan_Sungai_2_Tengah tidak ditemukan.");
            return;
        }

        Terrain desaTerrain = FindDesaTerrain();
        Vector3 bridgePos = bridgeObj.transform.position;
        Vector3 bridgeForward = bridgeObj.transform.forward;
        bridgeForward.y = 0f;
        if (bridgeForward.sqrMagnitude < 0.001f) bridgeForward = Vector3.forward;
        bridgeForward.Normalize();

        // Ukur panjang total jembatan dari Deck_Walkable_Collider
        float halfSpan = 5.5f;
        Transform deck = bridgeObj.transform.Find("Deck_Walkable_Collider");
        if (deck != null)
        {
            BoxCollider bc = deck.GetComponent<BoxCollider>();
            if (bc != null) halfSpan = bc.size.z * 0.5f + 2.2f;
        }

        // Ambil posisi awal (WP_Petani_1 di gubuk) & posisi akhir (WP terakhir di Pak Kepala Desa)
        Transform firstWp = wpRoot.transform.childCount > 0 ? wpRoot.transform.GetChild(0) : null;
        Transform lastWp = wpRoot.transform.childCount > 1 ? wpRoot.transform.GetChild(wpRoot.transform.childCount - 1) : null;

        Vector3 startPos = firstWp != null ? firstWp.position : new Vector3(464.5f, 5.65f, 107.62f);
        Vector3 endPos = lastWp != null ? lastWp.position : new Vector3(386.4f, 6.0f, 76.3f);

        // Pastikan ujung masuk jembatan berada di sisi yang sama dengan startPos (Utara/Gubuk), dan ujung keluar di sisi endPos (Selatan/Desa)
        Vector3 endA = bridgePos - bridgeForward * halfSpan;
        Vector3 endB = bridgePos + bridgeForward * halfSpan;
        bool aCloserToStart = Vector3.SqrMagnitude(endA - startPos) <= Vector3.SqrMagnitude(endB - startPos);
        Vector3 bridgeEntry = aCloserToStart ? endA : endB;
        Vector3 bridgeExit = aCloserToStart ? endB : endA;

        // Helper grounding Y
        Vector3 Ground(Vector3 p)
        {
            if (desaTerrain != null)
                p.y = desaTerrain.SampleHeight(p) + desaTerrain.transform.position.y;
            return p;
        }

        // Bangun ulang daftar waypoint bersih melewati tepat tengah jembatan
        for (int i = wpRoot.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(wpRoot.transform.GetChild(i).gameObject);
        }

        (string name, Vector3 pos)[] route =
        {
            ("WP_Petani_1", Ground(startPos)),
            ("WP_Petani_2_MasukJembatan", Ground(bridgeEntry)),
            ("WP_Petani_3_TengahJembatan", new Vector3(bridgePos.x, bridgePos.y + 0.05f, bridgePos.z)),
            ("WP_Petani_4_KeluarJembatan", Ground(bridgeExit)),
            ("WP_Petani_5_JalanDesa", Ground(new Vector3(bridgeExit.x, endPos.y, endPos.z))),
            ("WP_Petani_6_KepalaDesa", Ground(endPos))
        };

        List<Transform> newList = new List<Transform>(route.Length);
        for (int i = 0; i < route.Length; i++)
        {
            GameObject wp = new GameObject(route[i].name);
            wp.transform.SetParent(wpRoot.transform, false);
            wp.transform.position = route[i].pos;
            newList.Add(wp.transform);
        }

        // Sinkronkan ke KarhutlaStoryPrologue.farmerEscortWaypoints
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue != null)
        {
            Undo.RecordObject(prologue, "Update Petani Waypoints Over Bridge");
            prologue.farmerEscortWaypoints = newList;
            EditorUtility.SetDirty(prologue);
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        EditorPrefs.SetBool(DonePrefKey, true);
        Debug.Log(LogPrefix + $"Jalur Waypoints_Petani_Ke_KepalaDesa berhasil diselaraskan melewati {bridgeObj.name} ({route.Length} waypoints) & scene disimpan!");
    }

    private static GameObject FindExactObjectByName(string objName)
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && string.Equals(all[i].name.Trim(), objName, System.StringComparison.OrdinalIgnoreCase))
                return all[i].gameObject;
        }
        return null;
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
}
#endif
