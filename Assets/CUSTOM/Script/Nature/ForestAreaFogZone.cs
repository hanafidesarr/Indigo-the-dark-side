using System.Collections;
using UnityEngine;

/// <summary>
/// Mengatur kabut atmosferik dan kabut lantai merayap KHUSUS HANYA DI HUTAN.
/// Ketika player berada di area hutan (X < 180), kabut tebal malam & kabut badai aktif.
/// Begitu player bertransisi atau berada di luar hutan (desa), kabut otomatis dimatikan total (RenderSettings.fog = false).
/// Sangat ringan untuk HP Android 3GB RAM (0 garbage collection / alloc di Update).
/// </summary>
public class ForestAreaFogZone : MonoBehaviour
{
    public static ForestAreaFogZone Instance { get; private set; }

    [Header("=== TARGET PLAYER ===")]
    public Transform playerTransform;

    [Header("=== KABUT KHUSUS HUTAN (DARK HORROR OPTIMIZED) ===")]
    [Tooltip("Kepadatan kabut normal saat di dalam hutan")]
    public float forestFogDensity = 0.075f; // Kabut tebal & jelas di depan pandangan player

    [Tooltip("Kepadatan kabut sangat pekat saat badai petir dan hujan deras")]
    public float stormFogDensity = 0.095f; // Sangat tebal saat badai

    [Tooltip("Warna kabut malam hutan atmosferik")]
    public Color forestFogColor = new Color(0.040f, 0.048f, 0.062f, 1f); // Terlihat jelas saat disorot senter player

    [Tooltip("Warna kabut badai hujan")]
    public Color stormFogColor = new Color(0.030f, 0.038f, 0.050f, 1f);

    [Header("=== STATUS AREA ===")]
    public bool isInsideForest = true;
    public bool isStormActive = false;

    [Header("=== BATAS AREA HUTAN (WORLD COORDS) ===")]
    public float maxForestX = 250f; // Sumbu batas pemisah antara Hutan (0-200) dan Desa (300-500)

    [Header("=== SISTEM KABUT LANTAI MERAYAP (MULTI-LAYER GROUND MIST) ===")]
    public GameObject forestMistRoot;
    public ParticleSystem[] groundMistParticles;
    public PlayerFollowFog playerFollowFog;

    private Coroutine fogTransitionRoutine;

    private void Awake()
    {
        Instance = this;
        // Jika Zone_ForestAreaFog tidak sengaja menjadi child dari Terrain Hutan, lepas parenting agar tidak ikut nonaktif
        if (transform.parent != null && transform.parent.name.Contains("Terrain_Hutan"))
        {
            transform.SetParent(null, true);
        }
        EnsureReferences();
        EnsureGroundMist();
    }

    private void Start()
    {
        ApplyForestFogInstant();
    }

