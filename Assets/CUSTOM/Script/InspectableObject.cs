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

        UIObjectPopup.instance.Show(title, description, playerDialog, objectImage);
    }
}