using UnityEngine;

public class GhostFade2D : MonoBehaviour
{
    // ================= PLAYER =================
    [Header("Player Target")]
    [Tooltip("Target player / kamera utama")]
    public Transform player;
    private Camera mainCam;


    // ================= MODE HILANG (LOOK) =================
    [Header("Mode Hilang Saat Dilihat")]
    [Tooltip("Jika aktif, ghost akan hilang saat dilihat player")]
    public bool disappearWhenLooked = false;

    [Tooltip("Seberapa tepat player harus melihat (0.9 = sangat tepat)")]
    [Range(0f, 1f)]
    public float lookDotThreshold = 0.9f;

    [Tooltip("Delay sebelum ghost menghilang saat dilihat (detik)")]
    public float lookDisappearDelay = 0.5f;

    [Header("Cek Halangan (Raycast)")]
    [Tooltip("Layer yang dianggap sebagai penghalang (tembok, dll)")]
    public LayerMask obstacleMask;

    float lookTimer = 0f;


    // ================= SOUND =================
    [Header("Sound Effect")]
    [Tooltip("Suara saat ghost menghilang")]
    public AudioClip disappearSound;

    [Tooltip("Volume suara (0 - 1)")]
    [Range(0f, 1f)]
    public float soundVolume = 1f;

    [Tooltip("Delay setelah ghost selesai fade sebelum suara dimainkan")]
    public float disappearSoundDelay = 0.5f;

    private bool hasPlayedSound = false;


    // ================= MODE HILANG (JARAK) =================
    [Header("Mode Hilang Berdasarkan Jarak")]
    [Tooltip("Jarak dimana ghost mulai menghilang")]
    public float disappearDistance = 5f;


    // ================= EFEK VISUAL =================
    [Header("Efek Visual")]
    [Tooltip("Kecepatan fade")]
    public float fadeSpeed = 2f;

    [Tooltip("Seberapa jauh sprite bergeser saat menghilang")]
    public float moveAmount = 1f;

    [Tooltip("Jenis efek menghilang")]
    public FadeMode fadeMode = FadeMode.Alpha;


    // ================= INTERNAL =================
    private SpriteRenderer sr;
    private Vector3 startPos;

    float fadeValue = 1f;
    bool hasDisappeared = false;

    public enum FadeMode
    {
        Alpha,
        ToLeft,
        ToRight,
        ToBack,
        ToFront,
        ToBottom,
        ToTop
    }

    void Start()
    {
        sr = GetComponentInChildren<SpriteRenderer>();

        if (sr == null)
        {
            Debug.LogError("SpriteRenderer tidak ditemukan!");
            enabled = false;
            return;
        }

        mainCam = Camera.main;

        if (mainCam == null)
        {
            Debug.LogWarning("Main Camera tidak ditemukan!");
        }

        startPos = transform.position;

        if (player == null && mainCam != null)
            player = mainCam.transform;
    }

    void Update()
    {
        if (player == null) return;

        // billboard
        if (sr != null && mainCam != null)
        {
            sr.transform.LookAt(mainCam.transform);
            sr.transform.Rotate(0, 180, 0);
        }

        float distance = Vector3.Distance(player.position, transform.position);

        // 🔥 MODE 1: Hilang saat dilihat
        if (disappearWhenLooked)
        {
            if (!hasDisappeared)
            {
                Vector3 dirToGhost = (transform.position - player.position).normalized;
                float dot = Vector3.Dot(player.forward, dirToGhost);

                if (dot > lookDotThreshold && IsGhostVisible())
                {
                    lookTimer += Time.deltaTime;

                    if (lookTimer >= lookDisappearDelay)
                    {
                        hasDisappeared = true;
                    }
                }
                else
                {
                    lookTimer = 0f;
                }
            }
        }
        // 🔥 MODE 2: Hilang saat dekat (mode lama)
        else
        {
            if (distance <= disappearDistance)
            {
                hasDisappeared = true;
            }
        }

        // 🔒 target hanya berdasarkan status
        float target = hasDisappeared ? 0f : 1f;

        fadeValue = Mathf.MoveTowards(
            fadeValue,
            target,
            Time.deltaTime * fadeSpeed
        );

        ApplyFade(fadeValue);

        // optional: disable object
        if (hasDisappeared && fadeValue <= 0.01f)
        {
            if (!hasPlayedSound)
            {
                hasPlayedSound = true;
                StartCoroutine(PlayDisappearSoundAndDisable());
            }
        }
    }

    System.Collections.IEnumerator PlayDisappearSoundAndDisable()
    {
        // Tunggu sampai ghost benar-benar selesai fade
        yield return new WaitForSeconds(disappearSoundDelay);

        // 🔊 Play sound setelah fade selesai + delay
        if (disappearSound != null)
        {
            AudioSource.PlayClipAtPoint(
                disappearSound,
                transform.position,
                soundVolume
            );
        }

        gameObject.SetActive(false);
    }

    void ApplyFade(float value)
    {
        Color c = sr.color;
        c.a = value;
        sr.color = c;

        Vector3 offset = Vector3.zero;
        float move = (1f - value) * moveAmount;

        switch (fadeMode)
        {
            case FadeMode.ToLeft:
                offset = new Vector3(-move, 0, 0);
                break;

            case FadeMode.ToRight:
                offset = new Vector3(move, 0, 0);
                break;

            case FadeMode.ToBack:
                offset = new Vector3(0, 0, -move);
                break;

            case FadeMode.ToFront:
                offset = new Vector3(0, 0, move);
                break;

            case FadeMode.ToBottom:
                offset = new Vector3(0, -move, 0);
                break;

            case FadeMode.ToTop:
                offset = new Vector3(0, move, 0);
                break;
        }

        transform.position = startPos + offset;
    }

    bool IsGhostVisible()
    {
        if (player == null || sr == null)
            return false;

        Vector3 origin = player.position;
        Vector3 target = sr.bounds.center;
        Vector3 dir = (target - origin).normalized;
        float distance = Vector3.Distance(origin, target);

        RaycastHit hit;

        if (Physics.Raycast(origin, dir, out hit, distance))
        {
            if (hit.transform != transform && !hit.transform.IsChildOf(transform))
            {
                return false;
            }
        }

        return true;
    }
}