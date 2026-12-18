using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public class GlobalCutsceneController : MonoBehaviour
{
    // =========================================================
    // PLAYER
    // =========================================================

    [Header("PLAYER")]

    [Tooltip("Player yang akan dikunci selama cutscene.")]
    public PlayerController playerController;


    // =========================================================
    // MOBILE CONTROLLER
    // =========================================================

    [Header("MOBILE CONTROLLER")]

    [Tooltip("Mobile Controller yang disembunyikan selama cutscene.")]
    public GameObject mobileController;


    // =========================================================
    // CAMERA
    // =========================================================

    [Header("CAMERA")]

    [Tooltip("Camera utama yang digunakan player.")]
    public Camera playerCamera;


    // =========================================================
    // CAMERA RESTORE
    // =========================================================

    [Header("CAMERA RESTORE")]

    [Tooltip(
        "Jika aktif, camera akan kembali ke POV sebelum cutscene " +
        "setelah semua Step selesai."
    )]
    public bool restoreCameraAfterCutscene = true;

    [Tooltip("Durasi camera kembali ke POV awal.")]
    public float restoreCameraDuration = 1f;


    // =========================================================
    // CUTSCENE UI
    // =========================================================

    [Header("CUTSCENE UI")]

    [Tooltip("CanvasGroup untuk Fade utama cutscene.")]
    public CanvasGroup fadeCanvasGroup;

    [Tooltip(
        "UI Text utama untuk menampilkan text dari Cutscene Steps."
    )]
    public Text cutsceneText;


    // =========================================================
    // GENERAL SETTINGS
    // =========================================================

    [Header("GENERAL SETTINGS")]

    [Tooltip("Jika aktif, player tidak dapat bergerak selama cutscene.")]
    public bool lockPlayer = true;

    [Tooltip("Jika aktif bersama lockPlayer, player tidak bisa jalan tetapi tetap bebas menoleh kanan-kiri (mode duduk ala Fears to Fathom).")]
    public bool allowLookAround = false;

    [Tooltip("Jika aktif, kamera diturunkan halus seperti posisi duduk di awal cutscene dan terangkat berdiri saat selesai.")]
    public bool useSeatedCameraHeight = false;

    [Tooltip("Tinggi lokal Y kamera saat duduk (dibanding posisi berdiri normal).")]
    public float seatedCameraYOffset = 0.25f;

    [Tooltip("Durasi transisi kamera duduk <-> berdiri (detik).")]
    public float seatedTransitionDuration = 0.8f;

    [Header("DIALOGUE CHOICES UI (OPSIONAL — AUTO-CREATE JIKA KOSONG)")]
    public GameObject choicePanelContainer;
    public Button choiceAButton;
    public Button choiceBButton;
    public Text choiceAButtonText;
    public Text choiceBButtonText;
    public AudioClip choiceSelectAudio;

    [Header("SKIP DIALOG BUTTON (OPSIONAL — AUTO-CREATE DI ATAS TEXT)")]
    [Tooltip("Tampilkan tombol Skip di atas teks dialog agar pemain bisa langsung melewati percakapan.")]
    public bool showSkipButton = true;
    public Button skipDialogButton;


    // =========================================================
    // FADE
    // =========================================================

    [Header("FADE")]

    [Tooltip("Aktifkan Fade utama cutscene.")]
    public bool useFade = false;

    [Tooltip("Durasi Fade utama.")]
    public float fadeDuration = 0.5f;


    // =========================================================
    // TEXT
    // =========================================================

    [Header("TEXT")]

    [Tooltip("Aktifkan efek mengetik (typewriter) pada teks dialog.")]
    public bool enableTypingEffect = true;

    [Tooltip(
        "Typing speed default jika Step tidak memiliki speed sendiri."
    )]
    public float defaultTypingSpeed = 0.055f;

    [Tooltip("Warna teks lawan bicara / NPC / Petugas (default: Kuning Jeruk / Oranye, sama dengan sistem NPC).")]
    public Color npcTextColor = new Color(1f, 0.58f, 0.0f, 1f);

    [Tooltip("Warna teks monolog / ucapan Player (default: Putih).")]
    public Color playerTextColor = Color.white;

    [Tooltip("Jika aktif, pemain cukup tap layar (atau klik/Space/Enter) untuk menyelesaikan ketikan & lanjut ke kalimat dialog berikutnya seperti game mobile umumnya.")]
    public bool tapToAdvanceDialogue = true;


    // =========================================================
    // AUDIO
    // =========================================================

    [Header("AUDIO")]

    [Tooltip(
        "AudioSource utama yang dimainkan selama cutscene."
    )]
    public AudioSource audioSource;

    [Tooltip(
        "Jika aktif, AudioSource akan otomatis STOP saat game/cutscene belum berjalan."
    )]
    public bool stopAudioOnStart = true;

    [Tooltip(
        "Jika aktif, AudioSource akan PLAY ketika cutscene dimulai."
    )]
    public bool playAudioOnCutsceneStart = true;

    [Tooltip(
        "Jika aktif, audio akan perlahan mengecil ketika cutscene selesai."
    )]
    public bool fadeOutAudioOnCutsceneEnd = true;

    [Tooltip(
        "Durasi audio menghilang secara perlahan ketika cutscene selesai."
    )]
    public float audioFadeOutDuration = 2f;

    [Tooltip(
        "Jika aktif, AudioSource akan STOP setelah fade out selesai."
    )]
    public bool stopAudioAfterFadeOut = true;

    [Header("DIALOGUE TYPING AUDIO")]
    [Tooltip("Aktifkan suara ketikan halus di setiap percakapan (Hutan, Desa, Opening HT, HT Pak Bayu).")]
    public bool enableDialogueTypingSound = true;
    [Tooltip("Opsional: Daftar klip suara ketik dialog (jika kosong, otomatis memakai CharPrint dari GameControll).")]
    public AudioClip[] typingSounds;
    [Range(0f, 1f)]
    public float typingSoundVolume = 0.28f;
    [Tooltip("Jeda minimal antar bunyi ketikan (detik) agar terdengar nyaman dan tidak bising.")]
    public float typingSoundInterval = 0.065f;

    private AudioSource dialogueSfxSource;
    private static AudioClip fallbackTypingTickClip;

    // =========================================================
    // SPAWN AFTER CUTSCENE
    // =========================================================

    [Header("SPAWN AFTER CUTSCENE")]

    [Tooltip(
        "Jika aktif, player akan dipindahkan ke Spawn Target " +
        "setelah cutscene selesai."
    )]
    public bool spawnPlayerAfterCutscene = false;

    [Tooltip(
        "Target posisi dan arah player setelah cutscene."
    )]
    public Transform spawnTargetAfterCutscene;

    [Tooltip(
        "Jika aktif, camera akan di-reset mengikuti arah Spawn Target."
    )]
    public bool resetCameraAfterSpawn = true;

    [Tooltip(
        "Durasi camera bergerak ke arah Spawn Target."
    )]
    public float cameraResetAfterSpawnDuration = 0.5f;


    // =========================================================
    // SPAWN TRANSITION
    // =========================================================

    [Header("SPAWN TRANSITION")]

    [Tooltip(
        "Aktifkan panel Fade khusus sebelum player di-spawn."
    )]
    public bool useSpawnFadePanel = false;

    [Tooltip(
        "CanvasGroup dari SpawnFadePanel. " +
        "Harus menggunakan CanvasGroup terpisah dari Cutscene Fade."
    )]
    public CanvasGroup spawnFadeCanvasGroup;

    [Tooltip(
        "UI Text yang digunakan untuk menampilkan pesan Spawn Transition."
    )]
    public Text spawnFadeText;

    [Tooltip(
        "Isi text yang ditampilkan selama Spawn Transition."
    )]
    [TextArea(2, 5)]
    public string spawnFadeMessage = "";

    [Tooltip(
        "Audio yang dimainkan ketika Spawn Transition dimulai."
    )]
    public AudioClip spawnFadeAudioClip;

    [Tooltip("Volume audio Spawn Transition.")]
    [Range(0f, 1f)]
    public float spawnFadeAudioVolume = 1f;

    [Tooltip(
        "Durasi panel berubah dari transparan menjadi hitam."
    )]
    public float spawnFadeInDuration = 1f;

    [Tooltip(
        "Berapa lama panel tetap hitam sebelum player di-spawn."
    )]
    public float spawnFadeDisplayDuration = 2f;

    [Tooltip(
        "Durasi panel berubah dari hitam menjadi transparan."
    )]
    public float spawnFadeOutDuration = 1f;

    [Tooltip(
        "Jika aktif, Spawn Fade Message akan muncul menggunakan typing effect."
    )]
    public bool spawnFadeUseTyping = true;

    [Tooltip("Kecepatan typing Spawn Fade Message.")]
    public float spawnFadeTypingSpeed = 0.05f;


    // =========================================================
    // CUTSCENE STEPS
    // =========================================================

    [Header("CUTSCENE STEPS")]

    [Tooltip(
        "Urutan Step cutscene. Setiap Step dapat memiliki " +
        "camera, audio, text, blink, object dan timing."
    )]
    public List<CutsceneStep> steps =
        new List<CutsceneStep>();


    // =========================================================
    // PRIVATE
    // =========================================================

    private bool isPlaying = false;

    private Quaternion originalCameraRotation;
    private Vector3 originalCameraLocalPosition;
    private Font defaultCutsceneFont;
    private int selectedChoiceIndex = -1;
    private bool skipRequested = false;
    private RectTransform skipButtonRect;
    private GameObject dialoguePanelObj;
    private RectTransform dialoguePanelRect;
    private bool choicesCurrentlyVisible = false;
    private float currentChoicesTotalH = 0f;
    private Text tapContinueText;
    private Vector2 originalCutsceneTextPos;
    private bool hasSavedCutsceneTextPos = false;

    public void RequestSkipDialogue()
    {
        skipRequested = true;
    }


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        if (audioSource != null)
        {
            if (stopAudioOnStart)
            {
                audioSource.Stop();
            }
        }
        // -----------------------------------------------------
        // CUTSCENE TEXT
        // -----------------------------------------------------

        SetTapPromptVisible(false);
        SetCutsceneTextRaisedForChoices(false);

        if (cutsceneText != null)
        {
            defaultCutsceneFont = cutsceneText.font;
            cutsceneText.text = "";
            cutsceneText.gameObject.SetActive(false);
            SyncDialoguePanelAndSkipButton(false);
        }


        // -----------------------------------------------------
        // MAIN CUTSCENE FADE
        // -----------------------------------------------------

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
        }


        // -----------------------------------------------------
        // SPAWN FADE PANEL
        // -----------------------------------------------------

        if (spawnFadeCanvasGroup != null)
        {
            spawnFadeCanvasGroup.alpha = 0f;
            spawnFadeCanvasGroup.blocksRaycasts = false;
        }


        // -----------------------------------------------------
        // SPAWN FADE TEXT
        // -----------------------------------------------------

        if (spawnFadeText != null)
        {
            spawnFadeText.text = "";
            spawnFadeText.gameObject.SetActive(false);
        }


        // -----------------------------------------------------
        // MOBILE CONTROLLER
        // -----------------------------------------------------

        if (mobileController != null)
        {
            if (GameControll.Instance != null && !GameControll.IsGameStarted)
            {
                mobileController.SetActive(false);
            }
            else if (isPlaying)
            {
                mobileController.SetActive(false);
            }
            else
            {
                mobileController.SetActive(true);
            }
        }

        HideCanvasHierarchyIfFinished();
    }


    // =========================================================
    // PLAY CUTSCENE
    // =========================================================

    public void PlayCutscene()
    {
        if (isPlaying)
            return;

        EnsureCanvasHierarchyActive();

        StartCoroutine(
            PlayCutsceneRoutine()
        );
    }


    // =========================================================
    // MAIN CUTSCENE
    // =========================================================

    private IEnumerator PlayCutsceneRoutine()
    {
        isPlaying = true;
        skipRequested = false;

        if (audioSource != null &&
            playAudioOnCutsceneStart)
        {
            audioSource.volume = 1f;
            audioSource.Play();
        }
        // =====================================================
        // SAVE ORIGINAL CAMERA
        // =====================================================

        if (playerCamera != null)
        {
            originalCameraRotation =
                playerCamera.transform.rotation;
            originalCameraLocalPosition =
                playerCamera.transform.localPosition;
        }


        // =====================================================
        // LOCK PLAYER & GAMEPLAY
        // =====================================================

        if (GameControll.Instance != null)
        {
            GameControll.Instance.LockGameplayForCutscene();
        }

        if (lockPlayer &&
            playerController != null)
        {
            if (allowLookAround)
            {
                playerController.locked = false;
                playerController.lockMovementOnly = true;
            }
            else
            {
                playerController.locked = true;
                playerController.lockMovementOnly = false;
            }

            playerController.m_running = false;

            if (playerController.m_runArrownImage != null)
            {
                playerController.m_runArrownImage.SetActive(false);
            }
        }

        if (useSeatedCameraHeight && playerCamera != null)
        {
            yield return StartCoroutine(
                TransitionCameraLocalY(seatedCameraYOffset, seatedTransitionDuration)
            );
        }


        // =====================================================
        // ENSURE CANVAS HIERARCHY ACTIVE
        // =====================================================

        EnsureCanvasHierarchyActive();


        // =====================================================
        // DISABLE MOBILE CONTROLLER
        // =====================================================

        if (mobileController != null)
        {
            mobileController.SetActive(false);
        }


        // =====================================================
        // MAIN FADE IN
        // =====================================================

        if (useFade &&
            fadeCanvasGroup != null)
        {
            yield return StartCoroutine(
                Fade(
                    fadeCanvasGroup,
                    0f,
                    1f,
                    fadeDuration
                )
            );
        }


        // =====================================================
        // SHOW SKIP DIALOG BUTTON (DI ATAS TEXT DIALOG)
        // =====================================================

        CursorLockMode cutscenePrevCursorLock = Cursor.lockState;
        bool cutscenePrevCursorVisible = Cursor.visible;
        bool unlockedCursorForSkip = false;

        if (showSkipButton && cutsceneText != null)
        {
            EnsureSkipButtonUI();
            if (skipDialogButton != null)
            {
                skipDialogButton.onClick.RemoveAllListeners();
                skipDialogButton.onClick.AddListener(RequestSkipDialogue);
                UpdateSkipButtonPosition(false);
                skipDialogButton.gameObject.SetActive(true);

                if (!Application.isMobilePlatform)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    unlockedCursorForSkip = true;
                }
            }
        }


        // =====================================================
        // PLAY STEPS
        // =====================================================

        foreach (CutsceneStep step in steps)
        {
            if (skipRequested) break;
            yield return StartCoroutine(
                ExecuteStep(step)
            );
            if (skipRequested) break;
        }

        if (skipDialogButton != null)
        {
            skipDialogButton.gameObject.SetActive(false);
        }
        SyncDialoguePanelAndSkipButton(false);
        if (choicePanelContainer != null)
        {
            choicePanelContainer.SetActive(false);
        }
        if (unlockedCursorForSkip && !Application.isMobilePlatform)
        {
            Cursor.lockState = cutscenePrevCursorLock;
            Cursor.visible = cutscenePrevCursorVisible;
        }
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }


        // =====================================================
        // HIDE CUTSCENE TEXT
        // =====================================================

        SetTapPromptVisible(false);
        SetCutsceneTextRaisedForChoices(false);

        if (cutsceneText != null)
        {
            defaultCutsceneFont = cutsceneText.font;
            cutsceneText.text = "";
            cutsceneText.gameObject.SetActive(false);
            SyncDialoguePanelAndSkipButton(false);
        }


        // =====================================================
        // STAND UP CAMERA (IF SEATED)
        // =====================================================

        if (useSeatedCameraHeight && playerCamera != null)
        {
            float standY = playerController != null && playerController.cameraNormalOffset != 0f
                ? playerController.cameraNormalOffset
                : originalCameraLocalPosition.y;
            yield return StartCoroutine(
                TransitionCameraLocalY(standY, seatedTransitionDuration)
            );
        }


        // =====================================================
        // RESTORE CAMERA
        // =====================================================

        if (restoreCameraAfterCutscene &&
            !allowLookAround &&
            playerCamera != null)
        {
            yield return StartCoroutine(
                RestoreCameraRotation()
            );
        }


        // =====================================================
        // SPAWN TRANSITION
        // =====================================================

        if (spawnPlayerAfterCutscene &&
            spawnTargetAfterCutscene != null &&
            useSpawnFadePanel &&
            spawnFadeCanvasGroup != null)
        {
            yield return StartCoroutine(
                PlaySpawnTransition()
            );
        }
        else
        {
            SpawnPlayer();
        }


        // =====================================================
        // MAIN FADE OUT
        // =====================================================

        if (useFade &&
            fadeCanvasGroup != null)
        {
            yield return StartCoroutine(
                Fade(
                    fadeCanvasGroup,
                    1f,
                    0f,
                    fadeDuration
                )
            );
        }


        // =====================================================
        // UNLOCK PLAYER & ENABLE GAMEPLAY
        // =====================================================

        if (mobileController != null)
        {
            mobileController.SetActive(true);
        }

        if (playerController != null)
        {
            playerController.locked = false;
            playerController.lockMovementOnly = false;
            playerController.enabled = true;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (choicePanelContainer != null)
        {
            choicePanelContainer.SetActive(false);
        }
        SyncDialoguePanelAndSkipButton(false);

        if (GameControll.Instance != null)
        {
            GameControll.Instance.StartGameGameplay();
        }


        // =====================================================
        // FINISH
        // =====================================================

        isPlaying = false;

        if (audioSource != null &&
            fadeOutAudioOnCutsceneEnd)
        {
            yield return StartCoroutine(
                FadeOutAudio()
            );
        }
        else if (audioSource != null)
        {
            audioSource.Stop();
        }

        HideCanvasHierarchyIfFinished();
    }


    // =========================================================
    // EXECUTE STEP
    // =========================================================

    private IEnumerator ExecuteStep(
        CutsceneStep step
    )
    {
        if (step == null)
            yield break;


        // =====================================================
        // DELAY
        // =====================================================

        if (step.delay > 0f)
        {
            yield return StartCoroutine(
                WaitSkippable(step.delay)
            );
            if (skipRequested) yield break;
        }


        // =====================================================
        // AUDIO
        // =====================================================

        if (step.audioClip != null &&
            audioSource != null)
        {
            audioSource.Stop();

            audioSource.clip =
                step.audioClip;

            audioSource.volume =
                step.audioVolume;

            audioSource.loop =
                step.loopAudio;

            audioSource.Play();
        }


        // =====================================================
        // CAMERA
        // =====================================================

        if (step.cameraTarget != null &&
            playerCamera != null)
        {
            yield return StartCoroutine(
                LookAtTarget(
                    step.cameraTarget,
                    step.cameraMoveDuration
                )
            );
        }


        // =====================================================
        // TEXT
        // =====================================================

        if (!string.IsNullOrEmpty(step.message) &&
            cutsceneText != null)
        {
            cutsceneText.gameObject.SetActive(true);
            SyncDialoguePanelAndSkipButton(true);
            cutsceneText.color = step.isNpcSpeaker ? npcTextColor : playerTextColor;

            float typingSpeed =
                step.typingSpeed > 0f
                ? step.typingSpeed
                : defaultTypingSpeed;

            yield return StartCoroutine(
                TypeText(
                    LocalizationManager.Get(step.message),
                    typingSpeed
                )
            );
        }


        // =====================================================
        // BLINK
        // =====================================================

        if (step.useBlink)
        {
            yield return StartCoroutine(
                ExecuteBlink(step)
            );
        }


        // =====================================================
        // DIALOGUE CHOICES (2 OPSI ALA FEARS TO FATHOM)
        // =====================================================

        if (step.hasChoices)
        {
            yield return StartCoroutine(
                ExecuteStepChoices(step)
            );
        }


        // =====================================================
        // HOLD / TAP TO CONTINUE
        // =====================================================

        if (!skipRequested)
        {
            bool hasDialogueText = !string.IsNullOrEmpty(step.message) && cutsceneText != null;
            if (tapToAdvanceDialogue && hasDialogueText && !step.hasChoices)
            {
                yield return StartCoroutine(WaitForTapToContinue());
            }
            else if (step.holdDuration > 0f)
            {
                yield return StartCoroutine(
                    WaitSkippable(step.holdDuration)
                );
            }
        }


        // =====================================================
        // STOP AUDIO
        // =====================================================

        if (step.stopAudio &&
            audioSource != null)
        {
            audioSource.Stop();
        }


        // =====================================================
        // CLEAR TEXT
        // =====================================================

        if (step.clearText &&
            cutsceneText != null)
        {
            cutsceneText.text = "";
            cutsceneText.gameObject.SetActive(false);
            SyncDialoguePanelAndSkipButton(false);
        }
    }


    // =========================================================
    // BLINK
    // =========================================================

    private IEnumerator ExecuteBlink(
        CutsceneStep step
    )
    {
        if (step.eyeBlinkOverlay == null)
            yield break;


        // -----------------------------------------------------
        // CLOSE EYES
        // -----------------------------------------------------

        if (step.smoothBlink)
        {
            yield return StartCoroutine(
                BlinkFade(
                    step.eyeBlinkOverlay,
                    0f,
                    1f,
                    step.blinkCloseDuration
                )
            );
        }
        else
        {
            step.eyeBlinkOverlay.alpha = 1f;
        }


        step.eyeBlinkOverlay.blocksRaycasts = true;


        // -----------------------------------------------------
        // CHANGE OBJECTS
        // -----------------------------------------------------

        ShowObjects(
            step.objectsToShow
        );

        HideObjects(
            step.objectsToHide
        );


        // -----------------------------------------------------
        // EYES CLOSED
        // -----------------------------------------------------

        if (step.eyesClosedDuration > 0f)
        {
            yield return new WaitForSeconds(
                step.eyesClosedDuration
            );
        }


        // -----------------------------------------------------
        // OPEN EYES
        // -----------------------------------------------------

        if (step.smoothBlink)
        {
            yield return StartCoroutine(
                BlinkFade(
                    step.eyeBlinkOverlay,
                    1f,
                    0f,
                    step.blinkOpenDuration
                )
            );
        }
        else
        {
            step.eyeBlinkOverlay.alpha = 0f;
        }


        step.eyeBlinkOverlay.blocksRaycasts = false;
    }


    // =========================================================
    // BLINK FADE
    // =========================================================

    private IEnumerator BlinkFade(
        CanvasGroup overlay,
        float startAlpha,
        float targetAlpha,
        float duration
    )
    {
        if (overlay == null)
            yield break;


        if (duration <= 0f)
        {
            overlay.alpha = targetAlpha;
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


            overlay.alpha =
                Mathf.Lerp(
                    startAlpha,
                    targetAlpha,
                    progress
                );


            time += Time.deltaTime;

            yield return null;
        }


        overlay.alpha = targetAlpha;
    }


    // =========================================================
    // SHOW OBJECTS
    // =========================================================

    private void ShowObjects(
        List<GameObject> objects
    )
    {
        if (objects == null)
            return;


        foreach (GameObject obj in objects)
        {
            if (obj != null)
            {
                obj.SetActive(true);
            }
        }
    }


    // =========================================================
    // HIDE OBJECTS
    // =========================================================

    private void HideObjects(
        List<GameObject> objects
    )
    {
        if (objects == null)
            return;


        foreach (GameObject obj in objects)
        {
            if (obj != null)
            {
                obj.SetActive(false);
            }
        }
    }


    // =========================================================
    // CAMERA LOOK
    // =========================================================

    private IEnumerator LookAtTarget(
        Transform target,
        float duration
    )
    {
        if (target == null ||
            playerCamera == null)
        {
            yield break;
        }


        Quaternion startRotation =
            playerCamera.transform.rotation;


        Vector3 direction =
            target.position -
            playerCamera.transform.position;


        if (direction.sqrMagnitude <= 0.001f)
            yield break;


        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction.normalized
            );


        if (duration <= 0f)
        {
            playerCamera.transform.rotation =
                targetRotation;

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


            playerCamera.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    progress
                );


            time += Time.deltaTime;

            yield return null;
        }


        playerCamera.transform.rotation =
            targetRotation;
    }


    // =========================================================
    // RESTORE ORIGINAL CAMERA
    // =========================================================

    private IEnumerator RestoreCameraRotation()
    {
        if (playerCamera == null)
            yield break;


        if (restoreCameraDuration <= 0f)
        {
            playerCamera.transform.rotation =
                originalCameraRotation;

            yield break;
        }


        Quaternion startRotation =
            playerCamera.transform.rotation;


        float time = 0f;


        while (time < restoreCameraDuration)
        {
            float progress =
                time /
                restoreCameraDuration;


            progress =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    progress
                );


            playerCamera.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    originalCameraRotation,
                    progress
                );


            time += Time.deltaTime;

            yield return null;
        }


        playerCamera.transform.rotation =
            originalCameraRotation;
    }


    // =========================================================
    // SPAWN TRANSITION
    // =========================================================

    private IEnumerator PlaySpawnTransition()
    {
        // -----------------------------------------------------
        // PREPARE PANEL
        // -----------------------------------------------------

        spawnFadeCanvasGroup.alpha = 0f;
        spawnFadeCanvasGroup.blocksRaycasts = true;


        // -----------------------------------------------------
        // PREPARE TEXT
        // -----------------------------------------------------

        if (spawnFadeText != null)
        {
            spawnFadeText.text = "";
            spawnFadeText.gameObject.SetActive(
                !string.IsNullOrEmpty(spawnFadeMessage)
            );
        }


        // -----------------------------------------------------
        // PLAY AUDIO
        // -----------------------------------------------------

        if (spawnFadeAudioClip != null &&
            audioSource != null)
        {
            audioSource.Stop();

            audioSource.clip =
                spawnFadeAudioClip;

            audioSource.volume =
                spawnFadeAudioVolume;

            audioSource.loop = false;

            audioSource.Play();
        }


        // -----------------------------------------------------
        // FADE IN
        // -----------------------------------------------------

        yield return StartCoroutine(
            Fade(
                spawnFadeCanvasGroup,
                0f,
                1f,
                spawnFadeInDuration
            )
        );


        // -----------------------------------------------------
        // SHOW TEXT
        // -----------------------------------------------------

        if (spawnFadeText != null &&
            !string.IsNullOrEmpty(spawnFadeMessage))
        {
            if (spawnFadeUseTyping)
            {
                yield return StartCoroutine(
                    TypeSpawnFadeText()
                );
            }
            else
            {
                spawnFadeText.text =
                    LocalizationManager.Get(spawnFadeMessage);
            }
        }


        // -----------------------------------------------------
        // DISPLAY DURATION
        // -----------------------------------------------------

        if (spawnFadeDisplayDuration > 0f)
        {
            yield return new WaitForSeconds(
                spawnFadeDisplayDuration
            );
        }


        // -----------------------------------------------------
        // SPAWN PLAYER
        // -----------------------------------------------------

        SpawnPlayer();


        // -----------------------------------------------------
        // FADE OUT
        // -----------------------------------------------------

        yield return StartCoroutine(
            Fade(
                spawnFadeCanvasGroup,
                1f,
                0f,
                spawnFadeOutDuration
            )
        );


        // -----------------------------------------------------
        // CLEAN UP
        // -----------------------------------------------------

        spawnFadeCanvasGroup.blocksRaycasts = false;


        if (spawnFadeText != null)
        {
            spawnFadeText.text = "";
            spawnFadeText.gameObject.SetActive(false);
        }
    }


    // =========================================================
    // SPAWN PLAYER
    // =========================================================

    private void SpawnPlayer()
    {
        if (!spawnPlayerAfterCutscene ||
            spawnTargetAfterCutscene == null ||
            playerController == null)
        {
            return;
        }


        // -----------------------------------------------------
        // MOVE PLAYER
        // -----------------------------------------------------

        playerController.transform.position =
            spawnTargetAfterCutscene.position;


        // -----------------------------------------------------
        // ROTATE PLAYER
        // -----------------------------------------------------

        playerController.transform.rotation =
            spawnTargetAfterCutscene.rotation;


        // -----------------------------------------------------
        // RESET CAMERA
        // -----------------------------------------------------

        if (resetCameraAfterSpawn &&
            playerCamera != null)
        {
            StartCoroutine(
                ResetCameraAfterSpawn()
            );
        }
    }


    // =========================================================
    // RESET CAMERA AFTER SPAWN
    // =========================================================

    private IEnumerator ResetCameraAfterSpawn()
    {
        if (playerCamera == null ||
            spawnTargetAfterCutscene == null)
        {
            yield break;
        }


        Quaternion startRotation =
            playerCamera.transform.rotation;


        Quaternion targetRotation =
            spawnTargetAfterCutscene.rotation;


        if (cameraResetAfterSpawnDuration <= 0f)
        {
            playerCamera.transform.rotation =
                targetRotation;

            yield break;
        }


        float time = 0f;


        while (time <
               cameraResetAfterSpawnDuration)
        {
            float progress =
                time /
                cameraResetAfterSpawnDuration;


            progress =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    progress
                );


            playerCamera.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    progress
                );


            time += Time.deltaTime;

            yield return null;
        }


        playerCamera.transform.rotation =
            targetRotation;
    }


    // =========================================================
    // TYPE SPAWN FADE TEXT
    // =========================================================

    private IEnumerator TypeSpawnFadeText()
    {
        if (spawnFadeText == null)
            yield break;


        spawnFadeText.text = "";


        string localizedSpawnMsg = LocalizationManager.Get(spawnFadeMessage);
        foreach (char c in localizedSpawnMsg)
        {
            spawnFadeText.text += c;

            yield return new WaitForSeconds(
                spawnFadeTypingSpeed
            );
        }
    }


    // =========================================================
    // TYPE CUTSCENE TEXT
    // =========================================================

    private IEnumerator TypeText(
        string message,
        float typingSpeed
    )
    {
        if (cutsceneText == null)
            yield break;

        if (!LocalizationManager.IsJapanese && HorrorUIThemeManager.BodyHorrorFont != null)
        {
            cutsceneText.font = HorrorUIThemeManager.BodyHorrorFont;
        }
        else
        {
            LocalizationManager.EnsureFontForLanguage(cutsceneText, defaultCutsceneFont);
        }
        cutsceneText.supportRichText = true;
        cutsceneText.text = "";

        string headerPrefix = "";
        string bodyToType = message ?? "";

        // Jika diawali "[Nama Lawan Bicara]\n...", tampilkan header nama berwarna PUTIH di baris atas
        if (bodyToType.StartsWith("["))
        {
            int newlineIdx = bodyToType.IndexOf('\n');
            int closeBracketIdx = bodyToType.IndexOf(']');
            if (closeBracketIdx > 0 && newlineIdx == closeBracketIdx + 1)
            {
                string speakerTag = bodyToType.Substring(0, closeBracketIdx + 1);
                headerPrefix = "<color=#FFFFFF>" + speakerTag + "</color>\n<size=12>\n</size>";
                bodyToType = bodyToType.Substring(newlineIdx + 1);
                cutsceneText.text = headerPrefix;
            }
        }

        // Jika efek typing nonaktif atau kecepatan <= 0, tampilkan seluruh kalimat seketika
        if (skipRequested) yield break;
        if (!enableTypingEffect || typingSpeed <= 0f)
        {
            cutsceneText.text = headerPrefix + bodyToType;
            SyncDialoguePanelAndSkipButton(true);
            yield break;
        }

        // Hitung ukuran panel di awal berdasarkan teks penuh agar panel tidak goyang saat typing
        SyncDialoguePanelAndSkipButton(true, headerPrefix + bodyToType);

        float typingElapsed = 0f;
        float lastTypeSoundTime = -10f;
        bool isNpcTone = cutsceneText != null && cutsceneText.color == npcTextColor;
        foreach (char c in bodyToType)
        {
            if (skipRequested) yield break;
            cutsceneText.text += c;

            if (enableDialogueTypingSound && !char.IsWhiteSpace(c) && (Time.unscaledTime - lastTypeSoundTime) >= typingSoundInterval)
            {
                PlayDialogueTypingBlip(isNpcTone);
                lastTypeSoundTime = Time.unscaledTime;
            }

            float charTimer = 0f;
            while (charTimer < typingSpeed)
            {
                if (skipRequested) yield break;
                if (tapToAdvanceDialogue && typingElapsed > 0.14f && IsDialogueAdvanceTap())
                {
                    cutsceneText.text = headerPrefix + bodyToType;
                    yield break;
                }
                charTimer += Time.deltaTime;
                typingElapsed += Time.deltaTime;
                yield return null;
            }
        }
    }

    private void PlayDialogueTypingBlip(bool isNpcSpeaker)
    {
        if (dialogueSfxSource == null)
        {
            GameObject sfxObj = new GameObject("__DialogueTypingSfx");
            sfxObj.transform.SetParent(transform, false);
            dialogueSfxSource = sfxObj.AddComponent<AudioSource>();
            dialogueSfxSource.playOnAwake = false;
            dialogueSfxSource.spatialBlend = 0f;
            dialogueSfxSource.bypassReverbZones = true;
        }

        AudioClip[] pool = (typingSounds != null && typingSounds.Length > 0)
            ? typingSounds
            : (GameControll.Instance != null && GameControll.Instance.m_printSound != null && GameControll.Instance.m_printSound.Length > 0
                ? GameControll.Instance.m_printSound
                : null);

        AudioClip clip = null;
        if (pool != null && pool.Length > 0)
        {
            clip = pool[Random.Range(0, pool.Length)];
        }
        if (clip == null)
        {
            clip = GetOrCreateFallbackTypingTick();
        }
        if (clip == null) return;

        dialogueSfxSource.pitch = isNpcSpeaker
            ? Random.Range(0.88f, 0.98f)
            : Random.Range(1.02f, 1.12f);
        dialogueSfxSource.PlayOneShot(clip, typingSoundVolume);
    }

    private static AudioClip GetOrCreateFallbackTypingTick()
    {
        if (fallbackTypingTickClip != null) return fallbackTypingTickClip;
        int sampleRate = 8000;
        int len = (int)(sampleRate * 0.035f);
        float[] data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float env = (1f - t) * (1f - t);
            data[i] = Mathf.Sin(2f * Mathf.PI * 520f * i / sampleRate) * env * 0.35f;
        }
        fallbackTypingTickClip = AudioClip.Create("DialogueTick_Fallback", len, 1, sampleRate, false);
        fallbackTypingTickClip.SetData(data, 0);
        return fallbackTypingTickClip;
    }


    // =========================================================
    // GENERIC FADE
    // =========================================================

    private IEnumerator Fade(
        CanvasGroup canvasGroup,
        float start,
        float end,
        float duration
    )
    {
        if (canvasGroup == null)
            yield break;


        canvasGroup.blocksRaycasts = true;


        if (duration <= 0f)
        {
            canvasGroup.alpha = end;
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


            canvasGroup.alpha =
                Mathf.Lerp(
                    start,
                    end,
                    progress
                );


            time += Time.deltaTime;

            yield return null;
        }


        canvasGroup.alpha = end;


        if (end <= 0f)
        {
            canvasGroup.blocksRaycasts = false;
        }
    }


    // =========================================================
    // CHECK CUTSCENE
    // =========================================================

    public bool IsPlaying()
    {
        return isPlaying;
    }

    private IEnumerator FadeOutAudio()
    {
        if (audioSource == null)
            yield break;

        float startVolume =
            audioSource.volume;

        if (audioFadeOutDuration <= 0f)
        {
            audioSource.volume = 0f;

            if (stopAudioAfterFadeOut)
            {
                audioSource.Stop();
            }

            audioSource.volume = startVolume;

            yield break;
        }

        float time = 0f;

        while (time < audioFadeOutDuration)
        {
            float progress =
                time / audioFadeOutDuration;

            progress =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    progress
                );

            audioSource.volume =
                Mathf.Lerp(
                    startVolume,
                    0f,
                    progress
                );

            time += Time.deltaTime;

            yield return null;
        }

        audioSource.volume = 0f;

        if (stopAudioAfterFadeOut)
        {
            audioSource.Stop();
        }

        // Kembalikan volume agar siap digunakan
        // ketika cutscene berikutnya dimainkan.
        audioSource.volume = startVolume;
    }


    // =========================================================
    // CANVAS HIERARCHY MANAGEMENT
    // =========================================================

    private void EnsureCanvasHierarchyActive()
    {
        ActivateHierarchy(fadeCanvasGroup != null ? fadeCanvasGroup.transform : null);
        ActivateHierarchy(cutsceneText != null ? cutsceneText.transform : null);
        ActivateHierarchy(spawnFadeCanvasGroup != null ? spawnFadeCanvasGroup.transform : null);
        ActivateHierarchy(spawnFadeText != null ? spawnFadeText.transform : null);

        if (steps != null)
        {
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i] != null && steps[i].eyeBlinkOverlay != null)
                {
                    ActivateHierarchy(steps[i].eyeBlinkOverlay.transform);
                }
            }
        }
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
        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
        }
        if (cutsceneText != null)
        {
            cutsceneText.text = "";
            cutsceneText.gameObject.SetActive(false);
            SyncDialoguePanelAndSkipButton(false);
        }
        if (spawnFadeCanvasGroup != null)
        {
            spawnFadeCanvasGroup.alpha = 0f;
            spawnFadeCanvasGroup.blocksRaycasts = false;
        }
        if (spawnFadeText != null)
        {
            spawnFadeText.text = "";
            spawnFadeText.gameObject.SetActive(false);
        }

        Transform rootCanvasGlobal = null;
        if (fadeCanvasGroup != null && fadeCanvasGroup.transform.root != null && fadeCanvasGroup.transform.root.name.Contains("CANVAS GLOBAL"))
            rootCanvasGlobal = fadeCanvasGroup.transform.root;
        else if (cutsceneText != null && cutsceneText.transform.root != null && cutsceneText.transform.root.name.Contains("CANVAS GLOBAL"))
            rootCanvasGlobal = cutsceneText.transform.root;
        else if (spawnFadeCanvasGroup != null && spawnFadeCanvasGroup.transform.root != null && spawnFadeCanvasGroup.transform.root.name.Contains("CANVAS GLOBAL"))
            rootCanvasGlobal = spawnFadeCanvasGroup.transform.root;

        if (rootCanvasGlobal != null)
        {
            rootCanvasGlobal.gameObject.SetActive(false);
        }
    }

    // =========================================================
    // SEATED CAMERA HEIGHT TRANSITION
    // =========================================================

    private IEnumerator TransitionCameraLocalY(float targetY, float duration)
    {
        if (playerCamera == null) yield break;

        Vector3 startPos = playerCamera.transform.localPosition;
        Vector3 endPos = new Vector3(startPos.x, targetY, startPos.z);

        if (duration <= 0f)
        {
            playerCamera.transform.localPosition = endPos;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            playerCamera.transform.localPosition = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }

        playerCamera.transform.localPosition = endPos;
    }

    // =========================================================
    // DIALOGUE CHOICES (2 OPSI)
    // =========================================================

    private void EnsureChoiceUI()
    {
        if (choicePanelContainer != null && choiceAButton != null && choiceBButton != null)
        {
            if (choiceAButtonText == null) choiceAButtonText = choiceAButton.GetComponentInChildren<Text>(true);
            if (choiceBButtonText == null) choiceBButtonText = choiceBButton.GetComponentInChildren<Text>(true);
            return;
        }

        Canvas targetCanvas = cutsceneText != null ? cutsceneText.GetComponentInParent<Canvas>() : null;
        if (targetCanvas == null)
        {
            GameObject cObj = new GameObject("CANVAS_CUTSCENE_CHOICES");
            targetCanvas = cObj.AddComponent<Canvas>();
            targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            targetCanvas.sortingOrder = 55;
            CanvasScaler scaler = cObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cObj.AddComponent<GraphicRaycaster>();
        }
        else if (targetCanvas.GetComponent<GraphicRaycaster>() == null)
        {
            targetCanvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        GameObject panel = new GameObject("Panel_CutsceneChoices");
        panel.transform.SetParent(targetCanvas.transform, false);
        RectTransform panelRt = panel.AddComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.12f, 0f);
        panelRt.anchorMax = new Vector2(0.88f, 0f);
        panelRt.pivot = new Vector2(0.5f, 0f);
        panelRt.anchoredPosition = new Vector2(0f, 26f);
        panelRt.sizeDelta = new Vector2(0f, 196f);

        VerticalLayoutGroup vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        choiceAButton = CreateChoiceButton(panel.transform, "Button_ChoiceA", out choiceAButtonText);
        choiceBButton = CreateChoiceButton(panel.transform, "Button_ChoiceB", out choiceBButtonText);
        choicePanelContainer = panel;
        choicePanelContainer.SetActive(false);
    }

    private Button CreateChoiceButton(Transform parent, string objName, out Text labelText)
    {
        GameObject btnObj = new GameObject(objName);
        btnObj.transform.SetParent(parent, false);

        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1220f, 86f);

        Image bg = btnObj.AddComponent<Image>();
        bg.color = new Color(0.16f, 0.17f, 0.22f, 0.92f);

        Outline btnBorder = btnObj.AddComponent<Outline>();
        btnBorder.effectColor = new Color(1f, 0.92f, 0.72f, 0.35f);
        btnBorder.effectDistance = new Vector2(1.5f, -1.5f);

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.92f, 0.72f, 1f);
        colors.pressedColor = new Color(0.85f, 0.65f, 0.25f, 1f);
        btn.colors = colors;

        GameObject txtObj = new GameObject("Label");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRt = txtObj.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(24f, 6f);
        txtRt.offsetMax = new Vector2(-24f, -6f);

        labelText = txtObj.AddComponent<Text>();
        labelText.font = defaultCutsceneFont != null ? defaultCutsceneFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelText.fontSize = 28;
        labelText.fontStyle = FontStyle.Bold;
        labelText.resizeTextForBestFit = false;
        labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
        labelText.verticalOverflow = VerticalWrapMode.Overflow;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.color = new Color(0.98f, 0.96f, 0.90f, 1f);
        labelText.raycastTarget = false;

        Shadow shadow = txtObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);

        return btn;
    }

    private void FitChoiceButtonToText(Button btn, Text label)
    {
        if (btn == null || label == null) return;

        RectTransform btnRt = btn.GetComponent<RectTransform>();
        if (btnRt == null) return;

        const float padX = 56f;
        const float padY = 26f;
        const float minW = 160f;
        const float maxW = 1120f;
        const float minH = 62f;

        // Pastikan layout container tidak memaksa lebar tombol menjadi full-width
        if (btn.transform.parent != null)
        {
            VerticalLayoutGroup vlg = btn.transform.parent.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.childControlWidth = false;
                vlg.childForceExpandWidth = false;
            }
        }

        label.resizeTextForBestFit = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        // Hitung lebar ideal 1 baris dengan TextGenerator
        TextGenerationSettings singleLineSettings = label.GetGenerationSettings(new Vector2(10000f, 1000f));
        float singleLineW = label.cachedTextGeneratorForLayout.GetPreferredWidth(label.text, singleLineSettings) / label.pixelsPerUnit;
        float targetBtnW = Mathf.Clamp(singleLineW + padX, minW, maxW);

        // Hitung tinggi setelah wrap pada lebar tombol terpilih
        float innerTextW = Mathf.Max(40f, targetBtnW - padX);
        TextGenerationSettings wrapSettings = label.GetGenerationSettings(new Vector2(innerTextW, 1000f));
        float wrappedH = label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, wrapSettings) / label.pixelsPerUnit;
        float targetBtnH = Mathf.Max(minH, wrappedH + padY);

        btnRt.sizeDelta = new Vector2(targetBtnW, targetBtnH);
    }

    private IEnumerator ExecuteStepChoices(CutsceneStep step)
    {
        EnsureChoiceUI();
        if (choicePanelContainer == null || choiceAButton == null || choiceBButton == null)
            yield break;

        selectedChoiceIndex = -1;

        bool hasChoiceA = !string.IsNullOrEmpty(step.choiceAText);
        bool hasChoiceB = !string.IsNullOrEmpty(step.choiceBText);
        if (!hasChoiceA && !hasChoiceB)
            yield break;

        string textA = hasChoiceA ? LocalizationManager.Get(step.choiceAText) : "";
        string textB = hasChoiceB ? LocalizationManager.Get(step.choiceBText) : "";

        if (choiceAButtonText != null) choiceAButtonText.text = textA;
        if (choiceBButtonText != null) choiceBButtonText.text = textB;

        choiceAButton.gameObject.SetActive(hasChoiceA);
        choiceBButton.gameObject.SetActive(hasChoiceB);

        if (hasChoiceA) FitChoiceButtonToText(choiceAButton, choiceAButtonText);
        if (hasChoiceB) FitChoiceButtonToText(choiceBButton, choiceBButtonText);

        // Hitung tinggi total tombol jawaban secara responsif (1 tombol vs 2 tombol)
        float spacing = 14f;
        float totalChoicesH = 0f;
        int visibleBtnCount = 0;
        if (hasChoiceA)
        {
            totalChoicesH += choiceAButton.GetComponent<RectTransform>().sizeDelta.y;
            visibleBtnCount++;
        }
        if (hasChoiceB)
        {
            totalChoicesH += choiceBButton.GetComponent<RectTransform>().sizeDelta.y;
            visibleBtnCount++;
        }
        if (visibleBtnCount > 1) totalChoicesH += spacing;

        float panelBottomY = 24f;
        float choicesBottomY = panelBottomY + 18f;
        if (choicePanelContainer != null)
        {
            RectTransform panelRt = choicePanelContainer.GetComponent<RectTransform>();
            if (panelRt != null)
            {
                panelRt.anchoredPosition = new Vector2(0f, choicesBottomY);
                panelRt.sizeDelta = new Vector2(panelRt.sizeDelta.x, totalChoicesH);
                LayoutRebuilder.ForceRebuildLayoutImmediate(panelRt);
            }
        }
        float choicesTopY = choicesBottomY + totalChoicesH;
        choicesCurrentlyVisible = true;
        currentChoicesTotalH = totalChoicesH;

        choiceAButton.onClick.RemoveAllListeners();
        choiceBButton.onClick.RemoveAllListeners();
        choiceAButton.onClick.AddListener(() => { selectedChoiceIndex = 0; });
        if (hasChoiceB) choiceBButton.onClick.AddListener(() => { selectedChoiceIndex = 1; });

        CursorLockMode prevLock = Cursor.lockState;
        bool prevVisible = Cursor.visible;
        bool wasLookAround = allowLookAround && playerController != null;

        // Buka kursor di Desktop agar tombol pilihan mudah diklik
        if (!Application.isMobilePlatform)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (wasLookAround) playerController.locked = true;
        }

        SetCutsceneTextRaisedForChoices(true, choicesTopY);
        UpdateSkipButtonPosition(true, choicesTopY);
        choicePanelContainer.SetActive(true);

        while (selectedChoiceIndex < 0 && !skipRequested)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                selectedChoiceIndex = 0;
            else if (hasChoiceB && (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)))
                selectedChoiceIndex = 1;

            yield return null;
        }

        choicePanelContainer.SetActive(false);
        choicesCurrentlyVisible = false;
        currentChoicesTotalH = 0f;
        SetCutsceneTextRaisedForChoices(false);
        UpdateSkipButtonPosition(false);

        if (skipRequested) yield break;

        if (choiceSelectAudio != null && audioSource != null)
        {
            audioSource.PlayOneShot(choiceSelectAudio, 0.85f);
        }

        if (!Application.isMobilePlatform)
        {
            Cursor.lockState = prevLock;
            Cursor.visible = prevVisible;
            if (wasLookAround)
            {
                playerController.locked = false;
                playerController.lockMovementOnly = true;
            }
        }

        string reply = selectedChoiceIndex == 0 ? step.choiceAReply : step.choiceBReply;
        if (!string.IsNullOrEmpty(reply) && cutsceneText != null)
        {
            cutsceneText.gameObject.SetActive(true);
            SyncDialoguePanelAndSkipButton(true);
            cutsceneText.color = step.isChoiceReplyNpc ? npcTextColor : playerTextColor;
            float typingSpeed = step.typingSpeed > 0f ? step.typingSpeed : defaultTypingSpeed;
            yield return StartCoroutine(TypeText(LocalizationManager.Get(reply), typingSpeed));

            if (!skipRequested)
            {
                if (tapToAdvanceDialogue)
                {
                    yield return StartCoroutine(WaitForTapToContinue());
                }
                else if (step.choiceReplyHoldDuration > 0f)
                {
                    yield return StartCoroutine(WaitSkippable(step.choiceReplyHoldDuration));
                }
            }
        }
    }

    private IEnumerator WaitSkippable(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds && !skipRequested)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator WaitForTapToContinue()
    {
        // Tunggu 1 frame + jeda singkat agar tap sebelumnya tidak langsung melewati kalimat ini
        yield return null;
        float debounce = 0.16f;
        float elapsed = 0f;
        SetTapPromptVisible(true);

        while (!skipRequested)
        {
            elapsed += Time.deltaTime;

            if (tapContinueText != null)
            {
                float alpha = 0.45f + 0.50f * Mathf.Abs(Mathf.Sin(elapsed * 3.2f));
                Color c = tapContinueText.color;
                c.a = alpha;
                tapContinueText.color = c;
            }

            if (elapsed >= debounce && IsDialogueAdvanceTap())
            {
                break;
            }
            yield return null;
        }

        SetTapPromptVisible(false);
    }

    private bool IsDialogueAdvanceTap()
    {
        if (skipRequested) return false;

        // Cek tap sentuh Mobile
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (!IsPointOnSkipButton(t.position))
                        return true;
                }
            }
        }

        // Cek klik Mouse / Keyboard (Desktop & Unity Editor)
        if (Input.GetMouseButtonDown(0))
        {
            if (!IsPointOnSkipButton(Input.mousePosition))
                return true;
        }

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            return true;
        }

        return false;
    }

    private bool IsPointOnSkipButton(Vector2 screenPos)
    {
        if (skipButtonRect == null || !skipButtonRect.gameObject.activeInHierarchy) return false;
        Canvas c = skipButtonRect.GetComponentInParent<Canvas>();
        Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint(skipButtonRect, screenPos, cam);
    }

    private void EnsureTapPromptUI()
    {
        if (tapContinueText != null)
        {
            if (string.IsNullOrWhiteSpace(tapContinueText.text))
                tapContinueText.text = LocalizationManager.Get("[ Ketuk layar untuk lanjut ▼ ]");
            else
                tapContinueText.text = LocalizationManager.Get(tapContinueText.text);
            return;
        }

        Canvas targetCanvas = cutsceneText != null ? cutsceneText.GetComponentInParent<Canvas>() : null;
        if (targetCanvas == null) return;

        Transform existing = targetCanvas.transform.Find("Text_TapToContinue");
        if (existing != null)
        {
            tapContinueText = existing.GetComponent<Text>();
            if (tapContinueText != null)
            {
                if (string.IsNullOrWhiteSpace(tapContinueText.text))
                    tapContinueText.text = LocalizationManager.Get("[ Ketuk layar untuk lanjut ▼ ]");
                else
                    tapContinueText.text = LocalizationManager.Get(tapContinueText.text);
                return;
            }
        }

        GameObject obj = new GameObject("Text_TapToContinue");
        obj.transform.SetParent(targetCanvas.transform, false);

        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(-760f, 284f);
        rt.sizeDelta = new Vector2(640f, 48f);

        tapContinueText = obj.AddComponent<Text>();
        tapContinueText.font = defaultCutsceneFont != null ? defaultCutsceneFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tapContinueText.fontSize = 22;
        tapContinueText.fontStyle = FontStyle.Italic;
        tapContinueText.alignment = TextAnchor.MiddleLeft;
        tapContinueText.color = new Color(1f, 0.92f, 0.72f, 0.85f);
        tapContinueText.text = LocalizationManager.Get("[ Ketuk layar untuk lanjut ▼ ]");
        tapContinueText.raycastTarget = false;

        Shadow shadow = obj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);

        obj.SetActive(false);
    }

    private void SetTapPromptVisible(bool visible)
    {
        if (visible)
        {
            EnsureTapPromptUI();
            if (tapContinueText != null && dialoguePanelRect != null)
            {
                RectTransform tapRt = tapContinueText.rectTransform;
                tapRt.anchorMin = new Vector2(0.5f, 0f);
                tapRt.anchorMax = new Vector2(0.5f, 0f);
                tapRt.pivot = new Vector2(0f, 0f);
                tapRt.sizeDelta = new Vector2(tapRt.sizeDelta.x > 100f ? tapRt.sizeDelta.x : 640f, 48f);
                tapRt.anchoredPosition = new Vector2(
                    dialoguePanelRect.anchoredPosition.x - dialoguePanelRect.sizeDelta.x * 0.5f,
                    dialoguePanelRect.anchoredPosition.y + dialoguePanelRect.sizeDelta.y + 10f
                );
                tapContinueText.alignment = TextAnchor.MiddleLeft;
            }
        }
        if (tapContinueText != null && tapContinueText.gameObject.activeSelf != visible)
        {
            tapContinueText.gameObject.SetActive(visible);
        }
    }

    private void EnsureSkipButtonUI()
    {
        if (skipDialogButton != null)
        {
            skipButtonRect = skipDialogButton.GetComponent<RectTransform>();
            Text lbl = skipDialogButton.GetComponentInChildren<Text>(true);
            if (lbl != null) lbl.text = LocalizationManager.Get("Skip >>");
            return;
        }

        Canvas targetCanvas = cutsceneText != null ? cutsceneText.GetComponentInParent<Canvas>() : null;
        if (targetCanvas == null) return;
        if (targetCanvas.GetComponent<GraphicRaycaster>() == null)
        {
            targetCanvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        Transform existing = targetCanvas.transform.Find("Button_SkipDialog");
        if (existing != null)
        {
            skipDialogButton = existing.GetComponent<Button>();
            skipButtonRect = existing.GetComponent<RectTransform>();
            Text lbl = existing.GetComponentInChildren<Text>(true);
            if (lbl != null) lbl.text = LocalizationManager.Get("Skip >>");
            if (skipDialogButton != null) return;
        }

        GameObject btnObj = new GameObject("Button_SkipDialog");
        btnObj.transform.SetParent(targetCanvas.transform, false);

        skipButtonRect = btnObj.AddComponent<RectTransform>();
        skipButtonRect.anchorMin = new Vector2(0.5f, 0f);
        skipButtonRect.anchorMax = new Vector2(0.5f, 0f);
        skipButtonRect.pivot = new Vector2(1f, 0f);
        skipButtonRect.anchoredPosition = new Vector2(760f, 220f);
        skipButtonRect.sizeDelta = new Vector2(190f, 48f);

        Image bg = btnObj.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.08f, 0.10f, 0.85f);

        skipDialogButton = btnObj.AddComponent<Button>();
        ColorBlock colors = skipDialogButton.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.88f, 0.62f, 1f);
        colors.pressedColor = new Color(0.85f, 0.58f, 0.15f, 1f);
        skipDialogButton.colors = colors;

        GameObject txtObj = new GameObject("Label");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRt = txtObj.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.sizeDelta = Vector2.zero;

        Text label = txtObj.AddComponent<Text>();
        label.font = defaultCutsceneFont != null ? defaultCutsceneFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 26;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1f, 0.86f, 0.55f, 1f);
        label.text = LocalizationManager.Get("Skip >>");
        label.raycastTarget = false;

        Shadow shadow = txtObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);

        btnObj.SetActive(false);
    }

    private void EnsureDialoguePanelUI()
    {
        if (cutsceneText == null) return;
        if (dialoguePanelObj != null && dialoguePanelRect != null) return;

        Transform parent = cutsceneText.transform.parent;
        if (parent == null) return;

        Transform existing = parent.Find("Panel_DialogueBackground");
        if (existing != null)
        {
            dialoguePanelObj = existing.gameObject;
            dialoguePanelRect = existing.GetComponent<RectTransform>();
            return;
        }

        dialoguePanelObj = new GameObject("Panel_DialogueBackground");
        dialoguePanelObj.transform.SetParent(parent, false);
        // Letakkan tepat di belakang cutsceneText agar teks tampil di atas panel
        dialoguePanelObj.transform.SetSiblingIndex(cutsceneText.transform.GetSiblingIndex());

        dialoguePanelRect = dialoguePanelObj.AddComponent<RectTransform>();
        dialoguePanelRect.anchorMin = new Vector2(0.5f, 0f);
        dialoguePanelRect.anchorMax = new Vector2(0.5f, 0f);
        dialoguePanelRect.pivot = new Vector2(0.5f, 0f);
        dialoguePanelRect.sizeDelta = new Vector2(1540f, 130f);

        Image bg = dialoguePanelObj.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.09f, 0.12f, 0.48f);
        bg.raycastTarget = false;

        Outline border = dialoguePanelObj.AddComponent<Outline>();
        border.effectColor = new Color(1f, 1f, 1f, 0.12f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        dialoguePanelObj.SetActive(false);
    }

    private void SyncDialoguePanelAndSkipButton(bool visible, string measureTextOverride = null)
    {
        if (!visible || cutsceneText == null)
        {
            choicesCurrentlyVisible = false;
            currentChoicesTotalH = 0f;
            if (dialoguePanelObj != null && dialoguePanelObj.activeSelf)
                dialoguePanelObj.SetActive(false);
            return;
        }

        EnsureDialoguePanelUI();
        if (dialoguePanelObj == null || dialoguePanelRect == null) return;

        // Pastikan panel selalu berada di belakang teks dialog DAN di belakang tombol pilihan jawaban
        int minFrontIdx = cutsceneText.transform.GetSiblingIndex();
        if (choicePanelContainer != null && choicePanelContainer.transform.parent == dialoguePanelObj.transform.parent)
        {
            minFrontIdx = Mathf.Min(minFrontIdx, choicePanelContainer.transform.GetSiblingIndex());
        }
        if (dialoguePanelObj.transform.GetSiblingIndex() > minFrontIdx)
            dialoguePanelObj.transform.SetSiblingIndex(minFrontIdx);

        RectTransform textRt = cutsceneText.rectTransform;
        const float fixedPanelW = 1520f;
        const float fixedPanelH = 250f;
        const float maxPanelH = 460f;
        const float panelBottomY = 24f;

        float textW = textRt.sizeDelta.x > 100f ? textRt.sizeDelta.x : 1440f;

        string sampleText = !string.IsNullOrEmpty(measureTextOverride) ? measureTextOverride : cutsceneText.text;
        float prefH = 76f;
        if (!string.IsNullOrEmpty(sampleText))
        {
            TextGenerationSettings settings = cutsceneText.GetGenerationSettings(new Vector2(textW, 600f));
            prefH = cutsceneText.cachedTextGeneratorForLayout.GetPreferredHeight(sampleText, settings) / cutsceneText.pixelsPerUnit;
        }

        float neededH;
        if (choicesCurrentlyVisible && currentChoicesTotalH > 0f)
        {
            float contentTopY = textRt.anchoredPosition.y + Mathf.Max(60f, prefH);
            neededH = (contentTopY - panelBottomY) + 24f;
        }
        else
        {
            float contentTopY = textRt.anchoredPosition.y + prefH;
            neededH = (contentTopY - panelBottomY) + 28f;
        }

        // Lebar & tinggi dasar fixed (1520 x 250); hanya melebar vertikal jika dialog/pilihan panjang
        float panelW = fixedPanelW;
        float panelH = Mathf.Clamp(Mathf.Max(fixedPanelH, neededH), fixedPanelH, maxPanelH);

        dialoguePanelRect.anchorMin = new Vector2(0.5f, 0f);
        dialoguePanelRect.anchorMax = new Vector2(0.5f, 0f);
        dialoguePanelRect.pivot = new Vector2(0.5f, 0f);
        dialoguePanelRect.anchoredPosition = new Vector2(textRt.anchoredPosition.x, panelBottomY);
        dialoguePanelRect.sizeDelta = new Vector2(panelW, panelH);

        if (!dialoguePanelObj.activeSelf)
            dialoguePanelObj.SetActive(true);

        // Posisikan tombol "Lewati" tepat di kanan atas di atas panel dialog
        if (skipButtonRect != null)
        {
            skipButtonRect.anchorMin = new Vector2(0.5f, 0f);
            skipButtonRect.anchorMax = new Vector2(0.5f, 0f);
            skipButtonRect.pivot = new Vector2(1f, 0f);
            skipButtonRect.anchoredPosition = new Vector2(
                textRt.anchoredPosition.x + panelW * 0.5f,
                panelBottomY + panelH + 10f
            );
        }

        // Posisikan Text_TapToContinue di kiri atas di atas panel dialog, sejajar dengan tombol Skip Dialog
        if (tapContinueText != null)
        {
            RectTransform tapRt = tapContinueText.rectTransform;
            tapRt.anchorMin = new Vector2(0.5f, 0f);
            tapRt.anchorMax = new Vector2(0.5f, 0f);
            tapRt.pivot = new Vector2(0f, 0f);
            tapRt.sizeDelta = new Vector2(tapRt.sizeDelta.x > 100f ? tapRt.sizeDelta.x : 640f, 48f);
            tapRt.anchoredPosition = new Vector2(
                textRt.anchoredPosition.x - panelW * 0.5f,
                panelBottomY + panelH + 10f
            );
            tapContinueText.alignment = TextAnchor.MiddleLeft;
        }
    }

    private void SetCutsceneTextRaisedForChoices(bool raised, float choicesTopY = 222f)
    {
        if (cutsceneText == null) return;
        RectTransform rt = cutsceneText.rectTransform;
        if (!hasSavedCutsceneTextPos)
        {
            originalCutsceneTextPos = rt.anchoredPosition;
            hasSavedCutsceneTextPos = true;
        }

        if (raised)
        {
            // Posisikan pertanyaan NPC tepat 16px di atas tombol jawaban, keduanya di dalam Panel_DialogueBackground
            rt.anchoredPosition = new Vector2(originalCutsceneTextPos.x, choicesTopY + 16f);
        }
        else
        {
            rt.anchoredPosition = originalCutsceneTextPos;
        }

        if (cutsceneText.gameObject.activeSelf)
        {
            SyncDialoguePanelAndSkipButton(true);
        }
    }

    private void UpdateSkipButtonPosition(bool choicesVisible, float choicesTopY = 222f)
    {
        if (skipButtonRect == null) return;
        if (cutsceneText != null && cutsceneText.gameObject.activeSelf)
        {
            SyncDialoguePanelAndSkipButton(true);
            return;
        }

        // Fallback saat panel belum aktif: kanan atas area panel dialog default
        skipButtonRect.anchorMin = new Vector2(0.5f, 0f);
        skipButtonRect.anchorMax = new Vector2(0.5f, 0f);
        skipButtonRect.pivot = new Vector2(1f, 0f);
        skipButtonRect.anchoredPosition = new Vector2(770f, 180f);
    }
}


