using UnityEngine;

public class InspectableObject : MonoBehaviour
{
    public string title;
    public bool isShowing = false;
    public bool hasDescription = false;

    [TextArea]
    public string description;

    [TextArea]
    public string playerDialog; // text pikiran player

    public Sprite objectImage;

    public void ShowDescription()
    {
        if (!hasDescription)
            return;

        if (UIObjectPopup.instance == null)
        {
            UIObjectPopup popup = Object.FindFirstObjectByType<UIObjectPopup>(FindObjectsInactive.Include);
            if (popup != null)
            {
                UIObjectPopup.instance = popup;
            }
        }

        if (UIObjectPopup.instance != null)
        {
            UIObjectPopup.instance.gameObject.SetActive(true);
            UIObjectPopup.instance.Show(title, description, playerDialog, objectImage);
        }
    }
}