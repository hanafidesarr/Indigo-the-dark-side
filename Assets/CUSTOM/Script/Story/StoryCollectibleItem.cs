using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Komponen reusable untuk barang/objek misi cerita 3D (misal: Cincin Kawin, Obat, Sepeda, Surat Wasiat, Boneka Ibu Ratih).
/// Sepenuhnya terpisah dari sistem Paper bawaan HorrorEyes agar tidak mengganggu flow Paper di scene lain.
/// </summary>
public class StoryCollectibleItem : MonoBehaviour
{
    [Header("=== IDENTITAS ITEM CERITA ===")]
    public string itemId = "item_1";
    public string displayName = "Barang Warga";

    [TextArea(2, 4)]
    public string pickupMonologue = "Aku menemukan barang milik warga.";

    [Header("=== PENGATURAN TASK AKHIR & USABLE ===")]
    [Tooltip("Centang jika item ini baru boleh muncul & diambil setelah StoryCollectibleManager.isObjectUnlocked == true")]
    public bool isFinalLockedObject = false;

    [Tooltip("Centang jika item ini adalah usable item yang dapat digunakan/diserahkan pada target klimaks")]
    public bool isUsableObject = false;

    [Header("=== INTERAKSI ===")]
    [Tooltip("Jarak interaksi/pengambilan oleh player (meter)")]
    public float interactDistance = 2.4f;

    [Tooltip("Jika aktif, cukup mendekat ke item untuk langsung mengambilnya (sangat ramah kontrol Mobile)")]
    public bool autoPickupOnProximity = true;

    [Tooltip("Opsional: Tambahkan cahaya penanda lembut agar mudah terlihat di desa")]
    public bool enableSoftBeaconLight = true;
    public Color beaconColor = new Color(1.0f, 0.85f, 0.45f);

    [Header("=== AUDIO & EVENTS ===")]
    public AudioClip pickupSfx;
    public UnityEvent onCollected = new UnityEvent();

    [HideInInspector] public bool isCollected = false;
    [HideInInspector] public StoryCollectibleManager manager;

    private Transform playerTransform;
    private Light beaconLight;

    private void Start()
    {
        if (manager == null)
        {
            manager = FindFirstObjectByType<StoryCollectibleManager>();
        }

        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) playerTransform = pc.transform;

        if (enableSoftBeaconLight && beaconLight == null)
        {
            GameObject lightObj = new GameObject("SoftBeaconLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = Vector3.up * 0.45f;
            beaconLight = lightObj.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.color = beaconColor;
            beaconLight.range = 3.5f;
            beaconLight.intensity = 1.4f;
            beaconLight.shadows = LightShadows.None;
        }

        // Jika item akhir masih terkunci, sembunyikan sampai manager.isObjectUnlocked == true
        if (isFinalLockedObject && (manager == null || !manager.isObjectUnlocked))
        {
            gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (isCollected) return;
        if (isFinalLockedObject && manager != null && !manager.isObjectUnlocked) return;

        // Efek melayang / berkilau sangat halus agar terasa sebagai item penting
        if (beaconLight != null)
        {
            beaconLight.intensity = 1.2f + Mathf.Sin(Time.time * 3.2f) * 0.35f;
        }

        if (playerTransform == null)
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
            if (playerTransform == null) return;
        }

        Vector3 p = playerTransform.position;
        Vector3 me = transform.position;
        p.y = 0f;
        me.y = 0f;
        float dist = Vector3.Distance(p, me);

        if (dist <= interactDistance)
        {
            if (autoPickupOnProximity || Input.GetKeyDown(KeyCode.E))
            {
                Collect();
            }
        }
    }

    private void OnMouseDown()
    {
        if (isCollected) return;
        if (isFinalLockedObject && manager != null && !manager.isObjectUnlocked) return;

        if (playerTransform != null)
        {
            float dist = Vector3.Distance(playerTransform.position, transform.position);
            if (dist > interactDistance + 1.5f) return;
        }
        Collect();
    }

    public void Collect()
    {
        if (isCollected) return;
        isCollected = true;

        if (pickupSfx != null)
        {
            AudioSource.PlayClipAtPoint(pickupSfx, transform.position, 0.85f);
        }

        onCollected?.Invoke();

        if (manager != null)
        {
            manager.NotifyItemCollected(this);
        }

        gameObject.SetActive(false);
    }
}
