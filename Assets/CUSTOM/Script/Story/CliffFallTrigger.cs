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
            Gizmos.color = new Color(1.0f, 0.20f, 0.20f, 0.35f); // Merah transparan (bahaya jurang)
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(1.0f, 0.30f, 0.30f, 0.90f);
            Gizmos.DrawWireCube(box.center, box.size);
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
