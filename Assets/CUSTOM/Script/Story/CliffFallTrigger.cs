using UnityEngine;

/// <summary>
/// Komponen pemicu (BoxCollider IsTrigger) untuk jurang di Karhutla.
/// Saat disentuh player, memanggil KarhutlaStoryPrologue.TriggerCliffFall().
/// </summary>
[RequireComponent(typeof(Collider))]
public class CliffFallTrigger : MonoBehaviour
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
                prologueManager.TriggerCliffFall();
            }
        }
    }
}
