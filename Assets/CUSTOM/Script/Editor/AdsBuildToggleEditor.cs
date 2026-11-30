#if UNITY_EDITOR
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tool 1-Klik di Editor Unity untuk toggle status iklan (Enable / Disable) sebelum build APK.
/// Mengatur nilai 'enableAds' pada GameObject IronSourceInit di GameStartScene.unity.
/// </summary>
public static class AdsBuildToggleEditor
{
    private const string START_SCENE_PATH = "Assets/HorrorEyes/HE Project/Scenes/GameStartScene.unity";

    public static bool IsAdsEnabled()
    {
        // 1. Jika GameStartScene sedang terbuka di Editor
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path == START_SCENE_PATH)
        {
            IronSourceInit init = Object.FindAnyObjectByType<IronSourceInit>();
            if (init != null) return init.enableAds;
        }

        // 2. Baca langsung dari file YAML GameStartScene.unity tanpa perlu membuka scene
        if (File.Exists(START_SCENE_PATH))
        {
            try
            {
                string text = File.ReadAllText(START_SCENE_PATH);
                Match m = Regex.Match(text, @"guid:\s*c93d8e3ee2cb0410a8a9d223c220185d[\s\S]*?enableAds:\s*([01])");
                if (m.Success)
                {
                    return m.Groups[1].Value == "1";
                }
            }
            catch { }
        }

        return true; // Default aktif
    }

    public static void SetAdsEnabled(bool enable)
    {
        Scene activeScene = SceneManager.GetActiveScene();

        if (activeScene.path == START_SCENE_PATH)
        {
            IronSourceInit init = Object.FindAnyObjectByType<IronSourceInit>();
            if (init != null)
            {
                Undo.RecordObject(init, "Toggle Ads Mode");
                init.enableAds = enable;
                EditorUtility.SetDirty(init);
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }
        }
        else
        {
            // Update langsung di file YAML scene GameStartScene.unity
            if (File.Exists(START_SCENE_PATH))
            {
                string text = File.ReadAllText(START_SCENE_PATH);
                if (text.Contains("enableAds:"))
                {
                    text = Regex.Replace(text, @"(guid:\s*c93d8e3ee2cb0410a8a9d223c220185d[\s\S]*?enableAds:\s*)[01]", $"${{1}}{(enable ? "1" : "0")}");
                }
                else
                {
                    // Tambahkan baris enableAds tepat setelah m_EditorClassIdentifier:
                    text = Regex.Replace(text, @"(guid:\s*c93d8e3ee2cb0410a8a9d223c220185d[\s\S]*?m_EditorClassIdentifier:\s*\n)", $"${{1}}  enableAds: {(enable ? "1" : "0")}\n");
                }
                File.WriteAllText(START_SCENE_PATH, text);
                AssetDatabase.Refresh();
            }
        }

        string statusStr = enable ? "✅ IKLAN DIAKTIFKAN (Siap untuk Rilis / Production)" : "🛑 IKLAN DIMATIKAN (Test Mode: APK Bebas Iklan)";
        Debug.Log($"<color={(enable ? "green" : "yellow")}>[AdsToggle] Status Iklan Build saat ini: {statusStr}</color>");

        EditorUtility.DisplayDialog(
            "Status Iklan Diperbarui!",
            $"Status Iklan untuk Build APK:\n\n{statusStr}\n\n" +
            (enable 
                ? "Semua iklan (Banner, Interstitial, Rewarded) akan muncul normal di APK." 
                : "Semua iklan akan di-bypass secara otomatis di APK tanpa jeda."),
            "OK");
    }

    [MenuItem("Horror Tools/Ads/Centang = Iklan Aktif (Uncheck = Test Mode Bebas Iklan)", priority = 200)]
    public static void ToggleAdsMenuItem()
    {
        bool currentState = IsAdsEnabled();
        SetAdsEnabled(!currentState);
    }

    [MenuItem("Horror Tools/Ads/Centang = Iklan Aktif (Uncheck = Test Mode Bebas Iklan)", true)]
    public static bool ToggleAdsMenuItemValidate()
    {
        Menu.SetChecked("Horror Tools/Ads/Centang = Iklan Aktif (Uncheck = Test Mode Bebas Iklan)", IsAdsEnabled());
        return true;
    }
}
#endif
