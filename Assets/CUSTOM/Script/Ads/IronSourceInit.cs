using UnityEngine;

public class IronSourceInit : MonoBehaviour
{
    [Header("Testing & Build Mode")]
    [Tooltip("Centang untuk mengaktifkan iklan. Hapus centang (uncheck) jika ingin build APK testing tanpa iklan.")]
    public bool enableAds = true;

    [Header("Isi App Key dari Inspector")]
    public string androidAppKey = "ISI_APP_KEY_ANDROID_KAMU";
    public string iosAppKey = "ISI_APP_KEY_IOS_KAMU";

    private static IronSourceInit instance;
    public static bool IsInitialized { get; private set; }

    /// <summary>
    /// Master status apakah iklan diaktifkan saat build / runtime.
    /// Jika enableAds di Inspector di-uncheck, nilai ini bernilai false.
    /// </summary>
    public static bool AreAdsEnabled
    {
        get
        {
            if (instance != null) return instance.enableAds;
            return true;
        }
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
        if (!enableAds)
        {
            Debug.Log("🛑 [Test Mode] 'Enable Ads' dimatikan di Inspector. Seluruh inisialisasi dan penampilan iklan dilewati.");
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
