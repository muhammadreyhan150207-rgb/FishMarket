using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AquariumDragSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private Image iconImage;

    private StoredFishEntry boundFish;
    private RectTransform rectTransform;
    private Canvas rootCanvas;
    private Transform originalParent;
    private Vector2 originalAnchoredPos;
    private CanvasGroup canvasGroup;

    public StoredFishEntry BoundFish => boundFish;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        rootCanvas = GetComponentInParent<Canvas>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    public void BindFish(StoredFishEntry fish)
    {
        boundFish = fish;
        if (labelText != null)
        {
            labelText.text = $"{fish.fishName} ({fish.baseValue}G)";
        }
        if (iconImage != null && fish.iconSprite != null)
        {
            iconImage.sprite = fish.iconSprite;
            iconImage.enabled = true;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (boundFish == null) return;
        originalParent = transform.parent;
        originalAnchoredPos = rectTransform.anchoredPosition;
        canvasGroup.blocksRaycasts = false;
        if (rootCanvas != null)
        {
            transform.SetParent(rootCanvas.transform, true);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (boundFish == null || rootCanvas == null) return;
        rectTransform.anchoredPosition += eventData.delta / rootCanvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        transform.SetParent(originalParent, false);
        rectTransform.anchoredPosition = originalAnchoredPos;
    }
}