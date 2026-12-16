using UnityEngine;
using UnityEngine.EventSystems;

public class AquariumDropZoneUI : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        if (eventData == null || eventData.pointerDrag == null) return;

        AquariumDragSlotUI draggedSlot = eventData.pointerDrag.GetComponent<AquariumDragSlotUI>();
        if (draggedSlot == null || draggedSlot.BoundFish == null) return;

        if (AquariumStorageManager.Instance != null)
        {
            bool added = AquariumStorageManager.Instance.TryAddFish(draggedSlot.BoundFish);
            if (!added)
            {
                Debug.Log("[Aquarium] Akuarium sudah penuh!");
            }
        }
    }
}