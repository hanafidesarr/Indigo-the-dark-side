using UnityEngine;

public class RewardedAds : MonoBehaviour
{
    public PlayerController playerController;
    public GameControll gameControll;


    public enum RewardType
    {
        Stamina,
        EyePills
    }

    [System.Serializable]
    public class RewardConfig
    {
        public RewardType rewardType;
        public float staminaConsumptionReward;
        public float staminaRecoveryReward;
        public int amountEyePills;
    }

    private RewardConfig currentConfig;

    private void Start()
    {
        IronSourceRewardedVideoEvents.onAdRewardedEvent += OnAdRewarded;
    }

    public void ShowRewardedAd(RewardConfig config)
    {
        Debug.Log("📢 STARTING: " + config.rewardType);

        #if UNITY_EDITOR
            // 💡 Mode editor: langsung kasih reward tanpa iklan
            currentConfig = config;
            Debug.Log("🎮 UNITY_EDITOR MODE - memberikan reward langsung tanpa iklan.");
            SimulateReward();
        #else
            if (IronSource.Agent.isRewardedVideoAvailable())
            {
                currentConfig = config;
                Debug.Log("📢 Menampilkan Iklan Rewarded untuk: " + config.rewardType);
                IronSource.Agent.showRewardedVideo();
            }
            else
            {
                Debug.Log("⚠️ Rewarded Video tidak tersedia.");
            }
        #endif
        if (IronSource.Agent.isRewardedVideoAvailable())
        {
            currentConfig = config;
            Debug.Log("📢 Menampilkan Iklan Rewarded untuk: " + config.rewardType);

            // Simulasi reward di editor
            SimulateReward();
        }
        else
        {
            Debug.Log("⚠️ Rewarded Video tidak tersedia.");
        }
    }

    private void OnAdRewarded(IronSourcePlacement placement, IronSourceAdInfo adInfo)
    {
        ApplyReward();
    }

    public void SimulateReward() // untuk test di editor
    {
        ApplyReward();
    }

    private void ApplyReward()
    {
        if (currentConfig == null) return;

        Debug.Log("✅ Reward diberikan: " + currentConfig.rewardType);

        if (currentConfig.rewardType == RewardType.Stamina && playerController != null)
        {
            playerController.m_staminaConsumptionSpeed = Mathf.Max(0, playerController.m_staminaConsumptionSpeed - currentConfig.staminaConsumptionReward);
            playerController.m_staminaRecoverySpeed = Mathf.Min(100, playerController.m_staminaRecoverySpeed + currentConfig.staminaRecoveryReward);

        
            Debug.Log($"[RewardApplied] New RecoverySpeed: {playerController.m_staminaRecoverySpeed}, ConsumptionSpeed: {playerController.m_staminaConsumptionSpeed}");
        }


        if (currentConfig.rewardType == RewardType.EyePills && gameControll != null)
        {
            gameControll.AddEyePills(currentConfig.amountEyePills);
            Debug.Log($"[RewardApplied] EyePills: {currentConfig.amountEyePills}");
        }
    }

    private void OnDestroy()
    {
        IronSourceRewardedVideoEvents.onAdRewardedEvent -= OnAdRewarded;
    }
}
