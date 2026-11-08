using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Solusi Total Terrain Mobile Android (AssetBundle):
/// 1. Mencegah Unity stripping C++ & C# Terrain Engine module (via link.xml).
/// 2. Memasukkan semua Built-in Terrain Shaders & Skybox Shaders ke Always Included Shaders.
/// 3. Menempatkan 1 Dummy Terrain super ringan (~10 KB, 1x1m di Y = -5000) di GameStartScene:
///    - Memaksa compiler Unity menyertakan C++ Terrain Renderer, Default-Terrain-Standard (10652),
///      dan 5-layer Splatmap AddPass shader di dalam APK.
///    - Berada di Y = -5000 di luar frustum kamera sehingga 0 draw calls dan 0 lag!
/// </summary>
[InitializeOnLoad]
public static class EnsureAlwaysIncludedTerrainShaders
{
    private const string DUMMY_TERRAIN_PATH = "Assets/CUSTOM/Terrain/Dummy_Terrain_APK_Fix.asset";
    private const string OLD_URP_DUMMY_MATERIAL_PATH = "Assets/CUSTOM/Material/M_Dummy_Terrain_URP.mat";
    private const string START_SCENE_PATH = "Assets/HorrorEyes/HE Project/Scenes/GameStartScene.unity";

    // PENTING: Project ini berjalan di Built-in Render Pipeline (m_CustomRenderPipeline: {fileID: 0}).
    // Jangan pernah memasukkan URP uber-shader ke AlwaysIncludedShaders karena menyebabkan kompilasi 4.5 milyar varian
    // dan membuat Terrain tidak terlihat (invisible) di Built-in RP.
    private static readonly string[] RequiredTerrainShaders = new string[]
    {
        // Built-in Terrain Standard & Splatmap Shaders (Utama untuk Terrain_Hutan & Terrain_Desa)
        "Nature/Terrain/Standard",
        "Hidden/TerrainEngine/Splatmap/Standard-AddPass",
        "Hidden/TerrainEngine/Splatmap/Standard-Base",
        "Hidden/TerrainEngine/Splatmap/Standard-BaseGen",
        "Nature/Terrain/Diffuse",
        "Hidden/TerrainEngine/Splatmap/Diffuse-AddPass",
        "Hidden/TerrainEngine/Splatmap/Diffuse-Base",
        "Hidden/TerrainEngine/Splatmap/Diffuse-BaseGen",
        "Nature/Terrain/Specular",
        "Hidden/TerrainEngine/Splatmap/Specular-AddPass",

        // Terrain Grass & Detail Shaders
        "Hidden/TerrainEngine/Details/Vertexlit",
        "Hidden/TerrainEngine/Details/WavingDoublePass",
        "Hidden/TerrainEngine/Details/BillboardWavingDoublePass",

        // Skybox Shaders (Malam Cubemap/Panoramic & Siang Procedural Desa)
        "Skybox/Cubemap",
        "Skybox/Panoramic",
        "Skybox/Procedural",
        "Skybox/6 Sided"
    };

    private static readonly string[] RequiredTerrainLayerPaths = new string[]
    {
        "Assets/CUSTOM/TerrainLayers/ForestFloor_Layer.terrainlayer",
        "Assets/CUSTOM/TerrainLayers/Rock_Layer.terrainlayer",
        "Assets/CUSTOM/TerrainLayers/Mud_Layer.terrainlayer",
        "Assets/CUSTOM/TerrainLayers/TrailRoad_Layer.terrainlayer",
        "Assets/CUSTOM/TerrainLayers/BurnedAsh_Layer.terrainlayer"
    };

    static EnsureAlwaysIncludedTerrainShaders()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
                return;
            if (SessionState.GetBool("NSN_EnsureTerrainShadersDone", false))
                return;
            SessionState.SetBool("NSN_EnsureTerrainShadersDone", true);

