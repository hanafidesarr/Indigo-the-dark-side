#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Tool Optimasi Komprehensif untuk Scene Karthulia (Mobile 60 FPS Target):
/// 1. Bake permanen 156 rumpun padi sawah di Editor menjadi 3 mesh terpadu (mengurangi 156 GameObjects).
/// 2. Bake Static Flags (BatchingStatic, Occluder/OccludeeStatic) ke seluruh lingkungan statis (mengurangi ratusan draw calls).
/// 3. Switch material lingkungan dari Standard (PBR) ke Mobile/Diffuse + aktifkan GPU Instancing.
/// 4. Tuning partikel asap api unggun & partikel lainnya untuk menekan overdraw GPU fillrate.
/// 5. Menghilangkan runtime mesh combining di KarhutlaStoryPrologue.cs agar scene start instan tanpa freeze.
/// </summary>
public static class KarthuliaComprehensiveOptimizerEditor
{
    private const string SCENE_PATH = "Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity";
    private const string COMBINED_MESH_DIR = "Assets/CUSTOM/Mesh/Combined";

    [MenuItem("Horror Tools/Karhutla/★ Run Comprehensive Mobile Optimization ★", priority = 1)]
    public static void RunOptimizationMenu()
    {
        RunOptimization(true);
    }

    public static void RunOptimizationBatch()
    {
        Debug.Log("[KarthuliaOptimizer] Menjalankan optimasi komprehensif batchmode...");
        RunOptimization(false);
        EditorApplication.Exit(0);
    }

    public static void RunOptimization(bool showDialog)
    {
        var currentScene = EditorSceneManager.GetActiveScene();
        if (currentScene.path != SCENE_PATH)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            currentScene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
        }

        Debug.Log("[KarthuliaOptimizer] === MEMULAI OPTIMASI KOMPREHENSIF KARTHULIA ===");

        // 1. Bake Padi Sawah di Editor
        int bakedPadiCount = BakeSawahPadiMeshes();

        // 2. Set Static Flags untuk seluruh objek lingkungan
        int staticCount = ApplyStaticFlagsToEnvironment();

        // 3. Optimasi Material & Shader ke Mobile/Diffuse + GPU Instancing
        int matCount = OptimizeMaterialsToMobile();

        // 4. Tuning Partikel
        int psCount = TuneParticleSystems();

        // 5. Simpan Scene & Asset Database
        EditorSceneManager.MarkSceneDirty(currentScene);
        EditorSceneManager.SaveScene(currentScene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string summary = $"Optimasi Komprehensif Berhasil Selesai!\n\n" +
                         $"• Padi Sawah: {bakedPadiCount} rumpun digabung menjadi 3 mesh terpadu permanen.\n" +
                         $"• Objek Statis: {staticCount} GameObject diberi flag Batching & Occlusion Static.\n" +
                         $"• Material: {matCount} material di-switch ke Mobile/Diffuse + GPU Instancing.\n" +
                         $"• Partikel: {psCount} ParticleSystem di-tune untuk performa mobile.\n" +
                         $"• Scene disimpan ke {SCENE_PATH}.";

        Debug.Log($"<color=green>[KarthuliaOptimizer] {summary.Replace("\n", " ")}</color>");

        if (showDialog)
        {
            EditorUtility.DisplayDialog("Optimasi Komprehensif Selesai", summary, "OK");
        }
    }

