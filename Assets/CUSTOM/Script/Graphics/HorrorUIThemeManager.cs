using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Automates horror-themed UI styling across all Canvases, Panels, Buttons, Texts, and Sliders.
/// Strictly preserves existing sprite images (only tints colors, fonts, shadows, and outlines).
/// Ensures consistent dark psychological horror atmosphere across Main Menu and all game scenes.
/// </summary>
public class HorrorUIThemeManager : MonoBehaviour
{
    private static HorrorUIThemeManager _instance;

    [Header("Horror Color Palette")]
    public static readonly Color PanelObsidianColor = new Color(0.08f, 0.07f, 0.10f, 0.94f); // Deep Obsidian
    public static readonly Color PanelVignetteBorder = new Color(0.18f, 0.05f, 0.07f, 0.95f); // Subtle blood border
    public static readonly Color HeaderBloodRed = new Color(0.85f, 0.14f, 0.14f, 1f);     // Blood Red for Titles
    public static readonly Color HeaderAntiqueGold = new Color(0.88f, 0.72f, 0.25f, 1f);  // Ancient Gold
    public static readonly Color TextBoneWhite = new Color(0.89f, 0.86f, 0.82f, 1f);       // Aged Parchment
    public static readonly Color TextWeatheredGray = new Color(0.68f, 0.65f, 0.62f, 1f);
    public static readonly Color TextDangerCrimson = new Color(0.92f, 0.18f, 0.18f, 1f);
    public static readonly Color TextVictoryMint = new Color(0.55f, 0.90f, 0.70f, 1f);

    [Header("Button Horror Color Block")]
    public static readonly Color BtnNormalColor = new Color(0.18f, 0.16f, 0.20f, 1f);
    public static readonly Color BtnHighlightColor = new Color(0.58f, 0.12f, 0.12f, 1f);  // Menacing blood on hover
    public static readonly Color BtnPressedColor = new Color(0.28f, 0.05f, 0.05f, 1f);    // Dried blood on click
    public static readonly Color BtnSelectedColor = new Color(0.42f, 0.10f, 0.10f, 1f);
    public static readonly Color BtnDisabledColor = new Color(0.12f, 0.12f, 0.14f, 0.55f);

    [Header("Slider Horror Colors")]
    public static readonly Color SliderBgColor = new Color(0.10f, 0.09f, 0.12f, 1f);
    public static readonly Color SliderFillColor = new Color(0.70f, 0.10f, 0.10f, 1f);    // Blood fill
    public static readonly Color SliderHandleColor = new Color(0.82f, 0.68f, 0.26f, 1f);  // Brass handle

    private static Font _headerHorrorFont;
    private static Font _bodyHorrorFont;

    public static Font HeaderHorrorFont
    {
        get
        {
            if (_headerHorrorFont == null)
            {
                _headerHorrorFont = Resources.Load<Font>("HorrorFonts/CreepyBlood");
                if (_headerHorrorFont == null)
                {
                    _headerHorrorFont = Resources.Load<Font>("HorrorFonts/ImpactLabelReversed");
                }
            }
            return _headerHorrorFont;
        }
    }

    public static Font BodyHorrorFont
    {
        get
        {
            if (_bodyHorrorFont == null)
            {
                _bodyHorrorFont = Resources.Load<Font>("HorrorFonts/ImpactLabelReversed");
            }
            return _bodyHorrorFont;
        }
    }

    [Header("Global Font Override")]
    [Tooltip("If enabled, forces Impact_Label_Reversed font across all UI texts in all scenes/parts.")]
    public static bool ForceImpactLabelInAllParts = true;