// =============================================================
// CUTSCENE STEP
// =============================================================

[System.Serializable]
public class CutsceneStep
{
    // =========================================================
    // TIMING
    // =========================================================

    [Header("TIMING")]

    [Tooltip("Waktu tunggu sebelum Step dimulai.")]
    public float delay = 0f;


    // =========================================================
    // CAMERA
    // =========================================================

    [Header("CAMERA")]

    [Tooltip(
        "Target yang dilihat camera pada Step ini. " +
        "Kosongkan jika camera tidak bergerak."
    )]
    public Transform cameraTarget;

    [Tooltip("Durasi camera bergerak menuju target.")]
    public float cameraMoveDuration = 1f;


    // =========================================================
    // AUDIO
    // =========================================================

    [Header("AUDIO")]

    [Tooltip(
        "Audio yang dimainkan ketika Step dimulai."
    )]
    public AudioClip audioClip;

    [Tooltip("Volume audio Step.")]
    [Range(0f, 1f)]
    public float audioVolume = 1f;

    [Tooltip("Jika aktif, audio akan loop.")]
    public bool loopAudio = false;

    [Tooltip("Jika aktif, audio dihentikan pada akhir Step.")]
    public bool stopAudio = false;


    // =========================================================
    // TEXT
    // =========================================================

