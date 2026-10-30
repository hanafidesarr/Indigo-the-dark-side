using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class EventStartStopTrigger : MonoBehaviour
{
    // =========================================================
    // EVENT TRIGGERS
    // =========================================================

    [Header("EVENT TRIGGERS")]

    [Tooltip(
        "Trigger pertama. Ketika Player menyentuh trigger ini, " +
        "event akan dimulai."
    )]
    public Collider startTrigger;

    [Tooltip(
        "Trigger kedua. Ketika Player menyentuh trigger ini, " +
        "event akan dihentikan."
    )]
    public Collider stopTrigger;


    // =========================================================
    // PLAYER
    // =========================================================

    [Header("PLAYER")]

    [Tooltip(
        "Assign Transform Player yang akan mengaktifkan Start dan Stop Trigger."
    )]
    public Transform player;


    // =========================================================
    // EVENT SETTINGS
    // =========================================================

    [Header("EVENT SETTINGS")]

    [Tooltip(
        "Jika aktif, event hanya dapat dimulai satu kali."
    )]
    public bool triggerOnce = true;

    [Tooltip(
        "Durasi event setelah Start Trigger disentuh.\n" +
        "0 = event berlangsung sampai Stop Trigger disentuh."
    )]
    public float eventDuration = 0f;


    // =========================================================
    // AUDIO
    // =========================================================

    [Header("AUDIO")]

    [Tooltip(
        "AudioSource yang digunakan untuk event."
    )]
    public AudioSource eventAudioSource;

    [Tooltip(
        "Audio yang dimainkan ketika event dimulai."
    )]
    public AudioClip eventAudioClip;

    [Tooltip(
        "Volume audio event."
    )]
    [Range(0f, 1f)]
    public float audioVolume = 1f;

    [Tooltip(
        "Jika aktif, audio akan terus mengulang sampai event dihentikan."
    )]
    public bool loopAudio = true;

    [Tooltip(
        "Jika aktif, audio akan dihentikan ketika Stop Trigger disentuh."
    )]
    public bool stopAudioOnStop = true;


    // =========================================================
    // TEXT
    // =========================================================

    [Header("TEXT")]

    [Tooltip(
        "UI Text yang digunakan untuk menampilkan text event."
    )]
    public Text eventText;

    [Tooltip(
        "Text yang muncul ketika Start Trigger disentuh."
    )]
    [TextArea(2, 5)]
    public string startMessage = "";

    [Tooltip(
        "Text yang muncul ketika Stop Trigger disentuh.\n" +
        "Kosongkan jika tidak ingin menampilkan text."
    )]
    [TextArea(2, 5)]
    public string stopMessage = "";

    [Tooltip(
        "Jika aktif, Start Message menggunakan typing effect."
    )]
    public bool useTyping = true;

    [Tooltip(
        "Kecepatan typing text."
    )]
    public float typingSpeed = 0.05f;

    [Tooltip(
        "Berapa lama Start Message tetap terlihat.\n" +
        "0 = tetap terlihat sampai Stop Trigger."
    )]
    public float textDuration = 0f;


    // =========================================================
    // FADE
    // =========================================================

    [Header("FADE")]

    [Tooltip(
        "CanvasGroup yang digunakan untuk Fade."
    )]
    public CanvasGroup fadeCanvasGroup;

    [Tooltip(
        "Jika aktif, Fade In dijalankan ketika event dimulai."
    )]
    public bool useFade = false;

    [Tooltip(
        "Durasi Fade In ketika event dimulai."
    )]
    public float fadeInDuration = 1f;

    [Tooltip(
        "Jika aktif, Fade Out dijalankan ketika event dihentikan."
    )]
    public bool fadeOutOnStop = true;

    [Tooltip(
        "Durasi Fade Out ketika event dihentikan."
    )]
    public float fadeOutDuration = 1f;


    // =========================================================
    // OBJECT CONTROL
    // =========================================================

    [Header("OBJECT CONTROL")]

    [Tooltip(
        "Semua object di list ini akan ACTIVE ketika Start Trigger " +
        "tersentuh dan INACTIVE ketika Stop Trigger tersentuh."
    )]
    public List<GameObject> objects =
        new List<GameObject>();


    // =========================================================
    // PRIVATE VARIABLES
    // =========================================================

    private bool eventRunning = false;
    private bool hasStarted = false;

    private Coroutine eventDurationCoroutine;
    private Coroutine textCoroutine;


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        // -----------------------------------------------------
        // TEXT
        // -----------------------------------------------------

        if (eventText != null)
        {
            eventText.text = "";
            eventText.gameObject.SetActive(false);
        }


        // -----------------------------------------------------
        // FADE
        // -----------------------------------------------------

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
        }


        // -----------------------------------------------------
        // AUDIO
        // -----------------------------------------------------

        if (eventAudioSource != null)
        {
            eventAudioSource.playOnAwake = false;
            eventAudioSource.Stop();
        }


        // -----------------------------------------------------
        // OBJECTS
        // -----------------------------------------------------

        // Pastikan object yang dikontrol berada dalam kondisi OFF
        // ketika game dimulai.
        SetObjectsActive(false);
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (player == null)
            return;


        // =====================================================
        // START TRIGGER CHECK
        // =====================================================

        if (!eventRunning)
        {
            if (IsPlayerInsideTrigger(startTrigger))
            {
                StartEvent();
            }
        }


        // =====================================================
        // STOP TRIGGER CHECK
        // =====================================================

        if (eventRunning)
        {
            if (IsPlayerInsideTrigger(stopTrigger))
            {
                StopEvent();
            }
        }
    }


    // =========================================================
    // CHECK PLAYER INSIDE TRIGGER
    // =========================================================

    private bool IsPlayerInsideTrigger(
        Collider trigger
    )
    {
        if (trigger == null ||
            player == null)
        {
            return false;
        }


        // -----------------------------------------------------
        // Pastikan collider memang Trigger
        // -----------------------------------------------------

        if (!trigger.isTrigger)
            return false;


        // -----------------------------------------------------
        // Check posisi Player terhadap Bounds Trigger
        // -----------------------------------------------------

        Bounds bounds =
            trigger.bounds;


        return bounds.Contains(
            player.position
        );
    }


    // =========================================================
    // START EVENT
    // =========================================================

    public void StartEvent()
    {
        // Jangan mulai dua kali.
        if (eventRunning)
            return;


        // Trigger Once.
        if (triggerOnce && hasStarted)
            return;


        hasStarted = true;
        eventRunning = true;


        // =====================================================
        // OBJECT ACTIVE
        // =====================================================

        SetObjectsActive(true);


        // =====================================================
        // AUDIO
        // =====================================================

        if (eventAudioSource != null &&
            eventAudioClip != null)
        {
            eventAudioSource.Stop();

            eventAudioSource.clip =
                eventAudioClip;

            eventAudioSource.volume =
                audioVolume;

            eventAudioSource.loop =
                loopAudio;

            eventAudioSource.Play();
        }


        // =====================================================
        // FADE
        // =====================================================

        if (useFade &&
            fadeCanvasGroup != null)
        {
            StartCoroutine(
                Fade(
                    0f,
                    1f,
                    fadeInDuration
                )
            );
        }


        // =====================================================
        // TEXT
        // =====================================================

        if (eventText != null &&
            !string.IsNullOrEmpty(startMessage))
        {
            if (textCoroutine != null)
            {
                StopCoroutine(
                    textCoroutine
                );
            }

            textCoroutine =
                StartCoroutine(
                    ShowStartText()
                );
        }


        // =====================================================
        // EVENT DURATION
        // =====================================================

        if (eventDuration > 0f)
        {
            if (eventDurationCoroutine != null)
            {
                StopCoroutine(
                    eventDurationCoroutine
                );
            }

            eventDurationCoroutine =
                StartCoroutine(
                    AutoStopEvent()
                );
        }
    }


    // =========================================================
    // STOP EVENT
    // =========================================================

    public void StopEvent()
    {
        if (!eventRunning)
            return;


        eventRunning = false;


        // =====================================================
        // CANCEL AUTO STOP
        // =====================================================

        if (eventDurationCoroutine != null)
        {
            StopCoroutine(
                eventDurationCoroutine
            );

            eventDurationCoroutine = null;
        }


        // =====================================================
        // OBJECT INACTIVE
        // =====================================================

        SetObjectsActive(false);


        // =====================================================
        // AUDIO STOP
        // =====================================================

        if (stopAudioOnStop &&
            eventAudioSource != null)
        {
            eventAudioSource.Stop();
        }


        // =====================================================
        // TEXT STOP
        // =====================================================

        if (textCoroutine != null)
        {
            StopCoroutine(
                textCoroutine
            );

            textCoroutine = null;
        }


        if (eventText != null)
        {
            eventText.text = "";


            // -------------------------------------------------
            // OPTIONAL STOP MESSAGE
            // -------------------------------------------------

            if (!string.IsNullOrEmpty(stopMessage))
            {
                eventText.gameObject.SetActive(true);

                eventText.text =
                    LocalizationManager.Get(stopMessage);
            }
            else
            {
                eventText.gameObject.SetActive(false);
            }
        }


        // =====================================================
        // FADE OUT
        // =====================================================

        if (fadeOutOnStop &&
            fadeCanvasGroup != null)
        {
            StartCoroutine(
                Fade(
                    fadeCanvasGroup.alpha,
                    0f,
                    fadeOutDuration
                )
            );
        }
    }


    // =========================================================
    // AUTO STOP
    // =========================================================

    private IEnumerator AutoStopEvent()
    {
        yield return new WaitForSeconds(
            eventDuration
        );


        StopEvent();


        eventDurationCoroutine = null;
    }


    // =========================================================
    // OBJECT CONTROL
    // =========================================================

    private void SetObjectsActive(
        bool active
    )
    {
        if (objects == null)
            return;


        foreach (GameObject obj in objects)
        {
            if (obj != null)
            {
                obj.SetActive(active);
            }
        }
    }


    // =========================================================
    // SHOW START TEXT
    // =========================================================

    private IEnumerator ShowStartText()
    {
        eventText.gameObject.SetActive(true);


        // -----------------------------------------------------
        // TYPING
        // -----------------------------------------------------

        if (useTyping)
        {
            eventText.text = "";

            string localizedStartMessage = LocalizationManager.Get(startMessage);
            foreach (char c in localizedStartMessage)
            {
                eventText.text += c;

                yield return new WaitForSeconds(
                    typingSpeed
                );
            }
        }
        else
        {
            eventText.text =
                LocalizationManager.Get(startMessage);
        }


        // -----------------------------------------------------
        // TEXT DURATION
        // -----------------------------------------------------

        if (textDuration > 0f)
        {
            yield return new WaitForSeconds(
                textDuration
            );


            // Jangan menyembunyikan text jika event
            // sudah dihentikan oleh Stop Trigger.
            if (eventRunning)
            {
                eventText.text = "";

                eventText.gameObject.SetActive(false);
            }
        }


        textCoroutine = null;
    }


    // =========================================================
    // FADE
    // =========================================================

    private IEnumerator Fade(
        float start,
        float end,
        float duration
    )
    {
        if (fadeCanvasGroup == null)
            yield break;


        fadeCanvasGroup.blocksRaycasts = true;


        if (duration <= 0f)
        {
            fadeCanvasGroup.alpha = end;


            if (end <= 0f)
            {
                fadeCanvasGroup.blocksRaycasts =
                    false;
            }


            yield break;
        }


        float time = 0f;


        while (time < duration)
        {
            float progress =
                time / duration;


            progress =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    progress
                );


            fadeCanvasGroup.alpha =
                Mathf.Lerp(
                    start,
                    end,
                    progress
                );


            time += Time.deltaTime;

            yield return null;
        }


        fadeCanvasGroup.alpha = end;


        if (end <= 0f)
        {
            fadeCanvasGroup.blocksRaycasts =
                false;
        }
    }


    // =========================================================
    // PUBLIC STATUS
    // =========================================================

    public bool IsEventRunning()
    {
        return eventRunning;
    }
}