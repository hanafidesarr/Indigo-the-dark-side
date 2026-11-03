using UnityEngine;

/// <summary>
/// Komponen ringan untuk memberikan efek rumput/semak bergoyang lembut tertiup angin hutan.
/// Sangat hemat CPU (tanpa physics/rigidbody, murni rotasi sinusoidal ringan).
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

    private float randomOffset;
    private Quaternion initialLocalRotation;

    private void Start()
    {
        initialLocalRotation = transform.localRotation;
        // Berikan offset acak berdasarkan posisi agar tiap rumpun rumput tidak bergerak bersamaan
        randomOffset = (transform.position.x * 0.7f + transform.position.z * 1.3f) % 100f;
    }

    private void Update()
    {
        float time = Time.time * swaySpeed + randomOffset;
        float pitch = Mathf.Sin(time) * maxSwayAngle;
        float roll = Mathf.Cos(time * 0.7f) * sideSwayStrength;

        transform.localRotation = initialLocalRotation * Quaternion.Euler(pitch, 0f, roll);
    }
}
