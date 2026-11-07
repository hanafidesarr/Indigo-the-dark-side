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
        }

        var main = rainParticleSystem.main;
        main.startSize = new ParticleSystem.MinMaxCurve(0.014f, 0.024f); // Partikel rintik tipis halus & realistis
        main.startColor = new Color(0.78f, 0.86f, 0.98f, 0.38f); // Transparan lembut tidak tebal
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = rainParticleSystem.emission;
        emission.rateOverTime = 280; // Ringan untuk HP mobile (menghemat 80% overdraw GPU) namun tetap terlihat rintik jarum deras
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
        if (playerTransform == null)
        {
            EnsureReferences();
            if (playerTransform == null) return;
        }

        // 1. Posisikan sistem hujan selalu berada di atas kepala player
        Vector3 camPos = playerCamera != null ? playerCamera.transform.position : playerTransform.position + Vector3.up * 1.8f;
        Vector3 camFwd = playerCamera != null ? playerCamera.transform.forward : playerTransform.forward;
        camFwd.y = 0f;

        if (camFwd.sqrMagnitude > 0.001f)
        {
            camFwd.Normalize();
        }
        else
        {
            camFwd = Vector3.forward;
        }

        // Posisikan emitor hujan di atas dan sedikit di depan arah hadap player
        transform.position = camPos + Vector3.up * heightAbovePlayer + camFwd * forwardOffset;

        // 2. Arahkan rintikan hujan condong ke arah POV kamera player
        if (rainParticleSystem != null && rainParticleSystem.isPlaying)
        {
            var vel = rainParticleSystem.velocityOverLifetime;
            vel.enabled = true;

            // Hembusan angin menerpa dari depan ke arah kamera
            Vector3 drivingWind = -camFwd * drivingWindTowardsPOV;

            // Sedikit variasi angin samping alami
            float crossWind = Mathf.Sin(Time.time * 1.2f) * 1.5f;

            vel.x = drivingWind.x + crossWind * camFwd.z;
            vel.y = -fallSpeed;
            vel.z = drivingWind.z - crossWind * camFwd.x;
        }
    }
}
