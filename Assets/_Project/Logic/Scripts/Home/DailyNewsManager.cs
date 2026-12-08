using System;
using System.Collections.Generic;
using UnityEngine;

public enum NewsFishRarity
{
    Common,
    Rare,
    Unique
}

[Serializable]
public class NewsFishData
{
    public string fishName;
    public NewsFishRarity rarity = NewsFishRarity.Common;
    public int basePrice = 10;
}

[Serializable]
public class FishPriceOverride
{
    [Tooltip("Nama ikan harus sama persis dengan yang ada di daftar ikan")]
    public string fishName;
    [Tooltip("Harga ikan hari ini setelah kena efek berita")]
    public int todayPrice = 10;
}

[Serializable]
public class DailyNewsData
{
    [Header("Berita Utama")]
    public Sprite newsIllustration;
    [TextArea(4, 7)]
    public string newsBodyText;

    [Header("Prediksi Cuaca")]
    public Sprite weatherForecastIcon;
    [TextArea(3, 5)]
    public string weatherForecastText;

    [Header("Perubahan Harga Hari Ini (Opsional)")]
    [Tooltip("Isi ikan yang harganya berubah hari ini. Ikan yang tidak disebut di sini tetap pakai harga dasar.")]
    public List<FishPriceOverride> priceOverrides = new List<FishPriceOverride>();

    [Header("6 Ikan yang Tampil di Tabel (3 Common + 3 Rare)")]
    public List<string> tableCommonFishNames = new List<string>(3);
    public List<string> tableRareFishNames = new List<string>(3);
}

public struct TableRowDisplayData
{
    public string fishName;
    public int currentPrice;
    public bool isPriceUp;
    public bool isPriceDown;
}

public class DailyNewsManager : MonoBehaviour
{
    public static DailyNewsManager Instance { get; private set; }

    [Header("Database Ikan (5 Common, 4 Rare, 1 Unique)")]
    [SerializeField] private List<NewsFishData> allFish = new List<NewsFishData>();

    [Header("Gambar Tren Harga")]
    [SerializeField] private Sprite chartUpSprite;
    [SerializeField] private Sprite chartDownSprite;

    [Header("Daftar Berita Harian")]
    [SerializeField] private List<DailyNewsData> newsEntries = new List<DailyNewsData>();

    public Sprite ChartUpSprite => chartUpSprite;
    public Sprite ChartDownSprite => chartDownSprite;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public DailyNewsData GetTodayNews()
    {
        if (newsEntries == null || newsEntries.Count == 0) return null;

        int day = DayManager.Instance != null ? DayManager.Instance.CurrentDay : 1;
        int index = Mathf.Abs(day - 1) % newsEntries.Count;
        return newsEntries[index];
    }

    public NewsFishData GetFishData(string fishName)
    {
        foreach (NewsFishData fish in allFish)
        {
            if (string.Equals(fish.fishName, fishName, StringComparison.OrdinalIgnoreCase))
                return fish;
        }
        return null;
    }

    // Dipakai koran & scene Market untuk mendapatkan harga ikan aktif hari ini
    public int GetCurrentPrice(string fishName)
    {
        NewsFishData fish = GetFishData(fishName);
        if (fish == null) return 0;

        // Ikan Unique harganya selalu tetap sesuai basePrice
        if (fish.rarity == NewsFishRarity.Unique)
            return fish.basePrice;

        DailyNewsData todayNews = GetTodayNews();
        if (todayNews != null && todayNews.priceOverrides != null)
        {
            foreach (FishPriceOverride item in todayNews.priceOverrides)
            {
                if (string.Equals(item.fishName, fishName, StringComparison.OrdinalIgnoreCase))
                    return Mathf.Max(0, item.todayPrice);
            }
        }

        return fish.basePrice;
    }

    // Menyusun 6 baris tabel: 3 Common lalu 3 Rare
    public List<TableRowDisplayData> GetTableRows()
    {
        List<TableRowDisplayData> rows = new List<TableRowDisplayData>();
        DailyNewsData todayNews = GetTodayNews();

        List<string> commonNames = new List<string>();
        List<string> rareNames = new List<string>();

        if (todayNews != null)
        {
            if (todayNews.tableCommonFishNames != null)
                commonNames.AddRange(todayNews.tableCommonFishNames);

            if (todayNews.tableRareFishNames != null)
                rareNames.AddRange(todayNews.tableRareFishNames);
        }

        // Jika berita belum mengisi manual 3 common / 3 rare, ambil otomatis dari daftar ikan
        foreach (NewsFishData fish in allFish)
        {
            if (fish.rarity == NewsFishRarity.Common && commonNames.Count < 3 && !commonNames.Contains(fish.fishName))
                commonNames.Add(fish.fishName);
            else if (fish.rarity == NewsFishRarity.Rare && rareNames.Count < 3 && !rareNames.Contains(fish.fishName))
                rareNames.Add(fish.fishName);
        }

        for (int i = 0; i < 3; i++)
        {
            if (i < commonNames.Count && !string.IsNullOrEmpty(commonNames[i]))
                rows.Add(BuildRowData(commonNames[i]));
        }

        for (int i = 0; i < 3; i++)
        {
            if (i < rareNames.Count && !string.IsNullOrEmpty(rareNames[i]))
                rows.Add(BuildRowData(rareNames[i]));
        }

        return rows;
    }

    private TableRowDisplayData BuildRowData(string fishName)
    {
        NewsFishData fish = GetFishData(fishName);
        int basePrice = fish != null ? fish.basePrice : 0;
        int todayPrice = GetCurrentPrice(fishName);

        return new TableRowDisplayData
        {
            fishName = fishName,
            currentPrice = todayPrice,
            isPriceUp = todayPrice > basePrice,
            isPriceDown = todayPrice < basePrice
        };
    }
}