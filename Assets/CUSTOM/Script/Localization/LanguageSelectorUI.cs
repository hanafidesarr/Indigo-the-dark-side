using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LanguageSelectorUI : MonoBehaviour
{
    [Header("UI Elements")]
    public Text languageTitleText;
    public Button englishButton;
    public Button indonesianButton;
    public Button japaneseButton;
    public Text englishButtonText;
    public Text indonesianButtonText;
    public Text japaneseButtonText;

    [Header("Styling")]
    public Color activeTextColor = new Color(1f, 0.85f, 0.2f, 1f);       // Bright Gold
    public Color inactiveTextColor = new Color(0.55f, 0.55f, 0.55f, 1f);   // Dim Grey
    public Color activeImageColor = Color.white;
    public Color inactiveImageColor = new Color(0.6f, 0.6f, 0.6f, 0.75f);

    private AudioSource clickAudioSource;

    private void Awake()
    {
        EnsureUIConstructed();
    }

    private void Start()
    {
        // Locate audio click sound if in scene
        var audioObj = GameObject.Find("Audio Click Button");
        if (audioObj != null)
        {
            clickAudioSource = audioObj.GetComponent<AudioSource>();
        }

        if (englishButton != null)
        {
            englishButton.onClick.RemoveAllListeners();
            englishButton.onClick.AddListener(SelectEnglish);
        }

        if (indonesianButton != null)
        {
            indonesianButton.onClick.RemoveAllListeners();
            indonesianButton.onClick.AddListener(SelectIndonesian);
        }

        if (japaneseButton != null)
        {
            japaneseButton.onClick.RemoveAllListeners();
            japaneseButton.onClick.AddListener(SelectJapanese);
        }

        UpdateVisuals();
        LocalizationManager.OnLanguageChanged += UpdateVisuals;
    }

    private void OnDestroy()
    {
        LocalizationManager.OnLanguageChanged -= UpdateVisuals;
    }

    public void SelectEnglish()
    {
        PlayClickSound();
        LocalizationManager.SetLanguage(GameLanguage.English);
        UpdateVisuals();
    }

    public void SelectIndonesian()
    {
        PlayClickSound();
        LocalizationManager.SetLanguage(GameLanguage.Indonesian);
        UpdateVisuals();
    }

    public void SelectJapanese()
    {
        PlayClickSound();
        LocalizationManager.SetLanguage(GameLanguage.Japanese);
        UpdateVisuals();
    }

    private void PlayClickSound()
    {
        if (clickAudioSource != null)
        {
            clickAudioSource.Play();
        }
    }

    public void UpdateVisuals()
    {
        GameLanguage lang = LocalizationManager.CurrentLanguage;

        if (languageTitleText != null)
        {
            languageTitleText.text = LocalizationManager.Get("LANGUAGE");
        }

        UpdateButtonState(englishButton, englishButtonText, lang == GameLanguage.English, "ENGLISH");
        UpdateButtonState(indonesianButton, indonesianButtonText, lang == GameLanguage.Indonesian, "INDONESIA");
        UpdateButtonState(japaneseButton, japaneseButtonText, lang == GameLanguage.Japanese, "日本語");
    }

    private void UpdateButtonState(Button btn, Text txt, bool isActive, string label)
    {
        if (txt != null)
        {
            txt.color = isActive ? activeTextColor : inactiveTextColor;
            txt.text = label;
        }

        if (btn != null)
        {
            var img = btn.GetComponent<Image>();
            if (img != null) img.color = isActive ? activeImageColor : inactiveImageColor;
            btn.transform.localScale = isActive ? new Vector3(1.04f, 1.04f, 1f) : Vector3.one;
        }
    }

    /// <summary>
    /// Constructs or binds Language UI inside Options -> Settings if not pre-assigned in scene hierarchy.
    /// </summary>
    public void EnsureUIConstructed()
    {
        Transform settingsTrans = transform;
        if (!settingsTrans.name.Contains("Settings") && settingsTrans.parent != null)
        {
            var s = settingsTrans.parent.Find("Settings");
            if (s != null) settingsTrans = s;
        }

        // 1. Ensure Language Title Text under Settings/Title
        Transform titleParent = settingsTrans.Find("Title");
        if (titleParent != null && languageTitleText == null)
        {
            Transform existingLangTitle = titleParent.Find("LanguageTitle");
            if (existingLangTitle == null)
            {
                Transform volTitle = titleParent.Find("VolumeTitle");
                if (volTitle != null)
                {
                    GameObject langTitleObj = Instantiate(volTitle.gameObject, titleParent);
                    langTitleObj.name = "LanguageTitle";
                    RectTransform rt = langTitleObj.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0f, 0.5f);
                    rt.anchorMax = new Vector2(0f, 0.5f);
                    rt.anchoredPosition = new Vector2(419f, -64f);
                    rt.sizeDelta = new Vector2(468f, 101f);

                    languageTitleText = langTitleObj.GetComponent<Text>();
                    if (languageTitleText != null)
                    {
                        languageTitleText.text = LocalizationManager.Get("LANGUAGE");
                    }

                    // Remove cloned children if any
                    for (int i = langTitleObj.transform.childCount - 1; i >= 0; i--)
                    {
                        Destroy(langTitleObj.transform.GetChild(i).gameObject);
                    }
                }
            }
            else
            {
                languageTitleText = existingLangTitle.GetComponent<Text>();
            }
        }

        // 2. Ensure Language Buttons container under Settings
        Transform buttonsContainer = settingsTrans.Find("LanguageButtons");
        if (buttonsContainer == null)
        {
            GameObject containerObj = new GameObject("LanguageButtons", typeof(RectTransform));
            containerObj.transform.SetParent(settingsTrans, false);
            RectTransform containerRt = containerObj.GetComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(0.073f, 0.05f);
            containerRt.anchorMax = new Vector2(0.9135f, 0.28f);
            containerRt.anchoredPosition = Vector2.zero;
            containerRt.sizeDelta = Vector2.zero;
            containerRt.pivot = new Vector2(0.5f, 0.5f);

            // Fetch reference template from ApplyButton for button frame and font
            Button refButton = null;
            Transform applyBtn = settingsTrans.parent != null ? settingsTrans.parent.Find("ApplyButton") : null;
            if (applyBtn != null) refButton = applyBtn.GetComponent<Button>();

            Sprite btnSprite = refButton != null && refButton.GetComponent<Image>() != null 
                ? refButton.GetComponent<Image>().sprite : null;
            Font btnFont = refButton != null && refButton.GetComponentInChildren<Text>() != null 
                ? refButton.GetComponentInChildren<Text>().font : null;

            // Build English Button (0.01 to 0.32)
            englishButton = CreateButton("Btn_English", containerObj.transform, 
                new Vector2(0.01f, 0.05f), new Vector2(0.32f, 0.95f), "ENGLISH", btnSprite, btnFont, out englishButtonText);

            // Build Indonesian Button (0.35 to 0.66)
            indonesianButton = CreateButton("Btn_Indonesia", containerObj.transform, 
                new Vector2(0.35f, 0.05f), new Vector2(0.66f, 0.95f), "INDONESIA", btnSprite, btnFont, out indonesianButtonText);

            // Build Japanese Button (0.69 to 0.99)
            japaneseButton = CreateButton("Btn_Japanese", containerObj.transform, 
                new Vector2(0.69f, 0.05f), new Vector2(0.99f, 0.95f), "日本語", btnSprite, btnFont, out japaneseButtonText);
        }
        else
        {
            if (englishButton == null)
            {
                var b = buttonsContainer.Find("Btn_English");
                if (b != null)
                {
                    englishButton = b.GetComponent<Button>();
                    englishButtonText = b.GetComponentInChildren<Text>();
                }
            }

            if (indonesianButton == null)
            {
                var b = buttonsContainer.Find("Btn_Indonesia");
                if (b != null)
                {
                    indonesianButton = b.GetComponent<Button>();
                    indonesianButtonText = b.GetComponentInChildren<Text>();
                }
            }

            if (japaneseButton == null)
            {
                var b = buttonsContainer.Find("Btn_Japanese");
                if (b != null)
                {
                    japaneseButton = b.GetComponent<Button>();
                    japaneseButtonText = b.GetComponentInChildren<Text>();
                }
            }
        }
    }

    private Button CreateButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, string text, Sprite sprite, Font font, out Text outText)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);

        Image img = btnObj.GetComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Simple;
        }
        img.color = activeImageColor;

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = img;

        // Button Label
        GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObj.transform.SetParent(btnObj.transform, false);

        RectTransform textRt = textObj.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.anchoredPosition = Vector2.zero;
        textRt.sizeDelta = Vector2.zero;
        textRt.pivot = new Vector2(0.5f, 0.5f);

        outText = textObj.GetComponent<Text>();
        outText.text = text;
        if (font != null) outText.font = font;
        outText.fontSize = 24;
        outText.alignment = TextAnchor.MiddleCenter;
        outText.color = activeTextColor;

        // Add shadow for better readability
        Shadow shadow = textObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -2f);

        return btn;
    }
}
