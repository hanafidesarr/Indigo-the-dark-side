using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Unified subtitle controller attached to CANVAS_NPC_SUBTITLE.
/// Unifies NPC Dialogue (orange + white + Next button), Player Monologues (white, auto-hide),
/// Item/Tip Notifications (white, auto-hide), and InspectableObject Player Thoughts (white, typewriter)
/// with FIFO queuing and priority protection — while 100% preserving Editor styling (font, color, size, position).
/// </summary>
public class UnifiedSubtitleUI : MonoBehaviour
{
    public static UnifiedSubtitleUI Instance { get; private set; }

    [Header("Scene UI References (Editable in Unity Editor)")]
    public Canvas subtitleCanvas;
    public GameObject containerObj;
    public Text npcSubtitleText;
    public Text playerSubtitleText;
    public GameObject nextButtonObj;
    public Text nextSubtitleText;

    private struct QueuedLine
    {
        public string text;
        public float duration;
    }

    private readonly Queue<QueuedLine> _playerQueue = new Queue<QueuedLine>();
    private Coroutine _queueRoutine;
    private Coroutine _pulseNextRoutine;
    private Coroutine _inspectTypeRoutine;

    private bool _isNpcActive = false;
    private bool _isInspectActive = false;
    private bool _isManualMonologueActive = false;
    private string _activeQueuedText = null;
    private string _lastQueuedText = null;

    private Font _editorNpcFont;
    private Font _editorPlayerFont;
    private Font _editorNextFont;

    public bool IsNpcDialogueActive => _isNpcActive;

    private void Awake()
    {
        Instance = this;
        AutoWireReferences();
        CacheEditorFonts();
        if (containerObj != null)
        {
            containerObj.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (subtitleCanvas != null)
        {
            bool isPaused = Time.timeScale == 0f ||
                (GameControll.Instance != null && GameControll.Instance.pausePanel != null && GameControll.Instance.pausePanel.activeInHierarchy);

            if (isPaused && subtitleCanvas.enabled)
            {
                subtitleCanvas.enabled = false;
            }
            else if (!isPaused && !subtitleCanvas.enabled)
            {
                subtitleCanvas.enabled = true;
            }
        }
    }

    /// <summary>
    /// Finds an active or inactive UnifiedSubtitleUI in the scene, or auto-attaches to CANVAS_NPC_SUBTITLE if present.
    /// </summary>
    public static UnifiedSubtitleUI GetOrFind()
    {
        if (Instance != null) return Instance;

        UnifiedSubtitleUI found = FindFirstObjectByType<UnifiedSubtitleUI>(FindObjectsInactive.Include);
        if (found != null)
        {
            Instance = found;
            found.AutoWireReferences();
            found.CacheEditorFonts();
            return found;
        }

        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allCanvases.Length; i++)
        {
            if (allCanvases[i] != null && allCanvases[i].gameObject.name == "CANVAS_NPC_SUBTITLE")
            {
                UnifiedSubtitleUI ui = allCanvases[i].gameObject.AddComponent<UnifiedSubtitleUI>();
                Instance = ui;
                return ui;
            }
        }

        return null;
    }

    public void AutoWireReferences()
    {
        if (subtitleCanvas == null) subtitleCanvas = GetComponent<Canvas>();

        if (containerObj == null)
        {
            Transform ct = transform.Find("Subtitle_TextOnly_Container");
            if (ct != null) containerObj = ct.gameObject;
        }

        if (containerObj != null)
        {
            if (npcSubtitleText == null)
            {
                Transform t = containerObj.transform.Find("Text_Warga_Orange");
                if (t != null) npcSubtitleText = t.GetComponent<Text>();
            }
            if (playerSubtitleText == null)
            {
                Transform t = containerObj.transform.Find("Text_Player_White");
                if (t != null) playerSubtitleText = t.GetComponent<Text>();
            }
            if (nextButtonObj == null)
            {
                Transform t = containerObj.transform.Find("Button_Next_Dialogue");
                if (t != null) nextButtonObj = t.gameObject;
            }
            if (nextSubtitleText == null && nextButtonObj != null)
            {
                Transform t = nextButtonObj.transform.Find("Text_Next");
                if (t != null) nextSubtitleText = t.GetComponent<Text>();
            }
        }
    }

    private void CacheEditorFonts()
    {
        if (_editorNpcFont == null && npcSubtitleText != null) _editorNpcFont = npcSubtitleText.font;
        if (_editorPlayerFont == null && playerSubtitleText != null) _editorPlayerFont = playerSubtitleText.font;
        if (_editorNextFont == null && nextSubtitleText != null) _editorNextFont = nextSubtitleText.font;
    }

    private void ApplyLanguageFontSafe(Text txt, Font editorFont)
    {
        if (txt == null) return;
        LocalizationManager.EnsureFontForLanguage(txt, editorFont);
    }

