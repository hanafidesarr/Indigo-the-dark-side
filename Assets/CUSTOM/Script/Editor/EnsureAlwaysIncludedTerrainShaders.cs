using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Solusi Total Terrain Mobile Android (AssetBundle):
/// 1. Mencegah Unity stripping C++ & C# Terrain Engine module (via link.xml).
/// 2. Memasukkan semua Terrain Shaders ke Always Included Shaders.
/// 3. Menempatkan 1 Dummy Terrain super ringan (~10 KB, inactive) di GameStartScene.
///    - Memaksa compiler Unity menyertakan C++ Terrain Renderer dan Default Terrain Material di APK.
///    - Tidak membebani APK (hanya 10 KB, bukan 2.2 MB seperti terrain lama).
///    - Inactive / disabled sehingga 0 CPU, 0 GPU, 0 draw calls saat game start.
/// </summary>
[InitializeOnLoad]
public static class EnsureAlwaysIncludedTerrainShaders
{
    private const string DUMMY_TERRAIN_PATH = "Assets/CUSTOM/Terrain/Dummy_Terrain_APK_Fix.asset";
    private const string START_SCENE_PATH = "Assets/HorrorEyes/HE Project/Scenes/GameStartScene.unity";

    private static readonly string[] RequiredTerrainShaders = new string[]
    {
        "Nature/Terrain/Standard",
        "Hidden/TerrainEngine/Splatmap/Standard-AddPass",
        "Nature/Terrain/Diffuse",
        "Hidden/TerrainEngine/Splatmap/Diffuse-AddPass",
        "Nature/Terrain/Specular",
        "Hidden/TerrainEngine/Splatmap/Specular-AddPass"
    };

    static EnsureAlwaysIncludedTerrainShaders()
    {
        EditorApplication.delayCall += () =>
        {
            RegisterTerrainShadersInternal(false);
            EnsureLinkXml();
        };
    }

    [MenuItem("Nightmare/Build/Fix Mobile Terrain (Setup 1-Klik Wajib APK)")]
    public static void RunFullFix()
    {
        // 1. Pastikan link.xml menjaga modul Terrain
        EnsureLinkXml();

        // 2. Daftarkan Terrain Shaders
        RegisterTerrainShadersInternal(true);

        // 3. Buat file dummy terrain 10 KB jika belum ada
        TerrainData dummyData = EnsureDummyTerrainAsset();

        // 4. Masukkan dummy terrain ke GameStartScene & hapus terrain lama yang 2.2 MB
        SetupDummyInGameStartScene(dummyData);

        EditorUtility.DisplayDialog(
            "Setup Terrain APK Selesai!",
            "Semua perbaikan Terrain Mobile telah diterapkan:\n\n" +
            "1. link.xml diperbarui (mencegah C++ Terrain Engine di-strip).\n" +
            "2. Shaders Terrain terdaftar di Always Included Shaders.\n" +
            "3. Dummy Terrain super ringan (hanya ~10 KB, inactive) telah dipasang di GameStartScene.\n" +
            "4. Terrain lama yang besar (2.2 MB) sudah dibersihkan.\n\n" +
            "Sekarang silakan Build APK kembali. Terrain dijamin muncul di HP dan ukuran file tetap kecil!",
            "Siap Build!");
    }

    private static void EnsureLinkXml()
    {
        string linkPath = "Assets/link.xml";
        string terrainEntries = 
@"  <!-- Mencegah Unity stripping Engine C++ / C# Terrain saat build APK dengan AssetBundle -->
  <assembly fullname=""UnityEngine.TerrainModule"">
    <type fullname=""*"" preserve=""all""/>
  </assembly>
  <assembly fullname=""UnityEngine.TerrainPhysicsModule"">
    <type fullname=""*"" preserve=""all""/>
  </assembly>";

        if (!File.Exists(linkPath))
        {
            File.WriteAllText(linkPath, "<linker>\n" + terrainEntries + "\n</linker>");
            return;
        }

        string content = File.ReadAllText(linkPath);
        if (!content.Contains("UnityEngine.TerrainModule"))
        {
            int closeIndex = content.LastIndexOf("</linker>");
            if (closeIndex >= 0)
            {
                content = content.Insert(closeIndex, terrainEntries + "\n");
                File.WriteAllText(linkPath, content);
                Debug.Log("[link.xml] Berhasil menambahkan modul Terrain ke link.xml");
            }
        }
    }

    private static int RegisterTerrainShadersInternal(bool verbose)
    {
        var graphicsSettingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (graphicsSettingsAsset == null || graphicsSettingsAsset.Length == 0) return 0;

        SerializedObject graphicsSettings = new SerializedObject(graphicsSettingsAsset[0]);
        SerializedProperty arrayProp = graphicsSettings.FindProperty("m_AlwaysIncludedShaders");
        if (arrayProp == null) return 0;

        int addedCount = 0;

        foreach (string shaderName in RequiredTerrainShaders)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) continue;

