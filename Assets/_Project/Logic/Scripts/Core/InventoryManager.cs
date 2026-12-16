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

        Debug.LogWarning("[INVENTORY] Tas Penuh (5/5)! Tidak bisa menyimpan ikan lagi.");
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

    public void NotifyChanged() => OnInventoryChanged?.Invoke();
}