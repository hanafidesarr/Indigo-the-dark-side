using UnityEngine;

/// <summary>
/// Menampilkan pesan subtitle/tip yang dapat dikustomisasi di Inspector dan diterjemahkan (LocalizationManager)
/// ketika player menyentuh / menabrak BoxCollider pembatas ini (kompatibel dengan CharacterController).
/// </summary>
[RequireComponent(typeof(Collider))]
public class BoundaryMessageTrigger : MonoBehaviour
{
    [Header("Pesan Batas Area (Editable & Translatable)")]
    [Tooltip("Teks yang ditampilkan saat player menyentuh collider ini (otomatis diterjemahkan lewat LocalizationManager jika ada di id/en/ja.json).")]
    [TextArea(1, 3)]
    public string messageText = "Anda masih perlu menjaga hutan";

    [Tooltip("Jarak deteksi sentuhan dari permukaan collider ke posisi player (meter).")]
    public float touchDistance = 0.85f;

    [Tooltip("Jeda minimal sebelum pesan muncul lagi jika player terus menempel di collider (detik).")]
    public float cooldownSeconds = 4.0f;

    private Collider _boundaryCollider;
    private Transform _playerTransform;
    private float _nextAllowedTime = -10f;
    private float _nextCheckTime = 0f;

    private void Awake()
    {
        _boundaryCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        if (Time.time < _nextCheckTime || Time.time < _nextAllowedTime)
            return;

        _nextCheckTime = Time.time + 0.12f;

        if (_boundaryCollider == null || !_boundaryCollider.enabled)
            return;

        if (_playerTransform == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _playerTransform = pc.transform;
            if (_playerTransform == null) return;
        }

        // Cek jarak horizontal/3D ke titik terdekat pada permukaan collider (bekerja 100% dengan CharacterController)
        Vector3 pPos = _playerTransform.position;
        Vector3 closest = _boundaryCollider.ClosestPoint(pPos);
        float dist = Vector3.Distance(pPos, closest);

        if (dist <= touchDistance)
        {
            ShowBoundaryMessage();
            _nextAllowedTime = Time.time + Mathf.Max(0.5f, cooldownSeconds);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time < _nextAllowedTime) return;
        if (other != null && (other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null))
        {
            ShowBoundaryMessage();
            _nextAllowedTime = Time.time + Mathf.Max(0.5f, cooldownSeconds);
        }
    }

    private void ShowBoundaryMessage()
    {
        if (string.IsNullOrWhiteSpace(messageText)) return;

        string localized = LocalizationManager.Get(messageText);

        if (GameControll.Instance != null)
        {
            GameControll.Instance.ShowCustomTip(localized);
            return;
        }

        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.EnqueuePlayerSubtitle(localized, 3.5f);
        }
    }
}