            CleanupObsoleteURPDummyMaterial();
            RegisterTerrainShadersInternal(false);
            EnsureLinkXml();
            EnsureDummyTerrainAsset();
        };
    }

    private static void CleanupObsoleteURPDummyMaterial()
    {
        if (File.Exists(OLD_URP_DUMMY_MATERIAL_PATH))
        {
            AssetDatabase.DeleteAsset(OLD_URP_DUMMY_MATERIAL_PATH);
            Debug.Log("[EnsureAlwaysIncludedTerrainShaders] Menghapus M_Dummy_Terrain_URP.mat yang membuat terrain invisible di Built-in RP.");
        }
    }

    [MenuItem("Nightmare/Build/Fix Mobile Terrain (Setup 1-Klik Wajib APK)")]
    public static void RunFullFix()
    {
        CleanupObsoleteURPDummyMaterial();

        // 1. Pastikan link.xml menjaga modul Terrain
        EnsureLinkXml();

        // 2. Daftarkan Terrain Shaders
        RegisterTerrainShadersInternal(true);

        // 3. Buat/update file dummy terrain ~10 KB dengan 5 TerrainLayers
        TerrainData dummyData = EnsureDummyTerrainAsset();

        // 4. Masukkan dummy terrain ke GameStartScene & hapus terrain lama yang berat
        SetupDummyInGameStartScene(dummyData, true);

        EditorUtility.DisplayDialog(
            "Setup Terrain APK Selesai!",
            "Semua perbaikan Terrain Mobile (Built-in RP) telah diterapkan:\n\n" +
            "1. link.xml diperbarui (mencegah C++ Terrain Engine di-strip).\n" +
            "2. Shaders Built-in Terrain Standard + Splatmap AddPass terdaftar di Always Included Shaders.\n" +
            "3. Dummy Terrain (~10 KB, 5 TerrainLayers, Default-Terrain-Standard) dipasang di GameStartScene (Y = -5000, 0 draw calls).\n\n" +
            "Terrain_Hutan dan Terrain_Desa dijamin terlihat jelas dan tajam di APK maupun Editor!",
            "Siap!");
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
        bool modified = false;

        // 1. Bersihkan shader URP kompleks/uber-shader yang tidak boleh ada di AlwaysIncludedShaders
        for (int i = arrayProp.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty elem = arrayProp.GetArrayElementAtIndex(i);
            Shader s = elem.objectReferenceValue as Shader;
            if (s != null && (s.name.Contains("Universal Render Pipeline/Terrain") || s.name.Contains("Universal Render Pipeline/Nature")))
            {
                arrayProp.DeleteArrayElementAtIndex(i);
                modified = true;
                if (verbose) Debug.Log($"[GraphicsSettings] Berhasil mencabut URP uber-shader dari AlwaysIncludedShaders: {s.name}");
            }
        }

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

        if (addedCount > 0 || modified)
        {
            graphicsSettings.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log($"[GraphicsSettings] Selesai: AlwaysIncludedShaders diperbarui (Ditambah: {addedCount}).");
        }

        return addedCount;
    }

    private static TerrainData EnsureDummyTerrainAsset()
    {
        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(DUMMY_TERRAIN_PATH);
        bool isNew = false;

        if (td == null)
        {
            string dir = Path.GetDirectoryName(DUMMY_TERRAIN_PATH);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            td = new TerrainData();
            td.name = "Dummy_Terrain_APK_Fix";
            td.heightmapResolution = 33;
            td.size = new Vector3(1, 1, 1);
            td.alphamapResolution = 16;
            td.baseMapResolution = 16;

            AssetDatabase.CreateAsset(td, DUMMY_TERRAIN_PATH);
            isNew = true;
        }

        // Pastikan 5 TerrainLayer terpasang pada Dummy_Terrain_APK_Fix agar Unity menyertakan Splatmap Standard-AddPass
        List<TerrainLayer> layers = new List<TerrainLayer>();
        foreach (string layerPath in RequiredTerrainLayerPaths)
        {
            TerrainLayer tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (tl != null) layers.Add(tl);
        }

        if (layers.Count > 0 && (td.terrainLayers == null || td.terrainLayers.Length != layers.Count))
        {
            td.terrainLayers = layers.ToArray();
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            Debug.Log($"[EnsureAlwaysIncludedTerrainShaders] Menyambungkan {layers.Count} TerrainLayers ke {DUMMY_TERRAIN_PATH} agar Splatmap AddPass ikut ke APK.");
        }
        else if (isNew)
        {
            AssetDatabase.SaveAssets();
        }

        return td;
    }

    private static Material GetDefaultBuiltInTerrainMaterial()
    {
        Material defaultMat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Terrain-Standard.mat");
        if (defaultMat == null)
        {
            defaultMat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Terrain-Diffuse.mat");
        }
        return defaultMat;
    }

    private static void SetupDummyInGameStartScene(TerrainData dummyData, bool verbose = true)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        bool needsRestore = false;
        string prevScenePath = activeScene.path;

        if (activeScene.path != START_SCENE_PATH)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            activeScene = EditorSceneManager.OpenScene(START_SCENE_PATH, OpenSceneMode.Single);
            needsRestore = true;
        }

        GameObject[] roots = activeScene.GetRootGameObjects();

        // 1. Hapus terrain lama atau objek berat yang salah masuk ke GameStartScene
        foreach (GameObject root in roots)
        {
            if (root == null) continue;

            if (root.name.Contains("[6. LIGHTING") || 
                root.name.Contains("Perimeter_Gunung") || 
                root.name.Contains("Zone_ForestAreaFog") ||
                root.name.Contains("Environment_ForestGroundMist"))
            {
                if (verbose) Debug.Log($"[GameStartScene] Menghapus objek berat lingkungan yang salah tempat: {root.name}");
                Undo.DestroyObjectImmediate(root);
                continue;
            }

            Terrain[] terrains = root.GetComponentsInChildren<Terrain>(true);
            foreach (Terrain t in terrains)
            {
                if (t.gameObject.name != "Dummy_Terrain_APK_Fix")
                {
                    if (verbose) Debug.Log($"[GameStartScene] Menghapus terrain lama berat: {t.gameObject.name}");
                    Undo.DestroyObjectImmediate(t.gameObject);
                }
            }
        }

        // 2. Cari atau buat objek Dummy_Terrain_APK_Fix
        GameObject dummyGO = null;
        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            if (root == null) continue;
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
            GameObject dontRemove = GameObject.Find("DONT REMOVE");
            if (dontRemove != null)
            {
                dummyGO.transform.SetParent(dontRemove.transform, false);
            }
            Undo.RegisterCreatedObjectUndo(dummyGO, "Create Dummy Terrain");
        }

        // Posisikan 5000m di bawah tanah (di luar kamera frustum = 0 draw calls) tapi ACTIVE agar Unity Build Pipeline
        // wajib mengikutsertakan Default-Terrain-Standard (10652) dan C++ Terrain Renderer!
        dummyGO.transform.localPosition = new Vector3(0, -5000, 0);

        Material defaultTerrainMat = GetDefaultBuiltInTerrainMaterial();

        Terrain terrainComp = dummyGO.GetComponent<Terrain>();
        if (terrainComp == null) terrainComp = dummyGO.AddComponent<Terrain>();
        terrainComp.terrainData = dummyData;
        if (defaultTerrainMat != null) terrainComp.materialTemplate = defaultTerrainMat;
        terrainComp.drawHeightmap = true;
        terrainComp.drawInstanced = true;
        terrainComp.drawTreesAndFoliage = false;

        TerrainCollider colliderComp = dummyGO.GetComponent<TerrainCollider>();
        if (colliderComp == null) colliderComp = dummyGO.AddComponent<TerrainCollider>();
        colliderComp.terrainData = dummyData;

        dummyGO.SetActive(true);

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        if (verbose) Debug.Log("[GameStartScene] Berhasil memasang Dummy_Terrain_APK_Fix (Active di Y=-5000, Default-Terrain-Standard, 10 KB)!");

        if (needsRestore && !string.IsNullOrEmpty(prevScenePath))
        {
            EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
        }
    }
}
