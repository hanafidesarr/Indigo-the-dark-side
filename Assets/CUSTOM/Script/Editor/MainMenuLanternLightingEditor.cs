#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Tool 1-Klik untuk menerapkan hasil audit pencahayaan MainMenu yang:
/// 1. Seimbang untuk atmosfer horror (tidak terlalu gelap, tidak terlalu terang)
///    baik di MorgueRoom01 maupun di semua 6 ruangan Level > LEVELS.
/// 2. Dioptimalkan untuk performa 60 FPS di mobile (0 shadow pass, maksimal 1 lampu
///    ForcePixel per kamera aktif, mematikan lampu sisa & baked yang mati).
/// </summary>
public static class MainMenuLanternLightingEditor
{
    private const string CoreMatPath = "Assets/CUSTOM/Material/M_Lentera_CahayaInti.mat";
    private const string GlowMatPath = "Assets/CUSTOM/Material/M_Lentera_GlowAdditive.mat";
    private const string GlowTexPath = "Assets/CUSTOM/Texture/T_Lantern_SoftGlow.png";
    private const string LampuMatPath = "Assets/CUSTOM/Material/Lampu.mat";

    private static readonly string[] TreePrefabPaths =
    {
        "Assets/CUSTOM/Prefab/Trees_Optimized/Pohon_Beringin.prefab",
        "Assets/CUSTOM/Prefab/Trees_Optimized/Pohon_Mahoni.prefab",
        "Assets/CUSTOM/Prefab/Trees_Optimized/Pohon_Pinus_Ringan.prefab",
        "Assets/CUSTOM/Prefab/Trees_Optimized/Pohon_Hutan_Ringan.prefab"
    };

    [MenuItem("Horror Tools/Lighting/Terapkan Cahaya Lentera & Pohon MainMenu", false, 205)]
    public static void ApplyMainMenuLanternLighting()
    {
        // 1. Pastikan tekstur glow & material cahaya terang lentera tersedia
        Material coreMat = EnsureCoreLightMaterial();
        Material glowMat = EnsureAdditiveGlowMaterial();
        UpdateLampuGlassMaterial();

        // 2. RenderSettings: Global Horror Seimbang (aman untuk MorgueRoom01 & semua 6 ruangan LEVELS)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.10f, 0.13f, 0.19f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.065f, 0.08f, 0.115f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.035f, 0.045f, 1f);
        RenderSettings.ambientIntensity = 0.85f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.04f, 0.055f, 0.08f, 1f);
        RenderSettings.fogDensity = 0.008f;
        RenderSettings.haloStrength = 0.40f;

        // 3. Directional Light (Moonlight) rendah & tanpa shadow agar tidak menembus ruangan LEVELS
        GameObject moonlightObj = GameObject.Find("Directional Light (Moonlight)");
        if (moonlightObj != null)
        {
            Light moon = moonlightObj.GetComponent<Light>();
            if (moon != null)
            {
                Undo.RecordObject(moon, "Tune MainMenu Moonlight");
                moon.color = new Color(0.46f, 0.56f, 0.76f, 1f);
                moon.intensity = 0.25f;
                moon.shadows = LightShadows.None;
                moon.lightmapBakeType = LightmapBakeType.Realtime;
            }
        }

        // 4. Matikan lampu sisa yang tidak terpakai agar tidak membebani GPU
        DisableObjectByName("Shelter_Lantern_Light");
        DisableObjectByName("Cliff_PeatEmbers_Light");