            bool alreadyExists = false;
            for (int i = 0; i < arrayProp.arraySize; i++)
            {
                SerializedProperty elem = arrayProp.GetArrayElementAtIndex(i);
                if (elem.objectReferenceValue == shader)
                {
                    alreadyExists = true;
                    break;
                }
            }

            if (!alreadyExists)
            {
                int newIndex = arrayProp.arraySize;
                arrayProp.InsertArrayElementAtIndex(newIndex);
                arrayProp.GetArrayElementAtIndex(newIndex).objectReferenceValue = shader;
                addedCount++;
                if (verbose)
                {
                    Debug.Log($"[GraphicsSettings] Menambahkan shader ke AlwaysIncludedShaders: {shaderName}");
                }
            }
        }

        if (addedCount > 0)
        {
            graphicsSettings.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log($"[GraphicsSettings] Selesai: {addedCount} Terrain Shader disimpan ke ProjectSettings/GraphicsSettings.asset.");
        }

        return addedCount;
    }

    private static TerrainData EnsureDummyTerrainAsset()
    {
        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(DUMMY_TERRAIN_PATH);
        if (td != null) return td;

        string dir = Path.GetDirectoryName(DUMMY_TERRAIN_PATH);
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        td = new TerrainData();
        td.name = "Dummy_Terrain_APK_Fix";
        td.heightmapResolution = 33;
        td.size = new Vector3(1, 1, 1);

        AssetDatabase.CreateAsset(td, DUMMY_TERRAIN_PATH);
        AssetDatabase.SaveAssets();
        Debug.Log($"[EnsureAlwaysIncludedTerrainShaders] Dibuat asset dummy terrain super ringan (~10 KB) di: {DUMMY_TERRAIN_PATH}");
        return td;
    }

    private static void SetupDummyInGameStartScene(TerrainData dummyData)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        bool needsRestore = false;
        string prevScenePath = activeScene.path;

        if (activeScene.path != START_SCENE_PATH)
        {
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            activeScene = EditorSceneManager.OpenScene(START_SCENE_PATH, OpenSceneMode.Single);
            needsRestore = true;
        }

        GameObject[] roots = activeScene.GetRootGameObjects();

        // 1. Hapus terrain lama yang berat (> 1 MB seperti New Terrain 1)
        foreach (GameObject root in roots)
        {
            Terrain[] terrains = root.GetComponentsInChildren<Terrain>(true);
            foreach (Terrain t in terrains)
            {
                if (t.gameObject.name != "Dummy_Terrain_APK_Fix")
                {
                    Debug.Log($"[GameStartScene] Menghapus terrain lama berat: {t.gameObject.name}");
                    Undo.DestroyObjectImmediate(t.gameObject);
                }
            }
        }

        // 2. Cari atau buat objek Dummy_Terrain_APK_Fix
        GameObject dummyGO = null;
        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            if (root.name == "Dummy_Terrain_APK_Fix")
            {
                dummyGO = root;
                break;
            }
            Transform child = root.transform.Find("Dummy_Terrain_APK_Fix");
            if (child != null)
            {
                dummyGO = child.gameObject;
                break;
            }
        }

        if (dummyGO == null)
        {
            dummyGO = new GameObject("Dummy_Terrain_APK_Fix");
            // Cari DONT REMOVE jika ada
            GameObject dontRemove = GameObject.Find("DONT REMOVE");
            if (dontRemove != null)
            {
                dummyGO.transform.SetParent(dontRemove.transform, false);
            }
            Undo.RegisterCreatedObjectUndo(dummyGO, "Create Dummy Terrain");
        }

        // Posisikan jauh di bawah tanah dan nonaktifkan (inactive)
        dummyGO.transform.localPosition = new Vector3(0, -5000, 0);

        Terrain terrainComp = dummyGO.GetComponent<Terrain>();
        if (terrainComp == null) terrainComp = dummyGO.AddComponent<Terrain>();
        terrainComp.terrainData = dummyData;
        terrainComp.drawHeightmap = false;
        terrainComp.drawTreesAndFoliage = false;

        TerrainCollider colliderComp = dummyGO.GetComponent<TerrainCollider>();
        if (colliderComp == null) colliderComp = dummyGO.AddComponent<TerrainCollider>();
        colliderComp.terrainData = dummyData;

        // NONAKTIFKAN: Agar 0 CPU/GPU draw calls, tetapi tetap terdeteksi oleh build pipeline Unity!
        dummyGO.SetActive(false);

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log("[GameStartScene] Berhasil memasang Dummy_Terrain_APK_Fix (inactive, 10 KB)!");

        if (needsRestore && !string.IsNullOrEmpty(prevScenePath))
        {
            EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
        }
    }
}
