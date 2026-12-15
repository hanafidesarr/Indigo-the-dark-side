#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-shot sesuai permintaan USER: meninggikan seluruh segmen pagar di Pagar_Pembatas_Hutan
/// agar setinggi tiang Gapura_Hutan_Terlarang (~4.2m), tetap rapat & menapak tanah.
/// - TIDAK menyentuh treePrototypes, detailPrototypes, maupun pohon/grass terrain.
/// </summary>
[InitializeOnLoad]
public static class KarthuliaDesaGrassAndTreesAutoSetup
{
    private const string LogPrefix = "[TallFenceGapura] ";
    private const string DonePrefKey = "NSN_Karthulia_TallFenceMatchGapura_v1";

    static KarthuliaDesaGrassAndTreesAutoSetup()
    {
        EditorApplication.delayCall += TryRaiseFenceToGapuraHeight;
    }

    private static void TryRaiseFenceToGapuraHeight()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
            return;

        if (EditorPrefs.GetBool(DonePrefKey, false))
            return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || !activeScene.name.Contains("Karthulia"))
            return;

        GameObject fenceParent = FindObjectByName("Pagar_Pembatas_Hutan");
        if (fenceParent == null)
            return;

        Terrain desaTerrain = FindDesaTerrain();
        if (desaTerrain == null)
            return;

        // Ukur tinggi tiang Gapura_Hutan_Terlarang (default 4.2m)
        float targetHeight = 4.2f;
        GameObject tiangKiri = FindObjectByName("Tiang_Kiri");
        if (tiangKiri != null && tiangKiri.transform.parent != null && tiangKiri.transform.parent.name == "Gapura_Hutan_Terlarang")
        {
            Renderer r = tiangKiri.GetComponent<Renderer>();
            if (r != null && r.bounds.size.y > 1.5f)
                targetHeight = r.bounds.size.y;
        }

        int updated = 0;
        for (int i = 0; i < fenceParent.transform.childCount; i++)
        {
            Transform seg = fenceParent.transform.GetChild(i);
            if (seg == null) continue;

            if (!TryGetBounds(seg.gameObject, out Bounds b) || b.size.y < 0.05f)
                continue;

            Undo.RecordObject(seg, "Raise Fence To Gapura Height");

            // Skalakan tinggi (Y) agar setinggi tiang gapura, lebar tetap sama agar sambungan tetap rapat
            float heightRatio = targetHeight / b.size.y;
            Vector3 ls = seg.localScale;
            ls.y *= heightRatio;
            seg.localScale = ls;

            // Grounding ulang presisi ke kontur Terrain_Desa_Karthulia
            if (TryGetBounds(seg.gameObject, out Bounds newB))
            {
                float groundY = desaTerrain.SampleHeight(seg.position) + desaTerrain.transform.position.y;
                float bottomOffset = seg.position.y - newB.min.y;
                Vector3 pos = seg.position;
                pos.y = groundY + bottomOffset - 0.08f;
                seg.position = pos;
            }

            EditorUtility.SetDirty(seg);
            updated++;
        }

        if (updated > 0)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
        }

        EditorPrefs.SetBool(DonePrefKey, true);
        Debug.Log(LogPrefix + $"Berhasil meninggikan {updated} segmen pagar di Pagar_Pembatas_Hutan menjadi setinggi Gapura ({targetHeight:F2}m) & scene disimpan!");
    }

    private static bool TryGetBounds(GameObject go, out Bounds bounds)
    {
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
        bounds = new Bounds();
        bool has = false;
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] == null) continue;
            if (!has) { bounds = rends[i].bounds; has = true; }
            else bounds.Encapsulate(rends[i].bounds);
        }
        return has;
    }

    private static GameObject FindObjectByName(string objName)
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
