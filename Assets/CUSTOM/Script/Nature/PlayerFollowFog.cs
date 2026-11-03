using UnityEngine;

/// <summary>
/// Sistem kabut partikel dekat yang bergerak dinamis mengikuti pergerakan Player (seperti sistem hujan).
/// - Sangat Ringan untuk Android (3GB RAM): Cukup menggunakan 20-25 partikel teroptimasi (0 draw call overhead).
/// - Simulation Space: World (partikel melayang bebas di dunia saat player menembusnya).
/// - Menempel rendah di atas kontur tanah (Ground Hugging Fog).
/// - Eksklusif HANYA DI HUTAN: Otomatis nonaktif total ketika player berada di area Desa (X >= 250).
/// </summary>
public class PlayerFollowFog : MonoBehaviour
{
    public static PlayerFollowFog Instance { get; private set; }

    [Header("=== TARGET PLAYER ===")]
    public Transform playerTransform;
    public Camera playerCamera;
    public ParticleSystem fogParticleSystem;

    [Header("=== POSISI EMITTER (IKUTI PLAYER) ===")]
    [Tooltip("Jarak emitter agak condong ke depan arah pandang player")]
    public float forwardOffset = 4.5f;

    [Tooltip("Ketinggian kabut merayap di atas tanah")]
    public float groundYOffset = 0.4f;

    [Header("=== BATAS AREA HUTAN ===")]
    public float maxForestX = 250f;
    public bool isInsideForest = true;

    private Terrain activeTerrain;
    private ParticleSystem.VelocityOverLifetimeModule velModule;

    private void Awake()
    {
        Instance = this;
        if (fogParticleSystem == null)
        {
            fogParticleSystem = GetComponent<ParticleSystem>();
        }
        EnsureReferences();
        ApplyOptimizedFogSettings();
    }

    private void OnEnable()
    {
        EnsureReferences();
        ApplyOptimizedFogSettings();
    }

    public void EnsureReferences()
    {
        if (playerTransform == null || playerCamera == null)
        {
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc != null)
            {
                playerTransform = pc.transform;
                playerCamera = pc.GetComponentInChildren<Camera>(true);
            }
            else
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    playerCamera = cam;
                    playerTransform = cam.transform;
                }
            }
        }

        if (activeTerrain == null)
        {
            Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in terrains)
            {
                if (t.name.Contains("Hutan"))
                {
                    activeTerrain = t;
                    break;
                }
            }
            if (activeTerrain == null && terrains.Length > 0) activeTerrain = terrains[0];
        }
    }

    /// <summary>
    /// Menyetel partikel kabut menjadi sangat ringan (hanya 20 partikel), bervolume lembut,
    /// dan melayang merayap alami di lantai hutan.
    /// </summary>
    public void ApplyOptimizedFogSettings()
    {
        if (fogParticleSystem == null) fogParticleSystem = GetComponent<ParticleSystem>();
        if (fogParticleSystem == null) return;

        ParticleSystemRenderer psRenderer = GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            Material smokeMat = Resources.Load<Material>("Smoke_Blended_Mat");
#if UNITY_EDITOR
            if (smokeMat == null)
            {
                smokeMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/CUSTOM/Material/Smoke_Blended_Mat.mat");
            }
#endif
            if (smokeMat != null) psRenderer.sharedMaterial = smokeMat;
        }

        var main = fogParticleSystem.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6.0f, 9.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(8.0f, 13.0f); // Gumpalan kabut besar lembut
        main.startColor = new Color(0.85f, 0.90f, 1.0f, 0.16f);       // Transparansi lembut anti-overdraw
        main.simulationSpace = ParticleSystemSimulationSpace.World;    // Melayang alami saat player berjalan
        main.maxParticles = 24;                                       // Sangat ringan! Hanya 24 partikel maksimal

        var emission = fogParticleSystem.emission;
        emission.rateOverTime = 3.5f; // Cukup 3-4 partikel per detik

        var shape = fogParticleSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Donut;
        shape.radius = 16.0f;       // Lingkup kabut mengelilingi player hingga 16 meter
        shape.donutRadius = 3.0f;   // Lubang tengah 3 meter agar tidak langsung menempel di lensa kamera
        shape.scale = new Vector3(1f, 0.25f, 1f); // Pipih merayap di tanah

        var vel = fogParticleSystem.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        vel.y = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.20f, 0.20f);

        var col = fogParticleSystem.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { 
                new GradientAlphaKey(0f, 0f), 
                new GradientAlphaKey(1f, 0.25f), 
                new GradientAlphaKey(1f, 0.75f), 
                new GradientAlphaKey(0f, 1f) 
            }
        );
        col.color = grad;
    }

    private void LateUpdate()
    {
        if (playerTransform == null)
        {
            EnsureReferences();
            if (playerTransform == null) return;
        }

        Vector3 pPos = playerTransform.position;

        // 1. Cek Batas Hutan: Jika player sudah di Desa (X >= 250), matikan kabut
        bool currentlyInForest = pPos.x < maxForestX;
        if (currentlyInForest != isInsideForest)
        {
            isInsideForest = currentlyInForest;
            SetFogActive(isInsideForest);
        }

        if (!isInsideForest) return;

        // 2. Arah hadap pandang player (XZ)
        Vector3 camFwd = playerCamera != null ? playerCamera.transform.forward : playerTransform.forward;
        camFwd.y = 0f;
        if (camFwd.sqrMagnitude > 0.001f) camFwd.Normalize();
        else camFwd = Vector3.forward;

        // 3. Hitung posisi emitter di depan player menempel di permukaan tanah
        Vector3 targetPos = pPos + camFwd * forwardOffset;
        float groundY = pPos.y;

        if (activeTerrain != null)
        {
            groundY = activeTerrain.SampleHeight(targetPos) + activeTerrain.transform.position.y;
        }
        targetPos.y = groundY + groundYOffset;

        // Pindahkan emitter secara mulus
        transform.position = targetPos;
    }

    public void SetFogActive(bool active)
    {
        if (fogParticleSystem == null) fogParticleSystem = GetComponent<ParticleSystem>();
        if (fogParticleSystem == null) return;

        if (active)
        {
            if (!fogParticleSystem.isPlaying) fogParticleSystem.Play();
        }
        else
        {
            fogParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Horror Tools/Lighting/Pasang Kabut Mengikuti Player (Ultra Ringan)", priority = 209)]
    public static void SetupPlayerFollowFogMenu()
    {
        PlayerFollowFog fog = Object.FindFirstObjectByType<PlayerFollowFog>();
        if (fog == null)
        {
            GameObject go = GameObject.Find("Kabut_Mengikuti_Player");
            if (go == null) go = new GameObject("Kabut_Mengikuti_Player");
            fog = go.AddComponent<PlayerFollowFog>();
        }

        fog.EnsureReferences();
        fog.ApplyOptimizedFogSettings();
        fog.SetFogActive(true);

        UnityEditor.EditorUtility.DisplayDialog("Sukses!",
            "Sistem Kabut Mengikuti Player Berhasil Diterapkan!\n\n" +
            "• Karakteristik: Mengikuti posisi Player di lantai hutan (seperti hujan)\n" +
            "• Kepadatan: Hanya 20 partikel bervolume lembut (Ultra Ringan untuk RAM 3GB)\n" +
            "• Jarak: Menyelimuti radius 16 meter di depan dan sekeliling Player\n" +
            "• Simulation Space: World (partikel melayang bebas di dunia)\n" +
            "• Eksklusif: Otomatis nonaktif seketika saat masuk ke Desa.",
            "Mantap!");
    }
#endif
}