    /// <summary>
    /// Menggabungkan 156 rumpun padi individual menjadi 3 mesh terpadu per petak sawah secara permanen.
    /// </summary>
    private static int BakeSawahPadiMeshes()
    {
        GameObject sawahRoot = GameObject.Find("Sawah_Berundak_Karthulia");
        if (sawahRoot == null)
        {
            Debug.LogWarning("[KarthuliaOptimizer] Sawah_Berundak_Karthulia tidak ditemukan di scene.");
            return 0;
        }

        if (!Directory.Exists(COMBINED_MESH_DIR))
        {
            Directory.CreateDirectory(COMBINED_MESH_DIR);
        }

        Material padiMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/M_Padi_Karthulia.mat");

        string[] petakNames = new string[] { "Petak_1_Atas", "Petak_2_Tengah", "Petak_3_Bawah" };
        int totalCombined = 0;

        foreach (var pName in petakNames)
        {
            Transform petakTr = sawahRoot.transform.Find(pName);
            if (petakTr == null) continue;

            Transform rumpunContainer = petakTr.Find("Rumpun_Padi");
            if (rumpunContainer == null)
            {
                // Cek apakah sudah pernah digabung sebelumnya
                rumpunContainer = petakTr.Find("Combined_Rumpun_" + pName);
                if (rumpunContainer != null) continue; // Sudah optimal
                continue;
            }

            List<MeshFilter> childFilters = new List<MeshFilter>();
            List<GameObject> toDestroy = new List<GameObject>();

            foreach (Transform child in rumpunContainer)
            {
                if (child.name.StartsWith("Rumpun_"))
                {
                    MeshFilter mf = child.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        childFilters.Add(mf);
                        toDestroy.Add(child.gameObject);
                    }
                }
            }

            if (childFilters.Count == 0) continue;

            // Buat CombineInstance relatif terhadap rumpunContainer
            Matrix4x4 containerWorldToLocal = rumpunContainer.worldToLocalMatrix;
            CombineInstance[] combine = new CombineInstance[childFilters.Count];
            for (int i = 0; i < childFilters.Count; i++)
            {
                combine[i].mesh = childFilters[i].sharedMesh;
                combine[i].transform = containerWorldToLocal * childFilters[i].transform.localToWorldMatrix;
            }

            Mesh combinedMesh = new Mesh();
            combinedMesh.name = $"Mesh_Sawah_{pName}_Combined";
            combinedMesh.indexFormat = IndexFormat.UInt32;
            combinedMesh.CombineMeshes(combine, true, true);

            // Simpan mesh asset ke disk
            string assetPath = $"{COMBINED_MESH_DIR}/Mesh_Sawah_{pName}_Combined.asset";
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(combinedMesh, assetPath);

            // Pasang MeshFilter & MeshRenderer pada container
            MeshFilter cmf = rumpunContainer.GetComponent<MeshFilter>();
            if (cmf == null) cmf = rumpunContainer.gameObject.AddComponent<MeshFilter>();
            cmf.sharedMesh = combinedMesh;

            MeshRenderer cmr = rumpunContainer.GetComponent<MeshRenderer>();
            if (cmr == null) cmr = rumpunContainer.gameObject.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = padiMat;
            cmr.shadowCastingMode = ShadowCastingMode.Off;
            cmr.receiveShadows = false;
            cmr.lightProbeUsage = LightProbeUsage.Off;
            cmr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            // Hapus 156 objek individual
            foreach (var go in toDestroy)
            {
                Undo.DestroyObjectImmediate(go);
            }

            rumpunContainer.gameObject.name = $"Combined_Rumpun_{pName}";
            totalCombined += childFilters.Count;
            Debug.Log($"[KarthuliaOptimizer] Berhasil membake {childFilters.Count} rumpun padi pada {pName} -> {assetPath}");
        }

