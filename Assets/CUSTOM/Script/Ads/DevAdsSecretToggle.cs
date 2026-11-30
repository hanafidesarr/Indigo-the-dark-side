using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sistem Secret Tap / Developer Toggle untuk mematikan/menyalakan iklan saat testing di HP Android & Editor.
/// 
/// CARA MENGGUNAKAN:
/// 1. Di HP: Tap pojok KIRI-ATAS layar (area 25% lebar x 25% tinggi) sebanyak 5x berturut-turut dalam 3 detik.
/// 2. Di PC / Editor: Tekan tombol F9 atau Backquote (~).
/// 3. Akan muncul Toast notifikasi visual langsung di layar ("Ads DISABLED" / "Ads ENABLED").
/// 4. Pilihan disimpan di PlayerPrefs sehingga tetap aktif meski game di-restart.
/// </summary>
public class DevAdsSecretToggle : MonoBehaviour
{
    private static DevAdsSecretToggle instance;

    private int tapCount = 0;
    private float lastTapTime = 0f;
    private const float TAP_TIMEOUT = 3.0f;
    private const int REQUIRED_TAPS = 5;

    // Toast UI state
    private string toastMessage = "";
    private float toastEndTime = 0f;
    private bool toastIsDisabledState = false;

    private GUIStyle boxStyle;
    private GUIStyle headerStyle;
    private GUIStyle messageStyle;
    private bool stylesInitialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitialize()
    {
        if (instance != null) return;

        GameObject go = new GameObject("[DevAdsSecretToggle]");
        instance = go.AddComponent<DevAdsSecretToggle>();
        DontDestroyOnLoad(go);

        // Jika saat start ads dalam keadaan mati, tampilkan info toast singkat
        if (PlayerPrefs.GetInt(IronSourceInit.DEV_DISABLE_ADS_KEY, 0) == 1)
        {
            instance.ShowToast("🛑 Iklan Sedang DINONAKTIFKAN (Ads OFF)\nTap pojok kiri atas 5x untuk mengaktifkan", true, 3.5f);
        }
    }

    private void Update()
    {
        // 1. Keyboard shortcut untuk testing cepat di Editor / PC
        if (Input.GetKeyDown(KeyCode.F9) || Input.GetKeyDown(KeyCode.BackQuote))
        {
            ExecuteToggle();
            return;
        }

        // 2. Secret Tap di pojok kiri atas layar (Mobile / Touch / Mouse)
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePos = Input.mousePosition;
            bool isInTopLeftZone = mousePos.x <= Screen.width * 0.28f && mousePos.y >= Screen.height * 0.72f;

            if (isInTopLeftZone)
            {
                float currentTime = Time.realtimeSinceStartup;
                if (currentTime - lastTapTime > TAP_TIMEOUT)
                {
                    tapCount = 0;
                }

                lastTapTime = currentTime;
                tapCount++;

                if (tapCount >= REQUIRED_TAPS)
                {
                    tapCount = 0;
                    ExecuteToggle();
                }
                else
                {
                    // Beri feedback di console
                    Debug.Log($"[DevAdsToggle] Secret Tap: {tapCount}/{REQUIRED_TAPS} (Pojok Kiri Atas)");
                }
            }
        }
    }

    private void ExecuteToggle()
    {
        bool isNowDisabled = IronSourceInit.ToggleSecretAdsDisabled();

        if (isNowDisabled)
        {
            ShowToast("🛑 TEST MODE: IKLAN DINONAKTIFKAN!\n(Banner, Interstitial & Rewarded Ads OFF)", true, 4.0f);
        }
        else
        {
            ShowToast("✅ TEST MODE: IKLAN DIAKTIFKAN KEMBALI!\n(Semua iklan kembali normal)", false, 4.0f);
        }
    }

    public void ShowToast(string message, bool isDisabledState, float duration = 3.5f)
    {
        toastMessage = message;
        toastIsDisabledState = isDisabledState;
        toastEndTime = Time.realtimeSinceStartup + duration;
    }

    private void InitStyles()
    {
        if (stylesInitialized && boxStyle != null) return;

        // Background box style
        Texture2D bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0.08f, 0.08f, 0.12f, 0.92f));
        bgTex.Apply();

        boxStyle = new GUIStyle();
        boxStyle.normal.background = bgTex;
        boxStyle.padding = new RectOffset(16, 16, 12, 12);
        boxStyle.alignment = TextAnchor.MiddleCenter;

        int baseFontSize = Mathf.Clamp(Screen.height / 35, 14, 26);

        headerStyle = new GUIStyle();
        headerStyle.fontSize = (int)(baseFontSize * 1.15f);
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.alignment = TextAnchor.MiddleCenter;
        headerStyle.normal.textColor = new Color(1f, 0.82f, 0.2f); // Gold

        messageStyle = new GUIStyle();
        messageStyle.fontSize = baseFontSize;
        messageStyle.fontStyle = FontStyle.Bold;
        messageStyle.alignment = TextAnchor.MiddleCenter;
        messageStyle.wordWrap = true;

        stylesInitialized = true;
    }

    private void OnGUI()
    {
        if (Time.realtimeSinceStartup > toastEndTime || string.IsNullOrEmpty(toastMessage))
            return;

        InitStyles();

        // Posisi Toast di bagian atas tengah layar
        float boxWidth = Mathf.Min(Screen.width * 0.85f, 650f);
        float boxHeight = Mathf.Max(Screen.height * 0.12f, 95f);
        float posX = (Screen.width - boxWidth) * 0.5f;
        float posY = Screen.height * 0.05f;

        Rect toastRect = new Rect(posX, posY, boxWidth, boxHeight);

        // Gambar background box
        GUI.Box(toastRect, GUIContent.none, boxStyle);

        // Header
        Rect headerRect = new Rect(posX, posY + 8, boxWidth, 24);
        GUI.Label(headerRect, "— NIGHTMARE SIDE NUSANTARA : TEST MODE —", headerStyle);

        // Message
        messageStyle.normal.textColor = toastIsDisabledState ? new Color(1f, 0.45f, 0.45f) : new Color(0.45f, 1f, 0.55f);
        Rect msgRect = new Rect(posX + 10, posY + 32, boxWidth - 20, boxHeight - 36);
        GUI.Label(msgRect, toastMessage, messageStyle);
    }
}
