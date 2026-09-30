using UnityEngine;
using UnityEngine.UI;

public class StaminaUI : MonoBehaviour
{
    public PlayerController playerController;
    public Text staminaText; // UI Text gabungan

    void Update()
    {
        if (playerController != null && staminaText != null)
        {
            // Ambil nilai asli langsung dari PlayerController
            float recoverySpeed = playerController.m_staminaRecoverySpeed;
            float consumptionSpeed = playerController.m_staminaConsumptionSpeed;

            // Hitung waktu pulih penuh
            float secondsToFull = (recoverySpeed > 0) 
                ? playerController.m_maxStamina / recoverySpeed 
                : Mathf.Infinity;

            // Tampilkan keduanya di UI
            staminaText.text =
                // $"Recovery Speed: {recoverySpeed:F1}\n" +
                // $"Consumption Speed: {consumptionSpeed:F1}\n" +
                // $"Pulih penuh dalam {secondsToFull:F1} detik";
                
                $"{recoverySpeed}%";
        }
    }
}
