using UnityEngine;
// using TMPro;
using UnityEngine.UI;
using System.Collections;

public class UIObjectPopup : MonoBehaviour
{
    public static UIObjectPopup instance;

    public CanvasGroup panelGroup;

    // public TextMeshProUGUI titleText;
    // public TextMeshProUGUI descriptionText;
    // public TextMeshProUGUI playerText; // text player (paling bawah)

    public Text titleText;
    public Text descriptionText;
    public Text playerText;

    public Image objectImage;

    public float fadeDuration = 0.8f;

    [Header("Typewriter Settings")]
    public float typeSpeed = 0.05f;

    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip popupSound;

    public bool isShowing = false;

    void Awake()
    {
        instance = this;

        panelGroup.alpha = 0;
        panelGroup.interactable = false;
        panelGroup.blocksRaycasts = false;
    }

    public void Show(string title, string description, string playerDialog, Sprite image)
    {
        isShowing = true;

        titleText.text = LocalizationManager.Get(title);
        descriptionText.text = LocalizationManager.Get(description);
        objectImage.sprite = image;

        playerText.text = "";

        if (audioSource != null && popupSound != null)
        {
            audioSource.PlayOneShot(popupSound);
        }

        StopAllCoroutines();
        StartCoroutine(FadeIn());

        StartCoroutine(TypePlayerText(LocalizationManager.Get(playerDialog)));
    }

    public void Hide()
    {
        isShowing = false;
        StopAllCoroutines();
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeIn()
    {
        float time = 0;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            panelGroup.alpha = Mathf.Lerp(0, 1, time / fadeDuration);
            yield return null;
        }

        panelGroup.alpha = 1;
        panelGroup.interactable = true;
        panelGroup.blocksRaycasts = true;
    }

    IEnumerator FadeOut()
    {
        float time = 0;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            panelGroup.alpha = Mathf.Lerp(1, 0, time / fadeDuration);
            yield return null;
        }

        panelGroup.alpha = 0;
        panelGroup.interactable = false;
        panelGroup.blocksRaycasts = false;
    }

    IEnumerator TypePlayerText(string dialog)
    {
        playerText.text = "";

        foreach (char letter in dialog.ToCharArray())
        {
            playerText.text += letter;
            yield return new WaitForSeconds(typeSpeed);
        }
    }
}