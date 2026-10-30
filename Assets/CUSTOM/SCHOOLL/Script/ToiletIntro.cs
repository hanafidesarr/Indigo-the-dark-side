using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ToiletIntro : MonoBehaviour
{
  
    public GameObject inventoryUI;
        
    [Header("Camera Look Down")]
    public Transform playerCamera;
    public float lookDownAngle = 25f; // derajat lihat ke bawah
    public float lookDownSpeed = 3f;

    [Header("Camera Shake")]
    public Transform cameraTransform;
    public float shakeDuration = 0.5f;
    public float shakeIntensity = 0.05f;

    [Header("Durasi Kencing")]
    public float peeDuration = 3f;

    bool isPlaying = false;

    [Header("UI Text")]
    public Text innerText;
    public float textDuration = 2f;

    [Header("Sound (Optional)")]
    public AudioSource peeSound;

    [Header("Particle")]
    public GameObject peeParticle;

    private void Start()
    {
        if (innerText != null)
            innerText.gameObject.SetActive(false);

        if (peeParticle != null)
            peeParticle.SetActive(false);

        if (peeSound != null)
            peeSound.Stop(); // 🔥 paksa diam di awal
        if (inventoryUI != null)
            inventoryUI.SetActive(false);
    }

    public void StartPeeSequence()
    {
        if (isPlaying) return;
        isPlaying = true;

        StartCoroutine(PeeSequence());
    }
    
    IEnumerator PeeSequence()
    {
        StartCoroutine(LookDownCamera());
        // ❌ hide inventory saat mulai
        if (inventoryUI != null)
            inventoryUI.SetActive(false);

        // 🔊 sound mulai
        if (peeSound != null)
        {
            peeSound.loop = false;
            peeSound.Play();
        }

        // 💦 particle mulai
        if (peeParticle != null)
            peeParticle.SetActive(true);

        // ⏳ tunggu DURASI KENCING
        yield return new WaitForSeconds(peeDuration);

        // 🔇 stop sound
        if (peeSound != null)
            peeSound.Stop();

        // 💦 stop particle
        if (peeParticle != null)
        {
            var ps = peeParticle.GetComponent<ParticleSystem>();
            if (ps != null) ps.Stop();

            peeParticle.SetActive(false);
        }

        // 📸 SHAKE setelah selesai kencing
        yield return StartCoroutine(CameraShake());
        Handheld.Vibrate();
        
        // 💬 text
        if (innerText != null)
        {
            innerText.gameObject.SetActive(true);
            innerText.text = LocalizationManager.Get("ah.. leganya");
        }

        yield return new WaitForSeconds(textDuration);

        if (innerText != null)
            innerText.gameObject.SetActive(false);

        // ✅ show inventory lagi
        if (inventoryUI != null)
            inventoryUI.SetActive(true);

        isPlaying = false;
    }

    IEnumerator CameraShake()
    {
        if (cameraTransform == null) yield break;

        Vector3 originalPos = cameraTransform.localPosition;

        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float x = Random.Range(-1f, 1f) * shakeIntensity;
            float y = Random.Range(-1f, 1f) * shakeIntensity;

            cameraTransform.localPosition = originalPos + new Vector3(x, y, 0);

            elapsed += Time.deltaTime;
            yield return null;
        }

        cameraTransform.localPosition = originalPos;
    }

    IEnumerator LookDownCamera()
    {
        if (playerCamera == null) yield break;

        float currentX = 0f;
        float targetX = lookDownAngle;

        while (currentX < targetX)
        {
            float step = lookDownSpeed * Time.deltaTime * 50f;
            currentX += step;

            playerCamera.localRotation = Quaternion.Euler(currentX, 0, 0);

            yield return null;
        }
    }
}