using System;
using UnityEngine;
using UnityEngine.UI;

namespace UnityStandardAssets.CrossPlatformInput
{
    public class ButtonControll : MonoBehaviour
    {
        public string Name;

        [Header("Crouch / Stand Sprites")]
        public Sprite standSprite;
        public Sprite crouchSprite;

        private Image buttonImage;
        private Button uiButton;
        private PlayerController player;

        private void Awake()
        {
            buttonImage = GetComponent<Image>();
            uiButton = GetComponent<Button>();

            EnsureWhiteVisual();

            if (Name == "Crouch")
            {
                if (standSprite == null)
                {
                    standSprite = Resources.Load<Sprite>("MobileIcons/stand");
                }
                if (crouchSprite == null)
                {
                    crouchSprite = Resources.Load<Sprite>("MobileIcons/crouch");
                }

                // Default at start: standing
                UpdateCrouchVisual(false);
            }
        }

        private void Start()
        {
            EnsureWhiteVisual();
            FindPlayer();

            if (Name == "Crouch")
            {
                bool isCrouching = player != null && player.crouch;
                UpdateCrouchVisual(isCrouching);
            }
        }

        private void Update()
        {
            if (Name == "Crouch")
            {
                if (player == null)
                {
                    FindPlayer();
                }

                if (player != null)
                {
                    UpdateCrouchVisual(player.crouch);
                }
            }
        }

        private void FindPlayer()
        {
            player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        }

        public void EnsureWhiteVisual()
        {
            if (buttonImage == null) buttonImage = GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.color = Color.white;
            }

            if (uiButton == null) uiButton = GetComponent<Button>();
            if (uiButton != null)
            {
                ColorBlock cb = uiButton.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = Color.white;
                cb.selectedColor = Color.white;
                cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                cb.disabledColor = new Color(1f, 1f, 1f, 0.5f);
                cb.colorMultiplier = 1f;
                cb.fadeDuration = 0.1f;
                uiButton.colors = cb;
            }
        }

        public void UpdateCrouchVisual(bool isCrouching)
        {
            if (buttonImage == null) buttonImage = GetComponent<Image>();
            if (buttonImage == null) return;

            buttonImage.color = Color.white;

            // jika pemain berdiri -> icon berdiri
            // jika pemain duduk/jongkok -> icon duduk
            if (isCrouching)
            {
                if (crouchSprite != null && buttonImage.sprite != crouchSprite)
                {
                    buttonImage.sprite = crouchSprite;
                }
            }
            else
            {
                if (standSprite != null && buttonImage.sprite != standSprite)
                {
                    buttonImage.sprite = standSprite;
                }
            }
        }

        public void SetDownState()
        {
            CrossPlatformInputManager.SetButtonDown(Name);
        }

        public void SetUpState()
        {
            CrossPlatformInputManager.SetButtonUp(Name);
        }
    }
}