    private void EnsureCanvasAndContainerActive()
    {
        AutoWireReferences();
        CacheEditorFonts();
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (subtitleCanvas != null && !subtitleCanvas.gameObject.activeSelf)
            subtitleCanvas.gameObject.SetActive(true);
        if (containerObj != null && !containerObj.activeSelf)
            containerObj.SetActive(true);
    }

    // =========================================================================
    // 1. NPC DIALOGUE MODE (Highest Priority: Orange NPC + White Player + Next)
    // =========================================================================
    public void ShowNpcDialogue(string npcLine, string playerLine, string nextButtonLabel, UnityAction onNextClicked)
    {
        _isNpcActive = true;
        EnsureCanvasAndContainerActive();

        if (npcSubtitleText != null)
        {
            npcSubtitleText.gameObject.SetActive(true);
            npcSubtitleText.text = npcLine ?? "";
            ApplyLanguageFontSafe(npcSubtitleText, _editorNpcFont);
        }

        if (playerSubtitleText != null)
        {
            playerSubtitleText.gameObject.SetActive(true);
            playerSubtitleText.text = playerLine ?? "";
            ApplyLanguageFontSafe(playerSubtitleText, _editorPlayerFont);
        }

        if (nextButtonObj != null)
        {
            nextButtonObj.SetActive(true);
            Button btn = nextButtonObj.GetComponent<Button>();
            if (btn != null && onNextClicked != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(onNextClicked);
            }
        }

        if (nextSubtitleText != null)
        {
            nextSubtitleText.text = string.IsNullOrEmpty(nextButtonLabel) ? "Next ▶" : nextButtonLabel;
            ApplyLanguageFontSafe(nextSubtitleText, _editorNextFont);
        }

        if (_pulseNextRoutine != null) StopCoroutine(_pulseNextRoutine);
        _pulseNextRoutine = StartCoroutine(PulseNextRoutine());
    }

    public void HideNpcDialogue()
    {
        _isNpcActive = false;

        if (_pulseNextRoutine != null)
        {
            StopCoroutine(_pulseNextRoutine);
            _pulseNextRoutine = null;
        }
        if (nextSubtitleText != null)
        {
            CanvasGroup cg = nextSubtitleText.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
        }

        if (_isInspectActive || _isManualMonologueActive)
        {
            return;
        }

        if (_playerQueue.Count > 0)
        {
            EnsureQueueProcessorRunning();
        }
        else if (containerObj != null)
        {
            containerObj.SetActive(false);
        }
    }

    private IEnumerator PulseNextRoutine()
    {
        if (nextSubtitleText == null) yield break;
        CanvasGroup cg = nextSubtitleText.GetComponent<CanvasGroup>();
        if (cg == null) cg = nextSubtitleText.gameObject.AddComponent<CanvasGroup>();

        while (_isNpcActive)
        {
            if (cg != null) cg.alpha = 0.55f + Mathf.PingPong(Time.time * 2.2f, 0.45f);
            yield return null;
        }
        if (cg != null) cg.alpha = 1f;
    }

    // =========================================================================
    // 2. INSPECTABLE OBJECT PLAYER THOUGHT MODE (White Player Text, Instant)
    // =========================================================================
    public void ShowInspectPlayerDialog(string dialog, float typeSpeed = 0f)
    {
        if (string.IsNullOrEmpty(dialog))
        {
            HideInspectPlayerDialog();
            return;
        }

        _isInspectActive = true;
        if (_isNpcActive) return;

        EnsureCanvasAndContainerActive();
        SetPlayerOnlyVisualState();

        if (_inspectTypeRoutine != null)
        {
            StopCoroutine(_inspectTypeRoutine);
            _inspectTypeRoutine = null;
        }

        if (playerSubtitleText != null)
        {
            playerSubtitleText.text = dialog;
            ApplyLanguageFontSafe(playerSubtitleText, _editorPlayerFont);
        }
    }

    public void UpdateInspectPlayerDialogImmediate(string dialog)
    {
        if (!_isInspectActive || _isNpcActive) return;
        if (_inspectTypeRoutine != null)
        {
            StopCoroutine(_inspectTypeRoutine);
            _inspectTypeRoutine = null;
        }
        if (playerSubtitleText != null)
        {
            playerSubtitleText.text = dialog ?? "";
            ApplyLanguageFontSafe(playerSubtitleText, _editorPlayerFont);
        }
    }

    public void HideInspectPlayerDialog()
    {
        _isInspectActive = false;

        if (_inspectTypeRoutine != null)
        {
            StopCoroutine(_inspectTypeRoutine);
            _inspectTypeRoutine = null;
        }

        if (_isNpcActive || _isManualMonologueActive) return;

        if (playerSubtitleText != null) playerSubtitleText.text = "";

        if (_playerQueue.Count > 0)
        {
            EnsureQueueProcessorRunning();
        }
        else if (containerObj != null)
        {
            containerObj.SetActive(false);
        }
    }

