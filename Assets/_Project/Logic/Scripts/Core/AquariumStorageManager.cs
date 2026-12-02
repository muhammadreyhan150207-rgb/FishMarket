using System;
using System.Collections.Generic;
using UnityEngine;

public class AquariumStorageManager : MonoBehaviour
{
    public static AquariumStorageManager Instance { get; private set; }

    [Header("Aquarium Storage (Kamar)")]
    public List<FishData> storedFishes = new List<FishData>();
    public int maxCapacity = 10;

    public event Action OnAquariumChanged;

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
        while (storedFishes.Count < maxCapacity)
            storedFishes.Add(null);

        if (storedFishes.Count > maxCapacity)
            storedFishes.RemoveRange(maxCapacity, storedFishes.Count - maxCapacity);
    }

    /// <summary>
    /// Validasi agar hanya objek bertipe FishData (ikan) yang boleh masuk akuarium.
    /// </summary>
    public bool IsValidFish(object item)
    {
        return item is FishData && item != null;
    }

    /// <summary>
    /// Memindahkan atau menukar isi antara slot Tas dan slot Akuarium secara langsung.
    /// </summary>
    public bool TransferOrSwapWithInventory(int bagSlotIndex, int aquariumSlotIndex)
    {
        var inv = InventoryManager.Instance;
        if (inv == null) return false;

        EnsureSlotCount();
        inv.EnsureSlotCount();

        if (bagSlotIndex < 0 || bagSlotIndex >= inv.maxCapacity) return false;
        if (aquariumSlotIndex < 0 || aquariumSlotIndex >= maxCapacity) return false;

        FishData bagFish = inv.caughtFishes[bagSlotIndex];
        FishData aqFish = storedFishes[aquariumSlotIndex];

        // Tidak ada yang dipindahkan jika kedua slot kosong
        if (bagFish == null && aqFish == null) return false;

        // Pastikan item dari tas yang masuk ke akuarium benar-benar ikan (FishData)
        if (bagFish != null && !IsValidFish(bagFish))
        {
            Debug.LogWarning("[AQUARIUM] Hanya ikan yang bisa dimasukkan ke akuarium!");
            return false;
        }

        // Tukar langsung (jika slot tujuan kosong, otomatis hanya pindah)
        storedFishes[aquariumSlotIndex] = bagFish;
        inv.caughtFishes[bagSlotIndex] = aqFish;

        inv.NotifyChanged();
        OnAquariumChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Tukar posisi sesama slot di dalam Akuarium.
    /// </summary>
    public void SwapWithinAquarium(int fromIndex, int toIndex)
    {
        EnsureSlotCount();
        if (fromIndex == toIndex) return;
        if (fromIndex < 0 || fromIndex >= maxCapacity || toIndex < 0 || toIndex >= maxCapacity) return;

        FishData temp = storedFishes[fromIndex];
        storedFishes[fromIndex] = storedFishes[toIndex];
        storedFishes[toIndex] = temp;

        OnAquariumChanged?.Invoke();
    }
}