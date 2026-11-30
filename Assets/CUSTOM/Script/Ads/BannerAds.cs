using UnityEngine;

public class BannerAds : MonoBehaviour
{
    private void Start()
    {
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
        Debug.Log("📢 Load Banner");
        IronSource.Agent.loadBanner(IronSourceBannerSize.BANNER, IronSourceBannerPosition.TOP);
        IronSource.Agent.displayBanner();
    }

    private void OnDestroy()
    {
        IronSource.Agent.destroyBanner();
    }
}
