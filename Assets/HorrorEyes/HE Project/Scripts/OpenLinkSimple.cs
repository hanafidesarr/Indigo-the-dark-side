using UnityEngine;

public class OpenLinkSimple : MonoBehaviour
{
    [SerializeField] private string url;

    public void Open()
    {
        Application.OpenURL(url);
    }
}
