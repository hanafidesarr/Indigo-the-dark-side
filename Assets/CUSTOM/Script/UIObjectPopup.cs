using UnityEngine;
// using TMPro;
using UnityEngine.UI;
using System.Collections;

public class UIObjectPopup : MonoBehaviour
{
    public static UIObjectPopup instance;

    public CanvasGroup panelGroup;

    // public TextMeshProUGUI titleText;
    // public TextMeshProUGUI descriptionText;
    // public TextMeshProUGUI playerText; // text player (paling bawah)

    public Text titleText;
    public Text descriptionText;
    public Text playerText;

    public Image objectImage;

    public float fadeDuration = 0.8f;

    [Header("Typewriter Settings")]
    public float typeSpeed = 0.05f;

    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip popupSound;

    public bool isShowing = false;

    [Header("Responsive Layout")]
    [Tooltip("Jika dicentang, menimpa posisi anak saat runtime. Matikan (default) agar posisi yang sudah di-bake & diedit di Scene View tetap dihormati.")]
    public bool autoResponsiveLayout = false;

    private Font defaultTitleFont;
    private Font defaultDescFont;
    private Font defaultPlayerFont;

    private string currentTitle = "";
    private string currentDescription = "";
    private string currentPlayerDialog = "";
    private Vector2Int lastScreenSize = Vector2Int.zero;
    private Rect lastSafeArea = Rect.zero;

    void Awake()
    {
        instance = this;
        isShowing = false;

        if (titleText != null) defaultTitleFont = titleText.font;
        if (descriptionText != null) defaultDescFont = descriptionText.font;
        if (playerText != null) defaultPlayerFont = playerText.font;

        if (autoResponsiveLayout)
        {
            ApplyResponsiveLayout();
        }

        if (panelGroup != null)
        {
            panelGroup.alpha = 0;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
            panelGroup.gameObject.SetActive(false);
        }
    }

    void OnRectTransformDimensionsChange()
    {
        if (!autoResponsiveLayout || !isActiveAndEnabled) return;
        if (lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height || lastSafeArea != Screen.safeArea)
        {
            ApplyResponsiveLayout();
        }
    }

    [ContextMenu("Apply Responsive Layout Now")]
    public void ApplyResponsiveLayout()
    {
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        lastSafeArea = Screen.safeArea;

        // 1. Pastikan CanvasScaler memakai ScaleWithScreenSize (bukan ConstantPixelSize yang bikin UI terpotong di HP 720p/ultra-wide)
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = GetComponentInParent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        Transform panelT = panelGroup != null ? panelGroup.transform : transform.Find("Panel");
        if (panelT == null) return;

        RectTransform panelRt = panelT as RectTransform;
        if (panelRt != null)
        {
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            panelRt.pivot = new Vector2(0.5f, 0.5f);
        }

        // 2. Hitung batas aman:
        //    - Safe Area HP (notch / punch-hole kamera, misal Redmi Note 7 19.5:9)
        //    - Border transparan ~7% di sekeliling sprite background panel (black_BG2.png)
        //    Semua konten (gambar, judul, deskripsi, tombol close) dipastikan berada DI DALAM area gelap background!
        float sw = Mathf.Max(1f, Screen.width);
        float sh = Mathf.Max(1f, Screen.height);
        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, sw, sh);

        float safeMinX = Mathf.Clamp01(safe.xMin / sw);
        float safeMaxX = Mathf.Clamp01(safe.xMax / sw);
        float safeMinY = Mathf.Clamp01(safe.yMin / sh);
        float safeMaxY = Mathf.Clamp01(safe.yMax / sh);

        // Margin minimal 10.5% kiri/kanan & 10% atas/bawah agar pasti masuk ke dalam kotak gelap black_BG2.png (border transparan ~7%)
        float left = Mathf.Clamp(Mathf.Max(safeMinX + 0.045f, 0.105f), 0.105f, 0.22f);
        float right = Mathf.Clamp(Mathf.Min(safeMaxX - 0.045f, 0.895f), 0.78f, 0.895f);
        float bottom = Mathf.Clamp(Mathf.Max(safeMinY + 0.045f, 0.105f), 0.105f, 0.22f);
        float top = Mathf.Clamp(Mathf.Min(safeMaxY - 0.045f, 0.895f), 0.78f, 0.895f);

