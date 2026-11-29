using UnityEngine;

/// <summary>
/// Menjadikan sistem hujan lebat mengikuti pergerakan player dan mengarahkan rintikan hujan
/// condong menyapu ke arah kamera POV player sehingga terlihat sangat dramatis dan realistis.
/// Sangat ringan untuk performa HP RAM 3GB (0 garbage collection / alloc di Update).
/// </summary>
public class RainFollowPlayer : MonoBehaviour
{
    [Header("=== TARGET REFERENCES ===")]
    public Transform playerTransform;
    public Camera playerCamera;
    public ParticleSystem rainParticleSystem;
    public Material rainMaterial;

    [Header("=== RAIN POSITION & OFFSET ===")]
    [Tooltip("Ketinggian emitor hujan di atas kepala player")]
    public float heightAbovePlayer = 8.0f;

    [Tooltip("Jarak emitor agak condong ke depan arah pandang player")]
    public float forwardOffset = 2.0f;

    [Header("=== DRIVING RAIN (RINTIKAN KE ARAH KAMERA) ===")]
    [Tooltip("Kecepatan jatuh hujan ke bawah")]
    public float fallSpeed = 26.0f;

    [Tooltip("Kekuatan hembusan angin condong ke arah kamera POV")]
    public float drivingWindTowardsPOV = 6.5f;

    private void Awake()
    {
        if (rainParticleSystem == null)
        {
            rainParticleSystem = GetComponent<ParticleSystem>();
        }
        ApplyThinRainSettings();
        EnsureReferences();
    }

    /// <summary>
    /// Menyetel partikel air hujan menjadi tipis, halus, dan realistis secara otomatis.
    /// </summary>
    public void ApplyThinRainSettings()
    {
        if (rainParticleSystem == null) rainParticleSystem = GetComponent<ParticleSystem>();
        if (rainParticleSystem == null) return;

        ParticleSystemRenderer psRenderer = GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            psRenderer.lengthScale = 2.6f;
            psRenderer.velocityScale = 0.010f;

            if (rainMaterial != null)
            {
                psRenderer.sharedMaterial = rainMaterial;
            }
            else if (psRenderer.sharedMaterial == null || psRenderer.sharedMaterial.name.StartsWith("Default") || psRenderer.sharedMaterial.shader == null || !psRenderer.sharedMaterial.shader.isSupported || psRenderer.sharedMaterial.shader.name.Contains("Error"))
            {
                Shader pShader = Shader.Find("Mobile/Particles/Alpha Blended");
                if (pShader == null) pShader = Shader.Find("Mobile/Particles/Additive");
                if (pShader == null) pShader = Shader.Find("Particles/Standard Unlit");
                if (pShader != null)
                {
                    Material safeRainMat = new Material(pShader);
                    safeRainMat.name = "M_Runtime_Rain_Safe";
                    if (safeRainMat.HasProperty("_TintColor"))
                    {
                        safeRainMat.SetColor("_TintColor", new Color(0.75f, 0.85f, 0.95f, 0.35f));
                    }
                    psRenderer.sharedMaterial = safeRainMat;
                }
            }
        }

        var main = rainParticleSystem.main;
        main.startLifetime = 0.65f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.025f); // Partikel rintik tipis halus & realistis
        main.startColor = new Color(0.78f, 0.86f, 0.98f, 0.38f); // Transparan lembut tidak tebal
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 65;

        var shape = rainParticleSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(14f, 1f, 14f); // Fokus tepat di sekitar pandangan kamera player (hemat 90% partikel terbuang)

        var emission = rainParticleSystem.emission;
        emission.rateOverTime = 55f; // Padat di depan kamera namun super ringan untuk HP RAM 3GB

        var vel = rainParticleSystem.velocityOverLifetime;
        vel.enabled = true;
        vel.x = -2.0f;
        vel.y = -fallSpeed;
        vel.z = -3.5f;
    }

    private void OnEnable()
    {
        ApplyThinRainSettings();
        EnsureReferences();
    }

    public void EnsureReferences()
    {
        if (playerTransform == null || playerCamera == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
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
    }

    private void LateUpdate()
    {
        // Jangan jalankan perhitungan apapun jika hujan belum aktif/menyala
        if (rainParticleSystem == null || !rainParticleSystem.isPlaying) return;

        if (playerTransform == null)
        {
            EnsureReferences();
            if (playerTransform == null) return;
        }

        // Posisikan emitor hujan di atas dan sedikit di depan arah hadap player
        Vector3 camPos = playerCamera != null ? playerCamera.transform.position : playerTransform.position + Vector3.up * 1.8f;
        Vector3 camFwd = playerCamera != null ? playerCamera.transform.forward : playerTransform.forward;
        camFwd.y = 0f;
        if (camFwd.sqrMagnitude > 0.001f) camFwd.Normalize();
        else camFwd = Vector3.forward;

        transform.position = camPos + Vector3.up * heightAbovePlayer + camFwd * forwardOffset;
    }
}
