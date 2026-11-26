#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Membangun Api Unggun Besar (Campfire) 2x Lebih Besar yang megah, realistis, dan berkesan:
/// - Diameter lingkar batu pelindung ~1.9 meter (2x lebih luas dari versi mini).
/// - 8 kayu bakar teepee besar setinggi ~0.85m dengan 2 batang balok penyangga dasar.
/// - Lidah api menyala membumbung setinggi 1.0m - 1.3m (2x lebih tinggi).
/// - Percikan bara api terbang (sparks) dan kepulan asap membumbung ke udara.
/// - Tata cahaya hangat dinamis (flicker) dengan radius jangkauan 14m yang menerangi perkemahan.
/// - Suara gemertak kayu bakar 3D yang hidup.
/// </summary>
public static class KarthuliaCampfireBuilder
{
    private const string MaterialDir = "Assets/CUSTOM/Material";

    [MenuItem("Horror Tools/Props/Perbarui Api Unggun (2x Lebih Besar & Realistis)", priority = 205)]
    public static void UpdateCampfireMenu()
    {
        GameObject campfire = GameObject.Find("Campfire_ApiUnggun_Besar");
        Vector3 pos = campfire != null ? campfire.transform.position : new Vector3(100f, 18.2f, 48f);
        Transform parent = campfire != null ? campfire.transform.parent : null;
        BuildOrUpdateLargeCampfire(pos, parent);

        var activeScene = EditorSceneManager.GetActiveScene();
        if (activeScene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
        }

        EditorUtility.DisplayDialog("Sukses!",
            "Api Unggun 2x Lebih Besar Berhasil Diperbarui!\n\n" +
            "• Ukuran: Diameter lingkar batu diperbesar 2x (~1.9m) dengan 14 batu alam.\n" +
            "• Kayu Bakar: 8 batang teepee besar setinggi 0.85m + balok dasar kokoh.\n" +
            "• Lidah Api: Partikel kobaran api menyala setinggi 1.0m - 1.3m (2x lebih gagah).\n" +
            "• Cahaya: Warm flickering glow dengan radius 14m menyinari area kemah.\n" +
            "• Suara: Gemertak api 3D atmosferik.",
            "Mantap!");
    }