        float usableW = Mathf.Max(0.4f, right - left);
        float usableH = Mathf.Max(0.4f, top - bottom);

        // 3. Kolom Kiri: Gambar Objek (terpusat rapi di dalam panel gelap, proporsional, tidak gepeng)
        if (objectImage != null)
        {
            RectTransform imgRt = objectImage.rectTransform;
            imgRt.anchorMin = new Vector2(left + usableW * 0.01f, bottom + usableH * 0.14f);
            imgRt.anchorMax = new Vector2(left + usableW * 0.40f, top - usableH * 0.10f);
            imgRt.offsetMin = Vector2.zero;
            imgRt.offsetMax = Vector2.zero;
            imgRt.pivot = new Vector2(0.5f, 0.5f);
            objectImage.preserveAspect = true;
        }

        // 4. Kolom Kanan: Title, Garis Pemisah (Line), dan Description Text (100% di dalam kotak background)
        float rightColStart = left + usableW * 0.44f;
        float rightColEnd = right - usableW * 0.01f;

        if (titleText != null)
        {
            RectTransform titleRt = titleText.rectTransform;
            titleRt.anchorMin = new Vector2(rightColStart, top - usableH * 0.19f);
            titleRt.anchorMax = new Vector2(rightColEnd - usableW * 0.11f, top - usableH * 0.04f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;
            titleRt.pivot = new Vector2(0f, 0.5f);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 20;
            titleText.resizeTextMaxSize = 46;
            titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleText.verticalOverflow = VerticalWrapMode.Truncate;
        }

        Transform lineT = panelT.Find("Line");
        if (lineT != null && lineT is RectTransform lineRt)
        {
            float lineY = top - usableH * 0.215f;
            lineRt.anchorMin = new Vector2(rightColStart, lineY);
            lineRt.anchorMax = new Vector2(rightColEnd, lineY);
            lineRt.pivot = new Vector2(0.5f, 0.5f);
            lineRt.anchoredPosition = Vector2.zero;
            lineRt.sizeDelta = new Vector2(0f, 4f);
        }

        if (descriptionText != null)
        {
            RectTransform descRt = descriptionText.rectTransform;
            descRt.anchorMin = new Vector2(rightColStart, bottom + usableH * 0.14f);
            descRt.anchorMax = new Vector2(rightColEnd, top - usableH * 0.25f);
            descRt.offsetMin = Vector2.zero;
            descRt.offsetMax = Vector2.zero;
            descRt.pivot = new Vector2(0f, 1f);
            descriptionText.alignment = TextAnchor.UpperLeft;
            descriptionText.resizeTextForBestFit = true;
            descriptionText.resizeTextMinSize = 18;
            descriptionText.resizeTextMaxSize = 34;
            descriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descriptionText.verticalOverflow = VerticalWrapMode.Truncate;
        }

        // 5. Tombol Close di pojok kanan atas di dalam kotak background
        Transform closeT = panelT.Find("Close button");
        if (closeT == null)
        {
            Button btn = panelT.GetComponentInChildren<Button>(true);
            if (btn != null) closeT = btn.transform;
        }
        if (closeT != null && closeT is RectTransform closeRt)
        {
            closeRt.anchorMin = new Vector2(right, top);
            closeRt.anchorMax = new Vector2(right, top);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-8f, -8f);
            closeRt.sizeDelta = new Vector2(76f, 76f);
        }

