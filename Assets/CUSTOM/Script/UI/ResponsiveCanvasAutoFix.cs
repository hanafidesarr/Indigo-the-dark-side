using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityStandardAssets.CrossPlatformInput;

/// <summary>
/// Otomatis memastikan seluruh Canvas UI & MobileControll di semua scene bersifat responsif
/// (ScaleWithScreenSize match=0.5, Safe Area, dan anti-tabrakan tombol untuk HP biasa,
/// layar memanjang 20:9, tablet, maupun Samsung Galaxy Z Fold lipat/terbuka) saat runtime,
/// tanpa menambah menu Unity Editor dan tanpa mengedit ulang setiap scene.
/// </summary>
public static class ResponsiveCanvasAutoFix
{
    private static bool _initialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        SceneManager.sceneLoaded += OnSceneLoaded;
        FixAllCanvasesInActiveScenes();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FixAllCanvasesInActiveScenes();
    }

    public static void FixAllCanvasesInActiveScenes()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (canvases == null || canvases.Length == 0) return;

        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas == null) continue;

            // Jangan sentuh WorldSpace Canvas (papan 3D / UI di dalam dunia 3D)
            if (canvas.renderMode == RenderMode.WorldSpace) continue;

            // Panel Show Object sudah dikelola khusus oleh UIObjectPopup (termasuk Safe Area + margin black_BG2.png)
            if (canvas.GetComponent<UIObjectPopup>() != null) continue;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                bool wasConstantPixel = scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize;
                if (wasConstantPixel)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0.5f;
                }
                else if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    // Perbaiki Canvas yang memakai Width-only (match=0) seperti MainMenu agar tidak terpotong di HP 19.5:9 / 20:9
                    if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight &&
                        Mathf.Approximately(scaler.matchWidthOrHeight, 0f))
                    {
                        scaler.matchWidthOrHeight = 0.5f;
                    }
                }
            }

            string canvasName = canvas.gameObject.name;

            // Perbaiki posisi teks "Text Show Saved OPTION / CONTROLL" yang sebelumnya di y=+492 (terlempar keluar layar 720p)
            if (canvasName.Contains("Text Show Saved"))
            {
                FixSavedToastLayout(canvas.transform);
            }
            // Pastikan teks cutscene pada CutsceneCanvas / Canvas Transition Text tidak terpotong kiri-kanan
            else if (canvasName == "CutsceneCanvas" || canvasName == "Canvas Transition Text")
            {
                FixCutsceneTextsWrap(canvas.transform);
            }

            // Pasang auto-fitter responsif pada MobileControll (cari secara rekursif karena berada di bawah Canvas/InGameUI/MobileControll!)
            Transform mobileCtrl = FindChildRecursive(canvas.transform, "MobileControll");
            if (mobileCtrl != null && mobileCtrl.GetComponent<ResponsiveMobileControlFitter>() == null)
            {
                mobileCtrl.gameObject.AddComponent<ResponsiveMobileControlFitter>();
            }
        }
    }

    private static Transform FindChildRecursive(Transform root, string targetName)
    {
        if (root == null) return null;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child == null) continue;
            if (child.name == targetName) return child;
            Transform nested = FindChildRecursive(child, targetName);
            if (nested != null) return nested;
        }
        return null;
    }

    private static void FixSavedToastLayout(Transform canvasRoot)
    {
        Text[] texts = canvasRoot.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Text t = texts[i];
            if (t == null) continue;
            RectTransform rt = t.rectTransform;
            if (rt.anchoredPosition.y > 400f)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -64f);
            }
        }
    }

    private static void FixCutsceneTextsWrap(Transform canvasRoot)
    {
        Text[] texts = canvasRoot.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Text t = texts[i];
            if (t == null) continue;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }
    }
}

