using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SceneTransitionTrigger : MonoBehaviour
{
    // =========================================================
    // PLAYER
    // =========================================================

    [Header("PLAYER")]

    [Tooltip(
        "Controller player yang digunakan untuk mengunci dan membuka " +
        "kontrol player selama proses transisi."
    )]
    public PlayerController playerController;

    [Tooltip(
        "Transform player yang akan dipindahkan ke Target Position " +
        "setelah layar menjadi hitam."
    )]
    public Transform player;

    [Tooltip(
        "Titik tujuan player setelah transisi selesai. " +
        "Posisi dan arah hadap player akan mengikuti Transform ini."
    )]
    public Transform targetPosition;


    // =========================================================
    // UI TRANSITION
    // =========================================================

    [Header("UI TRANSITION")]

    [Tooltip(
        "CanvasGroup yang digunakan untuk membuat efek layar " +
        "Fade In dan Fade Out selama transisi."
    )]
    public CanvasGroup fadeCanvasGroup;

    [Tooltip(
        "UI Text yang digunakan untuk menampilkan pesan selama transisi."
    )]
    public Text transitionText;


    // =========================================================
    // OBJECT CONTROL
    // =========================================================

    [Header("OBJECT CONTROL")]

    [Tooltip(
        "Object lampu yang akan diaktifkan ketika transisi dimulai."
    )]
    public GameObject cameraLight;

    [Tooltip(
        "Object kucing yang akan dinonaktifkan ketika player " +
        "sudah memasuki proses transisi."
    )]
    public GameObject catObject;


    // =========================================================
    // TRIGGER SETTINGS
    // =========================================================

    [Header("Trigger Settings")]

    [Tooltip(
        "Waktu tunggu setelah trigger disentuh sebelum proses " +
        "transisi utama dimulai."
    )]
    public float triggerDelay = 5f;


    // =========================================================
    // FADE & DELAY SETTINGS
    // =========================================================

    [Header("Fade & Delay Settings")]

    [Tooltip(
        "Durasi proses Fade In atau Fade Out."
    )]
    public float fadeDuration = 1f;

    [Tooltip(
        "Berapa lama layar tetap hitam setelah Fade selesai " +
        "dan sebelum player dipindahkan."
    )]
    public float blackScreenDuration = 1.5f;

    [Tooltip(
        "Berapa lama pesan kedua tetap terlihat setelah player " +
        "dipindahkan ke lokasi baru."
    )]
    public float afterTeleportTextDuration = 2f;

    [Tooltip("Jika nonaktif (default), teks transisi langsung tampil penuh tanpa efek typing.")]
    public bool enableTypingEffect = false;

    [Tooltip(
        "Kecepatan munculnya karakter satu per satu pada text."
    )]
    public float typingSpeed = 0.05f;

    [Tooltip(
        "Waktu tunggu sebelum Fade dimulai setelah pesan pre-trigger muncul."
    )]
    public float preFadeDelay = 0.5f;


    // =========================================================
    // TRIGGER AUDIO
    // =========================================================

    [Header("Trigger Audio")]

    [Tooltip(
        "AudioSource yang digunakan untuk memainkan suara ketika " +
        "trigger disentuh."
    )]
    public AudioSource triggerAudio;


    // =========================================================
    // TRIGGER LIGHT
    // =========================================================

    [Header("Trigger Light")]

    [Tooltip(
        "Jika aktif, approaching light akan digunakan ketika trigger " +
        "disentuh."
    )]
    public bool useTriggerLight = true;

    [Tooltip(
        "Lampu yang bergerak mendekati player dan intensitasnya " +
        "bertambah selama proses trigger."
    )]
    public Light triggerLight;

    [Tooltip(
        "Intensitas awal Trigger Light ketika pertama kali aktif."
    )]
    public float triggerLightStartIntensity = 0.05f;

    [Tooltip(
        "Intensitas akhir Trigger Light setelah animasi selesai."
    )]
    public float triggerLightEndIntensity = 12f;

    [Tooltip(
        "Durasi pergerakan dan perubahan intensitas Trigger Light."
    )]
    public float triggerLightDuration = 4f;

    [Tooltip(
        "Kurva yang menentukan pola perubahan kecepatan gerakan " +
        "dan intensitas Trigger Light."
    )]
    public AnimationCurve triggerLightIntensityCurve =
        AnimationCurve.EaseInOut(0, 0, 1, 1);


    // =========================================================
    // TRIGGER LIGHT MOVEMENT
    // =========================================================

    [Header("Trigger Light Movement")]

    [Tooltip(
        "Jika aktif, Trigger Light akan bergerak mendekati player. " +
        "Jika nonaktif, lampu hanya mengubah intensitasnya."
    )]
    public bool moveTriggerLight = true;

    // Jarak aman antara Trigger Light dan posisi player
    // ketika lampu sudah mencapai posisi akhirnya.
    [Tooltip(
        "Jarak berhenti Trigger Light dari player ketika lampu " +
        "sudah mencapai posisi akhirnya."
    )]
    public float triggerLightStopDistance = 1f;


    // =========================================================
    // LOCOMOTIVE LIGHT
    // =========================================================

    [Header("Locomotive Light")]

    [Tooltip(
        "Point Light dari locomotive/kereta yang akan diaktifkan " +
        "bersamaan dengan Trigger Light."
    )]
    public Light locomotivePointLight;


    // =========================================================
    // MESSAGES
    // =========================================================

    [Header("Messages")]

    [Tooltip(
        "Pesan yang muncul sesaat setelah player menyentuh trigger, " +
        "sebelum proses transisi dimulai."
    )]
    [TextArea]
    public string preTriggerMessage =
        "Aku mendekati sesuatu...";

    [Tooltip(
        "Pesan pertama yang muncul ketika layar sudah sepenuhnya hitam."
    )]
    [TextArea]
    public string firstMessage =
        "Beberapa jam kemudian...";

    [Tooltip(
        "Pesan kedua yang muncul setelah player sudah dipindahkan " +
        "ke Target Position."
    )]
    [TextArea]
    public string secondMessage =
        "Aku terkejut! Dimana aku sekarang...?";


    // =========================================================
    // PRIVATE VARIABLES
    // =========================================================

    // Menandakan apakah trigger sudah pernah diaktifkan.
    // Digunakan agar trigger hanya berjalan satu kali.
    private bool hasTriggered = false;
    private Font defaultTransitionFont;


    // =========================================================
    // START
    // =========================================================

    void Start()
    {
        // -----------------------------------------------------
        // SEMBUNYIKAN TEXT
        // -----------------------------------------------------

        if (transitionText != null)
        {
            defaultTransitionFont = transitionText.font;
            transitionText.gameObject.SetActive(false);
        }


        // -----------------------------------------------------
        // CAMERA LIGHT
        // -----------------------------------------------------

        // Camera Light dimatikan terlebih dahulu.
        cameraLight.SetActive(false);


        // -----------------------------------------------------
        // FADE CANVAS
        // -----------------------------------------------------

        if (fadeCanvasGroup != null)
        {
            // Canvas Fade tidak ditampilkan saat awal scene.
            fadeCanvasGroup.gameObject.SetActive(false);
        }

        HideCanvasHierarchyIfFinished();


        // =====================================================
        // TRIGGER AUDIO
        // =====================================================

        // Pastikan audio tidak otomatis dimainkan ketika scene dimulai.
        if (triggerAudio != null)
        {
            triggerAudio.playOnAwake = false;
            triggerAudio.Stop();
            triggerAudio.enabled = false;
        }


        // =====================================================
        // TRIGGER LIGHT
        // =====================================================

        if (triggerLight != null)
        {
            // Atur intensitas awal sebelum trigger aktif.
            triggerLight.intensity =
                triggerLightStartIntensity;

            // Pastikan lampu mati saat awal scene.
            triggerLight.enabled = false;
        }


        // =====================================================
        // LOCOMOTIVE POINT LIGHT
        // =====================================================

        // Pastikan lampu locomotive mati saat awal scene.
        if (locomotivePointLight != null)
        {
            locomotivePointLight.enabled = false;
        }
    }


    // =========================================================
    // TRIGGER ENTER
    // =========================================================

    private void OnTriggerEnter(Collider other)
    {
        // Jalankan trigger hanya jika:
        // 1. Trigger belum pernah digunakan
        // 2. Object yang menyentuh memiliki Tag "Player"
        if (!hasTriggered && other.CompareTag("Player"))
        {
            // Tandai bahwa trigger sudah digunakan.
            hasTriggered = true;

            EnsureCanvasHierarchyActive();


            // =================================================
            // AUDIO LANGSUNG SAAT TRIGGER
            // =================================================

            if (triggerAudio != null)
            {
                // Aktifkan AudioSource.
                triggerAudio.enabled = true;

                // Mainkan suara trigger.
                triggerAudio.Play();
            }


            // =================================================
            // APPROACHING LIGHT
            // =================================================

            if (useTriggerLight && triggerLight != null)
            {
                // Aktifkan approaching light.
                triggerLight.enabled = true;

                // Set intensitas awal.
                triggerLight.intensity =
                    triggerLightStartIntensity;


                // =============================================
                // LOCOMOTIVE POINT LIGHT
                // =============================================

                // Aktif bersamaan dengan approaching light.
                if (locomotivePointLight != null)
                {
                    locomotivePointLight.enabled = true;
                }


                // Jalankan animasi pergerakan dan intensitas lampu.
                StartCoroutine(
                    AnimateTriggerLight()
                );
            }


            // Mulai proses transisi setelah delay.
            StartCoroutine(
                StartTransitionWithDelay()
            );
        }
    }


    // =========================================================
    // TRANSITION
    // =========================================================

    IEnumerator Transition()
    {
        // Tampilkan informasi apakah Camera Light ditemukan.
        Debug.Log(
            "Camera Light ditemukan: " +
            (cameraLight != null)
        );


        // =====================================================
        // CAMERA LIGHT
        // =====================================================

        // Aktifkan Camera Light ketika transisi dimulai.
        if (cameraLight != null)
        {
            cameraLight.SetActive(true);
        }


        // =====================================================
        // DISABLE PLAYER
        // =====================================================

        // Kunci kontrol player agar tidak dapat bergerak.
        playerController.locked = true;

        // Pastikan status running player dihentikan.
        playerController.m_running = false;

        // Sembunyikan tombol/indikator run.
        playerController.m_runArrownImage.SetActive(false);


        // =====================================================
        // FADE CANVAS
        // =====================================================

        EnsureCanvasHierarchyActive();

        // Aktifkan GameObject Canvas Fade.
        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.gameObject.SetActive(true);
        }


        // =====================================================
        // FADE KE HITAM
        // =====================================================

        yield return StartCoroutine(
            Fade(0, 1)
        );


        // =====================================================
        // CAT
        // =====================================================

        if (catObject != null)
        {
            // Sembunyikan object kucing ketika transisi berlangsung.
            catObject.SetActive(false);
        }


        // =====================================================
        // FIRST MESSAGE
        // =====================================================

        // Text ditampilkan ketika layar sudah FULL HITAM.
        transitionText.gameObject.SetActive(true);

        // Tampilkan firstMessage dengan efek typing.
        yield return StartCoroutine(
            TypeText(firstMessage)
        );


        // Tunggu selama blackScreenDuration.
        yield return new WaitForSeconds(
            blackScreenDuration
        );


        // =====================================================
        // TELEPORT PLAYER
        // =====================================================

        // Posisi player mengikuti Target Position.
        player.position =
            targetPosition.position;

        // Arah hadap player mengikuti Rotation Target Position.
        player.rotation =
            targetPosition.rotation;


        // Sembunyikan text pertama.
        transitionText.gameObject.SetActive(false);


        // =====================================================
        // MATIKAN TRIGGER LIGHT
        // =====================================================

        if (triggerLight != null)
        {
            // Matikan Trigger Light.
            triggerLight.enabled = false;

            // Kembalikan intensitas ke nilai awal.
            triggerLight.intensity =
                triggerLightStartIntensity;
        }


        // =====================================================
        // MATIKAN LOCOMOTIVE POINT LIGHT
        // =====================================================

        if (locomotivePointLight != null)
        {
            // Matikan lampu locomotive.
            locomotivePointLight.enabled = false;
        }


        // =====================================================
        // FADE BALIK
        // =====================================================

        // Layar kembali dari hitam menjadi transparan.
        yield return StartCoroutine(
            Fade(1, 0)
        );


        // =====================================================
        // SECOND MESSAGE
        // =====================================================

        // Tampilkan text kedua setelah layar kembali terang.
        transitionText.gameObject.SetActive(true);

        // Tampilkan secondMessage dengan efek typing.
        yield return StartCoroutine(
            TypeText(secondMessage)
        );


        // Tunggu selama afterTeleportTextDuration.
        yield return new WaitForSeconds(
            afterTeleportTextDuration
        );


        // Sembunyikan text kedua.
        transitionText.gameObject.SetActive(false);


        // =====================================================
        // ENABLE PLAYER
        // =====================================================

        // Buka kembali kontrol player.
        playerController.locked = false;


        // =====================================================
        // DISABLE CANVAS SETELAH TRANSISI
        // =====================================================

        if (fadeCanvasGroup != null)
        {
            // Matikan GameObject Canvas setelah transisi selesai.
            fadeCanvasGroup.gameObject.SetActive(false);
        }

        HideCanvasHierarchyIfFinished();
    }


    // =========================================================
    // APPROACHING LIGHT MOVEMENT + INTENSITY
    // =========================================================

    IEnumerator AnimateTriggerLight()
    {
        // Waktu animasi dimulai dari 0.
        float time = 0f;


        // =====================================================
        // POSISI AWAL
        // =====================================================

        // Simpan posisi awal Trigger Light.
        Vector3 startPosition =
            triggerLight.transform.position;


        // =====================================================
        // ARAH MENUJU PLAYER
        // =====================================================

        // Hitung arah dari Trigger Light menuju player.
        Vector3 direction =
            (player.position -
             startPosition).normalized;


        // =====================================================
        // POSISI AKHIR
        // =====================================================

        // Tentukan posisi berhenti Trigger Light.
        // Lampu berhenti sejauh triggerLightStopDistance
        // dari posisi player.
        Vector3 targetPosition =
            player.position -
            direction *
            triggerLightStopDistance;


        // =====================================================
        // ANIMASI
        // =====================================================

        while (time < triggerLightDuration)
        {
            // Hitung progress 0 sampai 1.
            float progress =
                time /
                triggerLightDuration;


            // Ambil nilai progress berdasarkan Animation Curve.
            float curveValue =
                triggerLightIntensityCurve.Evaluate(
                    progress
                );


            // =================================================
            // GERAKKAN APPROACHING LIGHT
            // =================================================

            if (moveTriggerLight)
            {
                // Gerakkan lampu dari posisi awal
                // menuju posisi akhir.
                triggerLight.transform.position =
                    Vector3.Lerp(
                        startPosition,
                        targetPosition,
                        curveValue
                    );
            }


            // =================================================
            // NAIKKAN INTENSITAS
            // =================================================

            // Tingkatkan intensitas lampu berdasarkan curve.
            triggerLight.intensity =
                Mathf.Lerp(
                    triggerLightStartIntensity,
                    triggerLightEndIntensity,
                    curveValue
                );


            // Tambahkan waktu berdasarkan frame.
            time += Time.deltaTime;

            // Tunggu frame berikutnya.
            yield return null;
        }


        // =====================================================
        // POSISI AKHIR
        // =====================================================

        if (moveTriggerLight)
        {
            // Pastikan posisi akhir tepat pada target.
            triggerLight.transform.position =
                targetPosition;
        }


        // =====================================================
        // INTENSITY AKHIR
        // =====================================================

        // Pastikan intensitas akhir tepat sesuai setting.
        triggerLight.intensity =
            triggerLightEndIntensity;
    }


    // =========================================================
    // FADE
    // =========================================================

    IEnumerator Fade(float start, float end)
    {
        // Waktu animasi Fade dimulai dari 0.
        float time = 0;


        // Saat Fade mulai, aktifkan raycast
        // agar UI dapat menerima/memblokir input.
        fadeCanvasGroup.blocksRaycasts = true;


        // =====================================================
        // FADE ANIMATION
        // =====================================================

        while (time < fadeDuration)
        {
            // Hitung alpha berdasarkan progress Fade.
            float alpha =
                Mathf.Lerp(
                    start,
                    end,
                    time / fadeDuration
                );


            // Terapkan alpha ke CanvasGroup.
            fadeCanvasGroup.alpha =
                alpha;


            // Tambahkan waktu berdasarkan frame.
            time += Time.deltaTime;

            // Tunggu frame berikutnya.
            yield return null;
        }


        // Pastikan alpha berada tepat di nilai akhir.
        fadeCanvasGroup.alpha =
            end;


        // =====================================================
        // RAYCAST
        // =====================================================

        // Kalau Fade sudah transparan,
        // matikan raycast agar UI tidak memblokir input.
        if (end == 0)
        {
            fadeCanvasGroup.blocksRaycasts =
                false;
        }
    }


    // =========================================================
    // TYPE TEXT
    // =========================================================

    IEnumerator TypeText(string message)
    {
        // Kosongkan text sebelum mulai mengetik.
        if (transitionText != null)
        {
            LocalizationManager.EnsureFontForLanguage(transitionText, defaultTransitionFont);
            transitionText.text = "";
        }


        string localizedMessage = LocalizationManager.Get(message);
        if (!enableTypingEffect || typingSpeed <= 0f)
        {
            if (transitionText != null) transitionText.text = localizedMessage;
            yield break;
        }

        foreach (char c in localizedMessage)
        {
            if (transitionText != null) transitionText.text += c;
            yield return new WaitForSeconds(typingSpeed);
        }
    }


    // =========================================================
    // START TRANSITION WITH DELAY
    // =========================================================

    IEnumerator StartTransitionWithDelay()
    {
        EnsureCanvasHierarchyActive();

        // =====================================================
        // PRE TRIGGER TEXT
        // =====================================================

        // Hanya tampilkan pre-trigger message
        // jika message tidak kosong.
        if (!string.IsNullOrEmpty(
            preTriggerMessage))
        {
            // Masukkan text pre-trigger.
            if (transitionText != null)
            {
                LocalizationManager.EnsureFontForLanguage(transitionText, defaultTransitionFont);
                transitionText.text =
                    LocalizationManager.Get(preTriggerMessage);

                // Tampilkan text.
                transitionText.gameObject.SetActive(
                    true
                );
            }


            // Tunggu sesuai preFadeDelay.
            yield return new WaitForSeconds(
                preFadeDelay
            );


            // Sembunyikan text.
            transitionText.gameObject.SetActive(
                false
            );
        }


        // =====================================================
        // TRIGGER DELAY
        // =====================================================

        // Tunggu sebelum transition utama dimulai.
        yield return new WaitForSeconds(
            triggerDelay
        );


        // =====================================================
        // START TRANSITION
        // =====================================================

        // Jalankan transition utama.
        yield return StartCoroutine(
            Transition()
        );
    }


    // =========================================================
    // CANVAS HIERARCHY MANAGEMENT
    // =========================================================

    private void EnsureCanvasHierarchyActive()
    {
        ActivateHierarchy(fadeCanvasGroup != null ? fadeCanvasGroup.transform : null);
        ActivateHierarchy(transitionText != null ? transitionText.transform : null);
    }

    private void ActivateHierarchy(Transform t)
    {
        while (t != null)
        {
            if (!t.gameObject.activeSelf)
            {
                t.gameObject.SetActive(true);
            }
            t = t.parent;
        }
    }

    private void HideCanvasHierarchyIfFinished()
    {
        Transform rootCanvasGlobal = null;
        if (fadeCanvasGroup != null && fadeCanvasGroup.transform.root != null && fadeCanvasGroup.transform.root.name.Contains("CANVAS GLOBAL"))
            rootCanvasGlobal = fadeCanvasGroup.transform.root;
        else if (transitionText != null && transitionText.transform.root != null && transitionText.transform.root.name.Contains("CANVAS GLOBAL"))
            rootCanvasGlobal = transitionText.transform.root;

        if (rootCanvasGlobal != null)
        {
            rootCanvasGlobal.gameObject.SetActive(false);
        }
    }
}