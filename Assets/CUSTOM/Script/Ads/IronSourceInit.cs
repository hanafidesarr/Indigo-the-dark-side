using UnityEngine;

public class IronSourceInit : MonoBehaviour
{
    [Header("Isi App Key dari Inspector")]
    public string androidAppKey = "ISI_APP_KEY_ANDROID_KAMU";
    public string iosAppKey = "ISI_APP_KEY_IOS_KAMU";

    [Header("Test Mode Settings")]
    [Tooltip("Master switch iklan di Inspector. Jika false, iklan 100% OFF.")]
    public bool enableAdsInInspector = true;

    [Tooltip("Otomatis matikan iklan jika sedang berjalan di Unity Editor.")]
    public bool disableAdsInEditor = true;

    public const string DEV_DISABLE_ADS_KEY = "DEV_TEST_DISABLE_ADS";

    private static IronSourceInit instance;
    public static bool IsInitialized { get; private set; }

    /// <summary>
    /// Master status apakah iklan diizinkan muncul saat ini.
    /// Mengecek Inspector toggle, status Editor, dan Dev Secret Tap (PlayerPrefs).
    /// </summary>
    public static bool AreAdsEnabled
    {
        get
        {
            if (instance != null && !instance.enableAdsInInspector) return false;
            if (instance != null && instance.disableAdsInEditor && Application.isEditor) return false;
            if (PlayerPrefs.GetInt(DEV_DISABLE_ADS_KEY, 0) == 1) return false;
            return true;
        }
    }

    /// <summary>
    /// Toggle status test mode disable ads via PlayerPrefs (Secret Tap).
    /// Mengembalikan true jika iklan sekarang dimatikan, false jika diaktifkan kembali.
    /// </summary>
    public static bool ToggleSecretAdsDisabled()
    {
        bool currentlyDisabled = PlayerPrefs.GetInt(DEV_DISABLE_ADS_KEY, 0) == 1;
        bool newState = !currentlyDisabled;
        PlayerPrefs.SetInt(DEV_DISABLE_ADS_KEY, newState ? 1 : 0);
        PlayerPrefs.Save();

        if (newState)
        {
            Debug.Log("🛑 [DEV TEST MODE] Iklan DINONAKTIFKAN (Ads OFF)!");
            // Hancurkan banner yang mungkin sedang tampil
            try { IronSource.Agent.destroyBanner(); } catch { }
        }
        else
        {
            Debug.Log("✅ [DEV TEST MODE] Iklan DIAKTIFKAN KEMBALI (Ads ON)!");
        }

        return newState;
    }

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(this.gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(this.gameObject);
    }

    private void Start()
    {
        if (!AreAdsEnabled)
        {
            Debug.Log("🛑 [Test Mode] IronSource Ads DINONAKTIFKAN (Inspector / Dev Secret Tap). Inisialisasi SDK dilewati.");
            IsInitialized = false;
            return;
        }

        string appKey = "";
#if UNITY_ANDROID
        appKey = androidAppKey;
#elif UNITY_IOS
        appKey = iosAppKey;
#endif

        if (!string.IsNullOrEmpty(appKey))
        {
            IronSourceEvents.onSdkInitializationCompletedEvent += () =>
            {
                Debug.Log("✅ IronSource SDK siap");
                IsInitialized = true;
            };

            IronSource.Agent.init(appKey);
            Debug.Log("✅ IronSource SDK init dengan appKey: " + appKey);
        }
        else
        {
            Debug.LogWarning("❌ AppKey kosong! Isi di Inspector.");
        }
    }
}
