using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class FishSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public enum SlotOwner
    {
        Aquarium,
        PlayerBag
    }

    [Header("Referensi UI Slot")]
    public Image slotBackground;
    public Image fishIconImage;

    [Header("Sprite Slot (Opsional dari Tim)")]
    public Sprite emptySlotSprite;
    public Sprite filledSlotSprite;

    [HideInInspector] public SlotOwner owner;
    [HideInInspector] public int slotIndex;

    public FishData CurrentFish { get; private set; }

    public void Setup(SlotOwner slotOwner, int index)
    {
        owner = slotOwner;
        slotIndex = index;
    }

    public void SetFish(FishData fish)
    {
        CurrentFish = fish;
        bool hasFish = fish != null;

        if (fishIconImage != null)
        {
            fishIconImage.enabled = hasFish;
            fishIconImage.sprite = hasFish ? fish.fishIcon : null;
        }

        if (slotBackground != null)
        {
            if (hasFish && filledSlotSprite != null)
                slotBackground.sprite = filledSlotSprite;
            else if (!hasFish && emptySlotSprite != null)
                slotBackground.sprite = emptySlotSprite;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (CurrentFish == null || AquariumDragDropManager.Instance == null) return;
        AquariumDragDropManager.Instance.BeginDrag(this);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (AquariumDragDropManager.Instance != null)
            AquariumDragDropManager.Instance.UpdateDragPosition(eventData.position);
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (AquariumDragDropManager.Instance != null)
            AquariumDragDropManager.Instance.HandleDropOnSlot(this);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (AquariumDragDropManager.Instance != null)
            AquariumDragDropManager.Instance.EndDragVisual();
    }
}