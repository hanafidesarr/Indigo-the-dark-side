using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Komponen pemicu area (BoxCollider IsTrigger) yang reusable untuk memunculkan Pak Bayu
/// setelah player mengeksplorasi area tertentu:
/// 1. Memutar komunikasi HT dari Pak Bayu (memberi tahu posisinya di tenda).
/// 2. Memunculkan NPC Pak Bayu dengan perlindungan Anti Pop-in.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PakBayuAppearanceTrigger : MonoBehaviour
{
    [Header("=== REFERENCES ===")]
    [Tooltip("Referensi ke KarhutlaStoryPrologue (otomatis dicari jika kosong)")]
    public KarhutlaStoryPrologue prologueManager;

    [Header("=== TRIGGER SETTINGS ===")]
    [Tooltip("Hanya aktif sekali saja")]
    public bool triggerOnce = true;

    [Tooltip("Jika aktif, trigger hanya bisa dipicu setelah player mengambil senter dinas terlebih dahulu")]
    public bool requireFlashlightPickedUp = true;

    [Tooltip("Tag objek player yang dapat memicu trigger")]
    public string requiredPlayerTag = "Player";

    [Header("=== EDITOR VISUAL ===")]
    [Tooltip("Warna kotak gizmo trigger di Scene View")]
    public Color gizmoColor = new Color(0.20f, 0.90f, 0.45f, 0.35f);

    [Header("=== EXTRA EVENTS (REUSABLE) ===")]
    [Tooltip("Event tambahan opsional saat area trigger ini tersentuh player")]
    public UnityEvent onTriggered;

    private bool hasTriggered = false;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        if (prologueManager == null)
        {
            prologueManager = FindFirstObjectByType<KarhutlaStoryPrologue>();
        }

        // Sembunyikan visual cube saat Play mode
        if (Application.isPlaying)
        {
            MeshRenderer mr = GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }
    }

    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            Gizmos.color = gizmoColor;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);

            Color wireColor = gizmoColor;
            wireColor.a = 0.9f;
            Gizmos.color = wireColor;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggerOnce && hasTriggered) return;
        if (other == null) return;

        bool isPlayer = (!string.IsNullOrEmpty(requiredPlayerTag) && other.CompareTag(requiredPlayerTag)) ||
                        other.GetComponent<PlayerController>() != null ||
                        other.GetComponentInParent<PlayerController>() != null;

        if (!isPlayer) return;

        if (prologueManager == null)
        {
            prologueManager = FindFirstObjectByType<KarhutlaStoryPrologue>();
        }

        if (requireFlashlightPickedUp && prologueManager != null && !prologueManager.IsFlashlightPickedUp())
        {
            return;
        }

        hasTriggered = true;

        if (prologueManager != null)
        {
            prologueManager.TriggerPakBayuAppearance();
        }

        onTriggered?.Invoke();
    }

    /// <summary>
    /// Reset status trigger jika ingin digunakan ulang saat testing.
    /// </summary>
    public void ResetTriggerState()
    {
        hasTriggered = false;
    }
}
