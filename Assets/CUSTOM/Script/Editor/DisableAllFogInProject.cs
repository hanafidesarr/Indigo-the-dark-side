using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Tool Otomatis untuk Mematikan dan Menghapus Seluruh Sistem Kabut (Fog) di Semua Scene Proyek.
/// - Mematikan RenderSettings.fog = false & density = 0 di setiap scene.
/// - Menonaktifkan / menghapus GameObject kabut (Zone_ForestAreaFog, Environment_ForestGroundMist, PlayerFollowFog, dll).
/// - Menjaga scene tetap bersih dari kabut saat dibuka di Editor maupun saat di-build ke APK.
/// </summary>
public static class DisableAllFogInProject
{
    [MenuItem("Nightmare/Graphics/Matikan Seluruh Kabut (Semua Scene)")]
    public static void DisableFogInAllScenesMenu()
    {
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
        int scenesUpdated = 0;
        int objectsCleaned = 0;

        string currentScenePath = SceneManager.GetActiveScene().path;

        try
        {
            for (int i = 0; i < sceneGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
                if (string.IsNullOrEmpty(path)) continue;

                EditorUtility.DisplayProgressBar(
                    "Menonaktifkan Kabut di Semua Scene",
                    $"Memproses: {System.IO.Path.GetFileName(path)} ({i + 1}/{sceneGuids.Length})",
                    (float)i / sceneGuids.Length
                );

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                bool modified = false;

                // 1. Matikan RenderSettings.fog
                if (RenderSettings.fog)
                {
                    RenderSettings.fog = false;
                    RenderSettings.fogDensity = 0f;
                    modified = true;
                }

                // 2. Cari dan nonaktifkan / hapus objek kabut
                GameObject[] roots = scene.GetRootGameObjects();
                foreach (GameObject root in roots)
                {
                    objectsCleaned += CleanFogObjectsRecursive(root, ref modified);
                }

                if (modified)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    scenesUpdated++;
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (!string.IsNullOrEmpty(currentScenePath))
            {
                EditorSceneManager.OpenScene(currentScenePath, OpenSceneMode.Single);
            }
        }

        EditorUtility.DisplayDialog(
            "Kabut Berhasil Dimatikan!",
            $"Selesai mematikan kabut di seluruh proyek:\n\n" +
            $"• Scene yang diperbarui: {scenesUpdated}\n" +
            $"• Objek / partikel kabut dinonaktifkan: {objectsCleaned}\n\n" +
            "Semua scene sekarang bebas kabut (fog disabled).",
            "OK");
    }

    private static int CleanFogObjectsRecursive(GameObject go, ref bool modified)
    {
        int count = 0;
        string name = go.name;

        bool isFogObject = name.Contains("Fog") || 
                           name.Contains("Mist") || 
                           name.Contains("Kabut") || 
                           name.Contains("GroundMist");

        // Jangan hapus jika bukan objek kabut atmosfer (misal nama material/script lain)
        if (isFogObject)
        {
            if (go.activeSelf)
            {
                go.SetActive(false);
                modified = true;
                count++;
            }
        }

        for (int i = 0; i < go.transform.childCount; i++)
        {
            count += CleanFogObjectsRecursive(go.transform.GetChild(i).gameObject, ref modified);
        }

        return count;
    }

    public static void DisableFogInActiveScene(bool verbose)
    {
        if (RenderSettings.fog)
        {
            RenderSettings.fog = false;
            RenderSettings.fogDensity = 0f;
            if (verbose) Debug.Log($"[DisableAllFog] RenderSettings.fog dimatikan di scene: {SceneManager.GetActiveScene().name}");
        }

        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        bool modified = false;
        foreach (GameObject root in roots)
        {
            CleanFogObjectsRecursive(root, ref modified);
        }
    }
}
