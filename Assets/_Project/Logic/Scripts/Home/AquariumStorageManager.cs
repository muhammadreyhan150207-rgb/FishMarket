using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class StoredFishEntry
{
    public string fishId;
    public string fishName;
    public int baseValue;
    public Sprite iconSprite;
    public Sprite swimSprite;
    public FishData sourceFishData; // Menyimpan data ikan asli dari InventoryManager
}

public class AquariumStorageManager : MonoBehaviour
{
    public static AquariumStorageManager Instance { get; private set; }

    [Header("Kapasitas Akuarium")]
    [SerializeField] private int maxCapacity = 10;
    [SerializeField] private List<StoredFishEntry> storedFish = new List<StoredFishEntry>();

    [Header("Data Dummy Untuk Test Sebelum Inventory Jadi")]
    [SerializeField] private bool spawnSampleFishOnStart = true;
    [SerializeField] private List<StoredFishEntry> sampleInventoryFish = new List<StoredFishEntry>();

    public event Action OnAquariumChanged;

    public int MaxCapacity => Mathf.Max(1, maxCapacity);
    public int CurrentCount => storedFish.Count;
    public bool IsFull => storedFish.Count >= MaxCapacity;
    public IReadOnlyList<StoredFishEntry> StoredFish => storedFish;
    public List<StoredFishEntry> SampleInventoryFish => sampleInventoryFish;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (spawnSampleFishOnStart && sampleInventoryFish.Count == 0)
        {
            sampleInventoryFish.Add(new StoredFishEntry { fishId = "kembung", fishName = "Kembung", baseValue = 25 });
            sampleInventoryFish.Add(new StoredFishEntry { fishId = "tuna", fishName = "Tuna", baseValue = 60 });
            sampleInventoryFish.Add(new StoredFishEntry { fishId = "pirate_skull", fishName = "Pirate Skull", baseValue = 150 });
        }
    }

    public bool TryAddFish(StoredFishEntry fish)
    {
        if (fish == null || IsFull) return false;

        StoredFishEntry copy = new StoredFishEntry
        {
            fishId = string.IsNullOrEmpty(fish.fishId) ? Guid.NewGuid().ToString() : fish.fishId,
            fishName = string.IsNullOrEmpty(fish.fishName) ? "Ikan" : fish.fishName,
            baseValue = fish.baseValue,
            iconSprite = fish.iconSprite,
            swimSprite = fish.swimSprite != null ? fish.swimSprite : fish.iconSprite,
            sourceFishData = fish.sourceFishData
        };

        storedFish.Add(copy);
        OnAquariumChanged?.Invoke();
        return true;
    }

    public static StoredFishEntry FromFishData(FishData fish)
    {
        if (fish == null) return null;

        return new StoredFishEntry
        {
            fishId = fish.name,
            fishName = string.IsNullOrEmpty(fish.fishName) ? "Ikan" : fish.fishName,
            baseValue = fish.basePrice,
            iconSprite = fish.fishIcon,
            swimSprite = fish.fishIcon,
            sourceFishData = fish
        };
    }

    public bool TryMoveFromPlayerInventory(FishData fish)
    {
        if (fish == null || IsFull) return false;

        StoredFishEntry entry = FromFishData(fish);
        if (!TryAddFish(entry)) return false;

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.RemoveFish(fish);
        }

        return true;
    }

    public bool TryMoveFromSampleInventory(StoredFishEntry sampleFish)
    {
        if (sampleFish == null || IsFull) return false;

        if (!TryAddFish(sampleFish)) return false;

        sampleInventoryFish.Remove(sampleFish);
        OnAquariumChanged?.Invoke();
        return true;
    }

    // Mengembalikan ikan ke asalnya: InventoryManager (asli) atau SampleInventoryFish (dummy)
    public bool TryReturnFishToOwner(StoredFishEntry fish)
    {
        if (fish == null) return false;
        int index = storedFish.IndexOf(fish);
        if (index < 0) return false;

        if (fish.sourceFishData != null && InventoryManager.Instance != null)
        {
            if (!InventoryManager.Instance.AddFish(fish.sourceFishData))
            {
                Debug.LogWarning("[Aquarium] Inventory player penuh, tidak bisa mengambil ikan!");
                return false;
            }
        }
        else
        {
            sampleInventoryFish.Add(fish);
        }

        storedFish.RemoveAt(index);
        OnAquariumChanged?.Invoke();
        return true;
    }

    public bool TryRemoveFishAt(int index, out StoredFishEntry removedFish)
    {
        removedFish = null;
        if (index < 0 || index >= storedFish.Count) return false;

        removedFish = storedFish[index];
        storedFish.RemoveAt(index);
        OnAquariumChanged?.Invoke();
        return true;
    }

    public void SetMaxCapacity(int newCapacity)
    {
        maxCapacity = Mathf.Max(1, newCapacity);
        OnAquariumChanged?.Invoke();
    }
}
