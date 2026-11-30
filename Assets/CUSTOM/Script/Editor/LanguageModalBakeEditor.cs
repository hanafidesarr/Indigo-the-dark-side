#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tool 1-Klik di Editor Unity untuk menanam (bake) LanguageSelectModal langsung ke Hierarchy scene.
/// Menggunakan API native Unity sehingga tidak terjadi missing script / GUID korup.
/// </summary>
public static class LanguageModalBakeEditor
{
    [MenuItem("Horror Tools/UI/Buat LanguageSelectModal di Hierarchy Scene (Visual Edit)", false, 100)]
    public static void BakeModalToScene()
    {
        Canvas rootCanvas = Object.FindAnyObjectByType<Canvas>();
        if (rootCanvas == null)
        {
            EditorUtility.DisplayDialog("Error", "Tidak ditemukan Canvas di scene yang sedang aktif!", "OK");
            return;
        }

        Transform existing = rootCanvas.transform.Find("LanguageSelectModal");
        if (existing != null)
        {
            existing.gameObject.SetActive(true);
            Selection.activeGameObject = existing.gameObject;
            EditorUtility.DisplayDialog("Sudah Ada", 
                "LanguageSelectModal sudah ada di dalam Canvas!\nObjek telah diaktifkan dan dipilih di Hierarchy agar siap Anda edit.", "OK");
            return;
        }

        // Panggil pembuatan modal resmi melalui LanguageSelectorUI
        LanguageSelectorUI selector = Object.FindAnyObjectByType<LanguageSelectorUI>();
        GameObject tempHost = null;
        if (selector == null)
        {
            tempHost = new GameObject("[TempSelectorHost]");
            tempHost.transform.SetParent(rootCanvas.transform, false);
            selector = tempHost.AddComponent<LanguageSelectorUI>();
        }

        selector.EnsureModalConstructed();
        selector.PopulateModalLanguageItems();

        if (tempHost != null)
        {
            Object.DestroyImmediate(tempHost);
        }

        Transform created = rootCanvas.transform.Find("LanguageSelectModal");
        if (created != null)
        {
            // Pindahkan ke urutan terakhir di Canvas agar tampil paling depan
            created.SetAsLastSibling();
            // Aktifkan agar langsung terlihat dan bisa diedit di Scene View
            created.gameObject.SetActive(true);
            Selection.activeGameObject = created.gameObject;

            EditorSceneManager.MarkSceneDirty(rootCanvas.gameObject.scene);
            EditorUtility.DisplayDialog("Berhasil!", 
                "LanguageSelectModal berhasil dibuat di bawah Canvas!\n\n" +
                "Objek telah diaktifkan agar bisa Anda edit tampilannya (DialogBox, Items, Font, Warna) langsung di Inspector.\n\n" +
                "Tips: Setelah selesai mengedit, gunakan menu 'Horror Tools > UI > Sembunyikan LanguageSelectModal' sebelum play.", "Mengerti");
        }
    }

    [MenuItem("Horror Tools/UI/Tampilkan LanguageSelectModal (Edit Mode)", false, 101)]
    public static void ShowModal()
    {
        Canvas rootCanvas = Object.FindAnyObjectByType<Canvas>();
        if (rootCanvas == null) return;
        Transform modal = rootCanvas.transform.Find("LanguageSelectModal");
        if (modal != null)
        {
            modal.gameObject.SetActive(true);
            Selection.activeGameObject = modal.gameObject;
        }
        else
        {
            EditorUtility.DisplayDialog("Info", "LanguageSelectModal belum ada di scene. Silakan buat terlebih dahulu menggunakan menu di atas.", "OK");
        }
    }

    [MenuItem("Horror Tools/UI/Sembunyikan LanguageSelectModal (Edit Mode)", false, 102)]
    public static void HideModal()
    {
        Canvas rootCanvas = Object.FindAnyObjectByType<Canvas>();
        if (rootCanvas == null) return;
        Transform modal = rootCanvas.transform.Find("LanguageSelectModal");
        if (modal != null)
        {
            modal.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(rootCanvas.gameObject.scene);
        }
    }
}
#endif