        // 6. Teks Monolog Player di bawah (di dalam kotak background, fallback bila UnifiedSubtitleUI tidak aktif)
        if (playerText != null)
        {
            RectTransform pRt = playerText.rectTransform;
            pRt.anchorMin = new Vector2(left + usableW * 0.02f, bottom);
            pRt.anchorMax = new Vector2(right - usableW * 0.02f, bottom + usableH * 0.12f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            pRt.pivot = new Vector2(0.5f, 0.5f);
            playerText.alignment = TextAnchor.MiddleCenter;
            playerText.resizeTextForBestFit = true;
            playerText.resizeTextMinSize = 18;
            playerText.resizeTextMaxSize = 32;
            playerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            playerText.verticalOverflow = VerticalWrapMode.Truncate;
        }
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += OnLanguageChanged;
        if (autoResponsiveLayout)
        {
            ApplyResponsiveLayout();
        }
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged()
    {
        if (!isShowing) return;
        if (autoResponsiveLayout)
        {
            ApplyResponsiveLayout();
        }

        ApplyFonts();
        if (titleText != null && !string.IsNullOrEmpty(currentTitle))
        {
            titleText.text = LocalizationManager.Get(currentTitle);
        }
        if (descriptionText != null && !string.IsNullOrEmpty(currentDescription))
        {
            descriptionText.text = LocalizationManager.Get(currentDescription);
        }
        if (!string.IsNullOrEmpty(currentPlayerDialog))
        {
            string localizedDialog = LocalizationManager.Get(currentPlayerDialog);
            UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
            if (unified != null)
            {
                unified.UpdateInspectPlayerDialogImmediate(localizedDialog);
            }
            else if (playerText != null)
            {
                playerText.text = localizedDialog;
            }
        }
    }

    private void ApplyFonts()
    {
        LocalizationManager.EnsureFontForLanguage(titleText, defaultTitleFont);
        LocalizationManager.EnsureFontForLanguage(descriptionText, defaultDescFont);
        LocalizationManager.EnsureFontForLanguage(playerText, defaultPlayerFont);
    }

    public void Show(string title, string description, string playerDialog, Sprite image)
    {
        gameObject.SetActive(true);
        isShowing = true;
        currentTitle = title ?? "";
        currentDescription = description ?? "";
        currentPlayerDialog = playerDialog ?? "";

        if (panelGroup != null)
        {
            panelGroup.gameObject.SetActive(true);
            panelGroup.alpha = 0;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
        }

        if (autoResponsiveLayout)
        {
            ApplyResponsiveLayout();
        }

        ApplyFonts();

        if (titleText != null)
            titleText.text = LocalizationManager.Get(title);
        if (descriptionText != null)
            descriptionText.text = LocalizationManager.Get(description);
        if (objectImage != null)
            objectImage.sprite = image;

        if (playerText != null)
            playerText.text = "";

        if (audioSource != null && popupSound != null)
        {
            audioSource.PlayOneShot(popupSound);
        }

        StopAllCoroutines();
        StartCoroutine(FadeIn());

        string localizedPlayerDialog = LocalizationManager.Get(playerDialog);
        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            if (playerText != null) playerText.gameObject.SetActive(false);
            unified.ShowInspectPlayerDialog(localizedPlayerDialog);
        }
        else if (playerText != null)
        {
            playerText.gameObject.SetActive(true);
            playerText.text = localizedPlayerDialog ?? "";
        }
    }

    public void Hide()
    {
        isShowing = false;
        UnifiedSubtitleUI unified = UnifiedSubtitleUI.GetOrFind();
        if (unified != null)
        {
            unified.HideInspectPlayerDialog();
        }
        StopAllCoroutines();
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeIn()
    {
        float time = 0;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            panelGroup.alpha = Mathf.Lerp(0, 1, time / fadeDuration);
            yield return null;
        }

        panelGroup.alpha = 1;
        panelGroup.interactable = true;
        panelGroup.blocksRaycasts = true;
    }

    IEnumerator FadeOut()
    {
        float time = 0;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            if (panelGroup != null)
            {
                panelGroup.alpha = Mathf.Lerp(1, 0, time / fadeDuration);
            }
            yield return null;
        }

        if (panelGroup != null)
        {
            panelGroup.alpha = 0;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
            panelGroup.gameObject.SetActive(false);
        }
    }

    IEnumerator TypePlayerText(string dialog)
    {
        playerText.text = "";

        foreach (char letter in dialog.ToCharArray())
        {
            playerText.text += letter;
            yield return new WaitForSeconds(typeSpeed);
        }
    }
}