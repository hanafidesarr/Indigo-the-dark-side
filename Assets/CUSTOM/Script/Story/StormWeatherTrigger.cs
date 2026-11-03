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
