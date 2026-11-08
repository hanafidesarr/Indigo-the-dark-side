#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor utility to configure the Karhutla (Karthulia) scene for AssetBundle Browser
/// and automatically add/duplicate its display and LevelSetup entry in MainMenu.unity.
/// </summary>
public static class KarhutlaMainMenuSetupEditor
{
    private const string KARTHULIA_SCENE_PATH = "Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity";
    private const string MAIN_MENU_SCENE_PATH = "Assets/HorrorEyes/HE Project/Scenes/MainMenu.unity";
    private const string BUNDLE_NAME = "karthulia";
    private const string SCENE_NAME = "Karthulia";
    private const string DISPLAY_NAME = "Karhutla";
    private const string EXAMPLE_URL = "https://drive.google.com/uc?export=download&id=EXAMPLE_KARHUTLA_BUNDLE_ID";

    [MenuItem("Horror Tools/Karhutla/1. Setup Karhutla in Main Menu (Copy Display + Example Link)")]
    public static void SetupKarhutlaInMainMenu()
    {
        EnsureAssetBundleAssigned();

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.LogWarning("[KarhutlaMainMenuSetup] Cancelled by user.");
            return;
        }

        var scene = EditorSceneManager.OpenScene(MAIN_MENU_SCENE_PATH, OpenSceneMode.Single);
        MainMenu mainMenu = UnityEngine.Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
        if (mainMenu == null)
        {
            Debug.LogError("[KarhutlaMainMenuSetup] Could not find MainMenu component in MainMenu.unity!");
            return;
        }

        Undo.RecordObject(mainMenu, "Setup Karhutla in MainMenu");

        // Find an existing level preview GameObject to copy
        GameObject templateShowGO = null;
        if (mainMenu.m_levels != null && mainMenu.m_levels.Length > 0)
        {
            for (int i = mainMenu.m_levels.Length - 1; i >= 0; i--)
            {
                if (mainMenu.m_levels[i].m_levelShowGameobject != null)
                {
                    templateShowGO = mainMenu.m_levels[i].m_levelShowGameobject;
                    break;
                }
            }
        }

        // Check if Karhutla level entry already exists
        int existingIndex = -1;
        if (mainMenu.m_levels != null)
        {
            for (int i = 0; i < mainMenu.m_levels.Length; i++)
            {
                if (string.Equals(mainMenu.m_levels[i].m_sceneName, SCENE_NAME, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(mainMenu.m_levels[i].name, DISPLAY_NAME, StringComparison.OrdinalIgnoreCase))
                {
                    existingIndex = i;
                    break;
                }
            }
        }

        GameObject karhutlaShowGO = null;
        if (existingIndex >= 0 && mainMenu.m_levels[existingIndex].m_levelShowGameobject != null)
        {
            karhutlaShowGO = mainMenu.m_levels[existingIndex].m_levelShowGameobject;
        }
        else if (templateShowGO != null)
        {
            Transform parent = templateShowGO.transform.parent;
            if (parent != null)
            {
                Transform existingChild = parent.Find(DISPLAY_NAME);
                if (existingChild != null)
                {
                    karhutlaShowGO = existingChild.gameObject;
                }
            }

            if (karhutlaShowGO == null)
            {
                karhutlaShowGO = UnityEngine.Object.Instantiate(templateShowGO, templateShowGO.transform.parent);
                karhutlaShowGO.name = DISPLAY_NAME;
                karhutlaShowGO.transform.localPosition = templateShowGO.transform.localPosition;
                karhutlaShowGO.transform.localRotation = templateShowGO.transform.localRotation;
                karhutlaShowGO.transform.localScale = templateShowGO.transform.localScale;
                karhutlaShowGO.SetActive(false);
                Undo.RegisterCreatedObjectUndo(karhutlaShowGO, "Create Karhutla MainMenu Preview");
            }
        }

        LevelSetup karhutlaSetup = new LevelSetup
        {
            name = DISPLAY_NAME,
            m_sceneName = SCENE_NAME,
            m_description = "Mencari tempat aman di tengah kabut asap dan badai hutan gambut.",
            m_levelShowGameobject = karhutlaShowGO,
            m_lockByDefault = false,
            m_lockState = 0,
            m_price = 0,
            url = EXAMPLE_URL
        };

        if (existingIndex >= 0)
        {
            mainMenu.m_levels[existingIndex] = karhutlaSetup;
            Debug.Log($"[KarhutlaMainMenuSetup] Updated existing '{DISPLAY_NAME}' entry at index {existingIndex} in MainMenu.m_levels.");
        }
        else
        {
            int oldLen = mainMenu.m_levels != null ? mainMenu.m_levels.Length : 0;
            LevelSetup[] newLevels = new LevelSetup[oldLen + 1];
            for (int i = 0; i < oldLen; i++)
            {
                newLevels[i] = mainMenu.m_levels[i];
            }
            newLevels[oldLen] = karhutlaSetup;
            mainMenu.m_levels = newLevels;
            Debug.Log($"[KarhutlaMainMenuSetup] Added new '{DISPLAY_NAME}' entry (scene: {SCENE_NAME}) at index {oldLen} in MainMenu.m_levels.");
        }

        EditorUtility.SetDirty(mainMenu);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        EditorUtility.DisplayDialog(
            "Karhutla Main Menu Setup Complete",
            $"Berhasil menambahkan '{DISPLAY_NAME}' (Scene: {SCENE_NAME}) ke MainMenu.unity:\n\n" +
            $"• Tampilan 3D Preview: {(karhutlaShowGO != null ? karhutlaShowGO.name : "None")}\n" +
            $"• AssetBundle Name: {BUNDLE_NAME}\n" +
            $"• Example URL: {EXAMPLE_URL}",
            "OK");
    }

