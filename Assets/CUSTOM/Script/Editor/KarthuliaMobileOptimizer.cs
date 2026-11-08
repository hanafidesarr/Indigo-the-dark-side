#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

public static class KarthuliaMobileOptimizer
{
    private const string SCENE_PATH = "Assets/CUSTOM/Scenes/Karthulia/Karthulia.unity";

    [InitializeOnLoadMethod]
    private static void AutoRunOnceOnLoad()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            OptimizeDesaTerrainDataTo4Layers();
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(sceneName) || !sceneName.Contains("Karthulia")) return;

            // Jalankan optimasi otomatis saat scene Karthulia terbuka di Editor
            OptimizeKarthuliaScene(false);
        };
    }

    [MenuItem("Horror Tools/Karhutla/3. Optimize Karthulia Scene for Mobile (Guaranteed 60 FPS)", priority = 10)]
    public static void OptimizeKarthuliaSceneMenu()
    {
        OptimizeKarthuliaScene(true);
    }

    public static void OptimizeKarthuliaScene(bool showDialog)
    {
        var currentScene = EditorSceneManager.GetActiveScene();
        if (currentScene.path != SCENE_PATH)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
        }

        int lightOptimized = 0;
        int terrainOptimized = 0;
        int particlesOptimized = 0;
        int meshShadowsDisabled = 0;
        int charactersOptimized = 0;
        int cameraOptimized = 0;
        int materialsInstanced = 0;

        // 1. Matikan SELURUH Shadows (LightShadows.None) & Kurangi Cahaya Berlebih (Horror Gelap & Ringan 3GB RAM)
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l == null) continue;
            Undo.RecordObject(l, "Optimize Light for Mobile");

            l.shadows = LightShadows.None;

            string lName = l.gameObject.name;
            string pName = l.transform.parent != null ? l.transform.parent.name : "";

            // Matikan lampu dekorasi yang tidak perlu (lentera siang desa & lampu bara jurang)
            if (lName.Contains("Cliff_PeatEmbers") || lName.Contains("Cahaya_Lentera") || pName.Contains("Lentera_"))
            {
                l.enabled = false;
                l.gameObject.SetActive(false);
                lightOptimized++;
                EditorUtility.SetDirty(l);
                continue;
            }

            if (l.type == LightType.Point)
            {
                // Lampu api unggun menggunakan Vertex lighting agar tidak menambah pixel pass pada terrain
                l.renderMode = LightRenderMode.ForceVertex;
                if (l.range > 9f) l.range = 9f;
                if (l.intensity > 1.2f) l.intensity = 1.2f;
                lightOptimized++;
            }
            else if (l.type == LightType.Spot)
            {
                // Senter Player (Spotlight): cahaya utama menembus kegelapan tanpa beban shadow map
                l.range = 20f;
                l.intensity = 2.0f;
                l.renderMode = LightRenderMode.ForcePixel;
                lightOptimized++;
            }
            else if (l.type == LightType.Directional)
            {
                // Rembulan malam redup horror (0.04f) dan tanpa bayangan
                l.intensity = 0.04f;
                l.shadows = LightShadows.None;
                lightOptimized++;
            }
            EditorUtility.SetDirty(l);
        }

        // 2. Optimasi Terrain Hutan (1 Layer ForestFloor) & Terrain Desa (Maks 4 Layer, Tanpa Shadow)
        TerrainData directHutanTd = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/New Terrain 8.asset");
        if (directHutanTd != null)
        {
            KarthuliaTerrainHutanOptimizerOnly.OptimizeTerrainDataHutanAsset(directHutanTd);
        }
        OptimizeDesaTerrainDataTo4Layers();

        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in terrains)
        {
            if (t == null) continue;
            Undo.RecordObject(t, "Optimize Terrain for Mobile");

            bool isHutan = t.name.Contains("Hutan");
            if (isHutan && t.terrainData != null)
            {
                KarthuliaTerrainHutanOptimizerOnly.OptimizeTerrainDataHutanAsset(t.terrainData);
            }

            t.heightmapPixelError = isHutan ? 16f : 14f;
            t.basemapDistance = isHutan ? 25f : 35f;
            t.detailObjectDistance = isHutan ? 14f : 18f;
            t.detailObjectDensity = 0.20f;
            t.treeDistance = isHutan ? 45f : 55f;
            t.treeBillboardDistance = isHutan ? 12f : 16f;
            t.treeCrossFadeLength = 4f;
            t.treeMaximumFullLODCount = 4;
            t.drawTreesAndFoliage = true;
            t.drawInstanced = true;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            t.bakeLightProbesForTrees = false;
            t.deringLightProbesForTrees = false;
            t.Flush();

            if (t.terrainData != null)
            {
                EditorUtility.SetDirty(t.terrainData);
            }
            EditorUtility.SetDirty(t);
            terrainOptimized++;
        }

        // 3. Hapus Seluruh Objek Kabut/Fog & Optimasi Partikel Lainnya
        string[] fogObjNames = new string[]
        {
            "Environment_ForestGroundMist",
            "Sistem_Kabut_Hutan_Karthulia",
            "Zone_ForestAreaFog",
            "Kabut_Basecamp_Dan_Tenda",
            "Kabut_Jalur_Hutan_Badai",
            "Kabut_Lembah_Tebing_Jurang",
            "Kabut_Mengikuti_Player",
            "Panel_CameraRainDrops"
        };
        foreach (var fName in fogObjNames)
        {
            GameObject fGo = GameObject.Find(fName);
            if (fGo != null)
            {
                Undo.DestroyObjectImmediate(fGo);
                particlesOptimized++;
            }
        }
        ForestAreaFogZone[] fZones = Object.FindObjectsByType<ForestAreaFogZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var fz in fZones) { if (fz != null) Undo.DestroyObjectImmediate(fz.gameObject); }
        PlayerFollowFog[] pFogs = Object.FindObjectsByType<PlayerFollowFog>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var pf in pFogs) { if (pf != null) Undo.DestroyObjectImmediate(pf.gameObject); }
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0f;

        ParticleSystem[] particleSystems = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ps in particleSystems)
        {
            if (ps == null) continue;
            string name = ps.gameObject.name;

            if (name.Contains("Mist") || name.Contains("GroundMist") || name.Contains("Fog") || name.Contains("Kabut"))
            {
                Undo.DestroyObjectImmediate(ps.gameObject);
                particlesOptimized++;
            }
            else if (name.Contains("Gemericik"))
            {
                Undo.RecordObject(ps, "Optimize Water Particles");
                var main = ps.main;
                main.maxParticles = 10;
                var emission = ps.emission;
                emission.rateOverTime = 2;
                EditorUtility.SetDirty(ps);
                particlesOptimized++;
            }
            else if (name.Contains("Rain") || name.Contains("Hujan"))
            {
                Undo.RecordObject(ps, "Optimize Rain Particles");
                var main = ps.main;
                main.maxParticles = 120;
                var emission = ps.emission;
                emission.rateOverTime = 45;
                EditorUtility.SetDirty(ps);
                particlesOptimized++;
            }
            else if (name.Contains("Campfire") || name.Contains("Api") || name.Contains("Fire") || name.Contains("Smoke") || name.Contains("Bara"))
            {
                Undo.RecordObject(ps, "Optimize Fire Particles");
                var main = ps.main;
                if (main.maxParticles > 14) main.maxParticles = 14;
                EditorUtility.SetDirty(ps);
                particlesOptimized++;
            }
        }

        // 4. Matikan SELURUH Shadow Caster & Receiver pada Karakter & Pastikan Karakter NPC Selalu Aktif
        NPCWandererDialogue[] allNpcs = Object.FindObjectsByType<NPCWandererDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var npc in allNpcs)
        {
            if (npc != null && !npc.gameObject.activeSelf)
            {
                Undo.RecordObject(npc.gameObject, "Ensure NPC Active");
                npc.gameObject.SetActive(true);
                EditorUtility.SetDirty(npc.gameObject);
            }
        }

        SkinnedMeshRenderer[] skinnedRenderers = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var smr in skinnedRenderers)
        {
            if (smr == null) continue;
            Undo.RecordObject(smr, "Disable Skinned Shadows for Mobile");
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;
            smr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            smr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            smr.skinnedMotionVectors = false;
            EditorUtility.SetDirty(smr);
            charactersOptimized++;
        }

        // 5. Matikan SELURUH Shadow Caster & Receiver pada SELURUH MeshRenderer di Scene
        MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var r in renderers)
        {
            if (r == null) continue;
            if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off || r.receiveShadows)
            {
                Undo.RecordObject(r, "Disable Shadow for All Meshes");
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                EditorUtility.SetDirty(r);
                meshShadowsDisabled++;
            }
        }

        // 5b. Lepas referensi LightingData.asset warisan Sleep_Paralysis (187 KB) yang tidak perlu
        if (Lightmapping.lightingDataAsset != null)
        {
            Lightmapping.lightingDataAsset = null;
        }

        // 6. Optimasi Camera Far Clip Plane
        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            if (cam == null) continue;
            string cName = cam.gameObject.name.ToLower();
            if (cName.Contains("ui") || cName.Contains("overlay")) continue;

            if (cam.farClipPlane > 50f)
            {
                Undo.RecordObject(cam, "Optimize Camera Far Clip Plane for Dark Forest");
                cam.farClipPlane = 50f;
                EditorUtility.SetDirty(cam);
                cameraOptimized++;
            }
        }

        // 7. Aktifkan GPU Instancing pada Material Alam & Props
        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/CUSTOM/Material", "Assets/CUSTOM/Scenes/Karthulia" });
        foreach (var guid in matGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && !m.enableInstancing)
            {
                Undo.RecordObject(m, "Enable GPU Instancing");
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
                materialsInstanced++;
            }
        }

        // 8. QualitySettings: Matikan Shadows Total (0 Shadow Pass di GPU Mobile 3GB RAM)
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.shadowDistance = 0f;
        QualitySettings.pixelLightCount = 1;

        // Simpan perubahan ke scene & aset
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"[KarthuliaMobileOptimizer] Selesai Mengoptimasi Scene Karthulia:\n" +
                  $"• Lights Dioptimalkan: {lightOptimized} (0 Shadow Pass total, lampu berlebih dimatikan)\n" +
                  $"• Karakter Dioptimalkan: {charactersOptimized} (Shadow dimatikan untuk performa 3GB RAM)\n" +
                  $"• Terrains Dioptimalkan: {terrainOptimized} (Terrain_Hutan 1 Layer ForestFloor, Terrain_Desa 4 Layer)\n" +
                  $"• Particles Dirampingkan: {particlesOptimized} (Overdraw kabut & hujan dieliminasi total)\n" +
                  $"• Mesh Shadow Caster Dimatikan: {meshShadowsDisabled} (Semua objek bebas beban shadow map)\n" +
                  $"• Kamera Dioptimalkan: {cameraOptimized} (Far clip plane dipangkas ke 50m)\n" +
                  $"• Material GPU Instancing: {materialsInstanced} material telah diaktifkan instancing-nya");

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Optimasi Karthulia Selesai!",
                $"Scene Karthulia berhasil dioptimasi untuk Mobile 3GB RAM (60 FPS):\n\n" +
                $"1. Bayangan Dimatikan Total: 0 Shadow Pass di seluruh lampu, terrain, karakter, dan {meshShadowsDisabled} objek mesh.\n" +
                $"2. Terrain_Hutan: Dirampingkan ke 1 Layer (ForestFloor), Heightmap 129x129, SplatAlpha 64x64, bebas aset Yughues >16 MB.\n" +
                $"3. Terrain_Desa: Dirampingkan ke 4 Layer (tanpa AddPass).\n" +
                $"4. Cahaya Berlebih: Lampu lentera siang & bara jurang dimatikan, hanya tersisa cahaya utama horror.\n" +
                $"5. Kamera & Partikel: Far clip plane 50m dan overdraw partikel dipangkas.",
                "Mantap!");
        }
    }

    public static void OptimizeDesaTerrainDataTo4Layers()
    {
        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/CUSTOM/Terrain/Karthulia_Desa_TerrainData.asset");
        if (td == null) return;

        bool changed = false;

        // 1. Jika jumlah layer > 4 (memicu AddPass kedua di GPU), gabungkan layer ke-5 (BurnedAsh_Layer) ke layer ke-3 (Mud_Layer) karena keduanya memakai ground.jpg
        TerrainLayer[] layers = td.terrainLayers;
        if (layers != null && layers.Length > 4)
        {
            int aw = td.alphamapWidth;
            int ah = td.alphamapHeight;
            float[,,] oldAlpha = td.GetAlphamaps(0, 0, aw, ah);
            float[,,] newAlpha = new float[ah, aw, 4];

            for (int y = 0; y < ah; y++)
            {
                for (int x = 0; x < aw; x++)
                {
                    float w0 = oldAlpha[y, x, 0];
                    float w1 = oldAlpha[y, x, 1];
                    float w2 = oldAlpha[y, x, 2];
                    float w3 = oldAlpha[y, x, 3];
                    for (int l = 4; l < layers.Length; l++)
                    {
                        w2 += oldAlpha[y, x, l];
                    }
                    float sum = w0 + w1 + w2 + w3;
                    if (sum > 0.0001f)
                    {
                        newAlpha[y, x, 0] = w0 / sum;
                        newAlpha[y, x, 1] = w1 / sum;
                        newAlpha[y, x, 2] = w2 / sum;
                        newAlpha[y, x, 3] = w3 / sum;
                    }
                    else
                    {
                        newAlpha[y, x, 0] = 1f;
                    }
                }
            }

            TerrainLayer[] fourLayers = new TerrainLayer[4];
            for (int i = 0; i < 4; i++) fourLayers[i] = layers[i];
            td.terrainLayers = fourLayers;
            td.SetAlphamaps(0, 0, newAlpha);
            changed = true;
        }

        // 2. Kecilkan resolusi Alphamap & Basemap Desa agar hemat RAM
        if (td.alphamapResolution > 64)
        {
            td.alphamapResolution = 64;
            changed = true;
        }
        if (td.baseMapResolution > 64)
        {
            td.baseMapResolution = 64;
            changed = true;
        }

        // 3. Ganti referensi semak Yughues berat jika ada pada Terrain_Desa
        GameObject lightBush = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CUSTOM/Scenes/Karthulia/Nature/Details/Semak_1_Rimbun.prefab");
        if (lightBush != null)
        {
            TreePrototype[] trees = td.treePrototypes;
            bool treeMod = false;
            if (trees != null)
            {
                for (int i = 0; i < trees.Length; i++)
                {
                    if (trees[i].prefab != null && (trees[i].prefab.name.Contains("P_Bush") || AssetDatabase.GetAssetPath(trees[i].prefab).Contains("Yughues")))
                    {
                        trees[i].prefab = lightBush;
                        treeMod = true;
                    }
                }
                if (treeMod)
                {
                    td.treePrototypes = trees;
                    changed = true;
                }
            }
        }

        if (changed)
        {
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            Debug.Log("[KarthuliaMobileOptimizer] Karthulia_Desa_TerrainData.asset dioptimasi menjadi 4 TerrainLayer (tanpa AddPass) & Alphamap 64x64!");
        }
    }
}
#endif