    private IEnumerator TypeInspectTextRoutine(string dialog, float speed)
    {
        if (playerSubtitleText == null) yield break;

        playerSubtitleText.text = "";
        ApplyLanguageFontSafe(playerSubtitleText, _editorPlayerFont);

        // Pre-check Japanese font using full string before typing
        if (LocalizationManager.IsJapanese && LocalizationManager.ContainsCJK(dialog) && LocalizationManager.CJKFallbackFont != null)
        {
            playerSubtitleText.font = LocalizationManager.CJKFallbackFont;
        }

        for (int i = 0; i < dialog.Length; i++)
        {
            if (!_isInspectActive || _isNpcActive) yield break;
            playerSubtitleText.text += dialog[i];
            yield return new WaitForSeconds(speed);
        }
        _inspectTypeRoutine = null;
    }

    // =========================================================================
    // 3. MANUAL PLAYER MONOLOGUE MODE (Scripted story beats until Hide called)
    // =========================================================================
    public void ShowPlayerMonologueImmediate(string text)
    {
        _isManualMonologueActive = true;
        if (_isNpcActive || _isInspectActive) return;

        EnsureCanvasAndContainerActive();
        SetPlayerOnlyVisualState();

        if (playerSubtitleText != null)
        {
            playerSubtitleText.text = text ?? "";
            ApplyLanguageFontSafe(playerSubtitleText, _editorPlayerFont);
        }
    }

    public void HidePlayerMonologueImmediate()
    {
        _isManualMonologueActive = false;
        if (_isNpcActive || _isInspectActive) return;

        if (playerSubtitleText != null) playerSubtitleText.text = "";

        if (_playerQueue.Count > 0)
        {
            EnsureQueueProcessorRunning();
        }
        else if (containerObj != null)
        {
            containerObj.SetActive(false);
        }
    }

    // =========================================================================
    // 4. QUEUED PLAYER SUBTITLE MODE (FIFO Queue: Prologue Auto-Monologues + Item Tips)
    // =========================================================================
    public void EnqueuePlayerSubtitle(string text, float duration)
    {
        if (string.IsNullOrEmpty(text)) return;

        // Avoid duplicate spam if identical line is already showing or last in queue
        if (text == _activeQueuedText || (_playerQueue.Count > 0 && text == _lastQueuedText))
            return;

        _lastQueuedText = text;
        _playerQueue.Enqueue(new QueuedLine
        {
            text = text,
            duration = Mathf.Max(0.8f, duration)
        });

        EnsureQueueProcessorRunning();
    }

    private void EnsureQueueProcessorRunning()
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (_queueRoutine == null)
        {
            _queueRoutine = StartCoroutine(ProcessPlayerQueueRoutine());
        }
    }

    private IEnumerator ProcessPlayerQueueRoutine()
    {
        while (_playerQueue.Count > 0)
        {
            // Wait if higher-priority UI (NPC dialogue, Inspect popup, or manual scripted beat) is active
            while (_isNpcActive || _isInspectActive || _isManualMonologueActive)
            {
                yield return null;
            }

            QueuedLine next = _playerQueue.Dequeue();
            if (_playerQueue.Count == 0) _lastQueuedText = null;
            _activeQueuedText = next.text;

            EnsureCanvasAndContainerActive();
            SetPlayerOnlyVisualState();

            if (playerSubtitleText != null)
            {
                playerSubtitleText.text = next.text;
                ApplyLanguageFontSafe(playerSubtitleText, _editorPlayerFont);
            }

            float elapsed = 0f;
            while (elapsed < next.duration)
            {
                // If interrupted by NPC dialogue, Inspect popup, or manual beat, pause wait cleanly
                if (_isNpcActive || _isInspectActive || _isManualMonologueActive)
                {
                    break;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            _activeQueuedText = null;

            // Brief breath between queued lines if more are waiting
            if (_playerQueue.Count > 0 && !_isNpcActive && !_isInspectActive && !_isManualMonologueActive)
            {
                yield return new WaitForSeconds(0.15f);
            }
        }

        _queueRoutine = null;

        if (!_isNpcActive && !_isInspectActive && !_isManualMonologueActive)
        {
            if (playerSubtitleText != null) playerSubtitleText.text = "";
            if (containerObj != null) containerObj.SetActive(false);
        }
    }

    private void SetPlayerOnlyVisualState()
    {
        if (npcSubtitleText != null)
        {
            npcSubtitleText.text = "";
            npcSubtitleText.gameObject.SetActive(false);
        }
        if (nextButtonObj != null)
        {
            nextButtonObj.SetActive(false);
        }
        if (playerSubtitleText != null)
        {
            playerSubtitleText.gameObject.SetActive(true);
        }
    }
}
