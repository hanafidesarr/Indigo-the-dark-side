using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dropdown / Modal Select Box UI for Language Selection.
/// Supports Main Menu and all in-game scenes (Sleep_Paralysis, RS_BMC, etc.)
/// Built as a compact select box with a modal popup to easily scale up for 5+ languages.
/// </summary>
public class LanguageSelectorUI : MonoBehaviour
{
    [Header("Select Box Elements")]
    public Text languageTitleText;
    public Button selectBoxButton;
    public Text selectBoxButtonText;

    [Header("Modal Dialog Elements")]
    public GameObject modalBackdropObj;
    public Transform modalOptionsContainer;
    public Text modalTitleText;
    public Button modalCloseButton;

    [Header("Modal Item Styling")]
    [Tooltip("Warna background item opsi bahasa saat sedang aktif/terpilih")]
    public Color selectedItemBgColor = new Color(0.83f, 0.83f, 0.83f, 1f);
    [Tooltip("Warna background item opsi bahasa saat biasa / tidak terpilih")]
    public Color normalItemBgColor = new Color(0.18f, 0.18f, 0.2f, 1f);
    [Tooltip("Warna teks opsi bahasa saat sedang aktif/terpilih")]
    public Color selectedTextColor = Color.black;
    [Tooltip("Warna teks opsi bahasa saat biasa / tidak terpilih")]
    public Color normalTextColor = Color.white;

    [Header("Styling")]
    public Color activeGoldColor = new Color(1f, 0.85f, 0.2f, 1f);
    public Color normalWhiteColor = Color.white;
    public Color inactiveDimColor = new Color(0.7f, 0.7f, 0.7f, 1f);

    private AudioSource clickAudioSource;

    // Expandable list of supported languages for easy addition of 5+ more languages
    public struct LanguageOption
    {
        public GameLanguage Language;
        public string Code;
        public string DisplayName;
        public string EnglishName;

        public LanguageOption(GameLanguage lang, string code, string displayName, string englishName)
        {
            Language = lang;
            Code = code;
            DisplayName = displayName;
            EnglishName = englishName;
        }
    }

    public static readonly List<LanguageOption> SupportedLanguages = new List<LanguageOption>
    {
        new LanguageOption(GameLanguage.English, "EN", "ENGLISH", "English"),
        new LanguageOption(GameLanguage.Indonesian, "ID", "INDONESIA", "Indonesian"),
        new LanguageOption(GameLanguage.Japanese, "JA", "日本語", "Japanese")
        // Easily add new languages here:
        // new LanguageOption((GameLanguage)3, "ES", "ESPAÑOL", "Spanish"),
        // new LanguageOption((GameLanguage)4, "FR", "FRANÇAIS", "French"),
        // new LanguageOption((GameLanguage)5, "DE", "DEUTSCH", "German"),
        // new LanguageOption((GameLanguage)6, "RU", "РУССКИЙ", "Russian"),
        // new LanguageOption((GameLanguage)7, "KO", "한국어", "Korean"),
    };

    private void Awake()
    {
        EnsureUIConstructed();
    }

    private void OnEnable()
    {
        EnsureUIConstructed();
        UpdateVisuals();
    }

    private void Start()
    {
        LocateAudio();

        if (selectBoxButton != null)
        {
            selectBoxButton.onClick.RemoveAllListeners();
            selectBoxButton.onClick.AddListener(OpenModal);
        }

        if (modalCloseButton != null)
        {
            modalCloseButton.onClick.RemoveAllListeners();
            modalCloseButton.onClick.AddListener(CloseModal);
        }

        UpdateVisuals();
        LocalizationManager.OnLanguageChanged += UpdateVisuals;
    }

    private void OnDestroy()
    {
        LocalizationManager.OnLanguageChanged -= UpdateVisuals;
    }

    private void LocateAudio()
    {
        if (clickAudioSource != null) return;
        var audioObj = GameObject.Find("Audio Click Button");
        if (audioObj != null)
        {
            clickAudioSource = audioObj.GetComponent<AudioSource>();
        }
    }

    public void PlayClickSound()
    {
        LocateAudio();
        if (clickAudioSource != null)
        {
            clickAudioSource.Play();
        }
    }

    public void OpenModal()
    {
        PlayClickSound();
        EnsureModalConstructed();
        if (modalBackdropObj != null)
        {
            modalBackdropObj.SetActive(true);
            modalBackdropObj.transform.SetAsLastSibling();
            PopulateModalLanguageItems();
        }
    }

    public void CloseModal()
    {
        PlayClickSound();
        if (modalBackdropObj != null)
        {
            modalBackdropObj.SetActive(false);
        }
    }

    public void SelectLanguage(GameLanguage lang)
    {
        PlayClickSound();
        LocalizationManager.SetLanguage(lang);
        UpdateVisuals();
        CloseModal();
    }

