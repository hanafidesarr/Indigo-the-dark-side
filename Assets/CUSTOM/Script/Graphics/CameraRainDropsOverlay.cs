using UnityEngine;

public class CameraRainDropsOverlay : MonoBehaviour
{
    public static CameraRainDropsOverlay Instance { get; private set; }
    public Sprite beadSprite;
    public Sprite dripSprite;
    public int totalDrops = 0;
    public float minDropSize = 25f;
    public float maxDropSize = 65f;
    public float currentAlpha = 0f;
    public bool isRainActive = false;

    private void Awake()
    {
        Destroy(gameObject);
    }

    public void SetRainActive(bool active, float duration = 1.5f) { }
}
