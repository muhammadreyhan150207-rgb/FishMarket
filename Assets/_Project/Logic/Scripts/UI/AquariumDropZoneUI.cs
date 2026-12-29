using UnityEngine;
using UnityEngine.EventSystems;

public class AquariumDropZoneUI : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        if (eventData == null || eventData.pointerDrag == null) return;
        if (AquariumStorageManager.Instance == null) return;

        InventorySlotUI invSlot = eventData.pointerDrag.GetComponent<InventorySlotUI>();
        if (invSlot != null && invSlot.BoundFish != null)
        {
            bool moved = AquariumStorageManager.Instance.TryMoveFromPlayerInventory(invSlot.BoundFish);
            if (moved)
            {
                invSlot.ClearDragGhost();
                HomeAudioController.Instance?.PlayAquariumDropSuccessSfx();
            }
            else
            {
                Debug.Log("[Aquarium] Akuarium sudah penuh atau gagal memindahkan ikan!");
            }
            return;
        }

        AquariumDragSlotUI draggedSlot = eventData.pointerDrag.GetComponent<AquariumDragSlotUI>();
        if (draggedSlot != null && draggedSlot.BoundFish != null)
        {
            bool movedSample = AquariumStorageManager.Instance.TryMoveFromSampleInventory(draggedSlot.BoundFish);
            if (movedSample)
            {
                HomeAudioController.Instance?.PlayAquariumDropSuccessSfx();
            }
            else
            {
                Debug.Log("[Aquarium] Akuarium sudah penuh atau ikan tidak bisa dipindahkan!");
            }
        }
    }
}
