using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class InventorySlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("UI Elements")]
    public Image fishIconImage;
    public TextMeshProUGUI fishNameText;

    private FishData boundFish;
    private Canvas rootCanvas;
    private CanvasGroup canvasGroup;
    private GameObject dragGhost;

    public FishData BoundFish => boundFish;

    private void Awake()
    {
        rootCanvas = GetComponentInParent<Canvas>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnDisable()
    {
        ClearDragGhost();
    }

    public void SetSlot(FishData fish)
    {
        boundFish = fish;

        if (fish != null)
        {
            if (fishIconImage != null)
            {
                fishIconImage.sprite = fish.fishIcon;
                fishIconImage.enabled = fish.fishIcon != null;
                fishIconImage.raycastTarget = true;
            }
            if (fishNameText != null)
            {
                fishNameText.text = fish.fishName;
                fishNameText.raycastTarget = false;
            }
        }
        else
        {
            if (fishIconImage != null)
            {
                fishIconImage.sprite = null;
                fishIconImage.enabled = false;
                fishIconImage.raycastTarget = false;
            }
            if (fishNameText != null)
            {
                fishNameText.text = "";
                fishNameText.raycastTarget = false;
            }
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (boundFish == null || rootCanvas == null) return;

        ClearDragGhost();
        canvasGroup.alpha = 0.45f;

        dragGhost = new GameObject("InventoryFishDragGhost");
        dragGhost.transform.SetParent(rootCanvas.transform, false);
        dragGhost.transform.SetAsLastSibling();

        CanvasGroup ghostGroup = dragGhost.AddComponent<CanvasGroup>();
        ghostGroup.blocksRaycasts = false;
        ghostGroup.interactable = false;

        Image ghostImg = dragGhost.AddComponent<Image>();
        ghostImg.sprite = boundFish.fishIcon;
        ghostImg.raycastTarget = false;

        RectTransform ghostRect = dragGhost.GetComponent<RectTransform>();
        ghostRect.sizeDelta = new Vector2(64f, 64f);
        dragGhost.transform.position = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (boundFish == null || dragGhost == null) return;
        dragGhost.transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        ClearDragGhost();
    }

    public void ClearDragGhost()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }

        if (dragGhost != null)
        {
            Destroy(dragGhost);
            dragGhost = null;
        }
    }
}
