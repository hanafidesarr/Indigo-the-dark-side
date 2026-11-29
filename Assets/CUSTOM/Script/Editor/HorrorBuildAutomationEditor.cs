#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Tool 1-Klik untuk:
/// 1. Build AssetBundle karthulia (dan semua bundle terdaftar) untuk Android
/// 2. Build APK Android (indigo.apk)
/// </summary>
public static class HorrorBuildAutomationEditor
{
    private const string BUNDLE_OUTPUT_DIR = "AssetBundles/Android";
    private const string APK_OUTPUT_PATH = "indigo.apk";
    private const string KARTHULIA_SCENE = "Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity";
    private const string BUNDLE_NAME = "karthulia";

    [MenuItem("Horror Tools/Build/1. Build AssetBundle (All - Android)", priority = 100)]
    public static void BuildAssetBundlesAndroid()
    {
        Debug.Log("[HorrorBuild] Memulai proses Build AssetBundle Android...");

        // 1. Optimasi terrain & scene sebelum di-pack
        TerrainData hutanTd = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/New Terrain 8.asset");
        if (hutanTd != null)
        {
            KarthuliaTerrainHutanOptimizerOnly.OptimizeTerrainDataHutanAsset(hutanTd);
        }
        KarthuliaMobileOptimizer.OptimizeDesaTerrainDataTo4Layers();
        KarthuliaMobileOptimizer.OptimizeKarthuliaScene(false);

        // 2. Pastikan tag asset bundle pada scene karthulia sudah benar
        AssetImporter importer = AssetImporter.GetAtPath(KARTHULIA_SCENE);
        if (importer != null && importer.assetBundleName != BUNDLE_NAME)
        {
            importer.assetBundleName = BUNDLE_NAME;
            importer.SaveAndReimport();
        }

        if (!Directory.Exists(BUNDLE_OUTPUT_DIR))
        {
            Directory.CreateDirectory(BUNDLE_OUTPUT_DIR);
        }

        // 3. Build All AssetBundles (karthulia, mainmenu, dan semua bundle terdaftar)
        var manifest = BuildPipeline.BuildAssetBundles(
            BUNDLE_OUTPUT_DIR,
            BuildAssetBundleOptions.None,
            BuildTarget.Android);

        if (manifest != null)
        {
            string[] allBundles = manifest.GetAllAssetBundles();
            string bundleList = string.Join(", ", allBundles);
            Debug.Log($"<color=green>[HorrorBuild] AssetBundle BERHASIL dibuat ({allBundles.Length} bundle):</color> {bundleList}");
            EditorUtility.DisplayDialog(
                "AssetBundle Berhasil Dibuat!",
                $"AssetBundle selesai di-generate!\nJumlah: {allBundles.Length} bundle ({bundleList})\nLokasi: {BUNDLE_OUTPUT_DIR}",
                "OK");
        }
        else
        {
            Debug.LogError("[HorrorBuild] Gagal membuat AssetBundle! Cek Console Unity untuk error detail.");
            EditorUtility.DisplayDialog("Error", "Gagal membuat AssetBundle. Cek Console Unity.", "OK");
        }
    }