    public static bool IsSleepParalysisScene
    {
        get
        {
            string sceneName = SceneManager.GetActiveScene().name;
            return !string.IsNullOrEmpty(sceneName) && sceneName.IndexOf("sleep", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    public static bool IsMainMenuScene
    {
        get
        {
            string sceneName = SceneManager.GetActiveScene().name;
            return !string.IsNullOrEmpty(sceneName) && sceneName.IndexOf("mainmenu", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    public static HorrorUIThemeManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("[HorrorUIThemeManager]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<HorrorUIThemeManager>();
            }
            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        Instance.EnsureListening();
        ApplyHorrorThemeToScene();
    }

    private void EnsureListening()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyHorrorThemeToScene();
    }

    /// <summary>
    /// Scans and applies the unified horror theme across all UI in the active scene.
    /// Preserves all sprite textures while dramatically improving color, typography, and contrast.
    /// </summary>
    public static void ApplyHorrorThemeToScene()
    {
        // In MainMenu, UI colors and typography are manually styled in the editor scene.
        // Do not auto-override MainMenu elements at runtime.
        if (IsMainMenuScene)
        {
            SettingsLayoutController.ApplyLayoutToScene();
            return;
        }

        // 1. Theme all Panels & Windows
        ApplyPanelsTheme();

        // 2. Theme all Buttons
        ApplyButtonsTheme();

        // 3. Theme all Texts & Titles
        ApplyTextsTheme();

        // 4. Theme all Sliders
        ApplySlidersTheme();

        // 5. Theme all Icons (Ensures crisp white icons)
        ApplyIconsTheme();

        // 6. Organize Settings & Options layout
        SettingsLayoutController.ApplyLayoutToScene();
    }

    private static bool IsUnderCanvasNamed(Transform tr, string canvasName)
    {
        Transform cur = tr;
        while (cur != null)
        {
            if (string.Equals(cur.name, canvasName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            cur = cur.parent;
        }
        return false;
    }

    private static void ApplyPanelsTheme()
    {
        Image[] allImages = UnityEngine.Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allImages.Length; i++)
        {
            Image img = allImages[i];
            if (img == null) continue;

            string nameLower = img.gameObject.name.ToLower();
            string parentLower = img.transform.parent != null ? img.transform.parent.name.ToLower() : "";

            // Avoid altering button graphics, slider handles, or icons
            if (img.GetComponent<Button>() != null) continue;
            if (nameLower.Contains("icon") || nameLower.Contains("eye") || nameLower.Contains("handle") || nameLower.Contains("fill")) continue;
            if (nameLower == "image" || nameLower.Contains("smile") || nameLower.Contains("google") || nameLower.Contains("logo") || nameLower.Contains("preview")) continue;

            // Avoid altering mobile gameplay controls/buttons/icons
            if (nameLower.Contains("run") || nameLower.Contains("crouch") || nameLower.Contains("mobile")
                || parentLower.Contains("mobile") || parentLower.Contains("run") || parentLower.Contains("crouch"))
            {
                continue;
            }

            // Avoid altering TipText, Story Prologue, or NPC Subtitle panels so they stay editable in the Editor
            if (nameLower.Contains("tiptext") || parentLower.Contains("tiptext")
                || IsUnderCanvasNamed(img.transform, "CANVAS_STORY_PROLOGUE")
                || IsUnderCanvasNamed(img.transform, "CANVAS_NPC_SUBTITLE")
                || nameLower.Contains("cutscene") || parentLower.Contains("cutscene"))
            {
                continue;
            }

            // Target background panels and dialog windows (check own name, not arbitrary children)
            bool isPanel = nameLower.Contains("panel") || nameLower.Contains("window") || nameLower.Contains("menu")
                || nameLower.Contains("options") || nameLower.Contains("settings") || nameLower.Contains("confirm")
                || nameLower.Contains("bg") || nameLower.Contains("background");

            if (isPanel)
            {
                // Darken existing panel sprite without removing the texture
                if (nameLower.Contains("warning") || nameLower.Contains("notenough") || nameLower.Contains("danger"))
                {
                    img.color = new Color(0.14f, 0.05f, 0.06f, 0.95f); // Dark blood tinted panel
                }
                else
                {
                    img.color = PanelObsidianColor; // Deep obsidian horror
                }

                // Add or tune Outline for horror border
                Outline outline = img.GetComponent<Outline>();
                if (outline == null && img.rectTransform.sizeDelta.x > 150f && img.rectTransform.sizeDelta.y > 100f)
                {
                    outline = img.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color(0.40f, 0.10f, 0.12f, 0.65f); // Subtle blood rim
                    outline.effectDistance = new Vector2(1.5f, -1.5f);
                }
            }
        }
    }

    private static void ApplyButtonsTheme()
    {
        Button[] allButtons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allButtons.Length; i++)
        {
            Button btn = allButtons[i];
            if (btn == null) continue;

            string nameLower = btn.gameObject.name.ToLower();
            string parentLower = btn.transform.parent != null ? btn.transform.parent.name.ToLower() : "";

            // Preserve buttons inside CANVAS_NPC_SUBTITLE & CANVAS_STORY_PROLOGUE & StartCutscenePrint so they stay editable in Editor
            if (IsUnderCanvasNamed(btn.transform, "CANVAS_STORY_PROLOGUE")
                || IsUnderCanvasNamed(btn.transform, "CANVAS_NPC_SUBTITLE"))
            {
                continue;
            }

            // Special handling for Mobile & HUD gameplay control / icon buttons / store links
            // Keep icons crisp white and responsive
            bool isIconButton = nameLower.Contains("runbutton") || nameLower.Contains("crouchbutton") || nameLower.Contains("runarrows")
                || nameLower == "run" || nameLower == "crouch" || parentLower.Contains("mobile") || nameLower.Contains("mobile")
                || nameLower.Contains("camerabutton") || nameLower.Contains("close") || nameLower.Contains("skip")
                || nameLower.Contains("eyebutton") || nameLower.Contains("interact") || nameLower.Contains("reward")
                || nameLower.Contains("pill") || nameLower.Contains("stamina")
                || nameLower.Contains("inventoryarrow") || nameLower.Contains("scrollarrow")
                || nameLower.Contains("google") || (nameLower.Contains("play") && nameLower.Contains("link")) || nameLower.Contains("store");

            if (isIconButton)
            {
                Image iconImg = btn.targetGraphic as Image ?? btn.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.color = Color.white;
                }

                ColorBlock mcb = btn.colors;
                mcb.normalColor = Color.white;
                mcb.highlightedColor = Color.white;
                mcb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                mcb.selectedColor = Color.white;
                mcb.disabledColor = new Color(1f, 1f, 1f, 0.5f);
                mcb.colorMultiplier = 1f;
                mcb.fadeDuration = 0.1f;
                btn.colors = mcb;

                Text iconBtnTxt = btn.GetComponentInChildren<Text>();
                if (iconBtnTxt != null)
                {
                    if (LocalizationManager.IsJapanese && LocalizationManager.ContainsCJK(iconBtnTxt.text))
                    {
                        iconBtnTxt.font = LocalizationManager.CJKFallbackFont;
                    }
                    else if (BodyHorrorFont != null)
                    {
                        iconBtnTxt.font = BodyHorrorFont;
                    }
                    if (IsSleepParalysisScene || ForceImpactLabelInAllParts)
                    {
                        iconBtnTxt.color = Color.white;
                    }
                }
                continue;
            }

            // Special handling for MenuButton / Pause / Hamburger buttons:
            // High contrast white icon with solid black background button
            if (nameLower.Contains("menubutton") || nameLower.Contains("btn_menu") || nameLower == "pause" || nameLower.Contains("hamburger"))
            {
                Image iconImg = btn.targetGraphic as Image ?? btn.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.color = Color.white;
                }

                ColorBlock mcb = btn.colors;
                mcb.normalColor = Color.white;
                mcb.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                mcb.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
                mcb.selectedColor = Color.white;
                mcb.disabledColor = new Color(1f, 1f, 1f, 0.5f);
                mcb.colorMultiplier = 1f;
                mcb.fadeDuration = 0.1f;
                btn.colors = mcb;

                // Modern Horror HUD uses a clean borderless white gear icon at top-right without a black box
                bool isModernHudGear = iconImg != null && iconImg.sprite != null && iconImg.sprite.name.StartsWith("HUD_IconSettings");
                if (isModernHudGear)
                {
                    Transform existingBg = btn.transform.parent != null ? btn.transform.parent.Find("MenuButton_BlackBG") : null;
                    if (existingBg != null)
                    {
                        existingBg.gameObject.SetActive(false);
                    }
                }
                else
                {
                    EnsureMenuButtonBlackBackground(btn);
                }
                continue;
            }

            // Set Horror ColorBlock
            ColorBlock cb = btn.colors;
            cb.normalColor = BtnNormalColor;
            cb.highlightedColor = BtnHighlightColor;
            cb.pressedColor = BtnPressedColor;
            cb.selectedColor = BtnSelectedColor;
            cb.disabledColor = BtnDisabledColor;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.1f;
            btn.colors = cb;

            // Tint the Target Graphic (keeps existing sprite!)
            Image btnImg = btn.targetGraphic as Image ?? btn.GetComponent<Image>();
            if (btnImg != null)
            {
                if (nameLower.Contains("exit") || nameLower.Contains("cancel") || nameLower.Contains("clear"))
                {
                    btnImg.color = new Color(0.24f, 0.08f, 0.10f, 1f); // Darker crimson for cancel/exit
                }
                else if (nameLower.Contains("play") || nameLower.Contains("apply") || nameLower.Contains("continue") || nameLower.Contains("buy"))
                {
                    btnImg.color = new Color(0.22f, 0.18f, 0.12f, 1f); // Weathered gold/brass for primary actions
                }
                else
                {
                    btnImg.color = BtnNormalColor;
                }
            }

            // Style Text inside Button
            Text btnTxt = btn.GetComponentInChildren<Text>();
            if (btnTxt != null)
            {
                // Use Impact_Label_Reversed (or CJK fallback for Japanese)
                if (LocalizationManager.IsJapanese && LocalizationManager.ContainsCJK(btnTxt.text))
                {
                    btnTxt.font = LocalizationManager.CJKFallbackFont;
                }
                else if (BodyHorrorFont != null)
                {
                    btnTxt.font = BodyHorrorFont;
                }

                if (IsSleepParalysisScene || ForceImpactLabelInAllParts)
                {
                    btnTxt.color = Color.white;
                }
                else if (nameLower.Contains("play") || nameLower.Contains("apply") || nameLower.Contains("continue"))
                {
                    btnTxt.color = HeaderAntiqueGold;
                }
                else if (nameLower.Contains("exit") || nameLower.Contains("cancel") || nameLower.Contains("clear"))
                {
                    btnTxt.color = new Color(0.95f, 0.45f, 0.45f, 1f);
                }
                else
                {
                    btnTxt.color = TextBoneWhite;
                }

                // Ensure deep horror shadow
                Shadow shadow = btnTxt.GetComponent<Shadow>();
                if (shadow == null)
                {
                    shadow = btnTxt.gameObject.AddComponent<Shadow>();
                }
                shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
                shadow.effectDistance = new Vector2(2f, -2f);
            }
        }
    }

    private static void EnsureMenuButtonBlackBackground(Button btn)
    {
        if (btn == null) return;
        Transform parent = btn.transform.parent;
        if (parent == null) return;

        // Check if black background already exists
        Transform existingBg = parent.Find("MenuButton_BlackBG");
        if (existingBg == null)
        {
            GameObject bgObj = new GameObject("MenuButton_BlackBG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgObj.transform.SetParent(parent, false);

            // Place it immediately behind the button
            int btnIndex = btn.transform.GetSiblingIndex();
            bgObj.transform.SetSiblingIndex(btnIndex);

            RectTransform btnRt = btn.GetComponent<RectTransform>();
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            if (btnRt != null)
            {
                bgRt.anchorMin = btnRt.anchorMin;
                bgRt.anchorMax = btnRt.anchorMax;
                bgRt.pivot = btnRt.pivot;
                bgRt.anchoredPosition = btnRt.anchoredPosition;
                bgRt.localScale = btnRt.localScale;
                bgRt.localRotation = btnRt.localRotation;
                bgRt.sizeDelta = btnRt.sizeDelta;
            }

            Image img = bgObj.GetComponent<Image>();
            img.color = new Color(0.04f, 0.04f, 0.05f, 0.96f); // Solid pitch black
            img.raycastTarget = false; // Do not block button clicks

            Outline outline = bgObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.45f, 0.45f, 0.8f); // Crisp subtle border
            outline.effectDistance = new Vector2(2f, -2f);
        }
        else
        {
            // Ensure proper position and properties
            int btnIndex = btn.transform.GetSiblingIndex();
            if (existingBg.GetSiblingIndex() > btnIndex)
            {
                existingBg.SetSiblingIndex(btnIndex);
            }
            Image img = existingBg.GetComponent<Image>();
            if (img != null)
            {
                img.color = new Color(0.04f, 0.04f, 0.05f, 0.96f);
                img.raycastTarget = false;
            }
        }
    }

    private static void ApplyTextsTheme()
    {
        Text[] allTexts = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTexts.Length; i++)
        {
            Text txt = allTexts[i];
            if (txt == null) continue;

            // Skip buttons as they are handled in ApplyButtonsTheme
            if (txt.GetComponentInParent<Button>() != null) continue;

            string nameLower = txt.gameObject.name.ToLower();
            string parentLower = txt.transform.parent != null ? txt.transform.parent.name.ToLower() : "";
            string contentLower = txt.text != null ? txt.text.ToLower() : "";

            // Preserve TipText, Story Prologue, NPC Subtitle, and Cutscene PrintText styling as configured in the Editor
            if (nameLower.Contains("tiptext") || parentLower.Contains("tiptext")
                || nameLower == "printtext" || nameLower.Contains("cutscene") || parentLower.Contains("cutscene")
                || IsUnderCanvasNamed(txt.transform, "CANVAS_STORY_PROLOGUE")
                || IsUnderCanvasNamed(txt.transform, "CANVAS_NPC_SUBTITLE"))
            {
                if (LocalizationManager.IsJapanese && LocalizationManager.ContainsCJK(txt.text) && LocalizationManager.CJKFallbackFont != null)
                {
                    txt.font = LocalizationManager.CJKFallbackFont;
                }
                continue;
            }

            // Apply Impact_Label_Reversed font for everything across all parts/scenes (with Japanese CJK fallback)
            if (ForceImpactLabelInAllParts || IsSleepParalysisScene)
            {
                if (LocalizationManager.IsJapanese && LocalizationManager.ContainsCJK(txt.text))
                {
                    txt.font = LocalizationManager.CJKFallbackFont;
                }
                else if (BodyHorrorFont != null)
                {
                    txt.font = BodyHorrorFont; // Impact_Label_Reversed
                }
                if (IsSleepParalysisScene || nameLower.Contains("print") || nameLower.Contains("cutscene") || txt.color == Color.black)
                {
                    txt.color = Color.white;
                }

                Shadow shadow = txt.GetComponent<Shadow>();
                if (shadow == null)
                {
                    shadow = txt.gameObject.AddComponent<Shadow>();
                }
                shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
                shadow.effectDistance = new Vector2(1.5f, -1.5f);
                continue;
            }

            // Check if Title / Big Header
            bool isTitle = nameLower.Contains("title") || nameLower.Contains("header")
                || contentLower.Contains("game over") || contentLower.Contains("warning")
                || contentLower.Contains("you die") || contentLower.Contains("you lose")
                || contentLower.Contains("end game") || contentLower.Contains("options")
                || contentLower.Contains("settings") || contentLower.Contains("free");

            if (isTitle)
            {
                // Apply dripping blood font for titles (Latin/English/ID)
                if (!LocalizationManager.IsJapanese && HeaderHorrorFont != null)
                {
                    txt.font = HeaderHorrorFont;
                }

                if (contentLower.Contains("warning") || contentLower.Contains("lose") || contentLower.Contains("die"))
                {
                    txt.color = HeaderBloodRed;
                }
                else if (contentLower.Contains("free") || contentLower.Contains("win") || contentLower.Contains("escape"))
                {
                    txt.color = TextVictoryMint;
                }
                else
                {
                    txt.color = HeaderAntiqueGold;
                }

                // Add ominous outline and shadow
                Outline outline = txt.GetComponent<Outline>();
                if (outline == null)
                {
                    outline = txt.gameObject.AddComponent<Outline>();
                }
                outline.effectColor = new Color(0.15f, 0f, 0f, 0.95f); // Pitch blood outline
                outline.effectDistance = new Vector2(1.5f, -1.5f);

                Shadow shadow = txt.GetComponent<Shadow>();
                if (shadow == null)
                {
                    shadow = txt.gameObject.AddComponent<Shadow>();
                }
                shadow.effectColor = new Color(0f, 0f, 0f, 1f);
                shadow.effectDistance = new Vector2(2.5f, -2.5f);
            }
            else
            {
                // Body, descriptions, and lore text
                if (!LocalizationManager.IsJapanese && BodyHorrorFont != null)
                {
                    txt.font = BodyHorrorFont;
                }

                if (nameLower.Contains("desc") || nameLower.Contains("lore") || nameLower.Contains("dialog"))
                {
                    txt.color = TextBoneWhite;
                }
                else if (nameLower.Contains("xp") || nameLower.Contains("price"))
                {
                    txt.color = HeaderAntiqueGold;
                }
                else if (txt.color.r > 0.8f && txt.color.g < 0.3f && txt.color.b < 0.3f)
                {
                    txt.color = TextDangerCrimson;
                }
                else
                {
                    txt.color = TextBoneWhite;
                }

                // Ensure drop shadow for readability
                Shadow shadow = txt.GetComponent<Shadow>();
                if (shadow == null)
                {
                    shadow = txt.gameObject.AddComponent<Shadow>();
                }
                shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
                shadow.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }
    }

    private static void ApplySlidersTheme()
    {
        Slider[] allSliders = UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allSliders.Length; i++)
        {
            Slider s = allSliders[i];
            if (s == null) continue;

            // Background
            Transform bg = s.transform.Find("Background");
            if (bg != null && bg.GetComponent<Image>() != null)
            {
                bg.GetComponent<Image>().color = SliderBgColor;
            }

            // Fill
            if (s.fillRect != null && s.fillRect.GetComponent<Image>() != null)
            {
                s.fillRect.GetComponent<Image>().color = SliderFillColor; // Blood red fill
            }

            // Handle
            if (s.handleRect != null && s.handleRect.GetComponent<Image>() != null)
            {
                s.handleRect.GetComponent<Image>().color = SliderHandleColor; // Antique gold/brass handle
            }
        }
    }

    private static void ApplyIconsTheme()
    {
        Image[] allImages = UnityEngine.Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allImages.Length; i++)
        {
            Image img = allImages[i];
            if (img == null) continue;

            string nameLower = img.gameObject.name.ToLower();
            string parentLower = img.transform.parent != null ? img.transform.parent.name.ToLower() : "";

            // Avoid backgrounds, panels, screen fades, blood vignette, or fill bars
            if (nameLower.Contains("panel") || nameLower.Contains("canvas") || nameLower.Contains("fade")
                || nameLower.Contains("bloodscreen") || nameLower.Contains("overlay") || nameLower.Contains("bar")
                || nameLower.Contains("fill") || nameLower.Contains("scroll") || nameLower.Contains("line")
                || (nameLower == "background" && !parentLower.Contains("touchpad") && !parentLower.Contains("joystick"))
                || (nameLower == "bg" && parentLower.Contains("fill")))
            {
                continue;
            }

            // Identify icons (hud, mobile buttons, camera controls, inventory, item inspection, indicators, illustrations)
            bool isIcon = nameLower.Contains("icon") || nameLower.Contains("eye") || nameLower.Contains("arrow")
                || nameLower.Contains("camera") || nameLower.Contains("target") || nameLower.Contains("item")
                || nameLower.Contains("check") || nameLower.Contains("hand") || nameLower.Contains("close")
                || nameLower.Contains("skip") || nameLower.Contains("pill") || nameLower.Contains("stamina")
                || nameLower.Contains("runarrows") || nameLower.Contains("runbutton") || nameLower.Contains("crouchbutton")
                || nameLower.Contains("menubutton") || nameLower.Contains("eyebutton") || nameLower.Contains("interact")
                || nameLower.Contains("joystick") || parentLower.Contains("mobile") || parentLower.Contains("videcam")
                || parentLower.Contains("target") || parentLower.Contains("picture") || parentLower.Contains("inspect")
                || nameLower == "image" || nameLower.Contains("smile") || nameLower.Contains("google")
                || (img.sprite != null && (img.sprite.name.ToLower().Contains("smile") || img.sprite.name.ToLower().Contains("google") || img.sprite.name.ToLower().Contains("icon")));

            if (isIcon)
            {
                // Force pure white while preserving alpha transparency if any
                img.color = new Color(1f, 1f, 1f, img.color.a);
            }
        }
    }
}