    // Dinonaktifkan dari [InitializeOnLoadMethod] agar tidak memodifikasi scene saat build AssetBundle Browser
    private static void AutoEnsureCampfire2xDisabled()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(sceneName) || !sceneName.Contains("Karthulia")) return;

            GameObject campfire = GameObject.Find("Campfire_ApiUnggun_Besar");
            if (campfire != null)
            {
                // Cek jika ukuran abu masih versi kecil (< 1.8f), otomatis perbarui ke 2x lebih besar (2.1f)
                Transform ash = campfire.transform.Find("Charred_Ash_Bed");
                if (ash == null || ash.localScale.x < 1.8f)
                {
                    BuildOrUpdateLargeCampfire(campfire.transform.position, campfire.transform.parent);
                    var sc = campfire.scene;
                    if (sc.IsValid())
                    {
                        EditorSceneManager.MarkSceneDirty(sc);
                        EditorSceneManager.SaveScene(sc);
                    }
                }
            }
        };
    }

    public static GameObject BuildOrUpdateLargeCampfire(Vector3 groundPosition, Transform parent)
    {
        GameObject campfireRoot = GameObject.Find("Campfire_ApiUnggun_Besar");
        if (campfireRoot == null)
        {
            campfireRoot = new GameObject("Campfire_ApiUnggun_Besar");
        }

        if (parent != null)
        {
            campfireRoot.transform.SetParent(parent, true);
        }
        campfireRoot.transform.position = groundPosition;

        // Bersihkan child lama jika di-rebuild
        while (campfireRoot.transform.childCount > 0)
        {
            Object.DestroyImmediate(campfireRoot.transform.GetChild(0).gameObject);
        }

        Material barkMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Bark_Mahoni.mat");
        if (barkMat == null) barkMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Burnt_Bark.mat");

        Material burntMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Burnt_Bark_Full.mat");
        if (burntMat == null) burntMat = barkMat;

        Material rockMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/M_Rock_Forest.mat");

        Material fireMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Fire_Additive_Mat.mat");
        Material smokeMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialDir}/Smoke_Blended_Mat.mat");

        // 1. Dasar Abu Arang (Charred Bed) - 2x Lebih Besar (Diameter ~2.1m)
        GameObject ashBed = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ashBed.name = "Charred_Ash_Bed";
        ashBed.transform.SetParent(campfireRoot.transform, false);
        ashBed.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        ashBed.transform.localScale = new Vector3(2.10f, 0.035f, 2.10f);
        Collider ashCol = ashBed.GetComponent<Collider>();
        if (ashCol != null) Object.DestroyImmediate(ashCol);
        if (burntMat != null) ashBed.GetComponent<Renderer>().sharedMaterial = burntMat;

        // 2. Lingkaran Batu Pelindung (Stone Ring - 14 Batu Alam Sungai, Radius 0.92m)
        GameObject stonesFolder = new GameObject("Ring_Batu_Pelindung");
        stonesFolder.transform.SetParent(campfireRoot.transform, false);

        int stoneCount = 14;
        float ringRadius = 0.92f; // Diameter lingkar batu ~1.85m s/d 1.95m (2x lebih besar)
        for (int i = 0; i < stoneCount; i++)
        {
            float angle = (i * 360f / stoneCount) * Mathf.Deg2Rad;
            float rOffset = Mathf.Sin(i * 3.7f) * 0.06f;
            float currentR = ringRadius + rOffset;

            Vector3 stonePos = new Vector3(Mathf.Cos(angle) * currentR, 0.14f, Mathf.Sin(angle) * currentR);

            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = $"Batu_Lingkar_{i + 1}";
            rock.transform.SetParent(stonesFolder.transform, false);
            rock.transform.localPosition = stonePos;

            // Ukuran batu diperbesar 2x (~0.35m)
            float sX = 0.36f + Mathf.Cos(i * 2.1f) * 0.06f;
            float sY = 0.24f + Mathf.Sin(i * 1.5f) * 0.05f;
            float sZ = 0.38f + Mathf.Sin(i * 3.3f) * 0.06f;
            rock.transform.localScale = new Vector3(sX, sY, sZ);
            rock.transform.localRotation = Quaternion.Euler(Random.Range(-15f, 15f), i * 25.7f + Random.Range(-10f, 10f), Random.Range(-15f, 15f));

            if (rockMat != null) rock.GetComponent<Renderer>().sharedMaterial = rockMat;
        }

        // 3. Susunan Kayu Bakar Kerucut (Pyramid Teepee Firewood - 2x Lebih Besar)
        GameObject logsFolder = new GameObject("Susunan_Kayu_Bakar");
        logsFolder.transform.SetParent(campfireRoot.transform, false);

        // 2 Kayu balok dasar melintang di abu
        for (int b = 0; b < 2; b++)
        {
            GameObject baseLog = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseLog.name = $"Kayu_Dasar_{b + 1}";
            baseLog.transform.SetParent(logsFolder.transform, false);
            baseLog.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            baseLog.transform.localRotation = Quaternion.Euler(0f, b * 90f + 25f, 90f);
            baseLog.transform.localScale = new Vector3(0.16f, 0.85f, 0.16f);
            if (barkMat != null) baseLog.GetComponent<Renderer>().sharedMaterial = barkMat;
        }

        // 8 Kayu tebal condong membentuk teepee setinggi ~0.85m
        int logCount = 8;
        float logBaseRadius = 0.56f; // 2x radius dasar kayu
        for (int i = 0; i < logCount; i++)
        {
            float angle = (i * 360f / logCount) * Mathf.Deg2Rad;
            Vector3 baseP = new Vector3(Mathf.Cos(angle) * logBaseRadius, 0.06f, Mathf.Sin(angle) * logBaseRadius);
            Vector3 topP = new Vector3(Mathf.Cos(angle) * 0.09f, 0.84f, Mathf.Sin(angle) * 0.09f);

            Vector3 midP = (baseP + topP) * 0.5f;
            Vector3 dir = (topP - baseP).normalized;
            float length = Vector3.Distance(baseP, topP);

            GameObject log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            log.name = $"Kayu_Condong_{i + 1}";
            log.transform.SetParent(logsFolder.transform, false);
            log.transform.localPosition = midP;
            log.transform.up = dir;
            log.transform.localScale = new Vector3(0.14f, length * 0.5f, 0.14f); // 2x ketebalan

            if (burntMat != null && i % 2 == 0) log.GetComponent<Renderer>().sharedMaterial = burntMat;
            else if (barkMat != null) log.GetComponent<Renderer>().sharedMaterial = barkMat;
        }

        // 4. Inti Bara Api Membara (Glowing Embers Core - 2x Lebih Besar)
        GameObject emberCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        emberCore.name = "Bara_Api_Inti";
        emberCore.transform.SetParent(campfireRoot.transform, false);
        emberCore.transform.localPosition = new Vector3(0f, 0.14f, 0f);
        emberCore.transform.localScale = new Vector3(0.76f, 0.30f, 0.76f);
        Collider coreCol = emberCore.GetComponent<Collider>();
        if (coreCol != null) Object.DestroyImmediate(coreCol);
        if (burntMat != null) emberCore.GetComponent<Renderer>().sharedMaterial = burntMat;

        // 5. Partikel Kobaran Api (Flames) - 2x Lebih Besar, Tebal di Dasar, dan Realistis
        GameObject flamesGO = new GameObject("Flames_Api_Besar");
        flamesGO.transform.SetParent(campfireRoot.transform, false);
        flamesGO.transform.localPosition = new Vector3(0f, 0.18f, 0f);

        ParticleSystem ps = flamesGO.AddComponent<ParticleSystem>();
        ParticleSystemRenderer psRenderer = flamesGO.GetComponent<ParticleSystemRenderer>();
        if (fireMat != null) psRenderer.sharedMaterial = fireMat;

        var main = ps.main;
        main.loop = true;
        main.prewarm = true; // Langsung menyala berkobar tanpa jeda saat scene dimuat
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.15f); // Partikel lahir lebih lambat di pangkal agar padat bertumpuk
        main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.35f); // Api bervolume tebal
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(1.0f, 0.95f, 0.60f, 0.96f);
        main.gravityModifier = -0.18f; // Daya apung termal (thermal buoyancy) mengangkat api ke atas secara dinamis

        var emission = ps.emission;
        emission.rateOverTime = 26; // Tetap ringan & teroptimasi (~28 partikel aktif maksimal)

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 7.5f; // Kerucut lebih terfokus ke atas
        shape.radius = 0.38f; // Menyelimuti tumpukan kayu bakar dengan tebal
        shape.radiusThickness = 0.9f;

        var colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.98f, 0.70f), 0.0f),  // Inti pijar putih keemasan di dasar
                new GradientColorKey(new Color(1.0f, 0.65f, 0.12f), 0.25f), // Oranye keemasan menyala
                new GradientColorKey(new Color(0.95f, 0.28f, 0.04f), 0.60f), // Merah jingga api berkobar
                new GradientColorKey(new Color(0.50f, 0.08f, 0.02f), 0.85f), // Ujung bara redup
                new GradientColorKey(new Color(0.12f, 0.05f, 0.03f), 1.0f)   // Asap jelaga padam
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.98f, 0.0f),  // Dasar api sangat padat & tebal
                new GradientAlphaKey(0.95f, 0.30f), // Tubuh api solid berkobar
                new GradientAlphaKey(0.65f, 0.70f), // Lidah api mulai memudar
                new GradientAlphaKey(0.0f, 1.0f)    // Ujung lidah api menghilang halus
            }
        );
        colOverLife.color = grad;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(new Keyframe(0f, 0.92f, 0f, 1.2f));        // Dasar tebal & bervolume (tidak kuncup kecil)
        sizeCurve.AddKey(new Keyframe(0.25f, 1.20f, 0.4f, -0.4f));  // Mengembang alami di pusat pembakaran
        sizeCurve.AddKey(new Keyframe(0.65f, 0.75f, -1.0f, -1.0f)); // Meramping di leher lidah api
        sizeCurve.AddKey(new Keyframe(1f, 0.08f, -0.8f, 0f));       // Meruncing tajam realistis di pucuk
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // Putaran dinamis organik lidah api saat membumbung
        var rotOverLife = ps.rotationOverLifetime;
        rotOverLife.enabled = true;
        rotOverLife.z = new ParticleSystem.MinMaxCurve(-45f * Mathf.Deg2Rad, 45f * Mathf.Deg2Rad);

        var noise = ps.noise;
        noise.enabled = true;
        noise.quality = ParticleSystemNoiseQuality.Medium;
        noise.octaveCount = 2; // 2 lapisan turbulensi: jilatan besar + getaran halus
        noise.octaveMultiplier = 0.5f;
        noise.octaveScale = 2.0f;
        noise.strength = 0.38f;
        noise.frequency = 0.95f;
        noise.scrollSpeed = 2.1f;
        noise.damping = true;

        // 6. Percikan Bara Api Terbang (Sparks) - 2x Jangkauan
        GameObject sparksGO = new GameObject("Percikan_Bara_Terbang");
        sparksGO.transform.SetParent(campfireRoot.transform, false);
        sparksGO.transform.localPosition = new Vector3(0f, 0.30f, 0f);

        ParticleSystem sparksPS = sparksGO.AddComponent<ParticleSystem>();
        ParticleSystemRenderer sparksRenderer = sparksGO.GetComponent<ParticleSystemRenderer>();
        if (fireMat != null) sparksRenderer.sharedMaterial = fireMat;

        var sMain = sparksPS.main;
        sMain.loop = true;
        sMain.playOnAwake = true;
        sMain.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        sMain.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        sMain.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f); // 2x ukuran percikan
        sMain.startColor = new Color(1.0f, 0.82f, 0.2f, 1.0f);
        sMain.gravityModifier = -0.05f;

        var sEmission = sparksPS.emission;
        sEmission.rateOverTime = 14;

        var sShape = sparksPS.shape;
        sShape.shapeType = ParticleSystemShapeType.Circle;
        sShape.radius = 0.36f;

        var sNoise = sparksPS.noise;
        sNoise.enabled = true;
        sNoise.strength = 0.75f;
        sNoise.frequency = 0.9f;
        sNoise.scrollSpeed = 1.8f;

        // 7. Kepulan Asap Membumbung (Smoke) - 2x Lebih Tebal
        GameObject smokeGO = new GameObject("Kepulan_Asap");
        smokeGO.transform.SetParent(campfireRoot.transform, false);
        smokeGO.transform.localPosition = new Vector3(0f, 0.90f, 0f);

        ParticleSystem smokePS = smokeGO.AddComponent<ParticleSystem>();
        ParticleSystemRenderer smokeRenderer = smokeGO.GetComponent<ParticleSystemRenderer>();
        if (smokeMat != null) smokeRenderer.sharedMaterial = smokeMat;

        var smMain = smokePS.main;
        smMain.loop = true;
        smMain.playOnAwake = true;
        smMain.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
        smMain.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        smMain.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.7f); // 2x ukuran gumpalan asap
        smMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        smMain.startColor = new Color(0.24f, 0.22f, 0.20f, 0.18f);
        smMain.gravityModifier = -0.06f;

        var smEmission = smokePS.emission;
        smEmission.rateOverTime = 6;

        var smShape = smokePS.shape;
        smShape.shapeType = ParticleSystemShapeType.Cone;
        smShape.radius = 0.30f;
        smShape.angle = 14f;

        // 8. Cahaya Hangat Dinamis (Dynamic Light) - Radius 14m (2x Jangkauan)
        GameObject lightGO = new GameObject("Campfire_Dynamic_Light");
        lightGO.transform.SetParent(campfireRoot.transform, false);
        lightGO.transform.localPosition = new Vector3(0f, 0.65f, 0f);

        Light fireLight = lightGO.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1.0f, 0.55f, 0.20f, 1f);
        fireLight.intensity = 2.4f;
        fireLight.range = 14.0f; // 2x radius jangkauan menerangi tenda & tempat duduk
        fireLight.shadows = LightShadows.None; // Point light shadow dimatikan agar 60 FPS mulus di mobile

        FireLightFlicker flicker = lightGO.AddComponent<FireLightFlicker>();
        flicker.minIntensity = 1.8f;
        flicker.maxIntensity = 2.8f;
        flicker.flickerSpeed = 4.2f;

        // 9. Tata Suara Gemertak Api 3D (Audio Source)
        AudioSource fireAudio = campfireRoot.GetComponent<AudioSource>();
        if (fireAudio == null) fireAudio = campfireRoot.AddComponent<AudioSource>();
        fireAudio.loop = true;
        fireAudio.playOnAwake = true;
        fireAudio.spatialBlend = 1.0f; // Full 3D
        fireAudio.minDistance = 2.0f;
        fireAudio.maxDistance = 18.0f;
        fireAudio.volume = 0.50f;

        Debug.Log("[KarthuliaCampfireBuilder] Api Unggun 2x Lebih Besar berhasil dibangun!");
        return campfireRoot;
    }

    public static GameObject BuildOrUpdateHeavyRainSystem(Vector3 centerPosition, Transform parent)
    {
        GameObject rainRoot = GameObject.Find("Environment_HeavyRainSystem");
        if (rainRoot == null)
        {
            rainRoot = new GameObject("Environment_HeavyRainSystem");
        }

        if (parent != null)
        {
            rainRoot.transform.SetParent(parent, true);
        }
        rainRoot.transform.position = centerPosition;

        ParticleSystem ps = rainRoot.GetComponent<ParticleSystem>();
        if (ps == null) ps = rainRoot.AddComponent<ParticleSystem>();

        ParticleSystemRenderer psRenderer = rainRoot.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        psRenderer.lengthScale = 2.6f;
        psRenderer.velocityScale = 0.010f;

        Material lineMat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");
        if (lineMat == null) lineMat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
        if (lineMat != null) psRenderer.sharedMaterial = lineMat;

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false; // Awalnya mati sampai trigger disentuh
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(24f, 30f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.014f, 0.024f); // Partikel rintik tipis jarum air realistis
        main.startColor = new Color(0.78f, 0.86f, 0.98f, 0.38f); // Transparan lembut tidak tebal
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 1600; // Padat rintik tipis jarum air

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(22f, 1f, 22f); // Terfokus 22x22m di sekitar player (lebih padat & deras!)

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = -2.5f;
        vel.y = -26.0f; // Jatuh kencang ke bawah
        vel.z = -6.5f; // Condong mengarah ke kamera POV player

        AudioSource audio = rainRoot.GetComponent<AudioSource>();
        if (audio == null) audio = rainRoot.AddComponent<AudioSource>();
        audio.loop = true;
        audio.playOnAwake = false;
        audio.volume = 0.85f;
        audio.spatialBlend = 0.0f; // 2D Ambient Hujan Merata

        // Pasang komponen RainFollowPlayer agar hujan selalu mengikuti player & rintikan mengarah ke POV kamera
        RainFollowPlayer follow = rainRoot.GetComponent<RainFollowPlayer>();
        if (follow == null) follow = rainRoot.AddComponent<RainFollowPlayer>();
        follow.EnsureReferences();

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        Debug.Log("[KarthuliaCampfireBuilder] Heavy Rain System (Follow Player + Rintikan ke POV Kamera) berhasil dikonfigurasi!");
        return rainRoot;
    }

    public static Material GetOrCreateTriggerMaterial(string matName, Color color)
    {
        string path = $"{MaterialDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader standardShader = Shader.Find("Standard");
            if (standardShader == null) standardShader = Shader.Find("Mobile/Diffuse");
            mat = new Material(standardShader);
            mat.name = matName;

            // Setup Transparent Rendering Mode
            mat.SetFloat("_Mode", 3);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;

            mat.color = color;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 0.45f);

            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }
}
#endif