    [Header("TEXT")]

    [Tooltip(
        "Text/narasi Step ini. Kosongkan jika tidak membutuhkan text."
    )]
    [TextArea(2, 5)]
    public string message;

    [Tooltip("Centang jika pesan Step ini diucapkan oleh lawan bicara / Petugas / NPC (warna Oranye). Kosongkan untuk teks Player (warna Putih).")]
    public bool isNpcSpeaker = false;

    [Tooltip("Kecepatan typing text.")]
    public float typingSpeed = 0.05f;

    [Tooltip(
        "Jika aktif, text disembunyikan setelah Step selesai."
    )]
    public bool clearText = false;


    // =========================================================
    // EYE BLINK
    // =========================================================

    [Header("EYE BLINK")]

    [Tooltip("Aktifkan kedipan pada Step ini.")]
    public bool useBlink = false;

    [Tooltip(
        "CanvasGroup EyeBlinkOverlay untuk menutup mata."
    )]
    public CanvasGroup eyeBlinkOverlay;

    [Tooltip("Durasi mata menutup.")]
    public float blinkCloseDuration = 0.8f;

    [Tooltip("Durasi mata tetap tertutup.")]
    public float eyesClosedDuration = 0.3f;

    [Tooltip("Durasi mata membuka kembali.")]
    public float blinkOpenDuration = 0.8f;