        return totalCombined;
    }

    /// <summary>
    /// Memberi StaticEditorFlags (BatchingStatic, OccluderStatic, OccludeeStatic) ke seluruh lingkungan statis.
    /// </summary>
    private static int ApplyStaticFlagsToEnvironment()
    {
        string[] staticRootNames = new string[]
        {
            "Sawah_Berundak_Karthulia",
            "Rumah_Warga_Desa",
            "Gubuk_Sawah_Petani",
            "Batu_Alam_Hutan",
            "Pagar_Jalan_Hutan",
            "Perimeter_Gunung_Tinggi",
            "Fitur_Air_Desa",
            "Kolam_Ikan_Warga",
            "Cube_Shelter_Placeholder",
            "Floor_Shelter_Platform",
            "Campfire_ApiUnggun_Besar",
            "Zona1_Basecamp_Shelter",
            "Zona2_Tong_Pembakar_Hutan",
            "Zona3_Puncak_Jurang_Amblas",
            "Pertigaan_Jalan_Bukit",
            "Dinding_Kiri_Belakang",
            "Tiang_Lentera_Pertigaan",
            "Tiang_Kolong_1"
        };

        StaticEditorFlags flags = StaticEditorFlags.BatchingStatic |
                                  StaticEditorFlags.OccluderStatic |
                                  StaticEditorFlags.OccludeeStatic;

        int count = 0;
        foreach (var rootName in staticRootNames)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null) continue;

            Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var tr in allTransforms)
            {
                if (tr == null) continue;
                GameObject go = tr.gameObject;

                // Jangan set static pada Light, Particle, Audio, Camera, atau Trigger
                if (go.GetComponent<Light>() != null) continue;
                if (go.GetComponent<ParticleSystem>() != null) continue;
                if (go.GetComponent<AudioSource>() != null) continue;
                if (go.GetComponent<Camera>() != null) continue;
                Collider col = go.GetComponent<Collider>();
                if (col != null && col.isTrigger) continue;

                GameObjectUtility.SetStaticEditorFlags(go, flags);
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Menukar shader material prop lingkungan ke Mobile/Diffuse dan mengaktifkan GPU Instancing.
    /// </summary>
    private static int OptimizeMaterialsToMobile()
    {
        Shader mobileDiffuse = Shader.Find("Mobile/Diffuse");
        if (mobileDiffuse == null)
        {
            Debug.LogWarning("[KarthuliaOptimizer] Shader Mobile/Diffuse tidak ditemukan. Mempertahankan shader bawaan.");
        }

        string[] targetMaterials = new string[]
        {
            "Assets/CUSTOM/Material/M_Padi_Karthulia.mat",
            "Assets/CUSTOM/Material/Wood light.mat",
            "Assets/CUSTOM/Material/Wood light 1.mat",
            "Assets/CUSTOM/Material/M_Rock_Forest.mat",
            "Assets/CUSTOM/Material/M_Bambu_Karthulia.mat",
            "Assets/CUSTOM/Material/M_Burnt_Bark_Full.mat",
            "Assets/CUSTOM/Material/M_Bark_Mahoni.mat",
            "Assets/CUSTOM/Material/M_Daun_Teratai.mat",
            "Assets/CUSTOM/Material/dipan kayu.mat"
        };

        int count = 0;
        foreach (var matPath in targetMaterials)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) continue;

            Undo.RecordObject(mat, "Optimize Material for Mobile");

            Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
            Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;

            if (mobileDiffuse != null && mat.shader != mobileDiffuse)
            {
                mat.shader = mobileDiffuse;
                if (mainTex != null && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            }

            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            count++;
        }

        return count;
    }

    /// <summary>
    /// Tuning partikel asap dan partikel lainnya agar tidak membebani fillrate GPU.
    /// </summary>
    private static int TuneParticleSystems()
    {
        int count = 0;
        ParticleSystem[] allPs = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ps in allPs)
        {
            if (ps == null) continue;
            string name = ps.gameObject.name;

            Undo.RecordObject(ps, "Tune Particle System");
            var main = ps.main;

            if (name == "Kepulan_Asap")
            {
                main.maxParticles = 30;
                var em = ps.emission;
                em.rateOverTime = 4f;
                count++;
            }
            else if (name == "Particle KENCING")
            {
                main.maxParticles = 50;
                var em = ps.emission;
                em.rateOverTime = 20f;
                count++;
            }
            else if (name.Contains("HeavyRain") || name.Contains("Hujan"))
            {
                main.maxParticles = 120;
                var em = ps.emission;
                em.rateOverTime = 45f;
                count++;
            }
            EditorUtility.SetDirty(ps);
        }

        return count;
    }
}
#endif
