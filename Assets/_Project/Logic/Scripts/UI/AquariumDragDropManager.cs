using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AquariumDragDropManager : MonoBehaviour
{
    public static AquariumDragDropManager Instance { get; private set; }

    [Header("10 Slot UI Akuarium")]
    public List<FishSlotUI> aquariumSlots = new List<FishSlotUI>();

    [Header("Visual Saat Drag & Tombol")]
    public Image dragGhostIcon;
    public Button btnClosePanel;

    private FishSlotUI currentDraggedSlot;

    private void Awake()
    {
        Instance = this;
        if (dragGhostIcon != null)
        {
            dragGhostIcon.raycastTarget = false;
            dragGhostIcon.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (btnClosePanel != null)
        {
            btnClosePanel.onClick.RemoveAllListeners();
            btnClosePanel.onClick.AddListener(() => gameObject.SetActive(false));
        }

        if (AquariumStorageManager.Instance != null)
            AquariumStorageManager.Instance.OnAquariumChanged += RefreshAquariumSlots;

        InitializeSlotIndices();
        RefreshAquariumSlots();
    }

    private void OnDisable()
    {
        if (AquariumStorageManager.Instance != null)
            AquariumStorageManager.Instance.OnAquariumChanged -= RefreshAquariumSlots;

        EndDragVisual();
    }

    private void InitializeSlotIndices()
    {
        for (int i = 0; i < aquariumSlots.Count; i++)
        {
            if (aquariumSlots[i] != null)
                aquariumSlots[i].Setup(FishSlotUI.SlotOwner.Aquarium, i);
        }
    }

    public void RefreshAquariumSlots()
    {
        var aq = AquariumStorageManager.Instance;
        if (aq == null) return;

        aq.EnsureSlotCount();
        for (int i = 0; i < aquariumSlots.Count; i++)
        {
            FishData fish = (i < aq.storedFishes.Count) ? aq.storedFishes[i] : null;
            aquariumSlots[i]?.SetFish(fish);
        }
    }

    public void BeginDrag(FishSlotUI fromSlot)
    {
        if (fromSlot == null || fromSlot.CurrentFish == null) return;

        currentDraggedSlot = fromSlot;
        if (dragGhostIcon != null)
        {
            dragGhostIcon.sprite = fromSlot.CurrentFish.fishIcon;
            dragGhostIcon.gameObject.SetActive(true);
            dragGhostIcon.transform.position = Input.mousePosition;
        }
    }

    public void UpdateDragPosition(Vector2 screenPos)
    {
        if (dragGhostIcon != null && dragGhostIcon.gameObject.activeSelf)
            dragGhostIcon.transform.position = screenPos;
    }

    public void HandleDropOnSlot(FishSlotUI targetSlot)
    {
        if (currentDraggedSlot == null || targetSlot == null || currentDraggedSlot == targetSlot)
        {
            EndDragVisual();
            return;
        }

        var aq = AquariumStorageManager.Instance;
        var inv = InventoryManager.Instance;
        if (aq == null || !aq.IsValidFish(currentDraggedSlot.CurrentFish))
        {
            EndDragVisual();
            return;
        }

        // 1. Hotbar / Tas -> Akuarium (pindah atau tukar langsung)
        if (currentDraggedSlot.owner == FishSlotUI.SlotOwner.PlayerBag &&
            targetSlot.owner == FishSlotUI.SlotOwner.Aquarium)
        {
            aq.TransferOrSwapWithInventory(currentDraggedSlot.slotIndex, targetSlot.slotIndex);
        }
        // 2. Akuarium -> Hotbar / Tas (pindah atau tukar langsung)
        else if (currentDraggedSlot.owner == FishSlotUI.SlotOwner.Aquarium &&
                 targetSlot.owner == FishSlotUI.SlotOwner.PlayerBag)
        {
            aq.TransferOrSwapWithInventory(targetSlot.slotIndex, currentDraggedSlot.slotIndex);
        }
        // 3. Sesama slot di dalam Akuarium (rapikan posisi ikan di akuarium)
        else if (currentDraggedSlot.owner == FishSlotUI.SlotOwner.Aquarium &&
                 targetSlot.owner == FishSlotUI.SlotOwner.Aquarium)
        {
            aq.SwapWithinAquarium(currentDraggedSlot.slotIndex, targetSlot.slotIndex);
        }
        // 4. Sesama slot Hotbar / Tas
        else if (currentDraggedSlot.owner == FishSlotUI.SlotOwner.PlayerBag &&
                 targetSlot.owner == FishSlotUI.SlotOwner.PlayerBag && inv != null)
        {
            FishData temp = inv.caughtFishes[currentDraggedSlot.slotIndex];
            inv.caughtFishes[currentDraggedSlot.slotIndex] = inv.caughtFishes[targetSlot.slotIndex];
            inv.caughtFishes[targetSlot.slotIndex] = temp;
            inv.NotifyChanged();
        }

        EndDragVisual();
    }

    public void EndDragVisual()
    {
        currentDraggedSlot = null;
        if (dragGhostIcon != null)
            dragGhostIcon.gameObject.SetActive(false);
    }
}