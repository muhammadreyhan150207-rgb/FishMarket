using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("Player Inventory")]
    public List<FishData> caughtFishes = new List<FishData>();
    public int maxCapacity = 5;

    public event Action OnInventoryChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureSlotCount();
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    public void EnsureSlotCount()
    {
        maxCapacity = Mathf.Max(1, maxCapacity);

        while (caughtFishes.Count < maxCapacity)
            caughtFishes.Add(null);

        if (caughtFishes.Count > maxCapacity)
            caughtFishes.RemoveRange(maxCapacity, caughtFishes.Count - maxCapacity);
    }

    public bool AddFish(FishData fish)
    {
        if (fish == null) return false;
        EnsureSlotCount();

        for (int i = 0; i < maxCapacity; i++)
        {
            if (caughtFishes[i] == null)
            {
                caughtFishes[i] = fish;
                Debug.Log($"[INVENTORY] Berhasil menangkap: {fish.fishName} ({fish.rarity})!");
                OnInventoryChanged?.Invoke();
                return true;
            }
        }

        Debug.LogWarning($"[INVENTORY] Tas Penuh ({maxCapacity}/{maxCapacity})! Tidak bisa menyimpan ikan lagi.");
        return false;
    }

    public bool RemoveFish(FishData fish)
    {
        if (fish == null) return false;
        EnsureSlotCount();

        int index = caughtFishes.IndexOf(fish);
        if (index < 0) return false;

        caughtFishes[index] = null;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public int GetFishCount(FishData fish)
    {
        if (fish == null) return 0;
        EnsureSlotCount();

        int count = 0;
        for (int i = 0; i < caughtFishes.Count; i++)
        {
            if (caughtFishes[i] == fish)
                count++;
        }
        return count;
    }

    public int RemoveFishQty(FishData fish, int qty)
    {
        if (fish == null || qty <= 0) return 0;
        EnsureSlotCount();

        int removed = 0;
        for (int i = caughtFishes.Count - 1; i >= 0 && removed < qty; i--)
        {
            if (caughtFishes[i] == fish)
            {
                caughtFishes[i] = null;
                removed++;
            }
        }

        if (removed > 0)
            OnInventoryChanged?.Invoke();

        return removed;
    }

    public void ClearAllFish()
    {
        EnsureSlotCount();
        bool changed = false;

        for (int i = 0; i < caughtFishes.Count; i++)
        {
            if (caughtFishes[i] != null)
            {
                caughtFishes[i] = null;
                changed = true;
            }
        }

        if (changed)
            OnInventoryChanged?.Invoke();
    }

    public void NotifyChanged() => OnInventoryChanged?.Invoke();
}
