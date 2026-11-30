using UnityEngine;

public class BannerAds : MonoBehaviour
{
    private void Start()
    {
        if (!IronSourceInit.AreAdsEnabled) return;

        if (IronSourceInit.IsInitialized)
        {
            ShowBanner();
        }
        else
        {
            IronSourceEvents.onSdkInitializationCompletedEvent += ShowBanner;
        }
    }

    private void ShowBanner()
    {
        if (!IronSourceInit.AreAdsEnabled) return;

        Debug.Log("📢 Load Banner");
        IronSource.Agent.loadBanner(IronSourceBannerSize.BANNER, IronSourceBannerPosition.TOP);
        IronSource.Agent.displayBanner();
    }

    private void OnDestroy()
    {
        try
        {
            IronSource.Agent.destroyBanner();
        }
        catch { }
    }
}
