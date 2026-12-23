using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class StoreUI : MonoBehaviour
{
    [Serializable]
    public class ShopCatalogItem
    {
        public string itemId;
        public string itemName;
        public Sprite icon;
        public int price = 100;
        [TextArea(1, 2)]
        public string description;
        public UnityEvent onPurchased;
    }

    [Serializable]
    public class FishStockEntry
    {
        public FishData fish;
        public int count;
    }

    [Header("Panel & Animasi")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private UIPopupAnimator popupAnimator;
    [SerializeField] private Button closeButton;

    [Header("Tab & Judul")]
    [SerializeField] private TMP_Text storeTitleText;
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private Button sellTabButton;
    [SerializeField] private Button buyTabButton;
    [SerializeField] private GameObject sellSectionRoot;
    [SerializeField] private GameObject buySectionRoot;

    [Header("List Sell (Ikan)")]
    [SerializeField] private Transform sellListContainer;
    [SerializeField] private GameObject sellRowPrefab;
    [SerializeField] private Button sellAllFishButton;

    [Header("List Buy (Alat Pancing / Upgrade)")]
    [SerializeField] private Transform buyListContainer;
    [SerializeField] private GameObject buyRowPrefab;
    [SerializeField] private List<ShopCatalogItem> tackleCatalog = new List<ShopCatalogItem>();

    [Header("Saldo Prototipe (Ganti ke Ekonomi Utama Jika Sudah Siap)")]
    [SerializeField] private int playerGold = 0 ;

    [Header("Sinkronisasi Event")]
    public UnityEvent<FishData, int, int> onFishSold; // (fish, qty, totalGoldEarned)
    public UnityEvent<ShopCatalogItem> onTackleBought;

    private StoreZoneInteractable.StoreMode currentMode = StoreZoneInteractable.StoreMode.FishMarket;
    private readonly List<FishStockEntry> fishInventoryCache = new List<FishStockEntry>();
    private readonly List<GameObject> spawnedRows = new List<GameObject>();
    private bool isSubscribed;

    public bool IsOpen => TargetPanel != null && TargetPanel.activeSelf;

    private GameObject TargetPanel => panelRoot != null ? panelRoot : gameObject;

    private void Awake()
    {
        if (popupAnimator == null && TargetPanel != null)
            popupAnimator = TargetPanel.GetComponent<UIPopupAnimator>();

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseStore);
        }

        if (sellTabButton != null)
        {
            sellTabButton.onClick.RemoveAllListeners();
            sellTabButton.onClick.AddListener(() => ShowTab(isSellTab: true));
        }

        if (buyTabButton != null)
        {
            buyTabButton.onClick.RemoveAllListeners();
            buyTabButton.onClick.AddListener(() => ShowTab(isSellTab: false));
        }

        if (sellAllFishButton != null)
        {
            sellAllFishButton.onClick.RemoveAllListeners();
            sellAllFishButton.onClick.AddListener(SellAllFish);
        }

        TargetPanel.SetActive(false);
    }

    private void OnEnable()
    {
        SubscribeMarketEvents();
    }

    private void OnDisable()
    {
        UnsubscribeMarketEvents();
    }

    private void SubscribeMarketEvents()
    {
        if (isSubscribed || DailyCycleAndMarketManager.Instance == null) return;
        DailyCycleAndMarketManager.Instance.OnDailyStateUpdated += RefreshAll;
        DailyCycleAndMarketManager.Instance.OnDayChanged += RefreshAll;
        isSubscribed = true;
    }

    private void UnsubscribeMarketEvents()
    {
        if (!isSubscribed) return;
        if (DailyCycleAndMarketManager.Instance != null)
        {
            DailyCycleAndMarketManager.Instance.OnDailyStateUpdated -= RefreshAll;
            DailyCycleAndMarketManager.Instance.OnDayChanged -= RefreshAll;
        }
        isSubscribed = false;
    }

    public void OpenStore(StoreZoneInteractable.StoreMode mode)
    {
        currentMode = mode;
        SubscribeMarketEvents();

        if (storeTitleText != null)
        {
            storeTitleText.text = mode == StoreZoneInteractable.StoreMode.FishMarket
                ? "Lapak Ikan & Timbangan"
                : "Toko Alat Pancing";
        }

        TargetPanel.transform.SetAsLastSibling();
        if (popupAnimator != null)
            popupAnimator.Open();
        else
            TargetPanel.SetActive(true);

        ShowTab(isSellTab: mode == StoreZoneInteractable.StoreMode.FishMarket);
        RefreshAll();
    }

    public void CloseStore()
    {
        if (popupAnimator != null && TargetPanel.activeInHierarchy)
            popupAnimator.Close();
        else
            TargetPanel.SetActive(false);
    }

    public void ShowTab(bool isSellTab)
    {
        if (sellSectionRoot != null) sellSectionRoot.SetActive(isSellTab);
        if (buySectionRoot != null) buySectionRoot.SetActive(!isSellTab);
        RebuildCurrentTabRows();
    }

    public void SetPrototypeFishStock(List<FishStockEntry> entries)
    {
        fishInventoryCache.Clear();
        if (entries == null) return;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null && entries[i].fish != null && entries[i].count > 0)
                fishInventoryCache.Add(entries[i]);
        }
        RefreshAll();
    }

    public int GetFishPriceToday(FishData fish)
    {
        if (fish == null) return 0;
        if (DailyCycleAndMarketManager.Instance != null)
            return DailyCycleAndMarketManager.Instance.GetCurrentFishPrice(fish);

        return Mathf.Max(1, fish.basePrice);
    }

    private void RefreshAll()
    {
        if (goldText != null)
            goldText.text = $"{playerGold} G";

        RebuildCurrentTabRows();
    }

    private void ClearSpawnedRows()
    {
        for (int i = spawnedRows.Count - 1; i >= 0; i--)
        {
            if (spawnedRows[i] != null)
                Destroy(spawnedRows[i]);
        }
        spawnedRows.Clear();
    }

    private void RebuildCurrentTabRows()
    {
        ClearSpawnedRows();

        bool isSellActive = sellSectionRoot != null && sellSectionRoot.activeSelf;
        if (isSellActive)
            BuildSellRows();
        else
            BuildBuyRows();
    }

    private void BuildSellRows()
    {
        if (sellListContainer == null || sellRowPrefab == null) return;

        List<FishStockEntry> displayList = new List<FishStockEntry>(fishInventoryCache);
        if (displayList.Count == 0 && DailyCycleAndMarketManager.Instance != null)
        {
            var marketList = DailyCycleAndMarketManager.Instance.allMarketFishes;
            for (int i = 0; i < marketList.Count; i++)
            {
                if (marketList[i] == null) continue;
                displayList.Add(new FishStockEntry { fish = marketList[i], count = 0 });
            }
        }

        for (int i = 0; i < displayList.Count; i++)
        {
            FishStockEntry entry = displayList[i];
            GameObject row = Instantiate(sellRowPrefab, sellListContainer);
            row.SetActive(true);
            spawnedRows.Add(row);

            int unitPrice = GetFishPriceToday(entry.fish);
            TMP_Text[] texts = row.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length >= 1) texts[0].text = entry.fish.fishName;
            if (texts.Length >= 2) texts[1].text = $"{unitPrice} G";
            if (texts.Length >= 3) texts[2].text = $"x{entry.count}";

            Image iconImg = row.GetComponentInChildren<Image>(true);
            if (iconImg != null)
            {
                iconImg.sprite = entry.fish.fishIcon;
                iconImg.enabled = entry.fish.fishIcon != null;
            }

            Button sellBtn = row.GetComponentInChildren<Button>(true);
            if (sellBtn != null)
            {
                sellBtn.interactable = entry.count > 0;
                FishData capturedFish = entry.fish;
                sellBtn.onClick.AddListener(() => SellOneFish(capturedFish));
            }
        }
    }

    private void BuildBuyRows()
    {
        if (buyListContainer == null || buyRowPrefab == null) return;

        for (int i = 0; i < tackleCatalog.Count; i++)
        {
            ShopCatalogItem item = tackleCatalog[i];
            GameObject row = Instantiate(buyRowPrefab, buyListContainer);
            row.SetActive(true);
            spawnedRows.Add(row);

            TMP_Text[] texts = row.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length >= 1) texts[0].text = item.itemName;
            if (texts.Length >= 2) texts[1].text = $"{item.price} G";

            Image iconImg = row.GetComponentInChildren<Image>(true);
            if (iconImg != null)
            {
                iconImg.sprite = item.icon;
                iconImg.enabled = item.icon != null;
            }

            Button buyBtn = row.GetComponentInChildren<Button>(true);
            if (buyBtn != null)
            {
                buyBtn.interactable = playerGold >= item.price;
                ShopCatalogItem capturedItem = item;
                buyBtn.onClick.AddListener(() => BuyTackleItem(capturedItem));
            }
        }
    }

    public void SellOneFish(FishData fish)
    {
        if (fish == null) return;
        FishStockEntry entry = fishInventoryCache.Find(e => e.fish == fish);
        if (entry == null || entry.count <= 0) return;

        int price = GetFishPriceToday(fish);
        entry.count--;
        playerGold += price;

        if (entry.count <= 0)
            fishInventoryCache.Remove(entry);

        onFishSold?.Invoke(fish, 1, price);
        RefreshAll();
    }

    public void SellAllFish()
    {
        if (fishInventoryCache.Count == 0) return;

        int totalEarned = 0;
        for (int i = fishInventoryCache.Count - 1; i >= 0; i--)
        {
            FishStockEntry entry = fishInventoryCache[i];
            if (entry == null || entry.fish == null || entry.count <= 0) continue;

            int unitPrice = GetFishPriceToday(entry.fish);
            int subtotal = unitPrice * entry.count;
            totalEarned += subtotal;
            onFishSold?.Invoke(entry.fish, entry.count, subtotal);
        }

        fishInventoryCache.Clear();
        playerGold += totalEarned;
        RefreshAll();
    }

    public void BuyTackleItem(ShopCatalogItem item)
    {
        if (item == null || playerGold < item.price) return;

        playerGold -= item.price;
        item.onPurchased?.Invoke();
        onTackleBought?.Invoke(item);
        RefreshAll();
    }
}
