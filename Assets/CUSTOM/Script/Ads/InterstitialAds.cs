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
        LoadInterstitial();
    }

    private void LoadInterstitial()
    {
        Debug.Log("🔄 Load Interstitial");
        IronSource.Agent.loadInterstitial();
    }

    private void OnInterstitialReady(IronSourceAdInfo adInfo)
    {
        Debug.Log("📢 Interstitial Ready");
    }

    public void ShowInterstitial()
    {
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
        LoadInterstitial();
    }
}
