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
    private bool initialized = false;

    private void Awake()
    {
        InitializeIfNeeded();
    }

    private void InitializeIfNeeded()
    {
        if (initialized) return;

        uiText = GetComponent<Text>();
        if (uiText != null)
        {
            originalText = uiText.text;
            if (string.IsNullOrEmpty(localizationKey))
            {
                localizationKey = originalText?.Trim() ?? "";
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
        if (uiText == null) uiText = GetComponent<Text>();
        if (uiText == null) return;

        string keyToUse = !string.IsNullOrEmpty(localizationKey) ? localizationKey : originalText;
        if (!string.IsNullOrEmpty(keyToUse))
        {
            uiText.text = LocalizationManager.Get(keyToUse, originalText);
        }
    }

    public void SetKey(string newKey)
    {
        localizationKey = newKey;
        UpdateText();
    }
}
