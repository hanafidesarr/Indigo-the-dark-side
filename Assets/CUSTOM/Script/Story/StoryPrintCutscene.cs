using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Komponen cutscene teks ketik layar penuh bergaya persis seperti StartCutscenePrint awal game.
/// Dapat dipasang pada hasil duplikat StartCutscenePrint agar teks, gambar background,
/// kecepatan ketik, dan suara ketik 100% bisa diedit langsung di Unity Inspector.
/// </summary>
public class StoryPrintCutscene : MonoBehaviour
{
    [Header("=== KONTEN CUTSCENE (EDITABLE DI INSPECTOR) ===")]
    [Tooltip("Teks narasi yang akan diketik di layar cutscene.")]
    [TextArea(6, 20)]
    public string cutsceneText =
        "Anwar masuk ke dalam rumah Pak Kepala Desa, membersihkan diri dari debu dan lumpur hutan.\n\n" +
        "Sambil menyantap hidangan hangat, Anwar menceritakan seluruh kejadian yang dialaminya di rimba — " +
        "mulai dari sinyal HT yang terputus, Pak Bayu yang tertimbun longsor, tangisan anak kecil di bibir jurang, " +
        "hingga dirinya terbangun di desa ini.\n\n" +
        "Tak terasa waktu berlalu... malam pun menyelimuti Desa Sei Gambut.";

    [Tooltip("Opsional: Gambar background cutscene. Kosongkan jika ingin latar warna solid (Background Color).")]
    public Sprite backgroundImage;

    [Tooltip("Warna background panel (hitam jika tanpa gambar, atau putih/gelap sebagai tint jika memakai Background Image).")]
    public Color backgroundColor = Color.black;

    [Header("=== PENGATURAN TYPING & AUDIO ===")]
    [Tooltip("Kecepatan ketik per karakter (detik).")]
    public float printSpeed = 0.045f;
    public AudioClip[] printSounds;
    public AudioClip printSpaceSound;
    [Range(0f, 1f)]
    public float audioVolume = 0.7f;

    [Header("=== REFERENSI UI (AUTO-TERISI DARI STARTCUTSCENEPRINT) ===")]
    public Image backgroundImageUI;
    public Text printTextArea;
    public Button skipTypingButton;
    public Button continueButton;

    [Header("=== EVENTS ===")]
    public UnityEvent onCutsceneFinished = new UnityEvent();

    public bool IsPlaying { get; private set; }

    private Coroutine _printRoutine;
    private bool _skipTypingRequested;
    private bool _finishRequested;
    private AudioSource _audioSource;
    private CursorLockMode _prevCursorLock;
    private bool _prevCursorVisible;

    private void AutoWireReferences()
    {
        if (backgroundImageUI == null)
            backgroundImageUI = GetComponent<Image>();

        if (printTextArea == null)
        {
            Transform t = transform.Find("PrintText");
            if (t != null) printTextArea = t.GetComponent<Text>();
        }

        if (continueButton == null)
        {
            Transform t = transform.Find("SkipCutsceneButton");
            if (t != null) continueButton = t.GetComponent<Button>();
        }

        if (skipTypingButton == null)
        {
            Transform t = transform.Find("Button_SkipTyping");
            if (t != null) skipTypingButton = t.GetComponent<Button>();
        }

        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
            }
        }
    }

    public void PlayCutscene()
    {
        AutoWireReferences();

        if (IsPlaying && _printRoutine != null)
        {
            StopCoroutine(_printRoutine);
        }

        // Terapkan gambar background atau warna solid dari Inspector
        if (backgroundImageUI != null)
        {
            backgroundImageUI.sprite = backgroundImage;
            if (backgroundImage != null)
            {
                backgroundImageUI.color = (backgroundColor == Color.black) ? Color.white : backgroundColor;
                backgroundImageUI.preserveAspect = false;
            }
            else
            {
                backgroundImageUI.color = backgroundColor;
            }
        }

        // Pastikan tampil paling depan di Canvas
        transform.SetAsLastSibling();
        gameObject.SetActive(true);

        if (skipTypingButton != null)
        {
            skipTypingButton.onClick.RemoveAllListeners();
            skipTypingButton.onClick.AddListener(SkipTyping);
            skipTypingButton.gameObject.SetActive(true);
        }

        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(FinishCutscene);
            continueButton.gameObject.SetActive(false);
        }

        if (!Application.isMobilePlatform)
        {
            _prevCursorLock = Cursor.lockState;
            _prevCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        IsPlaying = true;
        _skipTypingRequested = false;
        _finishRequested = false;
        _printRoutine = StartCoroutine(PrintRoutine());
    }

    public void SkipTyping()
    {
        _skipTypingRequested = true;
    }

    public void FinishCutscene()
    {
        _finishRequested = true;
    }

    private IEnumerator PrintRoutine()
    {
        string fullText = string.IsNullOrEmpty(cutsceneText) ? "" : LocalizationManager.Get(cutsceneText);

        if (printTextArea != null)
        {
            printTextArea.text = "";
            printTextArea.gameObject.SetActive(true);
        }

        float delay = Mathf.Max(0.01f, printSpeed);

        for (int i = 0; i < fullText.Length; i++)
        {
            if (_finishRequested) break;

            if (_skipTypingRequested)
            {
                if (printTextArea != null) printTextArea.text = fullText;
                break;
            }

            if (printTextArea != null)
                printTextArea.text += fullText[i];

            PlayTypeSound(fullText[i]);

            float t = 0f;
            while (t < delay)
            {
                if (_skipTypingRequested || _finishRequested) break;
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                {
                    _skipTypingRequested = true;
                    break;
                }
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        if (!_finishRequested)
        {
            if (printTextArea != null) printTextArea.text = fullText;
            if (skipTypingButton != null) skipTypingButton.gameObject.SetActive(false);
            if (continueButton != null) continueButton.gameObject.SetActive(true);

            // Tunggu sampai Player menekan tombol Lanjut / SkipCutsceneButton (atau Space/Enter)
            while (!_finishRequested)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                {
                    _finishRequested = true;
                    break;
                }
                yield return null;
            }
        }

        if (!Application.isMobilePlatform)
        {
            Cursor.lockState = _prevCursorLock;
            Cursor.visible = _prevCursorVisible;
        }

        IsPlaying = false;
        _printRoutine = null;
        gameObject.SetActive(false);
        onCutsceneFinished?.Invoke();
    }

    private void PlayTypeSound(char c)
    {
        if (_audioSource == null) return;
        if (c == ' ' || c == '\n')
        {
            if (printSpaceSound != null)
                _audioSource.PlayOneShot(printSpaceSound, audioVolume * 0.6f);
        }
        else if (printSounds != null && printSounds.Length > 0)
        {
            AudioClip clip = printSounds[Random.Range(0, printSounds.Length)];
            if (clip != null)
                _audioSource.PlayOneShot(clip, audioVolume * 0.55f);
        }
    }
}
