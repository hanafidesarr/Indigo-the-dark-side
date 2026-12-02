using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor utility to apply the Modern Horror HUD visual layout & sprites to the active scene
/// without modifying any gameplay scripts, drag-and-drop inventory flow, or stamina healing logic.
/// </summary>
public static class HorrorModernHUDGenerator
{
    private const string SpriteRoot = "Assets/CUSTOM/Texture/UI_HUD/";
    private const string SlotPrefabPath = "Assets/CUSTOM/Prefabs/UI/ItemSlot_HorrorHUD.prefab";

    [MenuItem("Horror Tools/UI/Terapkan Modern Horror HUD (Active Scene)", false, 110)]
    public static void ApplyFromMenu()
    {
        ApplyToActiveScene(true);
    }

    [MenuItem("Horror Tools/UI/Bake CANVAS_STORY_PROLOGUE & CANVAS_NPC_SUBTITLE (Visual Edit)", false, 111)]
    public static void BakeDialogCanvasesFromMenu()
    {
        BakeStoryAndNpcCanvasesInActiveScene(true);
    }

    public static void BakeStoryAndNpcCanvasesInActiveScene(bool showDialog)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // 1. Ensure CANVAS_STORY_PROLOGUE
        GameObject storyObj = FindCanvasByName("CANVAS_STORY_PROLOGUE");
        if (storyObj == null)
        {
            storyObj = new GameObject("CANVAS_STORY_PROLOGUE", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(storyObj, "Create CANVAS_STORY_PROLOGUE");
            storyObj.layer = LayerMask.NameToLayer("UI");
            Canvas cv = storyObj.GetComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 10;
            CanvasScaler cs = storyObj.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
        }

        CanvasGroup flashCg = EnsureOverlayPanel(storyObj.transform, "Panel_LightningFlash", Color.white);
        CanvasGroup fadeCg = EnsureOverlayPanel(storyObj.transform, "Panel_FadeBlack", Color.black);
        Text objText = EnsureStoryText(storyObj.transform, "Text_ObjectiveMisi", defaultFont, 36, FontStyle.Bold, TextAnchor.UpperCenter,
            new Color(1f, 0.88f, 0.45f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -64f), new Vector2(820f, 96f), "[!] Cari tempat berteduh dari hujan badai!", true);

        // Remove legacy Text_MonologueSubtitle (player monologues now use UnifiedSubtitleUI inside CANVAS_NPC_SUBTITLE)
        Transform oldMono = storyObj.transform.Find("Text_MonologueSubtitle");
        if (oldMono != null)
        {
            Undo.DestroyObjectImmediate(oldMono.gameObject);
        }

        KarhutlaStoryPrologue prologue = UnityEngine.Object.FindFirstObjectByType<KarhutlaStoryPrologue>(FindObjectsInactive.Include);
        if (prologue != null)
        {
            Undo.RecordObject(prologue, "Wire KarhutlaStoryPrologue Canvases");
            prologue.storyCanvas = storyObj.GetComponent<Canvas>();
            prologue.lightningFlashPanel = flashCg;
            prologue.fadeBlackPanel = fadeCg;
            prologue.objectiveText = objText;
            prologue.monologueText = null;
            EditorUtility.SetDirty(prologue);
        }

        // 2. Ensure CANVAS_NPC_SUBTITLE
        GameObject npcObj = FindCanvasByName("CANVAS_NPC_SUBTITLE");
        if (npcObj == null)
        {
            npcObj = new GameObject("CANVAS_NPC_SUBTITLE", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(npcObj, "Create CANVAS_NPC_SUBTITLE");
            npcObj.layer = LayerMask.NameToLayer("UI");
            Canvas cv = npcObj.GetComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 1005;
            CanvasScaler cs = npcObj.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
        }

        Transform contTr = npcObj.transform.Find("Subtitle_TextOnly_Container");
        GameObject contObj;
        if (contTr == null)
        {
            contObj = new GameObject("Subtitle_TextOnly_Container", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(contObj, "Create Subtitle_TextOnly_Container");
            contObj.transform.SetParent(npcObj.transform, false);
            contObj.layer = LayerMask.NameToLayer("UI");
            RectTransform rt = contObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, 0.04f);
            rt.anchorMax = new Vector2(0.92f, 0.32f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            Image im = contObj.GetComponent<Image>();
            im.color = new Color(0f, 0f, 0f, 0.001f);
            im.raycastTarget = false;
            contObj.SetActive(false);
        }
        else
        {
            contObj = contTr.gameObject;
        }

        EnsureStoryText(contObj.transform, "Text_Warga_Orange", defaultFont, 32, FontStyle.Bold, TextAnchor.LowerCenter,
            new Color(1f, 0.58f, 0f, 1f), new Vector2(0f, 0.54f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, "Warga Desa: \"Contoh dialog warga desa...\"", true, true);
        EnsureStoryText(contObj.transform, "Text_Player_White", defaultFont, 32, FontStyle.Normal, TextAnchor.UpperCenter,
            Color.white, new Vector2(0f, 0.20f), new Vector2(1f, 0.52f), new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, "\"Contoh balasan / batin player...\"", true, true);

        if (contObj.transform.Find("Button_Next_Dialogue") == null)
        {
            GameObject btnObj = new GameObject("Button_Next_Dialogue", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(btnObj, "Create Button_Next_Dialogue");
            btnObj.transform.SetParent(contObj.transform, false);
            btnObj.layer = LayerMask.NameToLayer("UI");
            RectTransform brt = btnObj.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0f);
            brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = Vector2.zero;
            brt.sizeDelta = new Vector2(180f, 44f);
            btnObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

            EnsureStoryText(btnObj.transform, "Text_Next", defaultFont, 22, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Color(1f, 0.88f, 0.25f, 1f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, "Next ▶", true, true);
        }

        // Attach & wire UnifiedSubtitleUI on CANVAS_NPC_SUBTITLE
        UnifiedSubtitleUI unified = npcObj.GetComponent<UnifiedSubtitleUI>();
        if (unified == null)
        {
            unified = Undo.AddComponent<UnifiedSubtitleUI>(npcObj);
        }
        Undo.RecordObject(unified, "Wire UnifiedSubtitleUI");
        unified.AutoWireReferences();
        EditorUtility.SetDirty(unified);

        EditorSceneManager.MarkSceneDirty(scene);
        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Dialog Canvases Ready",
                "CANVAS_STORY_PROLOGUE dan CANVAS_NPC_SUBTITLE sudah tersedia di Hierarchy scene dan bisa langsung diedit secara visual di Unity Editor!",
                "OK"
            );
        }
    }

    private static GameObject FindCanvasByName(string exactName)
    {
        Canvas[] all = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].gameObject.name == exactName)
                return all[i].gameObject;
        }
        return null;
    }

    private static CanvasGroup EnsureOverlayPanel(Transform parent, string name, Color color)
    {
        Transform tr = parent.Find(name);
        if (tr != null)
        {
            CanvasGroup existingCg = tr.GetComponent<CanvasGroup>();
            return existingCg != null ? existingCg : tr.gameObject.AddComponent<CanvasGroup>();
        }

        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(obj, "Create " + name);
        obj.transform.SetParent(parent, false);
        obj.layer = LayerMask.NameToLayer("UI");
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        Image img = obj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;
        return cg;
    }

    private static Text EnsureStoryText(Transform parent, string name, Font font, int fontSize, FontStyle style,
        TextAnchor align, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size,
        string sampleText, bool addOutline, bool active = false)
    {
        Transform tr = parent.Find(name);
        if (tr != null) return tr.GetComponent<Text>();

        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        Undo.RegisterCreatedObjectUndo(obj, "Create " + name);
        obj.transform.SetParent(parent, false);
        obj.layer = LayerMask.NameToLayer("UI");
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text txt = obj.GetComponent<Text>();
        txt.font = font;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.alignment = align;
        txt.color = color;
        txt.text = sampleText;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.raycastTarget = false;

        Shadow sh = obj.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.95f);
        sh.effectDistance = new Vector2(2f, -2f);

        if (addOutline)
        {
            Outline ol = obj.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.85f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);
        }

        obj.SetActive(active);
        return txt;
    }

    public static bool ApplyToActiveScene(bool showDialog)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
        {
            if (showDialog)
                EditorUtility.DisplayDialog("Modern Horror HUD", "Tidak ada scene aktif yang valid.", "OK");
            return false;
        }

        // Load HUD sprites
        Sprite sprArrowLeft    = LoadSprite("HUD_ArrowLeft.png");
        Sprite sprArrowRight   = LoadSprite("HUD_ArrowRight.png");
        Sprite sprJoyMoveBG    = LoadSprite("HUD_JoystickMoveBG.png");
        Sprite sprJoyLookBG    = LoadSprite("HUD_JoystickLookBG.png");
        Sprite sprJoyKnob      = LoadSprite("HUD_JoystickKnob.png");
        Sprite sprCircleBtnBG  = LoadSprite("HUD_CircleButtonBG.png");
        Sprite sprStaminaRing  = LoadSprite("HUD_StaminaRing.png");
        Sprite sprIconRun      = LoadSprite("HUD_IconRun.png");
        Sprite sprBtnCrouch    = LoadSprite("HUD_ButtonCrouch.png");
        Sprite sprUpgradeBadge = LoadSprite("HUD_UpgradeBadge.png");
        Sprite sprIconSettings = LoadSprite("HUD_IconSettings.png");
        Sprite sprIconEye      = LoadSprite("HUD_IconEye.png");
        GameObject slotPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(SlotPrefabPath);

        if (sprJoyMoveBG == null || sprCircleBtnBG == null || sprStaminaRing == null || sprIconSettings == null)
        {
            string msg = $"Sprite Modern Horror HUD tidak lengkap di '{SpriteRoot}'. Pastikan folder sprite sudah ter-import di Unity.";
            Debug.LogError("[HorrorModernHUDGenerator] " + msg);
            if (showDialog) EditorUtility.DisplayDialog("Modern Horror HUD - Asset Hilang", msg, "OK");
            return false;
        }

        int updatedCount = 0;

        // 1. INVENTORY (Top-Left, transparent outer container, < > scroll arrows, ItemSlot_HorrorHUD prefab)
        GameObject invObj = FindSceneObjectByName("Inventory");
        if (invObj != null)
        {
            RectTransform invRt = invObj.GetComponent<RectTransform>();
            if (invRt != null)
            {
                Undo.RecordObject(invRt, "Modern HUD Inventory");
                invRt.anchorMin = new Vector2(0f, 1f);
                invRt.anchorMax = new Vector2(0f, 1f);
                invRt.pivot = new Vector2(0f, 1f);
                invRt.anchoredPosition = new Vector2(64f, -52f);
                invRt.sizeDelta = new Vector2(524f, 108f);
                invRt.localScale = Vector3.one;
            }

            Image invImg = invObj.GetComponent<Image>();
            if (invImg != null)
            {
                Undo.RecordObject(invImg, "Modern HUD Inventory BG");
                invImg.color = new Color(1f, 1f, 1f, 0f);
                invImg.raycastTarget = false;
            }

            Transform slotsTr = invObj.transform.Find("Slots");
            if (slotsTr != null)
            {
                RectTransform slotsRt = slotsTr.GetComponent<RectTransform>();
                if (slotsRt != null)
                {
                    Undo.RecordObject(slotsRt, "Modern HUD Slots");
                    slotsRt.anchorMin = Vector2.zero;
                    slotsRt.anchorMax = Vector2.one;
                    slotsRt.pivot = new Vector2(0.5f, 0.5f);
                    slotsRt.anchoredPosition = Vector2.zero;
                    slotsRt.sizeDelta = new Vector2(-88f, 0f);
                    slotsRt.localScale = Vector3.one;
                }
                Image slotsImg = slotsTr.GetComponent<Image>();
                if (slotsImg != null)
                {
                    Undo.RecordObject(slotsImg, "Modern HUD Slots BG");
                    slotsImg.color = new Color(1f, 1f, 1f, 0f);
                    slotsImg.raycastTarget = false;
                }

                Transform svTr = slotsTr.Find("Scroll View");
                if (svTr != null)
                {
                    RectTransform svRt = svTr.GetComponent<RectTransform>();
                    if (svRt != null)
                    {
                        Undo.RecordObject(svRt, "Modern HUD ScrollView");
                        svRt.anchorMin = Vector2.zero;
                        svRt.anchorMax = Vector2.one;
                        svRt.pivot = new Vector2(0.5f, 0.5f);
                        svRt.anchoredPosition = Vector2.zero;
                        svRt.sizeDelta = Vector2.zero;
                        svRt.localScale = Vector3.one;
                    }
                    Image svImg = svTr.GetComponent<Image>();
                    if (svImg != null)
                    {
                        Undo.RecordObject(svImg, "Modern HUD ScrollView BG");
                        svImg.color = new Color(1f, 1f, 1f, 0f);
                        svImg.raycastTarget = true;
                    }

                    ScrollRect sr = svTr.GetComponent<ScrollRect>();
                    if (sr != null)
                    {
                        Undo.RecordObject(sr, "Modern HUD ScrollRect");
                        sr.horizontalScrollbar = null;
                        sr.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
                    }

                    Transform sbH = svTr.Find("Scrollbar Horizontal");
                    if (sbH != null) sbH.gameObject.SetActive(false);

                    Transform vpTr = svTr.Find("Viewport");
                    if (vpTr != null)
                    {
                        RectTransform vpRt = vpTr.GetComponent<RectTransform>();
                        if (vpRt != null)
                        {
                            Undo.RecordObject(vpRt, "Modern HUD Viewport");
                            vpRt.anchorMin = Vector2.zero;
                            vpRt.anchorMax = Vector2.one;
                            vpRt.pivot = new Vector2(0f, 1f);
                            vpRt.anchoredPosition = Vector2.zero;
                            vpRt.sizeDelta = Vector2.zero;
                        }

                        Transform contentTr = vpTr.Find("Content");
                        if (contentTr != null)
                        {
                            HorizontalLayoutGroup hlg = contentTr.GetComponent<HorizontalLayoutGroup>();
                            if (hlg != null)
                            {
                                Undo.RecordObject(hlg, "Modern HUD Content Layout");
                                hlg.padding = new RectOffset(4, 4, 6, 6);
                                hlg.spacing = 10f;
                                hlg.childAlignment = TextAnchor.MiddleLeft;
                            }
                        }
                    }

                    // Ensure < and > scroll arrow buttons
                    Button leftBtn = EnsureArrowButton(invObj.transform, "InventoryArrowLeft", sprArrowLeft, 0f, 20f);
                    Button rightBtn = EnsureArrowButton(invObj.transform, "InventoryArrowRight", sprArrowRight, 1f, -20f);

                    InventoryScrollButtons scrollHelper = invObj.GetComponent<InventoryScrollButtons>();
                    if (scrollHelper == null)
                    {
                        scrollHelper = Undo.AddComponent<InventoryScrollButtons>(invObj);
                    }
                    Undo.RecordObject(scrollHelper, "Wire InventoryScrollButtons");
                    scrollHelper.scrollRect = sr;
                    scrollHelper.leftButton = leftBtn;
                    scrollHelper.rightButton = rightBtn;
                    scrollHelper.scrollStepPixels = 106f;
                    scrollHelper.hideWhenEmpty = true;
                }
            }
            updatedCount++;
        }

        // Assign ItemSlot_HorrorHUD prefab to Inventory component without changing logic
        if (slotPrefab != null)
        {
            Inventory[] inventories = UnityEngine.Object.FindObjectsByType<Inventory>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Inventory inv in inventories)
            {
                if (inv != null)
                {
                    Undo.RecordObject(inv, "Assign Modern HUD Slot Prefab");
                    inv.m_slotPrefab = slotPrefab;
                    EditorUtility.SetDirty(inv);
                }
            }
        }

        // 2. TOP-RIGHT: MENU BUTTON (Clean Gear, no black box) & PICTURES COUNT (0/10)
        GameObject menuBtnObj = FindSceneObjectByName("MenuButton");
        if (menuBtnObj != null)
        {
            RectTransform rt = menuBtnObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                Undo.RecordObject(rt, "Modern HUD MenuButton");
                rt.anchorMin = Vector2.one;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-92f, -96f);
                rt.sizeDelta = new Vector2(58f, 58f);
                rt.localScale = Vector3.one;
            }
            Image img = menuBtnObj.GetComponent<Image>();
            if (img != null && sprIconSettings != null)
            {
                Undo.RecordObject(img, "Modern HUD MenuButton Icon");
                img.sprite = sprIconSettings;
                img.color = Color.white;
                img.preserveAspect = true;
            }
            Transform oldBlackBg = menuBtnObj.transform.parent != null ? menuBtnObj.transform.parent.Find("MenuButton_BlackBG") : null;
            if (oldBlackBg != null) oldBlackBg.gameObject.SetActive(false);
            updatedCount++;
        }

        GameObject picObj = FindSceneObjectByName("PicturesCount");
        if (picObj != null)
        {
            RectTransform rt = picObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                Undo.RecordObject(rt, "Modern HUD PicturesCount");
                rt.anchorMin = Vector2.one;
                rt.anchorMax = Vector2.one;
                rt.pivot = Vector2.one;
                rt.anchoredPosition = new Vector2(-168f, -58f);
                rt.sizeDelta = new Vector2(225f, 76f);
                rt.localScale = Vector3.one;
            }
            Image bgImg = picObj.GetComponent<Image>();
            if (bgImg != null)
            {
                Undo.RecordObject(bgImg, "Modern HUD PicturesCount BG");
                bgImg.color = new Color(1f, 1f, 1f, 0f);
                bgImg.raycastTarget = false;
            }
            Transform itemIconTr = picObj.transform.Find("ItemIcon");
            if (itemIconTr != null)
            {
                RectTransform irt = itemIconTr.GetComponent<RectTransform>();
                if (irt != null)
                {
                    Undo.RecordObject(irt, "Modern HUD Paper Icon");
                    irt.anchorMin = new Vector2(0f, 0.5f);
                    irt.anchorMax = new Vector2(0f, 0.5f);
                    irt.pivot = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = new Vector2(34f, 0f);
                    irt.sizeDelta = new Vector2(58f, 74f);
                    irt.localScale = Vector3.one;
                }
                Image iimg = itemIconTr.GetComponent<Image>();
                if (iimg != null)
                {
                    Undo.RecordObject(iimg, "Modern HUD Paper Icon Color");
                    iimg.color = Color.white;
                    iimg.preserveAspect = true;
                }
            }
            Transform countTr = picObj.transform.Find("CountText");
            if (countTr != null)
            {
                RectTransform crt = countTr.GetComponent<RectTransform>();
                if (crt != null)
                {
                    Undo.RecordObject(crt, "Modern HUD CountText");
                    crt.anchorMin = Vector2.zero;
                    crt.anchorMax = Vector2.one;
                    crt.pivot = new Vector2(0.5f, 0.5f);
                    crt.anchoredPosition = new Vector2(38f, 0f);
                    crt.sizeDelta = new Vector2(-76f, 0f);
                    crt.localScale = Vector3.one;
                }
                Text ctxt = countTr.GetComponent<Text>();
                if (ctxt != null)
                {
                    Undo.RecordObject(ctxt, "Modern HUD CountText Style");
                    ctxt.color = new Color(0.96f, 0.97f, 1f, 1f);
                    ctxt.fontSize = 30;
                    ctxt.resizeTextForBestFit = false;
                    ctxt.alignment = TextAnchor.MiddleLeft;
                }
            }
            updatedCount++;
        }

        // 3. BOTTOM-LEFT & BOTTOM-RIGHT: DUAL JOYSTICKS (Preserving GetChild(0) JoystickCircle for JoystickControll.cs!)
        ApplyJoystickStyle("JoystickMovement", new Vector2(0f, 0f), new Vector2(210f, 198f), sprJoyMoveBG, sprJoyKnob, ref updatedCount);
        ApplyJoystickStyle("JoystickLook", new Vector2(1f, 0f), new Vector2(-210f, 198f), sprJoyLookBG, sprJoyKnob, ref updatedCount);

        // 4. DIAGONAL RIGHT-SIDE ACTION BUTTONS: CROUCH & RUN (+ Stamina Ring + ^ Badge + 20% Text)
        GameObject crouchObj = FindSceneObjectByName("CrouchButton");
        if (crouchObj != null)
        {
            RectTransform rt = crouchObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                Undo.RecordObject(rt, "Modern HUD CrouchButton");
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-220f, 400f);
                rt.sizeDelta = new Vector2(88f, 88f);
                rt.localScale = Vector3.one;
            }
            Image img = crouchObj.GetComponent<Image>();
            if (img != null && sprBtnCrouch != null)
            {
                Undo.RecordObject(img, "Modern HUD Crouch Sprite");
                img.sprite = sprBtnCrouch;
                img.color = Color.white;
                img.preserveAspect = true;
            }
            updatedCount++;
        }

        GameObject runBgObj = FindSceneObjectByName("RunButtonBG");
        if (runBgObj != null)
        {
            RectTransform rt = runBgObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                Undo.RecordObject(rt, "Modern HUD RunButtonBG");
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-126f, 496f);
                rt.sizeDelta = new Vector2(96f, 96f);
                rt.localScale = Vector3.one;
            }
            Image bgImg = runBgObj.GetComponent<Image>();
            if (bgImg != null && sprCircleBtnBG != null)
            {
                Undo.RecordObject(bgImg, "Modern HUD RunButtonBG Sprite");
                bgImg.sprite = sprCircleBtnBG;
                bgImg.color = Color.white;
                bgImg.preserveAspect = true;
            }

            // RunBar: thin Radial 360 stamina ring (preserves PlayerController.Stamina() fill + red/green healing flow!)
            Transform runBarTr = runBgObj.transform.Find("RunBar");
            if (runBarTr != null)
            {
                RectTransform brt = runBarTr.GetComponent<RectTransform>();
                if (brt != null)
                {
                    Undo.RecordObject(brt, "Modern HUD RunBar");
                    brt.anchorMin = Vector2.zero;
                    brt.anchorMax = Vector2.one;
                    brt.pivot = new Vector2(0.5f, 0.5f);
                    brt.anchoredPosition = Vector2.zero;
                    brt.sizeDelta = new Vector2(4f, 4f);
                    brt.localScale = Vector3.one;
                }
                Image bimg = runBarTr.GetComponent<Image>();
                if (bimg != null && sprStaminaRing != null)
                {
                    Undo.RecordObject(bimg, "Modern HUD RunBar Sprite");
                    bimg.sprite = sprStaminaRing;
                    bimg.type = Image.Type.Filled;
                    bimg.fillMethod = Image.FillMethod.Radial360;
                    bimg.fillOrigin = (int)Image.Origin360.Top;
                    bimg.fillClockwise = true;
                    bimg.color = new Color(0.35f, 0.92f, 0.45f, 0.95f);
                    bimg.raycastTarget = false;
                }
            }

            // RunButton: crisp white running person icon
            Transform runBtnTr = runBgObj.transform.Find("RunButton");
            if (runBtnTr != null)
            {
                RectTransform rrt = runBtnTr.GetComponent<RectTransform>();
                if (rrt != null)
                {
                    Undo.RecordObject(rrt, "Modern HUD RunButton");
                    rrt.anchorMin = Vector2.zero;
                    rrt.anchorMax = Vector2.one;
                    rrt.pivot = new Vector2(0.5f, 0.5f);
                    rrt.anchoredPosition = Vector2.zero;
                    rrt.sizeDelta = new Vector2(-12f, -12f);
                    rrt.localScale = Vector3.one;
                }
                Image rimg = runBtnTr.GetComponent<Image>();
                if (rimg != null && sprIconRun != null)
                {
                    Undo.RecordObject(rimg, "Modern HUD RunButton Sprite");
                    rimg.sprite = sprIconRun;
                    rimg.color = Color.white;
                    rimg.preserveAspect = true;
                }
            }

            // openStaminaPanelButton: small crisp ^ badge at top-right rim of RunButton
            Transform staminaWrap = runBgObj.transform.Find("openStaminaPanelButton");
            if (staminaWrap != null)
            {
                RectTransform wrt = staminaWrap.GetComponent<RectTransform>();
                if (wrt != null)
                {
                    Undo.RecordObject(wrt, "Modern HUD Stamina Badge Wrapper");
                    wrt.anchorMin = Vector2.zero;
                    wrt.anchorMax = Vector2.one;
                    wrt.pivot = new Vector2(0.5f, 0.5f);
                    wrt.anchoredPosition = Vector2.zero;
                    wrt.sizeDelta = Vector2.zero;
                    wrt.localScale = Vector3.one;
                }

                Transform innerBtn = staminaWrap.Find("openStaminaPanelButton") ?? staminaWrap;
                RectTransform irt = innerBtn.GetComponent<RectTransform>();
                if (irt != null)
                {
                    Undo.RecordObject(irt, "Modern HUD Stamina Badge");
                    irt.anchorMin = Vector2.one;
                    irt.anchorMax = Vector2.one;
                    irt.pivot = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = new Vector2(-6f, -6f);
                    irt.sizeDelta = new Vector2(36f, 36f);
                    irt.localScale = Vector3.one;
                }
                Image iimg = innerBtn.GetComponent<Image>();
                if (iimg != null && sprUpgradeBadge != null)
                {
                    Undo.RecordObject(iimg, "Modern HUD Stamina Badge Sprite");
                    iimg.sprite = sprUpgradeBadge;
                    iimg.color = Color.white;
                    iimg.preserveAspect = true;
                }
            }

            // Hide floating electricity icon
            Transform elecImg = runBgObj.transform.Find("Image");
            if (elecImg != null) elecImg.gameObject.SetActive(false);

            // STAMINA AMOUNT TEXT (20%) clean small white text above Run button & ^ badge
            Transform staminaTxtTr = runBgObj.transform.Find("STAMINA AMOUNT TEXT");
            if (staminaTxtTr != null)
            {
                RectTransform trt = staminaTxtTr.GetComponent<RectTransform>();
                if (trt != null)
                {
                    Undo.RecordObject(trt, "Modern HUD Stamina Text");
                    trt.anchorMin = new Vector2(0.5f, 1f);
                    trt.anchorMax = new Vector2(0.5f, 1f);
                    trt.pivot = new Vector2(0.5f, 0.5f);
                    trt.anchoredPosition = new Vector2(4f, 22f);
                    trt.sizeDelta = new Vector2(96f, 28f);
                    trt.localScale = Vector3.one;
                }
                Text stxt = staminaTxtTr.GetComponent<Text>();
                if (stxt != null)
                {
                    Undo.RecordObject(stxt, "Modern HUD Stamina Text Style");
                    stxt.color = new Color(0.95f, 0.97f, 1f, 0.95f);
                    stxt.fontSize = 19;
                    stxt.alignment = TextAnchor.MiddleCenter;
                    stxt.raycastTarget = false;
                }
            }
            updatedCount++;
        }

        // 5. CENTER SCREEN: ICON EYE
        GameObject eyeObj = FindSceneObjectByName("Icon Eye");
        if (eyeObj != null)
        {
            RectTransform rt = eyeObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                Undo.RecordObject(rt, "Modern HUD Icon Eye");
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(46f, 46f);
                rt.localScale = Vector3.one;
            }
            Image img = eyeObj.GetComponent<Image>();
            if (img != null && sprIconEye != null)
            {
                Undo.RecordObject(img, "Modern HUD Icon Eye Sprite");
                img.sprite = sprIconEye;
                img.color = new Color(1f, 1f, 1f, 0.95f);
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            updatedCount++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[HorrorModernHUDGenerator] Modern Horror HUD berhasil diterapkan ke '{scene.name}' ({updatedCount} modul HUD diperbarui, 0 logic gameplay diubah).");

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Modern Horror HUD Diterapkan",
                $"Tampilan Modern Horror HUD berhasil diterapkan ke scene '{scene.name}' ({updatedCount} elemen HUD).\n\n" +
                "• Inventory kiri atas (< > scroll, slot kotak gelap, drag-and-drop utuh)\n" +
                "• Counter kertas + Gear putih di kanan atas\n" +
                "• RunButton (ring stamina tipis + badge ^ + teks %) & CrouchButton diagonal\n" +
                "• Dual Joystick minimalis + Ikon Mata tengah\n\n" +
                "Jangan lupa tekan Ctrl/Cmd+S untuk menyimpan scene!",
                "Mantap!"
            );
        }

        return updatedCount > 0;
    }

    private static void ApplyJoystickStyle(string goName, Vector2 anchor, Vector2 anchoredPos, Sprite bgSprite, Sprite knobSprite, ref int updatedCount)
    {
        GameObject joyObj = FindSceneObjectByName(goName);
        if (joyObj == null) return;

        RectTransform rt = joyObj.GetComponent<RectTransform>();
        if (rt != null)
        {
            Undo.RecordObject(rt, "Modern HUD " + goName);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(250f, 250f);
            rt.localScale = Vector3.one;
        }
        Image bgImg = joyObj.GetComponent<Image>();
        if (bgImg != null && bgSprite != null)
        {
            Undo.RecordObject(bgImg, "Modern HUD " + goName + " Sprite");
            bgImg.sprite = bgSprite;
            bgImg.color = Color.white;
        }

        if (joyObj.transform.childCount > 0)
        {
            Transform knobTr = joyObj.transform.GetChild(0);
            RectTransform krt = knobTr.GetComponent<RectTransform>();
            if (krt != null)
            {
                Undo.RecordObject(krt, "Modern HUD " + goName + " Knob");
                krt.anchorMin = new Vector2(0.5f, 0.5f);
                krt.anchorMax = new Vector2(0.5f, 0.5f);
                krt.pivot = new Vector2(0.5f, 0.5f);
                krt.anchoredPosition = Vector2.zero;
                krt.sizeDelta = new Vector2(86f, 86f);
                krt.localScale = Vector3.one;
            }
            Image kimg = knobTr.GetComponent<Image>();
            if (kimg != null && knobSprite != null)
            {
                Undo.RecordObject(kimg, "Modern HUD " + goName + " Knob Sprite");
                kimg.sprite = knobSprite;
                kimg.color = Color.white;
            }
        }
        updatedCount++;
    }

    private static Button EnsureArrowButton(Transform parent, string name, Sprite sprite, float anchorX, float posX)
    {
        Transform existing = parent.Find(name);
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");
        }

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(anchorX, 0.5f);
        rt.anchorMax = new Vector2(anchorX, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(posX, 0f);
        rt.sizeDelta = new Vector2(38f, 64f);
        rt.localScale = Vector3.one;

        Image img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = new Color(1f, 1f, 1f, 0.9f);
        img.preserveAspect = true;
        img.raycastTarget = true;

        Button btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
        btn.targetGraphic = img;
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        go.SetActive(false);
        return btn;
    }

    private static Sprite LoadSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteRoot + fileName);
    }

    private static GameObject FindSceneObjectByName(string exactName)
    {
        RectTransform[] all = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].gameObject.name == exactName)
                return all[i].gameObject;
        }
        return null;
    }
}
