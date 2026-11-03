using UnityEngine;

/// <summary>
/// Komponen pemicu (BoxCollider IsTrigger) untuk peristiwa cuaca buruk di hutan Karthulia:
/// Saat disentuh player saat menyusuri jalan setapak:
/// - Kilatan petir menyambar terang
/// - Suara guntur menggelegar
/// - Hujan deras tiba-tiba mengguyur
/// </summary>
[RequireComponent(typeof(Collider))]
public class StormWeatherTrigger : MonoBehaviour
{
    public KarhutlaStoryPrologue prologueManager;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        if (prologueManager == null)
        {
            prologueManager = FindFirstObjectByType<KarhutlaStoryPrologue>();
        }

        // Sembunyikan balok visual saat game dijalankan (Play mode)
        if (Application.isPlaying)
        {
            MeshRenderer mr = GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }
    }

    private void OnDrawGizmos()
    {
        // Tetap terlihat jelas di Scene View saat Edit mode agar mudah diposisikan
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            Gizmos.color = new Color(0.15f, 0.70f, 1.0f, 0.35f); // Biru muda transparan (hujan/badai)
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(0.15f, 0.85f, 1.0f, 0.90f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null || other.GetComponentInParent<PlayerController>() != null)
        {
            if (prologueManager != null)
            {
                prologueManager.TriggerStormWeather();
            }
        }
    }
}