/// <summary>
/// Menjaga seluruh tombol MobileControll (JoystickMovement, JoystickLook, CrouchButton,
/// RunButtonBG, MenuButton, Inventory) tetap proporsional, menghormati Safe Area, dan
/// tidak pernah saling menabrak di rasio layar ekstrem seperti Samsung Galaxy Z Fold
/// (Cover Screen 2.7:1, Unfolded 1.25:1, maupun Portrait).
/// </summary>
public class ResponsiveMobileControlFitter : MonoBehaviour
{
    private RectTransform mobileRt;
    private RectTransform joyMoveRt;
    private RectTransform joyLookRt;
    private RectTransform crouchRt;
    private RectTransform runBgRt;
    private RectTransform menuBtnRt;
    private RectTransform menuBgRt;
    private RectTransform inventoryRt;

    private Vector2 lastRectSize = Vector2.zero;
    private Rect lastSafeArea = Rect.zero;

    private void Awake()
    {
        CacheChildren();
    }

    private void Start()
    {
        ApplyLayout(force: true);
    }

    private void OnEnable()
    {
        ApplyLayout(force: true);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (!isActiveAndEnabled) return;
        ApplyLayout(force: false);
    }

    private void CacheChildren()
    {
        mobileRt = transform as RectTransform;
        joyMoveRt = transform.Find("JoystickMovement") as RectTransform;
        joyLookRt = transform.Find("JoystickLook") as RectTransform;
        crouchRt = transform.Find("CrouchButton") as RectTransform;
        runBgRt = transform.Find("RunButtonBG") as RectTransform;
        menuBtnRt = transform.Find("MenuButton") as RectTransform;
        menuBgRt = transform.Find("MenuButton_BlackBG") as RectTransform;
        inventoryRt = transform.Find("Inventory") as RectTransform;
    }

    public void ApplyLayout(bool force)
    {
        if (mobileRt == null) CacheChildren();
        if (mobileRt == null) return;

        float canvasW = mobileRt.rect.width;
        float canvasH = mobileRt.rect.height;
        if (canvasW < 100f || canvasH < 100f) return;

        Rect safe = Screen.safeArea;
        if (!force &&
            Mathf.Approximately(lastRectSize.x, canvasW) &&
            Mathf.Approximately(lastRectSize.y, canvasH) &&
            lastSafeArea == safe)
        {
            return;
        }

        lastRectSize = new Vector2(canvasW, canvasH);
        lastSafeArea = safe;

        // Re-check MenuButton_BlackBG jika baru dibuat oleh HorrorUIThemeManager
        if (menuBgRt == null) menuBgRt = transform.Find("MenuButton_BlackBG") as RectTransform;

        float sw = Mathf.Max(1f, Screen.width);
        float sh = Mathf.Max(1f, Screen.height);
        if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, sw, sh);

        float safeLeft = Mathf.Clamp((safe.xMin / sw) * canvasW, 0f, canvasW * 0.12f);
        float safeRight = Mathf.Clamp(((sw - safe.xMax) / sw) * canvasW, 0f, canvasW * 0.12f);
        float safeBottom = Mathf.Clamp((safe.yMin / sh) * canvasH, 0f, canvasH * 0.12f);
        float safeTop = Mathf.Clamp(((sh - safe.yMax) / sh) * canvasH, 0f, canvasH * 0.12f);

        float usableW = Mathf.Max(320f, canvasW - safeLeft - safeRight);
        float usableH = Mathf.Max(320f, canvasH - safeBottom - safeTop);

        // Skala adaptif: normal 1.0 di 16:9 & Unfolded Landscape, menyusut proporsional di Z Fold Cover Screen / layar sempit
        float scaleH = Mathf.Clamp(usableH / 860f, 0.56f, 1.0f);
        float scaleW = Mathf.Clamp(usableW / 1150f, 0.56f, 1.0f);
        float hudScale = Mathf.Min(scaleH, scaleW);

        float edgePadX = 36f * hudScale;
        float edgePadY = 28f * hudScale;

        float joyBaseSize = 250f;
        float joySize = joyBaseSize * hudScale;
        float joyHalf = joySize * 0.5f;
        float joyCenterY = safeBottom + edgePadY + joyHalf;

