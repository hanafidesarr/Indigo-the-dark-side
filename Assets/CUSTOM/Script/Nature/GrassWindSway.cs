using UnityEngine;

/// <summary>
/// Komponen ringan untuk memberikan efek rumput/semak bergoyang lembut tertiup angin hutan.
/// Dilengkapi Mobile & Distance Culling otomatis agar 100% bebas beban CPU di HP.
/// </summary>
[DisallowMultipleComponent]
public class GrassWindSway : MonoBehaviour
{
    [Header("Sway Settings")]
    [Tooltip("Kecepatan goyangan angin")]
    public float swaySpeed = 1.8f;

    [Tooltip("Sudut kemiringan maksimal saat tertiup angin (derajat)")]
    public float maxSwayAngle = 3.5f;

    [Tooltip("Kekuatan goyangan samping")]
    public float sideSwayStrength = 1.2f;

    [Header("Distance Culling")]
    [Tooltip("Jarak maksimal dari kamera agar perhitungan goyangan aktif")]
    public float maxDistance = 14f;

    private float randomOffset;
    private Quaternion initialLocalRotation;
    private Transform camTransform;

    private void Start()
    {
        initialLocalRotation = transform.localRotation;
        randomOffset = (transform.position.x * 0.7f + transform.position.z * 1.3f) % 100f;

        // Di mobile (Android/iOS), nonaktifkan sway per-frame agar CPU 60 FPS mulus dan hemat baterai
#if UNITY_ANDROID || UNITY_IOS
        enabled = false;
        return;
#else
        if (Camera.main != null) camTransform = Camera.main.transform;
#endif
    }

    private void Update()
    {
        if (camTransform == null)
        {
            if (Camera.main != null) camTransform = Camera.main.transform;
            else return;
        }

        // Distance Culling: hanya hitung rotasi rumput yang berada dekat kamera pemain
        float sqrDist = (transform.position - camTransform.position).sqrMagnitude;
        if (sqrDist > maxDistance * maxDistance) return;

        float time = Time.time * swaySpeed + randomOffset;
        float pitch = Mathf.Sin(time) * maxSwayAngle;
        float roll = Mathf.Cos(time * 0.7f) * sideSwayStrength;

        transform.localRotation = initialLocalRotation * Quaternion.Euler(pitch, 0f, roll);
    }
}
