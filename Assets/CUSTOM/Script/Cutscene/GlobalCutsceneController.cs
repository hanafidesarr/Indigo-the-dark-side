using UnityEngine;
using UnityEngine.UI;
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

    [Tooltip("Jika nonaktif (default), teks dialog langsung tampil penuh tanpa efek typing.")]
    public bool enableTypingEffect = false;

    [Tooltip(
        "Typing speed default jika Step tidak memiliki speed sendiri."
    )]
    public float defaultTypingSpeed = 0.05f;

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
        if (choicePanelContainer != null)
        {
            choicePanelContainer.SetActive(false);
        }
        if (unlockedCursorForSkip && !Application.isMobilePlatform)
        {
            Cursor.lockState = cutscenePrevCursorLock;
            Cursor.visible = cutscenePrevCursorVisible;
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

        if (lockPlayer && playerController != null)
        {
            playerController.locked = false;
            playerController.lockMovementOnly = false;
        }

        if (choicePanelContainer != null)
        {
            choicePanelContainer.SetActive(false);
        }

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
                headerPrefix = "<color=#FFFFFF>" + speakerTag + "</color>\n";
                bodyToType = bodyToType.Substring(newlineIdx + 1);
                cutsceneText.text = headerPrefix;
            }
        }

        // Jika efek typing nonaktif atau kecepatan <= 0, tampilkan seluruh kalimat seketika
        if (skipRequested) yield break;
        if (!enableTypingEffect || typingSpeed <= 0f)
        {
            cutsceneText.text = headerPrefix + bodyToType;
            yield break;
        }

        float typingElapsed = 0f;
        foreach (char c in bodyToType)
        {
            if (skipRequested) yield break;
            cutsceneText.text += c;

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
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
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
        bg.color = new Color(0.06f, 0.06f, 0.08f, 0.90f);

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
        labelText.fontSize = 30;
        labelText.fontStyle = FontStyle.Bold;
        labelText.resizeTextForBestFit = true;
        labelText.resizeTextMinSize = 20;
        labelText.resizeTextMaxSize = 30;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.color = new Color(0.98f, 0.96f, 0.90f, 1f);
        labelText.raycastTarget = false;

        Shadow shadow = txtObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);

        return btn;
    }

    private IEnumerator ExecuteStepChoices(CutsceneStep step)
    {
        EnsureChoiceUI();
        if (choicePanelContainer == null || choiceAButton == null || choiceBButton == null)
            yield break;

        selectedChoiceIndex = -1;

        string textA = LocalizationManager.Get(string.IsNullOrEmpty(step.choiceAText) ? "Pilihan 1" : step.choiceAText);
        bool hasChoiceB = !string.IsNullOrEmpty(step.choiceBText);
        string textB = hasChoiceB ? LocalizationManager.Get(step.choiceBText) : "";

        if (choiceAButtonText != null) choiceAButtonText.text = "[1]  " + textA;
        if (choiceBButtonText != null) choiceBButtonText.text = hasChoiceB ? "[2]  " + textB : "";

        choiceAButton.gameObject.SetActive(true);
        choiceBButton.gameObject.SetActive(hasChoiceB);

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

        SetCutsceneTextRaisedForChoices(true);
        UpdateSkipButtonPosition(true);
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
            tapContinueText.text = LocalizationManager.Get("[ Ketuk layar untuk lanjut ▼ ]");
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
                tapContinueText.text = LocalizationManager.Get("[ Ketuk layar untuk lanjut ▼ ]");
                return;
            }
        }

        GameObject obj = new GameObject("Text_TapToContinue");
        obj.transform.SetParent(targetCanvas.transform, false);

        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 16f);
        rt.sizeDelta = new Vector2(640f, 38f);

        tapContinueText = obj.AddComponent<Text>();
        tapContinueText.font = defaultCutsceneFont != null ? defaultCutsceneFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tapContinueText.fontSize = 22;
        tapContinueText.fontStyle = FontStyle.Italic;
        tapContinueText.alignment = TextAnchor.MiddleCenter;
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
        if (visible) EnsureTapPromptUI();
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
        skipButtonRect.pivot = new Vector2(0.5f, 0f);
        skipButtonRect.anchoredPosition = new Vector2(0f, 236f);
        skipButtonRect.sizeDelta = new Vector2(210f, 54f);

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

    private void SetCutsceneTextRaisedForChoices(bool raised)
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
            // Naikkan pertanyaan lawan bicara tepat di atas Panel_CutsceneChoices (yang berada di y=26..222)
            rt.anchoredPosition = new Vector2(originalCutsceneTextPos.x, Mathf.Max(originalCutsceneTextPos.y + 190f, 240f));
        }
        else
        {
            rt.anchoredPosition = originalCutsceneTextPos;
        }
    }

    private void UpdateSkipButtonPosition(bool choicesVisible)
    {
        if (skipButtonRect == null) return;
        // Saat pilihan tampil di bawah & pertanyaan naik ke atasnya, tombol Skip ikut naik rapi di atas pertanyaan
        skipButtonRect.anchoredPosition = choicesVisible ? new Vector2(0f, 445f) : new Vector2(0f, 236f);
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