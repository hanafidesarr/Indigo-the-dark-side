using UnityEngine;
using UnityEngine.UI;

public class RewardPanelController : MonoBehaviour
{
    [Header("Panels")]
    public GameObject staminaRewardPanel;
    public GameObject eyePillsRewardPanel;

    [Header("Descriptions")]
    public Text staminaDescriptionText;
    public Text eyePillsDescriptionText;

    [Header("Buttons")]
    public Button staminaRewardButton;
    public Button eyePillsRewardButton;
    public Button openStaminaPanelButton;
    public Button openEyePillsPanelButton;

    public RewardedAds rewardedAdsScript;

    [Header("Reward Configs")]
    public RewardedAds.RewardConfig staminaConfig;
    public RewardedAds.RewardConfig eyePillsConfig;

    private void Start()
    {
        staminaRewardPanel.SetActive(false);
        eyePillsRewardPanel.SetActive(false);

        openStaminaPanelButton.onClick.AddListener(OpenStaminaPanel);
        openEyePillsPanelButton.onClick.AddListener(OpenEyePillsPanel);

        staminaRewardButton.onClick.AddListener(() =>
        {
            rewardedAdsScript.ShowRewardedAd(staminaConfig);
            CloseStaminaPanel();
        });

        eyePillsRewardButton.onClick.AddListener(() =>
        {
            rewardedAdsScript.ShowRewardedAd(eyePillsConfig);
            CloseEyePillsPanel();
        });

        // staminaDescriptionText.text = "Tonton iklan untuk mendapatkan stamina tambahan!";
        // eyePillsDescriptionText.text = "Tonton iklan untuk mendapatkan Eye Pills!";
    }

    private void OpenStaminaPanel()
    {
        if (staminaDescriptionText != null)
            staminaDescriptionText.text = LocalizationManager.Get("REWARD_STAMINA_DESC");
        staminaRewardPanel.SetActive(true);
    }

    public void CloseStaminaPanel()
    {
        staminaRewardPanel.SetActive(false);
    }

    private void OpenEyePillsPanel()
    {
        if (eyePillsDescriptionText != null)
            eyePillsDescriptionText.text = LocalizationManager.Get("REWARD_EYEPILLS_DESC");
        eyePillsRewardPanel.SetActive(true);
    }

    public void CloseEyePillsPanel()
    {
        eyePillsRewardPanel.SetActive(false);
    }
}
