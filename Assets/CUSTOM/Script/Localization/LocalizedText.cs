using System;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Text))]
public class LocalizedText : MonoBehaviour
{
    [Tooltip("Optional custom key. If empty, the component uses the initial text as the dictionary key.")]
    [SerializeField] private string localizationKey = "";

    private Text uiText;
    private string originalText;
    private Font originalFont;
    private bool initialized = false;

    private static Font _cjkFallbackFont;

    private static Font CJKFallbackFont
    {
        get
        {
            if (_cjkFallbackFont == null)
            {
                string[] fontNames = new string[] 
                { 
                    "Hiragino Sans", 
                    "Meiryo", 
                    "Yu Gothic", 
                    "MS Gothic", 
                    "Noto Sans CJK JP", 
                    "DroidSansFallback", 
                    "Arial" 
                };
                _cjkFallbackFont = Font.CreateDynamicFontFromOSFont(fontNames, 20);
                if (_cjkFallbackFont == null)
                {
                    _cjkFallbackFont = Resources.GetBuiltinResource<Font>("Arial.font");
                }
            }
            return _cjkFallbackFont;
        }
    }

    private void Awake()
    {
        InitializeIfNeeded();
    }

    public void InitializeIfNeeded()
    {
        if (initialized && uiText != null) return;

        if (uiText == null) uiText = GetComponent<Text>();
        if (uiText != null)
        {
            originalFont = uiText.font;

            if (string.IsNullOrEmpty(originalText) && !string.IsNullOrEmpty(uiText.text))
            {
                originalText = uiText.text;
            }

            if (string.IsNullOrEmpty(localizationKey) && !string.IsNullOrEmpty(originalText))
            {
                localizationKey = originalText.Trim();
            }
        }
        initialized = true;
    }

    private void OnEnable()
    {
        InitializeIfNeeded();
        LocalizationManager.OnLanguageChanged += UpdateText;
        UpdateText();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= UpdateText;
    }

    public void UpdateText()
    {
        InitializeIfNeeded();

        if (uiText == null) uiText = GetComponent<Text>();
        if (uiText == null) return;

        string keyToUse = !string.IsNullOrEmpty(localizationKey) ? localizationKey : originalText;
        if (string.IsNullOrEmpty(keyToUse)) return;

        // 1. Manage Japanese font fallback
        if (LocalizationManager.IsJapanese)
        {
            if (CJKFallbackFont != null)
            {
                uiText.font = CJKFallbackFont;
            }
        }
        else
        {
            if (originalFont != null && uiText.font != originalFont)
            {
                uiText.font = originalFont;
            }
        }

        // 2. Resolve translation (with auto-translate fallback if unknown)
        if (LocalizationManager.HasTranslation(keyToUse))
        {
            uiText.text = LocalizationManager.Get(keyToUse, originalText ?? keyToUse);
        }
        else
        {
            uiText.text = LocalizationManager.GetWithAutoTranslate(keyToUse, updatedResult =>
            {
                if (this != null && uiText != null && !string.IsNullOrEmpty(updatedResult))
                {
                    uiText.text = updatedResult;
                }
            });
        }
    }

    public void SetKey(string newKey)
    {
        if (string.IsNullOrEmpty(newKey)) return;

        InitializeIfNeeded();
        localizationKey = newKey.Trim();

        if (string.IsNullOrEmpty(originalText))
        {
            originalText = newKey;
        }

        UpdateText();
    }
}
