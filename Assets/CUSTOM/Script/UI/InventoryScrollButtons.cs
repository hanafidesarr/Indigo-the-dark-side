using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pure UI helper that scrolls an Inventory ScrollRect left/right using minimal arrow buttons (< and >).
/// Does not modify any Inventory, Slot, or ItemDrag gameplay logic.
/// </summary>
public class InventoryScrollButtons : MonoBehaviour
{
    public ScrollRect scrollRect;
    public Button leftButton;
    public Button rightButton;
    public float scrollStepPixels = 106f;
    public bool hideWhenEmpty = true;

    private int _lastChildCount = -1;
    private float _lastNormPos = -1f;

    private void Awake()
    {
        if (scrollRect == null)
        {
            scrollRect = GetComponentInChildren<ScrollRect>(true);
        }
    }

    private void Start()
    {
        if (leftButton != null)
        {
            leftButton.onClick.RemoveListener(ScrollLeft);
            leftButton.onClick.AddListener(ScrollLeft);
        }
        if (rightButton != null)
        {
            rightButton.onClick.RemoveListener(ScrollRight);
            rightButton.onClick.AddListener(ScrollRight);
        }
        RefreshArrows(true);
    }

    private void LateUpdate()
    {
        RefreshArrows(false);
    }

    public void ScrollLeft()
    {
        ScrollBy(-scrollStepPixels);
    }

    public void ScrollRight()
    {
        ScrollBy(scrollStepPixels);
    }

    private void ScrollBy(float deltaPixels)
    {
        if (scrollRect == null || scrollRect.content == null || scrollRect.viewport == null) return;

        float contentWidth = scrollRect.content.rect.width;
        float viewportWidth = scrollRect.viewport.rect.width;
        float scrollable = contentWidth - viewportWidth;
        if (scrollable <= 1f) return;

        float stepNorm = deltaPixels / scrollable;
        scrollRect.horizontalNormalizedPosition = Mathf.Clamp01(scrollRect.horizontalNormalizedPosition + stepNorm);
        RefreshArrows(true);
    }

    private void RefreshArrows(bool force)
    {
        if (scrollRect == null || scrollRect.content == null) return;

        int count = scrollRect.content.childCount;
        float norm = scrollRect.horizontalNormalizedPosition;

        if (!force && count == _lastChildCount && Mathf.Abs(norm - _lastNormPos) < 0.005f)
            return;

        _lastChildCount = count;
        _lastNormPos = norm;

        bool hasItems = count > 0;
        if (hideWhenEmpty)
        {
            if (leftButton != null && leftButton.gameObject.activeSelf != hasItems)
                leftButton.gameObject.SetActive(hasItems);
            if (rightButton != null && rightButton.gameObject.activeSelf != hasItems)
                rightButton.gameObject.SetActive(hasItems);
        }

        if (!hasItems) return;

        float contentWidth = scrollRect.content.rect.width;
        float viewportWidth = scrollRect.viewport != null ? scrollRect.viewport.rect.width : 0f;
        bool canScroll = (contentWidth - viewportWidth) > 2f;

        SetArrowVisual(leftButton, canScroll && norm > 0.01f);
        SetArrowVisual(rightButton, canScroll && norm < 0.99f);
    }

    private void SetArrowVisual(Button btn, bool active)
    {
        if (btn == null) return;
        Image img = btn.targetGraphic as Image ?? btn.GetComponent<Image>();
        if (img != null)
        {
            Color c = img.color;
            c.a = active ? 0.95f : 0.35f;
            img.color = c;
        }
    }
}
