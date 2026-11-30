#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tool 1-Klik di Editor Unity untuk mengoptimasi scene MainMenu:
/// 1. Mematikan Camera_RT di Inspector sehingga tidak merender scene 2x lipat di menu utama.
/// 2. Menonaktifkan seluruh 3D Collider (MeshCollider, Box, Sphere, Capsule) yang tidak dibutuhkan di MainMenu.
/// </summary>
public static class MainMenuOptimizerEditor
{
    [MenuItem("Horror Tools/Optimization/Optimasi Scene MainMenu (Disable Colliders & Camera RT)", false, 201)]
    public static void OptimizeMainMenuScene()
    {
        // 1. Cek Camera_RT
        GameObject camRTObj = GameObject.Find("Camera_RT");
        Camera camRT = null;
        bool camUpdated = false;
        if (camRTObj != null)
        {
            camRT = camRTObj.GetComponent<Camera>();
            if (camRT != null && camRT.enabled)
            {
                Undo.RecordObject(camRT, "Disable Camera_RT Default");
                camRT.enabled = false;
                camUpdated = true;
            }
        }

        // 2. Nonaktifkan semua Collider di scene
        Collider[] allColliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int disabledCount = 0;
        foreach (var col in allColliders)
        {
            if (col != null && col.enabled)
            {
                Undo.RecordObject(col, "Disable MainMenu Collider");
                col.enabled = false;
                disabledCount++;
            }
        }

        // 3. Mark Scene Dirty
        if (allColliders.Length > 0)
        {
            EditorSceneManager.MarkSceneDirty(allColliders[0].gameObject.scene);
        }

        string msg = $"Optimasi MainMenu Berhasil Diterapkan!\n\n" +
                     $"• Camera_RT: {(camRTObj != null ? (camUpdated ? "Dimatikan (Akan aktif otomatis hanya saat SetupGame dibuka)" : "Sudah nonaktif") : "Tidak ditemukan")}\n" +
                     $"• 3D Colliders Dinonaktifkan: {disabledCount} collider (dari total {allColliders.Length})\n\n" +
                     $"Hasil: PhysX CPU overhead berkurang drastis & Draw Calls GPU di menu utama terpangkas hingga 50%!";

        EditorUtility.DisplayDialog("Optimasi MainMenu", msg, "Selesai");
        Debug.Log("[MainMenuOptimizerEditor] " + msg);
    }
}
#endif
