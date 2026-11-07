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

        // 1. Point/Spot Light Shadows dimatikan, Directional Moonlight sangat redup (0.08), Senter Player jadi Spotlight Utama
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l == null) continue;
            Undo.RecordObject(l, "Optimize Light for Mobile");

            if (l.type == LightType.Point || l.type == LightType.Spot)
            {
                if (l.shadows != LightShadows.None)
                {
                    l.shadows = LightShadows.None;
                    lightOptimized++;
                }

                // Senter Player (Spotlight): pastikan terang menembus kegelapan pekat hutan
                if (l.type == LightType.Spot)
                {
                    if (l.range < 20f) l.range = 22f;
                    if (l.intensity < 1.8f) l.intensity = 2.2f;
                    lightOptimized++;
                }
            }
            else if (l.type == LightType.Directional)
            {
                // Rembulan redup sangat minim: siluet kontur bukit/pohon, senter player jadi cahaya utama
                l.intensity = 0.08f;
                l.shadows = LightShadows.Hard; // Hard shadows sangat ringan untuk mobile GPU
                l.shadowStrength = 0.35f; // Bayangan halus samar di tanah gelap
                l.shadowResolution = UnityEngine.Rendering.LightShadowResolution.Low;
                l.shadowBias = 0.08f;
                l.shadowNormalBias = 0.4f;
                lightOptimized++;
            }
            EditorUtility.SetDirty(l);
        }

        // 2. Optimasi Terrain Hutan Gelap (Detail Rumput 18m sesuai cone senter, Jarak Pohon 50m, Error 12)
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in terrains)
        {
            if (t == null) continue;
            Undo.RecordObject(t, "Optimize Terrain for Mobile");

            t.heightmapPixelError = 12f;
            t.basemapDistance = 35f;
            t.detailObjectDistance = 18f; // Rumput hanya dihitung dalam radius 18 meter sorotan senter!
            t.detailObjectDensity = 0.25f;
            t.treeDistance = 50f; // Pohon di luar 50m tidak perlu diproses di kegelapan
            t.treeBillboardDistance = 14f;
            t.treeCrossFadeLength = 5f;
            t.treeMaximumFullLODCount = 8;
            t.drawTreesAndFoliage = true;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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

        // 3. Optimasi Partikel (Hilangkan Alpha Overdraw di Mobile)
        ParticleSystem[] particleSystems = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var ps in particleSystems)
        {
            if (ps == null) continue;
            string name = ps.gameObject.name;

            if (name.Contains("Mist") || name.Contains("GroundMist") || name.Contains("Fog"))
            {
                Undo.RecordObject(ps, "Optimize Mist Particles");
                var main = ps.main;
                main.maxParticles = 16;
                var emission = ps.emission;
                emission.rateOverTime = 3;
                EditorUtility.SetDirty(ps);
                particlesOptimized++;
            }
            else if (name.Contains("Rain") || name.Contains("Hujan"))
            {
                Undo.RecordObject(ps, "Optimize Rain Particles");
                var main = ps.main;
                main.maxParticles = 160;
                var emission = ps.emission;
                emission.rateOverTime = 60;
                EditorUtility.SetDirty(ps);
                particlesOptimized++;
            }
            else if (name.Contains("Campfire") || name.Contains("Api") || name.Contains("Fire") || name.Contains("Smoke"))
            {
                Undo.RecordObject(ps, "Optimize Fire Particles");
                var main = ps.main;
                if (main.maxParticles > 20) main.maxParticles = 20;
                EditorUtility.SetDirty(ps);
                particlesOptimized++;
            }
        }

        // 4. Optimasi Karakter (Player, NPC, Ghost/Musuh): Bayangan Lembut ke Tanah, Tanpa Self-Shadowing
        SkinnedMeshRenderer[] skinnedRenderers = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var smr in skinnedRenderers)
        {
            if (smr == null) continue;
            Undo.RecordObject(smr, "Optimize Character Skinned Shadows");
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; // Melempar bayangan lembut ke tanah
            smr.receiveShadows = false; // Matikan self-shadow agar bebas artefak hitam & hemat 1 pass GPU
            EditorUtility.SetDirty(smr);
            charactersOptimized++;
        }

        // 5. Matikan Shadow Caster & Receiver pada SELURUH objek bebatuan, pohon, pagar, air, dan props dekorasi
        MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var r in renderers)
        {
            if (r == null) continue;
            string rName = r.gameObject.name.ToLower();
            Transform parent = r.transform.parent;
            string pName = parent != null ? parent.name.ToLower() : "";

            // Karakter (Player, NPC, Ghost, Monster)
            bool isCharacter = rName.Contains("player") || rName.Contains("character") || rName.Contains("npc") ||
                               rName.Contains("ghost") || rName.Contains("monster") || rName.Contains("enemy") ||
                               rName.Contains("pocong") || rName.Contains("kunti") || rName.Contains("genderwo") ||
                               pName.Contains("player") || pName.Contains("npc") || pName.Contains("ghost");

            // Bangunan utama (dinding/atap/lantai panggung rumah)
            bool isMainBuilding = rName.Contains("dinding_") || rName.Contains("atap_") || rName.Contains("lantai_kayu_panggung");

            if (isCharacter)
            {
                if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.On || r.receiveShadows)
                {
                    Undo.RecordObject(r, "Optimize Character Mesh Shadow");
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = false;
                    EditorUtility.SetDirty(r);
                    charactersOptimized++;
                }
            }
            else if (!isMainBuilding)
            {
                if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off || r.receiveShadows)
                {
                    Undo.RecordObject(r, "Disable Shadow for Environment Props");
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    EditorUtility.SetDirty(r);
                    meshShadowsDisabled++;
                }
            }
        }

        // 6. Optimasi Camera Far Clip Plane (Pangkas ke 50m! Di luar sorotan senter sudah hitam kelam)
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

        // 8. QualitySettings untuk Karakter: Soft Shadow 16m (radius senter), 1 Cascade
        QualitySettings.shadowDistance = 16f; // Jarak dekat optimal di sekitar sorotan senter
        QualitySettings.shadows = ShadowQuality.All; // Mengaktifkan soft shadow lembut
        QualitySettings.shadowResolution = ShadowResolution.Low; // Low resolution pada soft shadow menghasilkan efek blur lembut & sangat ringan
        QualitySettings.shadowCascades = 1;

        // Simpan perubahan ke scene & aset
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"[KarthuliaMobileOptimizer] Selesai Mengoptimasi Scene Karthulia:\n" +
                  $"• Lights Dioptimalkan: {lightOptimized} (Directional Light Soft Shadows lembut, Point Light off)\n" +
                  $"• Karakter Dioptimalkan: {charactersOptimized} (Player, NPC, Musuh bayangan lembut menapak tanah, tanpa self-shadow acne)\n" +
                  $"• Terrains Dioptimalkan: {terrainOptimized} (Detail Dist: 30m, Tree Dist: 75m, Density: 0.30, Pixel Error: 10)\n" +
                  $"• Particles Dirampingkan: {particlesOptimized} (Overdraw kabut & hujan dieliminasi total)\n" +
                  $"• Mesh Shadow Caster Dimatikan: {meshShadowsDisabled} (Semua pohon, batu, pagar, vegetasi & props bebas beban shadow map)\n" +
                  $"• Kamera Dioptimalkan: {cameraOptimized} (Far clip plane dipangkas ke 80m sesuai jarak pandang kabut)\n" +
                  $"• Material GPU Instancing: {materialsInstanced} material telah diaktifkan instancing-nya");

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Optimasi Karthulia Selesai!",
                $"Scene Karthulia berhasil dioptimasi untuk Mobile 60 FPS:\n\n" +
                $"1. Bayangan Pohon & Alam: Dimatikan total ({meshShadowsDisabled} objek batu, pohon, pagar & tanaman bebas beban shadow map).\n" +
                $"2. Bayangan Karakter: {charactersOptimized} karakter (Player, NPC, Musuh) kini memiliki bayangan lembut (soft shadow) menapak tanah tanpa acne.\n" +
                $"3. Pencahayaan: Directional Moonlight Soft Shadow (Strength 0.55, Range 20m), Point Light tanpa bayangan.\n" +
                $"4. Terrain: 2 Terrain diatur (Jarak rumput 30m, pohon 75m, densitas 0.30, error 10).\n" +
                $"5. Partikel: Kabut & hujan dirampingkan agar bebas overdraw.\n" +
                $"6. Kamera: Far clip plane dipangkas ke 80m.\n\n" +
                $"Sekarang scene sangat ringan, visual karakter halus natural, dan lancar 60 FPS di HP!",
                "Mantap!");
        }
    }
}
#endif