    [Tooltip("Gunakan transisi smooth.")]
    public bool smoothBlink = true;


    // =========================================================
    // OBJECTS DURING BLINK
    // =========================================================

    [Header("OBJECTS DURING BLINK")]

    [Tooltip(
        "Object yang muncul ketika mata tertutup."
    )]
    public List<GameObject> objectsToShow =
        new List<GameObject>();

    [Tooltip(
        "Object yang hilang ketika mata tertutup."
    )]
    public List<GameObject> objectsToHide =
        new List<GameObject>();


    // =========================================================
    // DIALOGUE CHOICES (2 OPSI)
    // =========================================================

    [Header("DIALOGUE CHOICES (2 OPSI)")]

    [Tooltip("Aktifkan 2 tombol pilihan dialog setelah pesan Step ini selesai diketik.")]
    public bool hasChoices = false;

    [Tooltip("Teks tombol Pilihan A.")]
    public string choiceAText = "";

    [Tooltip("Balasan teks jika pemain memilih Pilihan A.")]
    [TextArea(2, 4)]
    public string choiceAReply = "";

    [Tooltip("Teks tombol Pilihan B.")]
    public string choiceBText = "";

    [Tooltip("Balasan teks jika pemain memilih Pilihan B.")]
    [TextArea(2, 4)]
    public string choiceBReply = "";

    [Tooltip("Lama (detik) balasan pilihan ditahan sebelum lanjut ke Step berikutnya.")]
    public float choiceReplyHoldDuration = 2.5f;

    [Tooltip("Centang jika balasan pilihan (choiceAReply/choiceBReply) diucapkan oleh lawan bicara / Petugas / NPC (warna Oranye).")]
    public bool isChoiceReplyNpc = true;


    // =========================================================
    // HOLD
    // =========================================================

    [Header("HOLD")]

    [Tooltip(
        "Berapa lama Step ditahan setelah semua proses selesai."
    )]
    public float holdDuration = 0f;
    
}