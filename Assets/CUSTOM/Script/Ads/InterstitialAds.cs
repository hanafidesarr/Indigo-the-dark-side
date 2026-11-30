using UnityEngine;

public class InterstitialAds : MonoBehaviour
{
    private bool hasShown = false;

    private void OnEnable()
    {
        IronSourceInterstitialEvents.onAdReadyEvent += OnInterstitialReady;
    }

    private void OnDisable()
    {
        IronSourceInterstitialEvents.onAdReadyEvent -= OnInterstitialReady;
    }

    private void Start()
    {
        if (IronSourceInit.AreAdsEnabled)
        {
            LoadInterstitial();
        }
    }

    private void LoadInterstitial()
    {
        if (!IronSourceInit.AreAdsEnabled) return;

        Debug.Log("🔄 Load Interstitial");
        IronSource.Agent.loadInterstitial();
    }

    private void OnInterstitialReady(IronSourceAdInfo adInfo)
    {
        Debug.Log("📢 Interstitial Ready");
    }

    public void ShowInterstitial()
    {
        if (!IronSourceInit.AreAdsEnabled)
        {
            Debug.Log("🛑 [Test Mode] Interstitial Ads dilewati karena iklan dinonaktifkan.");
            return;
        }

        if (IronSource.Agent.isInterstitialReady() && !hasShown)
        {
            Debug.Log("📢 Show Interstitial");
            IronSource.Agent.showInterstitial();
            hasShown = true;
        }
        else
        {
            Debug.Log("⚠️ Interstitial belum siap, load dulu");
            LoadInterstitial();
        }
    }

    public void ResetInterstitial()
    {
        hasShown = false;
        if (IronSourceInit.AreAdsEnabled)
        {
            LoadInterstitial();
        }
    }
}