    [MenuItem("Horror Tools/Build/2. Build APK Android (indigo.apk)", priority = 101)]
    public static void BuildAndroidAPK()
    {
        Debug.Log("[HorrorBuild] Memulai proses Build APK Android...");

        // Ambil daftar scene yang aktif di EditorBuildSettings
        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
        System.Collections.Generic.List<string> scenePaths = new System.Collections.Generic.List<string>();

        foreach (var scene in buildScenes)
        {
            if (scene.enabled)
            {
                scenePaths.Add(scene.path);
            }
        }

        if (scenePaths.Count == 0)
        {
            EditorUtility.DisplayDialog("Error Build", "Tidak ada scene yang di-centang pada File -> Build Profiles / Build Settings!", "OK");
            return;
        }

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = scenePaths.ToArray();
        buildPlayerOptions.locationPathName = APK_OUTPUT_PATH;
        buildPlayerOptions.target = BuildTarget.Android;
        buildPlayerOptions.options = BuildOptions.None;

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            string sizeMb = (summary.totalSize / (1024f * 1024f)).ToString("F2");
            Debug.Log($"<color=green>[HorrorBuild] Build APK SUKSES!</color> Total Size: {sizeMb} MB di {APK_OUTPUT_PATH}");
            EditorUtility.DisplayDialog(
                "Build APK Sukses!",
                $"File APK berhasil dibuat!\nLokasi: {Path.GetFullPath(APK_OUTPUT_PATH)}\nUkuran: {sizeMb} MB\nWaktu: {summary.totalTime.TotalSeconds:F1}s",
                "Buka Folder APK",
                "Tutup");
            EditorUtility.RevealInFinder(APK_OUTPUT_PATH);
        }
        else if (summary.result == BuildResult.Failed)
        {
            Debug.LogError($"[HorrorBuild] Build APK GAGAL dengan {summary.totalErrors} error.");
            EditorUtility.DisplayDialog("Build APK Gagal", $"Build APK gagal ({summary.totalErrors} error).\nSilakan cek pesan di Console Unity.", "OK");
        }
    }

    [MenuItem("Horror Tools/Build/★ BUILD ALL (AssetBundle + APK) ★", priority = 90)]
    public static void BuildAllAssetBundleAndAPK()
    {
        Debug.Log("[HorrorBuild] === MEMULAI BUILD TOTAL: ASSETBUNDLE + APK ===");
        BuildAssetBundlesAndroid();
        BuildAndroidAPK();
    }

    public static void BuildAndroidAPKBatch()
    {
        Debug.Log("[HorrorBuild] Memulai proses Build APK Android (Batchmode)...");

        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
        System.Collections.Generic.List<string> scenePaths = new System.Collections.Generic.List<string>();

        foreach (var scene in buildScenes)
        {
            if (scene.enabled)
            {
                scenePaths.Add(scene.path);
            }
        }

        if (scenePaths.Count == 0)
        {
            Debug.LogError("[HorrorBuild] Tidak ada scene yang di-centang pada File -> Build Settings!");
            EditorApplication.Exit(1);
            return;
        }

        bool originalUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;
        string keystorePass = Environment.GetEnvironmentVariable("UNITY_KEYSTORE_PASS");
        string keyaliasPass = Environment.GetEnvironmentVariable("UNITY_KEYALIAS_PASS");
        if (!string.IsNullOrEmpty(keystorePass))
        {
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasPass = string.IsNullOrEmpty(keyaliasPass) ? keystorePass : keyaliasPass;
        }
        else
        {
            Debug.Log("[HorrorBuild] UNITY_KEYSTORE_PASS tidak disetel, beralih ke signing default/debug agar build batchmode berhasil tanpa dialog password.");
            PlayerSettings.Android.useCustomKeystore = false;
        }

        try
        {
            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
            buildPlayerOptions.scenes = scenePaths.ToArray();
            buildPlayerOptions.locationPathName = APK_OUTPUT_PATH;
            buildPlayerOptions.target = BuildTarget.Android;
            buildPlayerOptions.options = BuildOptions.None;

            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                string sizeMb = (summary.totalSize / (1024f * 1024f)).ToString("F2");
                Debug.Log($"<color=green>[HorrorBuild] Build APK SUKSES!</color> Total Size: {sizeMb} MB di {APK_OUTPUT_PATH}");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[HorrorBuild] Build APK GAGAL dengan {summary.totalErrors} error.");
                EditorApplication.Exit(1);
            }
        }
        finally
        {
            PlayerSettings.Android.useCustomKeystore = originalUseCustomKeystore;
        }
    }

    public static void BuildAllBatch()
    {
        Debug.Log("[HorrorBuild] === MEMULAI BUILD TOTAL (BATCHMODE): ASSETBUNDLE + APK ===");
        try
        {
            // 1. Optimasi terrain & scene sebelum di-pack
            TerrainData hutanTd = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/New Terrain 8.asset");
            if (hutanTd != null)
            {
                KarthuliaTerrainHutanOptimizerOnly.OptimizeTerrainDataHutanAsset(hutanTd);
            }
            KarthuliaMobileOptimizer.OptimizeDesaTerrainDataTo4Layers();
            KarthuliaMobileOptimizer.OptimizeKarthuliaScene(false);

            AssetImporter importer = AssetImporter.GetAtPath(KARTHULIA_SCENE);
            if (importer != null && importer.assetBundleName != BUNDLE_NAME)
            {
                importer.assetBundleName = BUNDLE_NAME;
                importer.SaveAndReimport();
            }

            if (!Directory.Exists(BUNDLE_OUTPUT_DIR))
            {
                Directory.CreateDirectory(BUNDLE_OUTPUT_DIR);
            }

            var manifest = BuildPipeline.BuildAssetBundles(
                BUNDLE_OUTPUT_DIR,
                BuildAssetBundleOptions.None,
                BuildTarget.Android);

            if (manifest == null)
            {
                Debug.LogError("[HorrorBuild] Gagal membuat AssetBundle!");
                EditorApplication.Exit(1);
                return;
            }
            string[] allBundles = manifest.GetAllAssetBundles();
            Debug.Log($"[HorrorBuild] AssetBundle ({allBundles.Length} bundle: {string.Join(", ", allBundles)}) sukses dibuat. Melanjutkan build APK...");
            BuildAndroidAPKBatch();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[HorrorBuild] Exception during BuildAllBatch: {ex}");
            EditorApplication.Exit(1);
        }
    }
}
#endif