    [MenuItem("Horror Tools/Karhutla/2. Build Karhutla AssetBundle (Android)")]
    public static void BuildKarhutlaAssetBundleAndroid()
    {
        // Pastikan Terrain_Hutan (1 Layer ForestFloor, 129x129, SplatAlpha 64x64) & Scene Karthulia sudah teroptimasi penuh sebelum di-pack ke AssetBundle
        TerrainData hutanTd = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/New Terrain 8.asset");
        if (hutanTd != null)
        {
            KarthuliaTerrainHutanOptimizerOnly.OptimizeTerrainDataHutanAsset(hutanTd);
        }
        KarthuliaMobileOptimizer.OptimizeDesaTerrainDataTo4Layers();
        KarthuliaMobileOptimizer.OptimizeKarthuliaScene(false);

        EnsureAssetBundleAssigned();

        string outputDir = Path.Combine("AssetBundles", "Android");
        if (!Directory.Exists(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        AssetBundleBuild[] builds = new AssetBundleBuild[1];
        builds[0].assetBundleName = BUNDLE_NAME;
        builds[0].assetNames = new string[] { KARTHULIA_SCENE_PATH };

        var manifest = BuildPipeline.BuildAssetBundles(
            outputDir,
            builds,
            BuildAssetBundleOptions.None,
            BuildTarget.Android);

        if (manifest != null)
        {
            string bundleFile = Path.Combine(outputDir, BUNDLE_NAME);
            Debug.Log($"[KarhutlaMainMenuSetup] Successfully built AssetBundle: {bundleFile}");
            EditorUtility.DisplayDialog(
                "Build AssetBundle Berhasil",
                $"AssetBundle '{BUNDLE_NAME}' berhasil di-build ke:\n{bundleFile}",
                "OK");
        }
        else
        {
            Debug.LogError("[KarhutlaMainMenuSetup] BuildAssetBundles failed. Check Console for details.");
        }
    }

    private static void EnsureAssetBundleAssigned()
    {
        // Bersihkan jika ada asset non-scene yang tidak sengaja memakai nama bundle karthulia
        string[] existingBundleAssets = AssetDatabase.GetAssetPathsFromAssetBundle(BUNDLE_NAME);
        if (existingBundleAssets != null)
        {
            foreach (string path in existingBundleAssets)
            {
                if (path != KARTHULIA_SCENE_PATH)
                {
                    AssetImporter imp = AssetImporter.GetAtPath(path);
                    if (imp != null)
                    {
                        imp.assetBundleName = null;
                        imp.SaveAndReimport();
                        Debug.Log($"[KarhutlaMainMenuSetup] Cleared bundle name from non-scene asset: {path}");
                    }
                }
            }
        }

        AssetImporter importer = AssetImporter.GetAtPath(KARTHULIA_SCENE_PATH);
        if (importer != null && importer.assetBundleName != BUNDLE_NAME)
        {
            importer.assetBundleName = BUNDLE_NAME;
            importer.SaveAndReimport();
            Debug.Log($"[KarhutlaMainMenuSetup] Assigned assetBundleName='{BUNDLE_NAME}' to {KARTHULIA_SCENE_PATH}");
        }
    }
}
#endif
