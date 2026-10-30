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

    private Font defaultTitleFont;
    private Font defaultDescFont;
    private Font defaultPlayerFont;

    private string currentTitle = "";
    private string currentDescription = "";
    private string currentPlayerDialog = "";

    void Awake()
    {
        instance = this;
        isShowing = false;

        if (titleText != null) defaultTitleFont = titleText.font;
        if (descriptionText != null) defaultDescFont = descriptionText.font;
        if (playerText != null) defaultPlayerFont = playerText.font;

        if (panelGroup != null)
        {
            panelGroup.alpha = 0;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
            panelGroup.gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += OnLanguageChanged;
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged()
    {
        if (!isShowing) return;
        ApplyFonts();
        if (titleText != null && !string.IsNullOrEmpty(currentTitle))
        {
            titleText.text = LocalizationManager.Get(currentTitle);
        }
        if (descriptionText != null && !string.IsNullOrEmpty(currentDescription))
        {
            descriptionText.text = LocalizationManager.Get(currentDescription);
        }
        if (playerText != null && !string.IsNullOrEmpty(currentPlayerDialog))
        {
            playerText.text = LocalizationManager.Get(currentPlayerDialog);
        }
    }

    private void ApplyFonts()
    {
        LocalizationManager.EnsureFontForLanguage(titleText, defaultTitleFont);
        LocalizationManager.EnsureFontForLanguage(descriptionText, defaultDescFont);
        LocalizationManager.EnsureFontForLanguage(playerText, defaultPlayerFont);
    }

    public void Show(string title, string description, string playerDialog, Sprite image)
    {
        gameObject.SetActive(true);
        isShowing = true;
        currentTitle = title ?? "";
        currentDescription = description ?? "";
        currentPlayerDialog = playerDialog ?? "";

        if (panelGroup != null)
        {
            panelGroup.gameObject.SetActive(true);
            panelGroup.alpha = 0;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
        }

        ApplyFonts();

        if (titleText != null)
            titleText.text = LocalizationManager.Get(title);
        if (descriptionText != null)
            descriptionText.text = LocalizationManager.Get(description);
        if (objectImage != null)
            objectImage.sprite = image;

        if (playerText != null)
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
            if (panelGroup != null)
            {
                panelGroup.alpha = Mathf.Lerp(1, 0, time / fadeDuration);
            }
            yield return null;
        }

        if (panelGroup != null)
        {
            panelGroup.alpha = 0;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
            panelGroup.gameObject.SetActive(false);
        }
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