    public void EnsureReferences()
    {
        if (playerTransform == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null)
            {
                playerTransform = pc.transform;
            }
            else
            {
                Camera cam = Camera.main;
                if (cam != null) playerTransform = cam.transform;
            }
        }
    }

    /// <summary>
    /// Memastikan sistem kabut melayang di lantai hutan selalu ada dan aktif di hutan (3 lapis kabut tebal).
    /// </summary>
    public void EnsureGroundMist()
    {
        if (forestMistRoot == null)
        {
            forestMistRoot = GameObject.Find("Sistem_Kabut_Hutan_Karthulia");
            if (forestMistRoot == null) forestMistRoot = GameObject.Find("Environment_ForestGroundMist");
        }

        GameObject hutanGO = GameObject.Find("Terrain_Hutan_Karthulia");

        if (forestMistRoot == null)
        {
            forestMistRoot = new GameObject("Sistem_Kabut_Hutan_Karthulia");
            if (hutanGO != null) forestMistRoot.transform.SetParent(hutanGO.transform, true);
            forestMistRoot.transform.position = Vector3.zero;
        }

        Material smokeMat = Resources.Load<Material>("Smoke_Blended_Mat");
#if UNITY_EDITOR
        if (smokeMat == null)
        {
            smokeMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Smoke_Blended_Mat.mat");
        }
#endif

        // 3 Emitter Kabut Tebal Berlapis di Hutan:
        // 1. Kabut Basecamp & Tenda (Area player, tenda, dan api unggun)
        // 2. Kabut Jalur Hutan & Pinus (Area jalan setapak menuju jurang)
        // 3. Kabut Lembah Tebing Jurang (Area bibir tebing jurang)
        Transform t1 = forestMistRoot.transform.Find("Kabut_Basecamp_Dan_Tenda");
        Transform t2 = forestMistRoot.transform.Find("Kabut_Jalur_Hutan_Badai");
        Transform t3 = forestMistRoot.transform.Find("Kabut_Lembah_Tebing_Jurang");

        ParticleSystem ps1 = t1 != null ? t1.GetComponent<ParticleSystem>() : CreateMistEmitter(forestMistRoot.transform, "Kabut_Basecamp_Dan_Tenda", new Vector3(100f, 18.2f, 40f), new Vector3(65f, 2.5f, 55f), 12f, 22f, 0.18f, 90, smokeMat);
        ParticleSystem ps2 = t2 != null ? t2.GetComponent<ParticleSystem>() : CreateMistEmitter(forestMistRoot.transform, "Kabut_Jalur_Hutan_Badai", new Vector3(100f, 16.0f, 68f), new Vector3(70f, 3.5f, 60f), 14f, 26f, 0.22f, 100, smokeMat);
        ParticleSystem ps3 = t3 != null ? t3.GetComponent<ParticleSystem>() : CreateMistEmitter(forestMistRoot.transform, "Kabut_Lembah_Tebing_Jurang", new Vector3(100f, 10.0f, 92f), new Vector3(90f, 6.0f, 50f), 18f, 30f, 0.26f, 120, smokeMat);

        groundMistParticles = new ParticleSystem[] { ps1, ps2, ps3 };

        // 4. Emitter Kabut Dinamis Mengikuti Player (PlayerFollowFog - Sangat Ringan, Mengelilingi Player)
        if (playerFollowFog == null)
        {
            playerFollowFog = Object.FindFirstObjectByType<PlayerFollowFog>();
        }
        if (playerFollowFog == null)
        {
            Transform tFollow = forestMistRoot.transform.Find("Kabut_Mengikuti_Player");
            GameObject followGO = tFollow != null ? tFollow.gameObject : new GameObject("Kabut_Mengikuti_Player");
            followGO.transform.SetParent(forestMistRoot.transform, false);
            playerFollowFog = followGO.GetComponent<PlayerFollowFog>();
            if (playerFollowFog == null) playerFollowFog = followGO.AddComponent<PlayerFollowFog>();
        }
        playerFollowFog.EnsureReferences();
        playerFollowFog.ApplyOptimizedFogSettings();
    }

    private ParticleSystem CreateMistEmitter(Transform parent, string name, Vector3 pos, Vector3 boxSize, float minSize, float maxSize, float alpha, int maxParticles, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystemRenderer psRenderer = go.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        if (mat != null) psRenderer.sharedMaterial = mat;

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(10.0f, 18.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = new Color(0.85f, 0.90f, 1.0f, alpha);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;

        var emission = ps.emission;
        emission.rateOverTime = maxParticles / 8f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        vel.y = new ParticleSystem.MinMaxCurve(0.04f, 0.14f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.20f, 0.20f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = grad;

        ps.Play();
        return ps;
    }

    public void SetMistActive(bool active)
    {
        if (forestMistRoot != null)
        {
            forestMistRoot.SetActive(active);
        }
        if (playerFollowFog != null)
        {
            playerFollowFog.SetFogActive(active);
        }
        if (groundMistParticles != null)
        {
            foreach (var ps in groundMistParticles)
            {
                if (ps == null) continue;
                if (active)
                {
                    if (!ps.isPlaying) ps.Play();
                }
                else
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }
    }

    // Property kompatibilitas untuk script lama
    public ParticleSystem groundMistParticle
    {
        get { return (groundMistParticles != null && groundMistParticles.Length > 0) ? groundMistParticles[0] : null; }
        set { }
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            EnsureReferences();
            if (playerTransform == null) return;
        }

        bool currentlyInForest = playerTransform.position.x < maxForestX;

        if (currentlyInForest != isInsideForest)
        {
            isInsideForest = currentlyInForest;
            if (isInsideForest)
            {
                ApplyForestFogSmooth(2.0f);
            }
            else
            {
                DisableFogForVillage(1.5f);
            }
        }
    }

    private void OnDisable()
    {
        if (fogTransitionRoutine != null)
        {
            StopCoroutine(fogTransitionRoutine);
            fogTransitionRoutine = null;
        }
    }

    public void SetStormActive(bool storm, float transitionDuration = 2.5f)
    {
        isStormActive = storm;
        if (isInsideForest)
        {
            if (fogTransitionRoutine != null)
            {
                StopCoroutine(fogTransitionRoutine);
                fogTransitionRoutine = null;
            }

            if (!gameObject.activeInHierarchy || transitionDuration <= 0.05f)
            {
                RenderSettings.fogDensity = isStormActive ? stormFogDensity : forestFogDensity;
                RenderSettings.fogColor = isStormActive ? stormFogColor : forestFogColor;
                return;
            }

            fogTransitionRoutine = StartCoroutine(TransitionFog(
                isStormActive ? stormFogDensity : forestFogDensity,
                isStormActive ? stormFogColor : forestFogColor,
                transitionDuration
            ));
        }
    }

    public void ApplyForestFogInstant()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = isStormActive ? stormFogColor : forestFogColor;
        RenderSettings.fogDensity = isStormActive ? stormFogDensity : forestFogDensity;

        SetMistActive(true);
    }

    public void ApplyForestFogSmooth(float duration)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        if (fogTransitionRoutine != null)
        {
            StopCoroutine(fogTransitionRoutine);
            fogTransitionRoutine = null;
        }

        SetMistActive(true);

        if (!gameObject.activeInHierarchy || duration <= 0.05f)
        {
            RenderSettings.fogDensity = isStormActive ? stormFogDensity : forestFogDensity;
            RenderSettings.fogColor = isStormActive ? stormFogColor : forestFogColor;
            return;
        }

        fogTransitionRoutine = StartCoroutine(TransitionFog(
            isStormActive ? stormFogDensity : forestFogDensity,
            isStormActive ? stormFogColor : forestFogColor,
            duration
        ));
    }

    public void DisableFogForVillage(float duration)
    {
        if (fogTransitionRoutine != null)
        {
            StopCoroutine(fogTransitionRoutine);
            fogTransitionRoutine = null;
        }

        SetMistActive(false);

        // Langsung nonaktifkan kabut render settings agar desa langsung jernih total tanpa kabut
        RenderSettings.fog = false;
        RenderSettings.fogDensity = 0.0001f;

        // Jika object sedang nonaktif atau durasi instan, tidak perlu jalankan coroutine
        if (!gameObject.activeInHierarchy || duration <= 0.05f)
        {
            return;
        }

        fogTransitionRoutine = StartCoroutine(TransitionFog(
            0.0001f,
            RenderSettings.fogColor,
            duration,
            disableAtEnd: true
        ));
    }

    private IEnumerator TransitionFog(float targetDensity, Color targetColor, float duration, bool disableAtEnd = false)
    {
        float startDensity = RenderSettings.fogDensity;
        Color startColor = RenderSettings.fogColor;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            RenderSettings.fogDensity = Mathf.Lerp(startDensity, targetDensity, t);
            RenderSettings.fogColor = Color.Lerp(startColor, targetColor, t);
            yield return null;
        }

        RenderSettings.fogDensity = targetDensity;
        RenderSettings.fogColor = targetColor;
        if (disableAtEnd)
        {
            RenderSettings.fog = false;
        }
        fogTransitionRoutine = null;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.3f);
        Gizmos.DrawWireCube(new Vector3(100f, 18f, 100f), new Vector3(200f, 45f, 200f));
    }

    [UnityEditor.MenuItem("Horror Tools/Lighting/Terapkan Kabut Tebal Khusus Hutan", priority = 207)]
    public static void ApplyForestFogMenu()
    {
        ForestAreaFogZone zone = Object.FindFirstObjectByType<ForestAreaFogZone>(FindObjectsInactive.Include);
        if (zone == null)
        {
            GameObject go = GameObject.Find("Zone_ForestAreaFog");
            if (go == null) go = new GameObject("Zone_ForestAreaFog");
            zone = go.AddComponent<ForestAreaFogZone>();
        }

        zone.EnsureReferences();
        zone.EnsureGroundMist();
        zone.ApplyForestFogInstant();

        UnityEditor.EditorUtility.DisplayDialog("Sukses!",
            "Kabut Tebal Khusus Hutan Berhasil Diaktifkan!\n\n" +
            "• Mode: ExponentialSquared (Malam Indigo-Arang)\n" +
            "• Kepadatan: 0.052f (Sangat tebal & atmospheric)\n" +
            "• 3 Emitter Kabut Melayang Aktif:\n" +
            "  1. Kabut Basecamp & Tenda\n" +
            "  2. Kabut Jalur Hutan & Pinus\n" +
            "  3. Kabut Lembah Tebing Jurang\n\n" +
            "Saat berpindah ke Desa, seluruh kabut ini otomatis nonaktif total!",
            "Mantap!");
    }
#endif
}
