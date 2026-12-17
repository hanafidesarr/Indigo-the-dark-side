using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Komponen teks papan petunjuk / peringatan 3D (World-Space Canvas UI.Text)
/// yang otomatis menerjemahkan teks ke Bahasa Indonesia, Inggris, dan Jepang
/// mengikuti LocalizationManager.CurrentLanguage. Semua teks dapat diedit langsung di Inspector!
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Text))]
public class LocalizedWorldSignText : MonoBehaviour
{
    [Header("=== TEKS PAPAN (EDITABLE PER BAHASA) ===")]
    [TextArea(1, 3)]
    public string textIndonesian = "DILARANG MASUK";

    [TextArea(1, 3)]
    public string textEnglish = "DO NOT ENTER";

    [TextArea(1, 3)]
    public string textJapanese = "立入禁止";

    private Text uiText;
    private Font defaultFont;

    private void Awake()
    {
        CacheComponents();
    }

    private void OnEnable()
    {
        CacheComponents();
        LocalizationManager.OnLanguageChanged += RefreshText;
        RefreshText();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshText;
    }

    private void OnValidate()
    {
        CacheComponents();
        RefreshText();
    }

    private void CacheComponents()
    {
        if (uiText == null) uiText = GetComponent<Text>();
        if (uiText != null && defaultFont == null) defaultFont = uiText.font;
    }

    public void RefreshText()
    {
        if (uiText == null) uiText = GetComponent<Text>();
        if (uiText == null) return;

        GameLanguage lang = Application.isPlaying
            ? LocalizationManager.CurrentLanguage
            : GameLanguage.Indonesian;

        switch (lang)
        {
            case GameLanguage.English:
                uiText.text = !string.IsNullOrEmpty(textEnglish) ? textEnglish : textIndonesian;
                if (defaultFont != null) uiText.font = defaultFont;
                break;

            case GameLanguage.Japanese:
                uiText.text = !string.IsNullOrEmpty(textJapanese) ? textJapanese : textEnglish;
                if (LocalizationManager.CJKFallbackFont != null)
                    uiText.font = LocalizationManager.CJKFallbackFont;
                break;

            case GameLanguage.Indonesian:
            default:
                uiText.text = textIndonesian;
                if (defaultFont != null) uiText.font = defaultFont;
                break;
        }
    }
}
