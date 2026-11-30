using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controls and standardizes the layout of the Settings/Options menu.
/// Stacks Sensitivity, Volume, Controls (Joystick/Touchpad), and Language vertically downwards,
/// perfectly left-aligned, preventing any overlapping with the bottom "Kembali" (Back) and "Terapkan" (Apply) buttons.
/// Safe for mobile, tablet, and desktop aspect ratios.
/// </summary>
public class SettingsLayoutController : MonoBehaviour
{
    private static SettingsLayoutController _instance;

    public static SettingsLayoutController Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("[SettingsLayoutController]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SettingsLayoutController>();
            }
            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        Instance.EnsureListening();
        ApplyLayoutToScene();
    }

    private void EnsureListening()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyLayoutToScene();
    }

    private void OnEnable()
    {
        ApplyLayoutToCurrentMenu();
    }

    /// <summary>
    /// Scans active scene for Options or Options02 menus and applies the standardized horror layout.
    /// </summary>
    public static void ApplyLayoutToScene()
    {
        // MainMenu and Karthulia use their original centered horror layout and should not be rearranged
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "MainMenu" || sceneName == "Karthulia")
        {
            return;
        }

        // Search for Options or Options02 panels
        GameObject[] allGos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allGos.Length; i++)
        {
            GameObject go = allGos[i];
            if (go == null) continue;

            string name = go.name;
            if (name == "Options02" || name == "Options" || name == "Option")
            {
                ApplyLayoutToOptionsPanel(go);
            }
        }
    }

    public void ApplyLayoutToCurrentMenu()
    {
        ApplyLayoutToOptionsPanel(gameObject);
    }

    public static void ApplyLayoutToOptionsPanel(GameObject optionsPanel)
    {
        if (optionsPanel == null) return;

        // StartGameMenu in MainMenu and Options02 in Karthulia maintain their original centered horror layout
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "MainMenu" || sceneName == "Karthulia" ||
            (optionsPanel.transform.parent != null && optionsPanel.transform.parent.name == "StartGameMenu"))
        {
            return;
        }

        // Ensure this controller component is on optionsPanel for reactive layout on activation
        if (optionsPanel.GetComponent<SettingsLayoutController>() == null)
        {
            optionsPanel.AddComponent<SettingsLayoutController>();
        }

        RectTransform panelRt = optionsPanel.GetComponent<RectTransform>();
        if (panelRt == null) return;
        panelRt.localScale = Vector3.one;

        // 1. Locate Settings container
        Transform settingsTrans = optionsPanel.transform.Find("Settings");
        if (settingsTrans == null)
        {
            // Settings might be the panel itself or a direct child
            settingsTrans = optionsPanel.transform;
        }
        RectTransform settingsRt = settingsTrans.GetComponent<RectTransform>();

        // 2. Locate or find Controls04 (might be under optionsPanel or under settingsTrans)
        Transform controlsTrans = optionsPanel.transform.Find("Controls04");
        if (controlsTrans == null && settingsTrans != null)
        {
            controlsTrans = settingsTrans.Find("Controls04");
        }
        if (controlsTrans == null)
        {
            controlsTrans = EnsureControlsUI(optionsPanel.transform);
        }

        // 3. Locate Title container and sub-titles
        Transform titleTrans = settingsTrans.Find("Title");
        Transform sensTitleTrans = null;
        Transform volTitleTrans = null;

        if (titleTrans != null)
        {
            sensTitleTrans = titleTrans.Find("SensitivityTitle");
            volTitleTrans = titleTrans.Find("VolumeTitle");
        }
        if (sensTitleTrans == null) sensTitleTrans = settingsTrans.Find("SensitivityTitle");
        if (volTitleTrans == null) volTitleTrans = settingsTrans.Find("VolumeTitle");

        // 4. Locate Sliders
        Transform sensSliderTrans = settingsTrans.Find("SensitivitySlider");
        Transform volSliderTrans = settingsTrans.Find("VolumeSlider");

        // 5. Locate Language Elements
        Transform langTitleTrans = titleTrans != null ? titleTrans.Find("LanguageTitle") : null;
        if (langTitleTrans == null) langTitleTrans = settingsTrans.Find("LanguageTitle");
        Transform langSelectBoxTrans = settingsTrans.Find("LanguageSelectBox");

        // 6. Locate Bottom Buttons (Kembali / Terapkan)
        Transform backBtnTrans = optionsPanel.transform.Find("BackButton");
        Transform applyBtnTrans = optionsPanel.transform.Find("ApplyButton");

        // Layout Parameters
        float leftMargin = 75f;
        float contentWidth = 560f;
        float sliderHeight = 36f;
        float titleHeight = 30f;
        float spacingY = 24f;

        float currentY = -35f;

        // --- SECTION 1: SENSITIVITY ---
        if (sensTitleTrans != null)
        {
            RectTransform rt = sensTitleTrans.GetComponent<RectTransform>();
            SetTopLeftLayout(rt, leftMargin, currentY, contentWidth, titleHeight);
            FormatTitleText(sensTitleTrans.GetComponentInChildren<Text>(), "SENSITIVITY");
            currentY -= (titleHeight + 6f);
        }

        if (sensSliderTrans != null)
        {
            RectTransform rt = sensSliderTrans.GetComponent<RectTransform>();
            SetTopLeftLayout(rt, leftMargin, currentY, contentWidth, sliderHeight);
            AdjustSliderVisuals(sensSliderTrans.GetComponent<Slider>());
            currentY -= (sliderHeight + spacingY);
        }

        // --- SECTION 2: VOLUME ---
        if (volTitleTrans != null)
        {
            RectTransform rt = volTitleTrans.GetComponent<RectTransform>();
            SetTopLeftLayout(rt, leftMargin, currentY, contentWidth, titleHeight);
            FormatTitleText(volTitleTrans.GetComponentInChildren<Text>(), "VOLUME");
            currentY -= (titleHeight + 6f);
        }

        if (volSliderTrans != null)
        {
            RectTransform rt = volSliderTrans.GetComponent<RectTransform>();
            SetTopLeftLayout(rt, leftMargin, currentY, contentWidth, sliderHeight);
            AdjustSliderVisuals(volSliderTrans.GetComponent<Slider>());
            currentY -= (sliderHeight + spacingY);
        }

        // --- SECTION 3: CONTROLS (Joystick / Touchpad) ---
        if (controlsTrans != null)
        {
            // Ensure Controls Title Text exists
            Transform ctrlTitleTrans = settingsTrans.Find("ControlsTitle");
            if (ctrlTitleTrans == null && titleTrans != null)
            {
                ctrlTitleTrans = titleTrans.Find("ControlsTitle");
            }
            if (ctrlTitleTrans == null)
            {
                GameObject ctrlTitleObj = new GameObject("ControlsTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(LocalizedText));
                ctrlTitleObj.transform.SetParent(titleTrans != null ? titleTrans : settingsTrans, false);
                ctrlTitleTrans = ctrlTitleObj.transform;
            }

            RectTransform titleRt = ctrlTitleTrans.GetComponent<RectTransform>();
            SetTopLeftLayout(titleRt, leftMargin, currentY, contentWidth, titleHeight);
            FormatTitleText(ctrlTitleTrans.GetComponent<Text>(), "CONTROLS");
            currentY -= (titleHeight + 6f);

            // Arrange Controls04
            RectTransform ctrlRt = controlsTrans.GetComponent<RectTransform>();
            SetTopLeftLayout(ctrlRt, leftMargin, currentY, contentWidth, 42f);

            // Format Joystick & Touchpad inside Controls04
            FormatControlToggles(controlsTrans);
            currentY -= (42f + spacingY);
        }

        // --- SECTION 4: LANGUAGE SELECTION ---
        // Ensure Language Title
        if (langTitleTrans == null)
        {
            GameObject langTitleObj = new GameObject("LanguageTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(LocalizedText));
            langTitleObj.transform.SetParent(titleTrans != null ? titleTrans : settingsTrans, false);
            langTitleTrans = langTitleObj.transform;
        }

        if (langTitleTrans != null)
        {
            RectTransform rt = langTitleTrans.GetComponent<RectTransform>();
            SetTopLeftLayout(rt, leftMargin, currentY, contentWidth, titleHeight);
            FormatTitleText(langTitleTrans.GetComponent<Text>(), "LANGUAGE");
            currentY -= (titleHeight + 6f);
        }

        // Ensure Language SelectBox
        if (langSelectBoxTrans != null)
        {
            RectTransform rt = langSelectBoxTrans.GetComponent<RectTransform>();
            SetTopLeftLayout(rt, leftMargin, currentY, 380f, 46f);

            // Style select box button
            Button selectBtn = langSelectBoxTrans.GetComponentInChildren<Button>();
            if (selectBtn != null)
            {
                Text btnTxt = selectBtn.GetComponentInChildren<Text>();
                if (btnTxt != null)
                {
                    if (LocalizationManager.IsJapanese)
                    {
                        btnTxt.font = LocalizationManager.CJKFallbackFont;
                    }
                    else if (HorrorUIThemeManager.BodyHorrorFont != null)
                    {
                        btnTxt.font = HorrorUIThemeManager.BodyHorrorFont;
                    }
                    btnTxt.fontSize = 20;
                    btnTxt.alignment = TextAnchor.MiddleCenter;
                    btnTxt.color = HorrorUIThemeManager.IsSleepParalysisScene ? Color.white : HorrorUIThemeManager.HeaderAntiqueGold;
                }
            }
            currentY -= (46f + spacingY);
        }

        // --- BOTTOM BUTTONS: KEMBALI & TERAPKAN ---
        // Ensure BackButton and ApplyButton are docked to the bottom with plenty of clearance
        float bottomBtnWidth = 260f;
        float bottomBtnHeight = 65f;
        float bottomY = 40f;

        if (backBtnTrans != null)
        {
            RectTransform rt = backBtnTrans.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(leftMargin, bottomY);
            rt.sizeDelta = new Vector2(bottomBtnWidth, bottomBtnHeight);

            Button backBtn = backBtnTrans.GetComponent<Button>();
            FormatActionButton(backBtn, "BACK", HorrorUIThemeManager.TextBoneWhite);
            if (backBtn != null)
            {
                backBtn.onClick.RemoveListener(OnBackClicked);
                backBtn.onClick.AddListener(OnBackClicked);
            }
        }

        if (applyBtnTrans != null)
        {
            RectTransform rt = applyBtnTrans.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-leftMargin, bottomY);
            rt.sizeDelta = new Vector2(bottomBtnWidth, bottomBtnHeight);

            Button applyBtn = applyBtnTrans.GetComponent<Button>();
            FormatActionButton(applyBtn, "APPLY", HorrorUIThemeManager.HeaderAntiqueGold);
            if (applyBtn != null)
            {
                applyBtn.onClick.RemoveListener(OnApplySaveClicked);
                applyBtn.onClick.AddListener(OnApplySaveClicked);
            }
        }
    }

    public static void OnApplySaveClicked()
    {
        // 1. Save all settings via GameControll if in game
        GameControll gc = UnityEngine.Object.FindAnyObjectByType<GameControll>();
        if (gc != null)
        {
            gc.ConfigureApply();
        }

        // 2. Save via MainMenu if in Main Menu
        MainMenu mm = UnityEngine.Object.FindAnyObjectByType<MainMenu>();
        if (mm != null)
        {
            mm.ApplyConfig();
        }

        // 3. Fallback: Save directly from any active Options/Controls04 in scene
        GameObject[] allGos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allGos.Length; i++)
        {
            GameObject go = allGos[i];
            if (go == null) continue;
            if (go.name == "Options02" || go.name == "Options" || go.name == "Option")
            {
                Transform joyTrans = go.transform.Find("Controls04/Joystick");
                if (joyTrans == null)
                {
                    Transform settings = go.transform.Find("Settings");
                    if (settings != null) joyTrans = settings.Find("Controls04/Joystick");
                }
                if (joyTrans != null)
                {
                    Toggle joyToggle = joyTrans.GetComponent<Toggle>();
                    if (joyToggle != null)
                    {
                        PlayerPrefs.SetInt("ControllerType", joyToggle.isOn ? 0 : 1);
                    }
                }

                Transform sensSlider = go.transform.Find("Settings/SensitivitySlider");
                if (sensSlider != null)
                {
                    Slider s = sensSlider.GetComponent<Slider>();
                    if (s != null) PlayerPrefs.SetFloat("Sensitivity", s.value);
                }
                Transform volSlider = go.transform.Find("Settings/VolumeSlider");
                if (volSlider != null)
                {
                    Slider s = volSlider.GetComponent<Slider>();
                    if (s != null)
                    {
                        PlayerPrefs.SetFloat("Volume", s.value);
                        AudioListener.volume = s.value;
                    }
                }
            }
        }

        // 4. Ensure PlayerPrefs are flushed to disk
        PlayerPrefs.Save();

        // 5. Close the active Options panel and restore parent menu
        CloseOptionsAndRestoreParentMenu();
    }

    public static void OnBackClicked()
    {
        CloseOptionsAndRestoreParentMenu();
    }

    private static void CloseOptionsAndRestoreParentMenu()
    {
        GameObject[] allGos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allGos.Length; i++)
        {
            GameObject go = allGos[i];
            if (go == null) continue;

            string name = go.name;
            if (name == "Options02" || name == "Options" || name == "Option")
            {
                Transform parent = go.transform.parent;
                if (parent != null)
                {
                    // In-Game pause menu
                    Transform pause01 = parent.Find("Pause01");
                    if (pause01 != null)
                    {
                        pause01.gameObject.SetActive(true);
                    }

                    // Main Menu
                    Transform mainMenu = parent.Find("MainMenu");
                    if (mainMenu != null)
                    {
                        mainMenu.gameObject.SetActive(true);
                    }

                    // StartGameMenu -> StartMenu
                    Transform startMenu = parent.Find("StartMenu");
                    if (startMenu != null)
                    {
                        startMenu.gameObject.SetActive(true);
                    }

                    // Saved text notification dismissal
                    Transform savedText = parent.Find("Text Show Saved OPTION");
                    if (savedText != null)
                    {
                        savedText.gameObject.SetActive(false);
                    }
                }

                go.SetActive(false);
            }
        }
    }

    private static void SetTopLeftLayout(RectTransform rt, float x, float y, float width, float height)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
    }

    private static void FormatTitleText(Text txt, string defaultLocalizationKey)
    {
        if (txt == null) return;
        if (LocalizationManager.IsJapanese)
        {
            txt.font = LocalizationManager.CJKFallbackFont;
        }
        else
        {
            if ((HorrorUIThemeManager.ForceImpactLabelInAllParts || HorrorUIThemeManager.IsSleepParalysisScene) && HorrorUIThemeManager.BodyHorrorFont != null)
            {
                txt.font = HorrorUIThemeManager.BodyHorrorFont;
            }
            else if (HorrorUIThemeManager.HeaderHorrorFont != null)
            {
                txt.font = HorrorUIThemeManager.HeaderHorrorFont;
            }
        }
        txt.fontSize = 24;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.color = HorrorUIThemeManager.IsSleepParalysisScene ? Color.white : HorrorUIThemeManager.HeaderAntiqueGold;

        LocalizedText loc = txt.GetComponent<LocalizedText>();
        if (loc == null)
        {
            loc = txt.gameObject.AddComponent<LocalizedText>();
        }
        loc.SetKey(defaultLocalizationKey);

        // Subtle dark shadow
        Shadow shadow = txt.GetComponent<Shadow>();
        if (shadow == null) shadow = txt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
    }

    public static Transform EnsureControlsUI(Transform parent)
    {
        if (parent == null) return null;

        Transform existing = parent.Find("Controls04");
        if (existing != null) return existing;

        GameObject controlsObj = new GameObject("Controls04", typeof(RectTransform), typeof(ToggleGroup));
        controlsObj.transform.SetParent(parent, false);
        controlsObj.layer = 5; // UI layer

        RectTransform ctrlRt = controlsObj.GetComponent<RectTransform>();
        ctrlRt.localScale = Vector3.one;

        ToggleGroup group = controlsObj.GetComponent<ToggleGroup>();
        group.allowSwitchOff = false;

        // Fetch standard checkmark sprite if available
        Sprite checkSprite = null;
        Image refImg = parent.GetComponentInChildren<Image>(true);
        if (refImg != null) checkSprite = refImg.sprite;

        // Joystick Toggle
        GameObject joyObj = CreateToggleObject("Joystick", controlsObj.transform, group, "JOYSTICK", checkSprite);
        // Touchpad Toggle
        GameObject touchObj = CreateToggleObject("Touchpad", controlsObj.transform, group, "TOUCHPAD", checkSprite);

        return controlsObj.transform;
    }

    private static GameObject CreateToggleObject(string name, Transform parent, ToggleGroup group, string defaultLabelKey, Sprite checkSprite)
    {
        GameObject toggleObj = new GameObject(name, typeof(RectTransform), typeof(Toggle));
        toggleObj.transform.SetParent(parent, false);
        toggleObj.layer = 5;

        // Background
        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(toggleObj.transform, false);
        bgObj.layer = 5;
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.5f);
        bgRt.anchorMax = new Vector2(0f, 0.5f);
        bgRt.pivot = new Vector2(0f, 0.5f);
        bgRt.anchoredPosition = Vector2.zero;
        bgRt.sizeDelta = new Vector2(26f, 26f);
        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.color = new Color(0.10f, 0.09f, 0.12f, 0.95f);

        // Checkmark
        GameObject checkObj = new GameObject("Checkmark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        checkObj.transform.SetParent(bgObj.transform, false);
        checkObj.layer = 5;
        RectTransform checkRt = checkObj.GetComponent<RectTransform>();
        checkRt.anchorMin = new Vector2(0.5f, 0.5f);
        checkRt.anchorMax = new Vector2(0.5f, 0.5f);
        checkRt.pivot = new Vector2(0.5f, 0.5f);
        checkRt.anchoredPosition = Vector2.zero;
        checkRt.sizeDelta = new Vector2(18f, 18f);
        Image checkImg = checkObj.GetComponent<Image>();
        if (checkSprite != null) checkImg.sprite = checkSprite;
        checkImg.color = HorrorUIThemeManager.HeaderAntiqueGold;

        // Label
        GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(LocalizedText));
        labelObj.transform.SetParent(toggleObj.transform, false);
        labelObj.layer = 5;
        RectTransform labelRt = labelObj.GetComponent<RectTransform>();
        labelRt.anchorMin = new Vector2(0f, 0.5f);
        labelRt.anchorMax = new Vector2(0f, 0.5f);
        labelRt.pivot = new Vector2(0f, 0.5f);
        labelRt.anchoredPosition = new Vector2(36f, 0f);
        labelRt.sizeDelta = new Vector2(175f, 32f);
        Text labelText = labelObj.GetComponent<Text>();
        if (LocalizationManager.IsJapanese) labelText.font = LocalizationManager.CJKFallbackFont;
        else if (HorrorUIThemeManager.BodyHorrorFont != null) labelText.font = HorrorUIThemeManager.BodyHorrorFont;
        labelText.fontSize = 20;
        labelText.alignment = TextAnchor.MiddleLeft;
        labelText.color = HorrorUIThemeManager.TextBoneWhite;
        labelText.text = LocalizationManager.Get(defaultLabelKey);
        LocalizedText loc = labelObj.GetComponent<LocalizedText>();
        if (loc != null) loc.SetKey(defaultLabelKey);

        // Configure Toggle
        Toggle toggle = toggleObj.GetComponent<Toggle>();
        toggle.group = group;
        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;

        return toggleObj;
    }

    private static void FormatControlToggles(Transform controlsTrans)
    {
        if (controlsTrans == null) return;

        // Reset scale of controls container if distorted
        RectTransform ctrlRt = controlsTrans.GetComponent<RectTransform>();
        if (ctrlRt != null) ctrlRt.localScale = Vector3.one;

        // Look for Joystick and Touchpad toggles
        Transform joyTrans = controlsTrans.Find("Joystick");
        Transform touchTrans = controlsTrans.Find("Touchpad");

        Toggle joyToggle = joyTrans != null ? joyTrans.GetComponent<Toggle>() : null;
        Toggle touchToggle = touchTrans != null ? touchTrans.GetComponent<Toggle>() : null;

        int savedController = PlayerPrefs.GetInt("ControllerType", 0);
        if (joyToggle != null) joyToggle.isOn = (savedController == 0);
        if (touchToggle != null) touchToggle.isOn = (savedController == 1);

        if (joyToggle != null && touchToggle != null)
        {
            joyToggle.onValueChanged.RemoveAllListeners();
            joyToggle.onValueChanged.AddListener((isOn) =>
            {
                if (isOn)
                {
                    touchToggle.isOn = false;
                    PlayerPrefs.SetInt("ControllerType", 0);
                }
            });

            touchToggle.onValueChanged.RemoveAllListeners();
            touchToggle.onValueChanged.AddListener((isOn) =>
            {
                if (isOn)
                {
                    joyToggle.isOn = false;
                    PlayerPrefs.SetInt("ControllerType", 1);
                }
            });
        }

        if (joyTrans != null)
        {
            RectTransform rt = joyTrans.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(220f, 36f);

            FormatSingleToggle(joyTrans, "JOYSTICK");
        }

        if (touchTrans != null)
        {
            RectTransform rt = touchTrans.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(240f, 0f);
            rt.sizeDelta = new Vector2(220f, 36f);

            FormatSingleToggle(touchTrans, "TOUCHPAD");
        }
    }

    private static void FormatSingleToggle(Transform toggleTrans, string defaultKey)
    {
        // 1. Checkbox Background & Checkmark
        Transform bg = toggleTrans.Find("Background");
        if (bg != null)
        {
            RectTransform bgRt = bg.GetComponent<RectTransform>();
            bgRt.localScale = Vector3.one;
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(0f, 0.5f);
            bgRt.pivot = new Vector2(0f, 0.5f);
            bgRt.anchoredPosition = new Vector2(0f, 0f);
            bgRt.sizeDelta = new Vector2(26f, 26f);

            Image bgImg = bg.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.color = new Color(0.10f, 0.09f, 0.12f, 0.95f);
            }

            Outline outline = bg.GetComponent<Outline>();
            if (outline == null) outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = HorrorUIThemeManager.HeaderAntiqueGold;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            Transform checkmark = bg.Find("Checkmark");
            if (checkmark != null)
            {
                RectTransform checkRt = checkmark.GetComponent<RectTransform>();
                checkRt.localScale = Vector3.one;
                checkRt.anchorMin = new Vector2(0.5f, 0.5f);
                checkRt.anchorMax = new Vector2(0.5f, 0.5f);
                checkRt.pivot = new Vector2(0.5f, 0.5f);
                checkRt.anchoredPosition = Vector2.zero;
                checkRt.sizeDelta = new Vector2(18f, 18f);

                Image checkImg = checkmark.GetComponent<Image>();
                if (checkImg != null)
                {
                    checkImg.color = HorrorUIThemeManager.IsSleepParalysisScene ? Color.white : HorrorUIThemeManager.HeaderAntiqueGold;
                }
            }
        }

        // 2. Label Text
        Transform lblTrans = toggleTrans.Find("Label");
        Text lbl = lblTrans != null ? lblTrans.GetComponent<Text>() : toggleTrans.GetComponentInChildren<Text>();
        if (lbl != null)
        {
            RectTransform lblRt = lbl.GetComponent<RectTransform>();
            lblRt.localScale = Vector3.one;
            lblRt.anchorMin = new Vector2(0f, 0.5f);
            lblRt.anchorMax = new Vector2(0f, 0.5f);
            lblRt.pivot = new Vector2(0f, 0.5f);
            lblRt.anchoredPosition = new Vector2(36f, 0f);
            lblRt.sizeDelta = new Vector2(175f, 32f);

            if (LocalizationManager.IsJapanese)
            {
                lbl.font = LocalizationManager.CJKFallbackFont;
            }
            else if (HorrorUIThemeManager.BodyHorrorFont != null)
            {
                lbl.font = HorrorUIThemeManager.BodyHorrorFont;
            }
            lbl.fontSize = 20;
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.color = HorrorUIThemeManager.IsSleepParalysisScene ? Color.white : HorrorUIThemeManager.TextBoneWhite;

            LocalizedText loc = lbl.GetComponent<LocalizedText>();
            if (loc == null)
            {
                loc = lbl.gameObject.AddComponent<LocalizedText>();
            }
            loc.SetKey(defaultKey);

            Shadow shadow = lbl.GetComponent<Shadow>();
            if (shadow == null) shadow = lbl.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }

    private static void AdjustSliderVisuals(Slider slider)
    {
        if (slider == null) return;

        // Ensure fill and handle are sized properly
        if (slider.fillRect != null)
        {
            slider.fillRect.offsetMin = new Vector2(0f, 4f);
            slider.fillRect.offsetMax = new Vector2(0f, -4f);
        }
        if (slider.handleRect != null)
        {
            slider.handleRect.sizeDelta = new Vector2(36f, 36f);
        }
    }

    private static void FormatActionButton(Button btn, string defaultKey, Color textColor)
    {
        if (btn == null) return;

        Text txt = btn.GetComponentInChildren<Text>();
        if (txt != null)
        {
            if (LocalizationManager.IsJapanese)
            {
                txt.font = LocalizationManager.CJKFallbackFont;
            }
            else if (HorrorUIThemeManager.BodyHorrorFont != null)
            {
                txt.font = HorrorUIThemeManager.BodyHorrorFont;
            }
            txt.fontSize = 22;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = HorrorUIThemeManager.IsSleepParalysisScene ? Color.white : textColor;

            LocalizedText loc = txt.GetComponent<LocalizedText>();
            if (loc == null)
            {
                loc = txt.gameObject.AddComponent<LocalizedText>();
            }
            loc.SetKey(defaultKey);

            Shadow shadow = txt.GetComponent<Shadow>();
            if (shadow == null) shadow = txt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
            shadow.effectDistance = new Vector2(2f, -2f);
        }
    }
}
