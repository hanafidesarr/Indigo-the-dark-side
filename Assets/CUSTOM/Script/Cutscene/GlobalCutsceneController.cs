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

    [Tooltip(
        "Typing speed default jika Step tidak memiliki speed sendiri."
    )]
    public float defaultTypingSpeed = 0.05f;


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
    private Font defaultCutsceneFont;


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
            else if (isPlaying || (steps != null && steps.Count > 0))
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
            playerController.locked = true;

            playerController.m_running = false;

            if (playerController.m_runArrownImage != null)
            {
                playerController.m_runArrownImage.SetActive(false);
            }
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
        // PLAY STEPS
        // =====================================================

        foreach (CutsceneStep step in steps)
        {
            yield return StartCoroutine(
                ExecuteStep(step)
            );
        }


        // =====================================================
        // HIDE CUTSCENE TEXT
        // =====================================================

        if (cutsceneText != null)
        {
            defaultCutsceneFont = cutsceneText.font;
            cutsceneText.text = "";
            cutsceneText.gameObject.SetActive(false);
        }


        // =====================================================
        // RESTORE CAMERA
        // =====================================================

        if (restoreCameraAfterCutscene &&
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

        if (GameControll.Instance != null)
        {
            GameControll.Instance.StartGameGameplay();
        }
        else
        {
            if (mobileController != null)
            {
                mobileController.SetActive(true);
            }

            if (lockPlayer &&
                playerController != null)
            {
                playerController.locked = false;
            }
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
            yield return new WaitForSeconds(
                step.delay
            );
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
        // HOLD
        // =====================================================

        if (step.holdDuration > 0f)
        {
            yield return new WaitForSeconds(
                step.holdDuration
            );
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
        cutsceneText.text = "";


        foreach (char c in message)
        {
            cutsceneText.text += c;

            yield return new WaitForSeconds(
                typingSpeed
            );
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
    // HOLD
    // =========================================================

    [Header("HOLD")]

    [Tooltip(
        "Berapa lama Step ditahan setelah semua proses selesai."
    )]
    public float holdDuration = 0f;
    
}