    public void UpdateVisuals()
    {
        GameLanguage lang = LocalizationManager.CurrentLanguage;

        if (languageTitleText != null)
        {
            languageTitleText.text = LocalizationManager.Get("LANGUAGE");
        }

        if (selectBoxButtonText != null)
        {
            string currentName = "ENGLISH";
            for (int i = 0; i < SupportedLanguages.Count; i++)
            {
                if (SupportedLanguages[i].Language == lang)
                {
                    currentName = SupportedLanguages[i].DisplayName;
                    break;
                }
            }
            selectBoxButtonText.text = $"🌐  {currentName}   ▼";
        }
    }

    /// <summary>
    /// Constructs Select Box inside Settings.
    /// Works for both MainMenu (Options/Settings) and In-Game (Options02/Settings).
    /// </summary>
    public void EnsureUIConstructed()
    {
        Transform settingsTrans = transform;
        if (!settingsTrans.name.Contains("Settings") && settingsTrans.parent != null)
        {
            var s = settingsTrans.parent.Find("Settings");
            if (s != null) settingsTrans = s;
        }

        // Clean up old horizontal buttons if present from previous version
        Transform oldButtons = settingsTrans.Find("LanguageButtons");
        if (oldButtons != null)
        {
            Destroy(oldButtons.gameObject);
        }

        // 1. Language Title
        Transform titleParent = settingsTrans.Find("Title");
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        bool isStartGameMenu = settingsTrans.parent != null && settingsTrans.parent.parent != null && settingsTrans.parent.parent.name == "StartGameMenu";
        bool isMainMenuOrKarthulia = sceneName == "MainMenu" || sceneName == "Karthulia" || isStartGameMenu;

        if (titleParent != null && languageTitleText == null && !isMainMenuOrKarthulia)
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
                    rt.anchorMin = new Vector2(0f, 1f);
                    rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 1f);
                    rt.anchoredPosition = new Vector2(75f, -335f);
                    rt.sizeDelta = new Vector2(560f, 30f);

                    languageTitleText = langTitleObj.GetComponent<Text>();
                    if (languageTitleText != null)
                    {
                        languageTitleText.text = LocalizationManager.Get("LANGUAGE");
                    }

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

        // 2. Select Box Button Container under Settings
        Transform selectBoxTrans = settingsTrans.Find("LanguageSelectBox");
        if (selectBoxTrans == null)
        {
            GameObject containerObj = new GameObject("LanguageSelectBox", typeof(RectTransform));
            containerObj.transform.SetParent(settingsTrans, false);
            RectTransform containerRt = containerObj.GetComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(0f, 1f);
            containerRt.anchorMax = new Vector2(0f, 1f);
            containerRt.pivot = new Vector2(0f, 1f);
            containerRt.anchoredPosition = new Vector2(75f, -370f);
            containerRt.sizeDelta = new Vector2(380f, 46f);

            // Fetch reference button sprite & font
            Button refBtn = settingsTrans.parent != null ? settingsTrans.parent.GetComponentInChildren<Button>(true) : null;
            Sprite btnSprite = refBtn != null && refBtn.GetComponent<Image>() != null ? refBtn.GetComponent<Image>().sprite : null;
            Font btnFont = refBtn != null && refBtn.GetComponentInChildren<Text>() != null ? refBtn.GetComponentInChildren<Text>().font : null;

            selectBoxButton = CreateButton("Btn_SelectLanguage", containerObj.transform, 
                Vector2.zero, Vector2.one, "🌐  ENGLISH   ▼", btnSprite, btnFont, out selectBoxButtonText);

            selectBoxButton.onClick.AddListener(OpenModal);
        }
        else
        {
            if (selectBoxButton == null)
            {
                selectBoxButton = selectBoxTrans.GetComponentInChildren<Button>();
                if (selectBoxButton != null)
                {
                    selectBoxButtonText = selectBoxButton.GetComponentInChildren<Text>();
                    selectBoxButton.onClick.RemoveAllListeners();
                    selectBoxButton.onClick.AddListener(OpenModal);
                }
            }
        }

        EnsureModalConstructed();

