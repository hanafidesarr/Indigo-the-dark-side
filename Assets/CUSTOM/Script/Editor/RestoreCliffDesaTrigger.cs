#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tool khusus untuk mengembalikan 'Cube_Jurang_Trigger' (Trigger Jatuh & Spawn ke Desa):
/// - Menempatkan trigger di bibir jurang dekat Papan_Peringatan_Jurang & Batang_Kayu_Bibir_Jurang.
/// - Menghubungkan CliffFallTrigger ke KarhutlaStoryPrologue & Target_DesaSpawnPoint.
/// - Menjamin BoxCollider IsTrigger = true & Rigidbody Kinematic terpasang.
/// - TIDAK mengubah posisi props lain maupun kontur terrain yang sudah diset oleh user.
/// </summary>
public static class RestoreCliffDesaTrigger
{
    private const string LogPrefix = "[RestoreCliffDesaTrigger] ";

    // Dinonaktifkan dari [InitializeOnLoadMethod] agar tidak memodifikasi scene saat build AssetBundle Browser
    private static void AutoEnsureCliffTriggerDisabled()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(sceneName) || !sceneName.Contains("Karthulia")) return;

            // Jika Cube_Jurang_Trigger belum ada, buat kembali secara presisi
            if (GameObject.Find("Cube_Jurang_Trigger") == null)
            {
                RestoreTrigger(false);
            }
        };
    }

    [MenuItem("Horror Tools/Story/Kembalikan Trigger Jurang ke Desa", priority = 2)]
    public static void MenuRestoreTrigger()
    {
        RestoreTrigger(true);
    }

    public static void RestoreTrigger(bool showDialog)
    {
        var activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.IsValid()) return;

        // 1. Cari titik patokan bibir jurang di scene user
        Vector3 triggerPos = new Vector3(22.0f, 3.5f, 46.5f); // Posisi default bibir jurang

        GameObject batangKayu = GameObject.Find("Batang_Kayu_Bibir_Jurang");
        GameObject papanJurang = GameObject.Find("Papan_Peringatan_Jurang");

        if (batangKayu != null)
        {
            // Tempatkan trigger tepat di depan batang kayu pembatas jurang
            triggerPos = batangKayu.transform.position + new Vector3(2.0f, 0.5f, 1.5f);
        }
        else if (papanJurang != null)
        {
            triggerPos = papanJurang.transform.position + new Vector3(4.0f, 0.0f, 3.5f);
        }

        // 2. Dapatkan atau Buat GameObject Cube_Jurang_Trigger
        GameObject cliffTrigger = GameObject.Find("Cube_Jurang_Trigger");
        if (cliffTrigger == null)
        {
            cliffTrigger = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cliffTrigger.name = "Cube_Jurang_Trigger";
            Undo.RegisterCreatedObjectUndo(cliffTrigger, "Create Cube_Jurang_Trigger");
        }
        else
        {
            Undo.RecordObject(cliffTrigger, "Update Cube_Jurang_Trigger");
        }

        // 3. Atur Posisi dan Ukuran (Cukup lebar dan tinggi agar pemain pasti menyentuhnya saat jatuh)
        cliffTrigger.transform.position = triggerPos;
        cliffTrigger.transform.localScale = new Vector3(12.0f, 8.0f, 12.0f);

        // 4. Pastikan BoxCollider bernilai Is Trigger
        BoxCollider col = cliffTrigger.GetComponent<BoxCollider>();
        if (col == null) col = cliffTrigger.AddComponent<BoxCollider>();
        col.isTrigger = true;

        // 5. Tambahkan Rigidbody Kinematic untuk menjamin 100% deteksi trigger fisika Unity
        Rigidbody rb = cliffTrigger.GetComponent<Rigidbody>();
        if (rb == null) rb = cliffTrigger.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // 6. Pasang Komponen Script CliffFallTrigger
        CliffFallTrigger comp = cliffTrigger.GetComponent<CliffFallTrigger>();
        if (comp == null) comp = cliffTrigger.AddComponent<CliffFallTrigger>();

        // 7. Hubungkan ke KarhutlaStoryPrologue & Target_DesaSpawnPoint
        KarhutlaStoryPrologue prologue = Object.FindFirstObjectByType<KarhutlaStoryPrologue>();
        if (prologue != null)
        {
            comp.prologueManager = prologue;
            prologue.cliffTrigger = col;

            // Pastikan titik spawn di desa terhubung
            if (prologue.villageSpawnPoint == null)
            {
                GameObject spObj = GameObject.Find("Target_DesaSpawnPoint");
                if (spObj != null) prologue.villageSpawnPoint = spObj.transform;
            }

            EditorUtility.SetDirty(prologue);
        }

        // 8. Tampilan Visual di Scene View (Transparan Merah / Biru)
        MeshRenderer mr = cliffTrigger.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Material triggerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Trigger_Jurang_Visual.mat");
            if (triggerMat != null)
            {
                mr.sharedMaterial = triggerMat;
            }
            mr.enabled = true; // Terlihat di Scene view, otomatis disembunyikan saat Play mode oleh prologue
        }

        // 9. Simpan Scene
        EditorUtility.SetDirty(cliffTrigger);
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log(LogPrefix + $"SUKSES: 'Cube_Jurang_Trigger' berhasil dipasang kembali di posisi ({triggerPos.x:F1}, {triggerPos.y:F1}, {triggerPos.z:F1}) dan terhubung ke Desa!");

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Trigger Jurang Berhasil Dikembalikan!",
                $"Objek 'Cube_Jurang_Trigger' telah berhasil dibuat dan dipasang kembali:\n\n" +
                $"- Posisi: ({triggerPos.x:F1}, {triggerPos.y:F1}, {triggerPos.z:F1})\n" +
                $"- Ukuran: 12m x 8m x 12m (Mencakup seluruh bibir tebing jurang)\n" +
                $"- BoxCollider: Is Trigger (AKTIF)\n" +
                $"- Rigidbody: Kinematic (AKTIF)\n" +
                $"- Skrip: CliffFallTrigger terhubung ke KarhutlaStoryPrologue & Target_DesaSpawnPoint.\n\n" +
                "Saat pemain terjatuh/melangkah ke jurang ini, alur jatuh, fade to black, dan spawn bangun di desa akan langsung aktif!",
                "Mantap!");
        }
    }
}
#endif