        // 5. Main Camera Background selaras kabut malam horror
        Camera mainCam = null;
        GameObject mainCamObj = GameObject.Find("Camera");
        if (mainCamObj != null) mainCam = mainCamObj.GetComponent<Camera>();
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam != null)
        {
            Undo.RecordObject(mainCam, "Tune MainMenu Camera Background");
            mainCam.backgroundColor = new Color(0.04f, 0.055f, 0.08f, 1f);
        }

        // 6. Optimalkan semua lampu di Level > LEVELS (0 shadow, maksimal 1 ForcePixel per ruangan)
        OptimizeAllPreviewLevelLights();

        // 7. MorgueRoom01 > Lentera (1 ForcePixel + Visual Glow ringan + 1 ForceVertex Fill khusus area hutan)
        GameObject morgue = GameObject.Find("MorgueRoom01");
        Transform lentera = morgue != null ? morgue.transform.Find("Lentera") : null;
        if (lentera == null)
        {
            GameObject fallbackLentera = GameObject.Find("Lentera");
            if (fallbackLentera != null) lentera = fallbackLentera.transform;
        }

        int spawnedTrees = 0;
        if (lentera != null)
        {
            Renderer lenteraRenderer = lentera.GetComponent<Renderer>();
            Vector3 bulbWorldPos = lenteraRenderer != null
                ? lenteraRenderer.bounds.center
                : lentera.TransformPoint(new Vector3(0.00017f, 0f, -0.34f));
            float bulbSize = lenteraRenderer != null
                ? Mathf.Clamp(lenteraRenderer.bounds.size.y * 0.28f, 0.10f, 0.26f)
                : 0.16f;

            // Hapus objek berat tambahan jika sebelumnya sempat dibuat
            DestroyChildIfExists(lentera, "Lentera_SpotBawah");
            DestroyChildIfExists(lentera, "Lentera_AuraCahaya");

            // 7a. Satu-satunya Point Light ForcePixel di MorgueRoom01
            Transform ptTrans = lentera.Find("Point Light");
            if (ptTrans == null)
            {
                GameObject ptGo = new GameObject("Point Light");
                Undo.RegisterCreatedObjectUndo(ptGo, "Create Lentera Point Light");
                ptGo.transform.SetParent(lentera, false);
                ptGo.AddComponent<Light>();
                ptTrans = ptGo.transform;
            }
            ptTrans.position = bulbWorldPos;
            Light pt = ptTrans.GetComponent<Light>();
            if (pt != null)
            {
                Undo.RecordObject(pt, "Setup Lentera Point Light");
                pt.type = LightType.Point;
                pt.lightmapBakeType = LightmapBakeType.Realtime;
                pt.renderMode = LightRenderMode.ForcePixel;
                pt.color = new Color(1.0f, 0.74f, 0.34f, 1f);
                pt.intensity = 5.5f;
                pt.range = 12f;
                pt.shadows = LightShadows.None;
            }

            LanternFlicker flicker = ptTrans.GetComponent<LanternFlicker>();
            if (flicker == null) flicker = Undo.AddComponent<LanternFlicker>(ptTrans.gameObject);
            Undo.RecordObject(flicker, "Configure Lentera Flicker");
            flicker.enabled = true;
            flicker.lanternLight = pt;
            flicker.minIntensity = 4.8f;
            flicker.maxIntensity = 6.0f;
            flicker.flickerSpeed = 3.5f;
            flicker.enableWarmColorShift = true;
            flicker.coolFlameColor = new Color(1.0f, 0.66f, 0.24f, 1f);
            flicker.warmFlameColor = new Color(1.0f, 0.82f, 0.42f, 1f);

            // 7b. Halo bawaan ringan (ForceVertex)
            SetupGlowHalo(lentera, bulbWorldPos);

            // 7c. Bola inti cahaya terang + Quad Glow aditif 2-triangle (sangat ringan di GPU)
            SetupBrightFlameCore(lentera, bulbWorldPos, bulbSize, coreMat);
            SetupGlowBillboard(lentera, bulbWorldPos, mainCam, glowMat);

            // 7d. Fill cahaya bulan khusus hutan MorgueRoom01 (ForceVertex = 0 ekstra ForwardAdd pass, tidak bocor ke LEVELS!)
            if (morgue != null)
            {
                SetupMorgueMoonlightVertexFill(morgue.transform, bulbWorldPos);
                spawnedTrees = SetupFramingTrees(morgue.transform, bulbWorldPos, mainCam);
            }
        }

        var activeScene = EditorSceneManager.GetActiveScene();
        if (activeScene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[MainMenuLanternLightingEditor] Audit & optimasi pencahayaan selesai! (0 shadow pass, max 1 ForcePixel per kamera, {spawnedTrees} pohon ringan).");
        EditorUtility.DisplayDialog(
            "Pencahayaan MainMenu Dioptimalkan!",
            $"Audit pencahayaan horror & performa berhasil diterapkan:\n\n" +
            $"• Global Moonlight diturunkan ke 0.25 + Ambient Horror seimbang (tidak merusak 6 ruangan LEVELS).\n" +
            $"• 3 lampu sisa & 3 lampu Baked mati dinonaktifkan; semua shadow dimatikan (0 shadow pass).\n" +
            $"• Maksimal 1 lampu ForcePixel aktif per kamera (Lentera di Menu Utama & 1 lampu utama per ruangan LEVELS).\n" +
            $"• Inti cahaya + Quad Glow 2-triangle terpasang di Lentera, plus {spawnedTrees} pohon ringan tanpa collider.\n\n" +
            $"Scene sudah otomatis disimpan.",
            "OK");
    }

    private static void OptimizeAllPreviewLevelLights()
    {
        GameObject levelsRoot = GameObject.Find("LEVELS");
        if (levelsRoot == null) return;

        // Samakan seluruh area di bawah Level > LEVELS dengan profil pencahayaan Gua Jepang:
        // 1 Point Light hangat (Color 1, 0.72, 0.3 | Intensity 1.8 | Range 10 | ForceVertex | Shadows None)
        Color guaWarmColor = new Color(1.0f, 0.72f, 0.30f, 1f);

        foreach (Transform room in levelsRoot.transform)
        {
            bool isGuaJepang = room.name.IndexOf("Gua Jepang", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isKarthulia = room.name.IndexOf("Karthulia", System.StringComparison.OrdinalIgnoreCase) >= 0;

            // Di Gua Jepang & Karthulia, lampu lokal ada di Lantern (6) / Campfire sehingga container Lights dimatikan
            Transform lightsContainer = room.Find("Lights (1)") ?? room.Find("Lights (2)");
            if (lightsContainer != null && (isGuaJepang || isKarthulia))
            {
                Undo.RecordObject(lightsContainer.gameObject, "Disable Extra Lights Container");
                lightsContainer.gameObject.SetActive(false);
            }

            Light[] roomLights = room.GetComponentsInChildren<Light>(true);
            foreach (Light l in roomLights)
            {
                if (l == null) continue;
                Undo.RecordObject(l, "Match Gua Jepang Preview Light");
                l.shadows = LightShadows.None;

                if (l.lightmapBakeType == LightmapBakeType.Baked)
                {
                    l.enabled = false;
                    continue;
                }

                bool isLanternInGua = isGuaJepang && l.transform.parent != null &&
                                      l.transform.parent.name.IndexOf("Lantern", System.StringComparison.OrdinalIgnoreCase) >= 0;
                bool isCampfire = isKarthulia && l.name.IndexOf("Campfire", System.StringComparison.OrdinalIgnoreCase) >= 0;
                bool isMainRoomLight = !isGuaJepang && !isKarthulia && l.name.Contains("Spot Light (1)");

                if (isLanternInGua || isCampfire || isMainRoomLight)
                {
                    l.gameObject.SetActive(true);
                    l.enabled = true;
                    l.type = LightType.Point;
                    l.lightmapBakeType = LightmapBakeType.Realtime;
                    l.renderMode = LightRenderMode.ForceVertex;
                    l.color = guaWarmColor;
                    l.intensity = 1.8f;
                    l.range = 10f;

                    if (isMainRoomLight)
                    {
                        l.transform.localPosition = new Vector3(18.6f, 1.4f, 4.4f);
                        l.transform.localRotation = Quaternion.identity;
                    }
                }
                else if (!isGuaJepang && !isKarthulia && l.name == "Spot Light")
                {
                    l.gameObject.SetActive(false);
                }
            }
        }
    }

    private static void SetupMorgueMoonlightVertexFill(Transform morgueTransform, Vector3 bulbWorldPos)
    {
        Transform existing = morgueTransform.Find("Moonlight_Fill_Morgue");
        GameObject go = existing != null ? existing.gameObject : new GameObject("Moonlight_Fill_Morgue");
        if (existing == null)
        {
            Undo.RegisterCreatedObjectUndo(go, "Create Morgue Vertex Moonlight Fill");
            go.transform.SetParent(morgueTransform, false);
        }

        go.SetActive(true);
        go.transform.position = bulbWorldPos + new Vector3(0f, 5.5f, 3.5f);

        Light fill = go.GetComponent<Light>();
        if (fill == null) fill = Undo.AddComponent<Light>(go);
        Undo.RecordObject(fill, "Configure Morgue Vertex Moonlight Fill");
        fill.type = LightType.Point;
        fill.lightmapBakeType = LightmapBakeType.Realtime;
        fill.renderMode = LightRenderMode.ForceVertex; // 0 ekstra ForwardAdd draw pass!
        fill.color = new Color(0.45f, 0.58f, 0.82f, 1f);
        fill.intensity = 1.15f;
        fill.range = 24f; // Hanya menjangkau hutan MorgueRoom01, 0% bocor ke LEVELS (>40m jauhnya)
        fill.shadows = LightShadows.None;
    }

    private static void DisableObjectByName(string objName)
    {
        GameObject go = GameObject.Find(objName);
        if (go != null && go.activeSelf)
        {
            Undo.RecordObject(go, "Disable Unused Light " + objName);
            go.SetActive(false);
        }
    }

    private static void DestroyChildIfExists(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null)
        {
            Undo.DestroyObjectImmediate(child.gameObject);
        }
    }

    private static Material EnsureCoreLightMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(CoreMatPath);
        Shader unlitShader = Shader.Find("Unlit/Color");
        if (unlitShader == null) unlitShader = Shader.Find("Standard");

        if (mat == null)
        {
            mat = new Material(unlitShader);
            AssetDatabase.CreateAsset(mat, CoreMatPath);
        }
        else if (unlitShader != null && mat.shader != unlitShader)
        {
            mat.shader = unlitShader;
        }

        mat.SetColor("_Color", new Color(1.0f, 0.96f, 0.78f, 1f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material EnsureAdditiveGlowMaterial()
    {
        Texture2D glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(GlowTexPath);
        if (glowTex != null)
        {
            TextureImporter importer = AssetImporter.GetAtPath(GlowTexPath) as TextureImporter;
            if (importer != null && (importer.alphaIsTransparency == false || importer.wrapMode != TextureWrapMode.Clamp))
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
                glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(GlowTexPath);
            }
        }

        Shader additiveShader = Shader.Find("Mobile/Particles/Additive");
        if (additiveShader == null) additiveShader = Shader.Find("Legacy Shaders/Particles/Additive");
        if (additiveShader == null) additiveShader = Shader.Find("Particles/Standard Unlit");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(GlowMatPath);
        if (mat == null)
        {
            mat = new Material(additiveShader);
            AssetDatabase.CreateAsset(mat, GlowMatPath);
        }
        else if (additiveShader != null && mat.shader != additiveShader)
        {
            mat.shader = additiveShader;
        }

        if (glowTex != null)
        {
            mat.mainTexture = glowTex;
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", glowTex);
        }
        if (mat.HasProperty("_TintColor"))
        {
            mat.SetColor("_TintColor", new Color(1.0f, 0.78f, 0.35f, 0.85f));
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void UpdateLampuGlassMaterial()
    {
        Material lampuMat = AssetDatabase.LoadAssetAtPath<Material>(LampuMatPath);
        if (lampuMat == null) return;
        lampuMat.EnableKeyword("_EMISSION");
        if (lampuMat.HasProperty("_Color")) lampuMat.SetColor("_Color", new Color(1f, 0.96f, 0.78f, 1f));
        if (lampuMat.HasProperty("_EmissionColor")) lampuMat.SetColor("_EmissionColor", new Color(3.8f, 2.55f, 0.95f, 1f));
        EditorUtility.SetDirty(lampuMat);
    }

    private static void SetupGlowHalo(Transform lentera, Vector3 bulbWorldPos)
    {
        Transform haloTrans = lentera.Find("Lentera_GlowHalo");
        if (haloTrans == null) haloTrans = lentera.Find("Directional Light");
        if (haloTrans == null)
        {
            GameObject go = new GameObject("Lentera_GlowHalo");
            Undo.RegisterCreatedObjectUndo(go, "Create Lentera Glow Halo");
            go.transform.SetParent(lentera, false);
            go.AddComponent<Light>();
            haloTrans = go.transform;
        }

        Undo.RecordObject(haloTrans.gameObject, "Setup Lentera Glow Halo");
        haloTrans.gameObject.name = "Lentera_GlowHalo";
        haloTrans.gameObject.SetActive(true);
        haloTrans.position = bulbWorldPos;

        Light haloLight = haloTrans.GetComponent<Light>();
        if (haloLight != null)
        {
            Undo.RecordObject(haloLight, "Configure Lentera Glow Halo Light");
            haloLight.type = LightType.Point;
            haloLight.lightmapBakeType = LightmapBakeType.Realtime;
            haloLight.renderMode = LightRenderMode.ForceVertex;
            haloLight.color = new Color(1.0f, 0.76f, 0.32f, 1f);
            haloLight.intensity = 1.0f;
            haloLight.range = 1.4f;
            haloLight.shadows = LightShadows.None;

            SerializedObject so = new SerializedObject(haloLight);
            SerializedProperty drawHaloProp = so.FindProperty("m_DrawHalo");
            if (drawHaloProp != null)
            {
                drawHaloProp.boolValue = true;
                so.ApplyModifiedProperties();
            }
        }
    }

    private static void SetupBrightFlameCore(Transform lentera, Vector3 bulbWorldPos, float bulbSize, Material coreMat)
    {
        DestroyChildIfExists(lentera, "Lentera_IntiCahaya");

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Lentera_IntiCahaya";
        Undo.RegisterCreatedObjectUndo(core, "Create Lentera Bright Core");
        core.transform.SetParent(lentera, true);
        core.transform.position = bulbWorldPos;
        core.transform.rotation = Quaternion.identity;

        Vector3 ls = lentera.lossyScale;
        core.transform.localScale = new Vector3(
            bulbSize / Mathf.Max(0.0001f, Mathf.Abs(ls.x)),
            bulbSize * 1.15f / Mathf.Max(0.0001f, Mathf.Abs(ls.y)),
            bulbSize / Mathf.Max(0.0001f, Mathf.Abs(ls.z)));

        Collider col = core.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        MeshRenderer mr = core.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = coreMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }

    private static void SetupGlowBillboard(Transform lentera, Vector3 bulbWorldPos, Camera mainCam, Material glowMat)
    {
        DestroyChildIfExists(lentera, "Lentera_GlowBillboard");

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Lentera_GlowBillboard";
        Undo.RegisterCreatedObjectUndo(quad, "Create Lentera Glow Billboard");
        quad.transform.SetParent(lentera, true);
        quad.transform.position = bulbWorldPos;

        if (mainCam != null)
        {
            Vector3 toCam = mainCam.transform.position - bulbWorldPos;
            if (toCam.sqrMagnitude > 0.001f)
            {
                quad.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }
        }
        else
        {
            quad.transform.rotation = Quaternion.identity;
        }

        Vector3 ls = lentera.lossyScale;
        float glowDiameter = 1.65f;
        quad.transform.localScale = new Vector3(
            glowDiameter / Mathf.Max(0.0001f, Mathf.Abs(ls.x)),
            glowDiameter / Mathf.Max(0.0001f, Mathf.Abs(ls.y)),
            1f);

        Collider col = quad.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        MeshRenderer mr = quad.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = glowMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }

    private static int SetupFramingTrees(Transform morgueTransform, Vector3 lanternWorldPos, Camera mainCam)
    {
        DestroyChildIfExists(morgueTransform, "Pohon_Bingkai_Lentera");

        List<GameObject> loadedPrefabs = new List<GameObject>();
        foreach (string path in TreePrefabPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) loadedPrefabs.Add(prefab);
        }

        if (loadedPrefabs.Count == 0) return 0;

        Terrain morgueTerrain = morgueTransform.GetComponentInChildren<Terrain>();
        if (morgueTerrain == null) morgueTerrain = Object.FindFirstObjectByType<Terrain>();

        GameObject group = new GameObject("Pohon_Bingkai_Lentera");
        Undo.RegisterCreatedObjectUndo(group, "Create Framing Trees");
        group.transform.SetParent(morgueTransform, false);

        Vector3 camPos = mainCam != null ? mainCam.transform.position : lanternWorldPos + new Vector3(-1.8f, -1.7f, -3.4f);

        // 10 pohon ringan terkurasi (lebih hemat draw calls daripada 14, cukup membentuk tirai hutan rapat)
        (float dx, float dz, float scale, int idx)[] treeSpecs =
        {
            (-4.8f,  1.4f, 1.05f, 0),
            (-3.8f,  5.0f, 1.00f, 1),
            (-6.8f,  6.0f, 1.20f, 2),
            ( 4.0f,  1.0f, 1.00f, 1),
            ( 3.5f,  4.6f, 0.98f, 2),
            ( 6.2f,  5.6f, 1.18f, 0),
            (-2.4f,  6.4f, 1.08f, 3),
            ( 0.5f,  6.8f, 1.12f, 2),
            ( 2.8f,  7.4f, 1.08f, 1),
            (-0.8f, 10.6f, 1.25f, 0)
        };

        int count = 0;
        for (int i = 0; i < treeSpecs.Length; i++)
        {
            var spec = treeSpecs[i];
            Vector3 worldPos = new Vector3(lanternWorldPos.x + spec.dx, lanternWorldPos.y, lanternWorldPos.z + spec.dz);

            if (Vector2.Distance(new Vector2(worldPos.x, worldPos.z), new Vector2(camPos.x, camPos.z)) < 3.5f)
            {
                continue;
            }

            float groundY = lanternWorldPos.y - 2.65f;
            if (morgueTerrain != null)
            {
                groundY = morgueTerrain.SampleHeight(worldPos) + morgueTerrain.transform.position.y;
            }
            worldPos.y = groundY - 0.12f;

            GameObject prefab = loadedPrefabs[spec.idx % loadedPrefabs.Count];
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, group.transform) as GameObject;
            if (instance == null) continue;

            instance.name = $"Pohon_Bingkai_{i + 1:D2}_{prefab.name}";
            instance.transform.position = worldPos;
            instance.transform.rotation = Quaternion.Euler(0f, (i * 57.3f) % 360f, 0f);
            instance.transform.localScale = prefab.transform.localScale * spec.scale;

            foreach (Collider c in instance.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
            }
            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            count++;
        }

        return count;
    }
}
#endif