        // 1. JoystickMovement (Kiri-Bawah)
        if (joyMoveRt != null)
        {
            joyMoveRt.anchorMin = Vector2.zero;
            joyMoveRt.anchorMax = Vector2.zero;
            joyMoveRt.pivot = new Vector2(0.5f, 0.5f);
            joyMoveRt.localScale = Vector3.one * hudScale;
            joyMoveRt.anchoredPosition = new Vector2(safeLeft + edgePadX + joyHalf, joyCenterY);
        }

        // 2. JoystickLook (Kanan-Bawah)
        if (joyLookRt != null)
        {
            joyLookRt.anchorMin = new Vector2(1f, 0f);
            joyLookRt.anchorMax = new Vector2(1f, 0f);
            joyLookRt.pivot = new Vector2(0.5f, 0.5f);
            joyLookRt.localScale = Vector3.one * hudScale;
            joyLookRt.anchoredPosition = new Vector2(-(safeRight + edgePadX + joyHalf), joyCenterY);
        }

        // 3. MenuButton & MenuButton_BlackBG
        //    Di scene Karthulia: dipindahkan ke KIRI-ATAS sejajar rapi di sebelah kiri Inventory!
        //    Di scene lain: tetap di Kanan-Atas.
        bool isKarthuliaScene = SceneManager.GetActiveScene().name.Equals("Karthulia", System.StringComparison.OrdinalIgnoreCase);
        float menuBaseSize = isKarthuliaScene ? 64f : 58f;
        float menuSize = menuBaseSize * hudScale;
        float menuHalf = menuSize * 0.5f;
        float invH = 108f * hudScale;

        Vector2 menuAnchor = isKarthuliaScene ? new Vector2(0f, 1f) : Vector2.one;
        Vector2 menuPos = isKarthuliaScene
            ? new Vector2(safeLeft + edgePadX + menuHalf, -(safeTop + edgePadY + invH * 0.5f))
            : new Vector2(-(safeRight + edgePadX + menuHalf), -(safeTop + edgePadY + menuHalf));

        if (menuBtnRt != null)
        {
            menuBtnRt.anchorMin = menuAnchor;
            menuBtnRt.anchorMax = menuAnchor;
            menuBtnRt.pivot = new Vector2(0.5f, 0.5f);
            menuBtnRt.sizeDelta = new Vector2(menuBaseSize, menuBaseSize);
            menuBtnRt.localScale = Vector3.one * hudScale;
            menuBtnRt.anchoredPosition = menuPos;
        }
        if (menuBgRt != null)
        {
            menuBgRt.anchorMin = menuAnchor;
            menuBgRt.anchorMax = menuAnchor;
            menuBgRt.pivot = new Vector2(0.5f, 0.5f);
            menuBgRt.sizeDelta = new Vector2(menuBaseSize + 10f, menuBaseSize + 10f);
            menuBgRt.localScale = Vector3.one * hudScale;
            menuBgRt.anchoredPosition = menuPos;
        }

        // 4. RunButtonBG & CrouchButton (Adaptif: bertumpuk diagonal di layar normal, melebar ke kiri joystick di layar pipih seperti Z Fold Cover!)
        float runSize = 96f * hudScale;
        float staminaLabelH = 30f * hudScale;
        float crouchSize = 88f * hudScale;
        float gap = 18f * hudScale;

        float joyTopY = safeBottom + edgePadY + joySize;
        float menuBottomY = isKarthuliaScene
            ? canvasH - (safeTop + edgePadY)
            : canvasH - (safeTop + edgePadY + menuSize + gap);
        float verticalHeadroom = menuBottomY - joyTopY;
        float stackedNeeded = crouchSize + runSize + staminaLabelH + gap * 2.5f;

        bool useCompactSideLayout = verticalHeadroom < stackedNeeded;