        if (settingsTrans.parent != null)
        {
            if (isMainMenuOrKarthulia)
            {
                // MainMenu and Karthulia keep their original layout intact
            }
            else
            {
                SettingsLayoutController.ApplyLayoutToOptionsPanel(settingsTrans.parent.gameObject);
            }
        }
        else if (!isMainMenuOrKarthulia)
        {
            SettingsLayoutController.ApplyLayoutToOptionsPanel(settingsTrans.gameObject);
        }
    }

    /// <summary>
    /// Constructs Language Modal popup at Root Canvas level so it displays over everything.
    /// </summary>
    public void EnsureModalConstructed()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null)
        {
            rootCanvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        }
        if (rootCanvas == null) return;

        Transform existingModal = rootCanvas.transform.Find("LanguageSelectModal");
        if (existingModal != null)
        {
            modalBackdropObj = existingModal.gameObject;
            modalOptionsContainer = existingModal.Find("DialogBox/ScrollContent");
            if (modalOptionsContainer == null) modalOptionsContainer = existingModal.Find("DialogBox/Items");
            Transform titleTrans = existingModal.Find("DialogBox/Title");
            if (titleTrans != null) modalTitleText = titleTrans.GetComponent<Text>();
            Transform closeBtn = existingModal.Find("DialogBox/CloseButton");
            if (closeBtn != null)
            {
                modalCloseButton = closeBtn.GetComponent<Button>();
                if (modalCloseButton != null)
                {
                    modalCloseButton.onClick.RemoveAllListeners();
                    modalCloseButton.onClick.AddListener(CloseModal);
                }
            }
            Button existingBackdropBtn = existingModal.GetComponent<Button>();
            if (existingBackdropBtn != null)
            {
                existingBackdropBtn.onClick.RemoveAllListeners();
                existingBackdropBtn.onClick.AddListener(CloseModal);
            }
            modalBackdropObj.SetActive(false);
            return;
        }

        // 1. Create Modal Fullscreen Backdrop
        GameObject modalObj = new GameObject("LanguageSelectModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        modalObj.transform.SetParent(rootCanvas.transform, false);
        RectTransform modalRt = modalObj.GetComponent<RectTransform>();
        modalRt.anchorMin = Vector2.zero;
        modalRt.anchorMax = Vector2.one;
        modalRt.anchoredPosition = Vector2.zero;
        modalRt.sizeDelta = Vector2.zero;

        Image backdropImg = modalObj.GetComponent<Image>();
        backdropImg.color = new Color(0f, 0f, 0f, 0.82f); // Semi-transparent black

        // Clicking backdrop closes modal
        Button backdropBtn = modalObj.AddComponent<Button>();
        backdropBtn.targetGraphic = backdropImg;
        backdropBtn.onClick.AddListener(CloseModal);

        modalBackdropObj = modalObj;

        // 2. Central Dialog Box
        GameObject dialogBox = new GameObject("DialogBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dialogBox.transform.SetParent(modalObj.transform, false);
        RectTransform dialogRt = dialogBox.GetComponent<RectTransform>();
        dialogRt.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRt.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRt.pivot = new Vector2(0.5f, 0.5f);
        dialogRt.sizeDelta = new Vector2(500f, 440f);

        Image dialogImg = dialogBox.GetComponent<Image>();
        dialogImg.color = new Color(0.12f, 0.12f, 0.14f, 0.98f); // Dark horror background

        // Outline border
        Outline dialogOutline = dialogBox.AddComponent<Outline>();
        dialogOutline.effectColor = activeGoldColor;
        dialogOutline.effectDistance = new Vector2(2f, -2f);

        // Fetch template font
        Font baseFont = selectBoxButtonText != null ? selectBoxButtonText.font : null;

        // 3. Dialog Title Header
        GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        titleObj.transform.SetParent(dialogBox.transform, false);
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -15f);
        titleRt.sizeDelta = new Vector2(0f, 50f);

        modalTitleText = titleObj.GetComponent<Text>();
        modalTitleText.text = "SELECT LANGUAGE";
        if (baseFont != null) modalTitleText.font = baseFont;
        else if (HorrorUIThemeManager.BodyHorrorFont != null) modalTitleText.font = HorrorUIThemeManager.BodyHorrorFont;
        modalTitleText.fontSize = 28;
        modalTitleText.fontStyle = FontStyle.Bold;
        modalTitleText.alignment = TextAnchor.MiddleCenter;
        modalTitleText.color = HorrorUIThemeManager.IsSleepParalysisScene ? Color.white : activeGoldColor;

        // 4. Items Container
        GameObject itemsObj = new GameObject("Items", typeof(RectTransform), typeof(VerticalLayoutGroup));
        itemsObj.transform.SetParent(dialogBox.transform, false);
        RectTransform itemsRt = itemsObj.GetComponent<RectTransform>();
        itemsRt.anchorMin = new Vector2(0.08f, 0.2f);
        itemsRt.anchorMax = new Vector2(0.92f, 0.82f);
        itemsRt.anchoredPosition = Vector2.zero;
        itemsRt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vlg = itemsObj.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        modalOptionsContainer = itemsObj.transform;

        // 5. Close Button
        GameObject closeBtnObj = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        closeBtnObj.transform.SetParent(dialogBox.transform, false);
        RectTransform closeRt = closeBtnObj.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(0.25f, 0.04f);
        closeRt.anchorMax = new Vector2(0.75f, 0.16f);
        closeRt.anchoredPosition = Vector2.zero;
        closeRt.sizeDelta = Vector2.zero;

        Image closeImg = closeBtnObj.GetComponent<Image>();
        closeImg.color = new Color(0.25f, 0.25f, 0.25f, 1f);

        modalCloseButton = closeBtnObj.GetComponent<Button>();
        modalCloseButton.targetGraphic = closeImg;
        modalCloseButton.onClick.AddListener(CloseModal);

        GameObject closeTextObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        closeTextObj.transform.SetParent(closeBtnObj.transform, false);
        RectTransform closeTextRt = closeTextObj.GetComponent<RectTransform>();
        closeTextRt.anchorMin = Vector2.zero;
        closeTextRt.anchorMax = Vector2.one;
        closeTextRt.sizeDelta = Vector2.zero;

        Text closeTxt = closeTextObj.GetComponent<Text>();
        closeTxt.text = "CLOSE";
        if (baseFont != null) closeTxt.font = baseFont;
        closeTxt.fontSize = 22;
        closeTxt.alignment = TextAnchor.MiddleCenter;
        closeTxt.color = normalWhiteColor;

        modalObj.SetActive(false);
    }

    public void PopulateModalLanguageItems()
    {
        if (modalOptionsContainer == null) return;

        Font baseFont = selectBoxButtonText != null ? selectBoxButtonText.font : null;
        GameLanguage currentLang = LocalizationManager.CurrentLanguage;

        if (modalTitleText != null)
        {
            modalTitleText.text = LocalizationManager.Get("LANGUAGE");
        }

        for (int i = 0; i < SupportedLanguages.Count; i++)
        {
            LanguageOption opt = SupportedLanguages[i];
            bool isSelected = opt.Language == currentLang;

            Transform itemTrans = modalOptionsContainer.Find($"Item_{opt.Code}");
            GameObject itemObj;
            Button itemBtn;
            Image itemImg;
            Text txt;

            if (itemTrans != null)
            {
                itemObj = itemTrans.gameObject;
                itemImg = itemObj.GetComponent<Image>();
                itemBtn = itemObj.GetComponent<Button>();
                txt = itemObj.GetComponentInChildren<Text>();
            }
            else
            {
                itemObj = new GameObject($"Item_{opt.Code}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
                itemObj.transform.SetParent(modalOptionsContainer, false);

                LayoutElement le = itemObj.GetComponent<LayoutElement>();
                le.minHeight = 55f;
                le.preferredHeight = 55f;

                itemImg = itemObj.GetComponent<Image>();
                itemBtn = itemObj.GetComponent<Button>();
                itemBtn.targetGraphic = itemImg;

                GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                textObj.transform.SetParent(itemObj.transform, false);
                RectTransform textRt = textObj.GetComponent<RectTransform>();
                textRt.anchorMin = new Vector2(0.05f, 0f);
                textRt.anchorMax = new Vector2(0.95f, 1f);
                textRt.sizeDelta = Vector2.zero;

                txt = textObj.GetComponent<Text>();
            }

            if (itemImg != null)
            {
                itemImg.color = isSelected ? selectedItemBgColor : normalItemBgColor;
            }

            if (txt != null)
            {
                string checkMark = isSelected ? "  ✔" : "";
                txt.text = $"{opt.DisplayName} ({opt.EnglishName}){checkMark}";
                if (opt.Language == GameLanguage.Japanese || LocalizationManager.IsJapanese) txt.font = LocalizationManager.CJKFallbackFont;
                else if (baseFont != null) txt.font = baseFont;
                else if (HorrorUIThemeManager.BodyHorrorFont != null) txt.font = HorrorUIThemeManager.BodyHorrorFont;
                txt.fontSize = 22;
                txt.alignment = TextAnchor.MiddleLeft;
                txt.color = isSelected ? selectedTextColor : normalTextColor;
            }

            if (itemBtn != null)
            {
                itemBtn.onClick.RemoveAllListeners();
                GameLanguage langToSet = opt.Language;
                itemBtn.onClick.AddListener(() => SelectLanguage(langToSet));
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
        img.color = new Color(0.2f, 0.2f, 0.22f, 1f);

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = img;

        Outline outline = btnObj.AddComponent<Outline>();
        outline.effectColor = activeGoldColor;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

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
        else if (HorrorUIThemeManager.BodyHorrorFont != null) outText.font = HorrorUIThemeManager.BodyHorrorFont;
        outText.fontSize = 24;
        outText.alignment = TextAnchor.MiddleCenter;
        outText.color = HorrorUIThemeManager.IsSleepParalysisScene ? Color.white : activeGoldColor;

        Shadow shadow = textObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -2f);

        return btn;
    }
}