        if (useCompactSideLayout)
        {
            // Layar sangat pipih (misal Samsung Z Fold Cover Screen Landscape 2.7:1):
            // RunButtonBG di atas JoystickLook (aman di bawah batas atas), CrouchButton di sisi KIRI JoystickLook!
            if (runBgRt != null)
            {
                float maxRunY = menuBottomY - (runSize * 0.5f + staminaLabelH);
                float desiredRunY = joyTopY + gap + runSize * 0.5f;
                float runY = Mathf.Min(desiredRunY, maxRunY);

                runBgRt.anchorMin = new Vector2(1f, 0f);
                runBgRt.anchorMax = new Vector2(1f, 0f);
                runBgRt.pivot = new Vector2(0.5f, 0.5f);
                runBgRt.localScale = Vector3.one * hudScale;
                runBgRt.anchoredPosition = new Vector2(-(safeRight + edgePadX + runSize * 0.5f), runY);
            }

            if (crouchRt != null)
            {
                float crouchX = -(safeRight + edgePadX + joySize + gap + crouchSize * 0.5f);
                float crouchY = safeBottom + edgePadY + crouchSize * 0.5f + 12f * hudScale;

                crouchRt.anchorMin = new Vector2(1f, 0f);
                crouchRt.anchorMax = new Vector2(1f, 0f);
                crouchRt.pivot = new Vector2(0.5f, 0.5f);
                crouchRt.localScale = Vector3.one * hudScale;
                crouchRt.anchoredPosition = new Vector2(crouchX, crouchY);
            }
        }
        else
        {
            // Layar normal / tinggi (16:9, 20:9, Z Fold Unfolded, Tablet):
            // Susunan diagonal klasik di atas JoystickLook dengan jarak aman dari batas atas
            float crouchY = joyTopY + gap + crouchSize * 0.5f;
            if (crouchRt != null)
            {
                crouchRt.anchorMin = new Vector2(1f, 0f);
                crouchRt.anchorMax = new Vector2(1f, 0f);
                crouchRt.pivot = new Vector2(0.5f, 0.5f);
                crouchRt.localScale = Vector3.one * hudScale;
                crouchRt.anchoredPosition = new Vector2(-(safeRight + edgePadX + joySize * 0.55f), crouchY);
            }

            if (runBgRt != null)
            {
                float maxRunY = menuBottomY - (runSize * 0.5f + staminaLabelH);
                float desiredRunY = crouchY + crouchSize * 0.5f + gap * 0.7f + runSize * 0.45f;
                float runY = Mathf.Min(desiredRunY, maxRunY);

                runBgRt.anchorMin = new Vector2(1f, 0f);
                runBgRt.anchorMax = new Vector2(1f, 0f);
                runBgRt.pivot = new Vector2(0.5f, 0.5f);
                runBgRt.localScale = Vector3.one * hudScale;
                runBgRt.anchoredPosition = new Vector2(-(safeRight + edgePadX + runSize * 0.5f), runY);
            }
        }

        // 5. Inventory (Kiri-Atas; di Karthulia bergeser rapi di sebelah kanan icon gear MenuButton)
        if (inventoryRt != null)
        {
            float invStartX = isKarthuliaScene
                ? safeLeft + edgePadX + menuSize + gap
                : safeLeft + edgePadX;
            float maxInvWorldW = isKarthuliaScene
                ? Mathf.Max(180f, usableW - (edgePadX * 2f + menuSize + gap + 24f * hudScale))
                : Mathf.Max(180f, usableW - (edgePadX * 2f + menuSize + 36f * hudScale));
            float invUnscaledW = Mathf.Min(524f, maxInvWorldW / hudScale);

            inventoryRt.anchorMin = new Vector2(0f, 1f);
            inventoryRt.anchorMax = new Vector2(0f, 1f);
            inventoryRt.pivot = new Vector2(0f, 1f);
            inventoryRt.localScale = Vector3.one * hudScale;
            inventoryRt.sizeDelta = new Vector2(invUnscaledW, 108f);
            inventoryRt.anchoredPosition = new Vector2(invStartX, -(safeTop + edgePadY));
        }

        // 6. Sinkronkan ulang m_StartPos semua Joystick agar titik tengah knob akurat setelah reposisi / fold-unfold!
        Canvas.ForceUpdateCanvases();
        Joystick[] joysticks = GetComponentsInChildren<Joystick>(true);
        for (int i = 0; i < joysticks.Length; i++)
        {
            if (joysticks[i] != null) joysticks[i].RefreshStartPosition();
        }
    }
}
