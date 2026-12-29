using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class StoreUI : MonoBehaviour
{
    private enum SelectedKind { None, Fish, Tackle }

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

    [Serializable]
    public class RaritySpriteSet
    {
        public Sprite commonSprite;
        public Sprite rareSprite;
        public Sprite uniqueSprite;
        public Sprite tackleSprite;
    }

    [Header("Panel & Animasi")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private UIPopupAnimator popupAnimator;
    [SerializeField] private Button closeButton;
    [SerializeField] private bool bypassPopupAnimatorOnClose = true;
    [SerializeField] private float reopenBlockDuration = 0.35f;

    [Header("Kontrol Keyboard (E)")]
    [SerializeField] private bool enableEKeyToggle = true;
    [SerializeField] private float eToggleCooldown = 0.2f;

    [Header("Tab & Judul")]
    [SerializeField] private TMP_Text storeTitleText;
    [SerializeField] private Image storeTitleImage;
    [SerializeField] private Sprite fishMarketTitleSprite;
    [SerializeField] private Sprite tackleShopTitleSprite;
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private Button sellTabButton;
    [SerializeField] private Button buyTabButton;

    [Header("Catalog Grid (3 Kolom)")]
    [SerializeField] private Transform cardGridContainer;
    [SerializeField] private GameObject fishCardPrefab;
    [SerializeField] private GameObject tackleCardPrefab;
    [SerializeField] private Button sellAllFishButton;
    [SerializeField] private List<FishData> fallbackMarketFishes = new List<FishData>();

    [Header("Layout Responsif Detail")]
    [SerializeField] private RectTransform catalogPanelRect;
    [SerializeField] private ScrollRect catalogScrollRect;
    [SerializeField] private GridLayoutGroup catalogGridLayout;
    [SerializeField] private float catalogRightWhenDetailClosed = 0f;
    [SerializeField] private float catalogRightWhenDetailOpen = 460f;
    [SerializeField] private float catalogLayoutAnimDuration = 0.22f;
    [SerializeField] private float cardGlideDuration = 0.22f;
    [SerializeField] private bool fadeCardsOnRowWrap = true;
    [Range(0.1f, 0.9f)]
    [SerializeField] private float columnSwitchProgress = 0.5f;
    [SerializeField] private int columnsWhenClosed = 3;
    [SerializeField] private int columnsWhenOpen = 2;
    [SerializeField] private Vector2 cellSizeWhenClosed = new Vector2(330f, 325f);
    [SerializeField] private Vector2 cellSizeWhenOpen = new Vector2(250f, 320f);
    [SerializeField] private Vector2 spacingWhenClosed = new Vector2(26f, 28f);
    [SerializeField] private Vector2 spacingWhenOpen = new Vector2(16f, 22f);

    [Header("Detail Panel")]
    [SerializeField] private GameObject detailPanel;
    [SerializeField] private Image detailIcon;
    [SerializeField] private TMP_Text detailNameText;
    [SerializeField] private Image rarityImage;
    [SerializeField] private RaritySpriteSet raritySprites = new RaritySpriteSet();
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private TMP_Text detailStockText;
    [SerializeField] private TMP_Text unitPriceText;
    [SerializeField] private TMP_Text trendPercentText;
    [SerializeField] private TMP_Text descText;

    [Header("Animasi Detail Panel")]
    [SerializeField] private RectTransform detailPanelRect;
    [SerializeField] private CanvasGroup detailCanvasGroup;
    [SerializeField] private float detailAnimDuration = 0.25f;
    [SerializeField] private float detailEnterOffsetX = 520f;
    [SerializeField] private float detailExitOffsetX = 520f;
    [SerializeField] private bool fadeDetailPanel = true;
    [SerializeField] private bool expandCatalogAfterCloseAnim = true;
    [SerializeField] private AnimationCurve detailAnimCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Qty & Konfirmasi Detail")]
    [SerializeField] private TMP_Text qtyText;
    [SerializeField] private TMP_Text totalPriceText;
    [SerializeField] private TMP_Text confirmButtonLabel;
    [SerializeField] private Button minusButton;
    [SerializeField] private Button plusButton;
    [SerializeField] private Button maxButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button closeDetailButton;

    [Header("Katalog Alat Pancing / Upgrade")]
    [SerializeField] private List<ShopCatalogItem> tackleCatalog = new List<ShopCatalogItem>();

    [Header("Saldo Prototipe (Ganti ke Ekonomi Utama Jika Sudah Siap)")]
    [SerializeField] private int playerGold = 0;

    [Header("Sinkronisasi Event")]
    public UnityEvent<FishData, int, int> onFishSold;
    public UnityEvent<ShopCatalogItem> onTackleBought;

    private StoreZoneInteractable.StoreMode currentMode = StoreZoneInteractable.StoreMode.FishMarket;
    private readonly List<FishStockEntry> fishInventoryCache = new List<FishStockEntry>();
    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    private bool isSellTabActive = true;
    private bool isSubscribed;
    private bool isAquariumSubscribed;
    private bool isRebuildingCards;

    private SelectedKind selectedKind = SelectedKind.None;
    private FishStockEntry selectedFishEntry;
    private ShopCatalogItem selectedTackleItem;
    private int currentQty = 1;

    private Coroutine detailAnimCoroutine;
    private Coroutine catalogLayoutCoroutine;
    private Coroutine cardGlideCoroutine;
    private Vector2 detailRestAnchoredPos;
    private Vector2 detailRestOffsetMin;
    private Vector2 detailRestOffsetMax;
    private bool hasDetailRestPos;
    private bool isClosingDetail;
    private float lastToggleTime = -999f;
    private float blockReopenUntilTime = -999f;

    public bool IsOpen => TargetPanel != null && TargetPanel.activeInHierarchy && TargetPanel.activeSelf;
    private GameObject TargetPanel => panelRoot != null ? panelRoot : gameObject;

    private bool CanRunCoroutineOnSelf => this != null && isActiveAndEnabled && gameObject.activeInHierarchy;

    private void Awake()
    {
        if (popupAnimator == null && TargetPanel != null)
            popupAnimator = TargetPanel.GetComponent<UIPopupAnimator>();

        if (catalogGridLayout == null && cardGridContainer != null)
            catalogGridLayout = cardGridContainer.GetComponent<GridLayoutGroup>();

        if (catalogScrollRect == null && catalogPanelRect != null)
            catalogScrollRect = catalogPanelRect.GetComponent<ScrollRect>();

        if (detailPanelRect == null && detailPanel != null)
            detailPanelRect = detailPanel.GetComponent<RectTransform>();

        if (detailCanvasGroup == null && detailPanel != null)
            detailCanvasGroup = detailPanel.GetComponent<CanvasGroup>();

        CacheDetailRestPosition();
        EnsureScrollRectReady();

        BindButton(closeButton, CloseStore);
        BindButton(sellTabButton, () => ShowTab(isSellTab: true));
        BindButton(buyTabButton, () => ShowTab(isSellTab: false));
        BindButton(sellAllFishButton, SellAllFish);

        BindButton(minusButton, OnMinusClicked);
        BindButton(plusButton, OnPlusClicked);
        BindButton(maxButton, OnMaxClicked);
        BindButton(confirmButton, ConfirmDetailAction);
        BindButton(closeDetailButton, OnCloseDetailButtonClicked);

        CloseDetailPanel(instant: true, playSfx: false);
        if (TargetPanel != null) TargetPanel.SetActive(false);
    }

    private void Update()
    {
        if (!enableEKeyToggle) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;
        if (Time.unscaledTime - lastToggleTime < eToggleCooldown) return;

        if (IsOpen)
        {
            lastToggleTime = Time.unscaledTime;
            CloseStore();
        }
        else if (TargetPanel != null && !TargetPanel.activeSelf && Time.unscaledTime >= blockReopenUntilTime)
        {
            lastToggleTime = Time.unscaledTime;
            OpenStore(currentMode);
        }
    }

    private static void BindButton(Button btn, UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    private void OnEnable()
    {
        SubscribeMarketEvents();
        SubscribeAquariumEvents();
        EnsureScrollRectReady();
    }

    private void OnDisable()
    {
        UnsubscribeMarketEvents();
        UnsubscribeAquariumEvents();
        detailAnimCoroutine = null;
        catalogLayoutCoroutine = null;
        cardGlideCoroutine = null;
        isClosingDetail = false;
        StoreAudioController.Instance?.SetDetailPanelDucked(false);
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
        detailAnimCoroutine = null;
        catalogLayoutCoroutine = null;
        cardGlideCoroutine = null;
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

    private void SubscribeAquariumEvents()
    {
        if (isAquariumSubscribed || AquariumStorageManager.Instance == null) return;
        AquariumStorageManager.Instance.OnAquariumChanged += HandleAquariumChanged;
        isAquariumSubscribed = true;
    }

    private void UnsubscribeAquariumEvents()
    {
        if (!isAquariumSubscribed) return;
        if (AquariumStorageManager.Instance != null)
            AquariumStorageManager.Instance.OnAquariumChanged -= HandleAquariumChanged;
        isAquariumSubscribed = false;
    }

    private void HandleAquariumChanged()
    {
        if (!IsOpen || this == null) return;
        SyncStockFromAquarium(refreshImmediately: true);
    }

    public void OpenStore(StoreZoneInteractable.StoreMode mode)
    {
        if (TargetPanel == null) return;
        if (Time.unscaledTime < blockReopenUntilTime)
        {
            Debug.Log($"[StoreUI] OpenStore diblokir (cooldown). Caller: {Environment.StackTrace}");
            return;
        }

        bool wasAlreadyOpen = IsOpen;

        currentMode = mode;
        lastToggleTime = Time.unscaledTime;
        Debug.Log($"[StoreUI] OpenStore({mode}) oleh {gameObject.name}");

        TargetPanel.transform.SetAsLastSibling();
        if (!TargetPanel.activeSelf) TargetPanel.SetActive(true);
        if (popupAnimator != null && !bypassPopupAnimatorOnClose) popupAnimator.Open();

        if (!wasAlreadyOpen)
            StoreAudioController.Instance?.PlayOpenStoreSfx();

        SubscribeMarketEvents();
        SubscribeAquariumEvents();
        ApplyStoreTitleVisual(mode);

        CloseDetailPanel(instant: true, playSfx: false);
        ShowTab(isSellTab: mode == StoreZoneInteractable.StoreMode.FishMarket);
        SyncStockFromAquarium(refreshImmediately: false);
        RefreshAll(preserveScroll: false);
        ResetScrollToTop();
    }

    private void ApplyStoreTitleVisual(StoreZoneInteractable.StoreMode mode)
    {
        bool isFishMarket = mode == StoreZoneInteractable.StoreMode.FishMarket;

        if (storeTitleText != null)
        {
            storeTitleText.text = isFishMarket
                ? "Lapak Ikan & Timbangan"
                : "Toko Alat Pancing";
        }

        if (storeTitleImage != null)
        {
            Sprite targetSprite = isFishMarket ? fishMarketTitleSprite : tackleShopTitleSprite;
            if (targetSprite != null)
            {
                storeTitleImage.sprite = targetSprite;
                storeTitleImage.enabled = true;
            }
        }
    }

    public void CloseStore()
    {
        bool wasOpen = IsOpen;

        lastToggleTime = Time.unscaledTime;
        blockReopenUntilTime = Time.unscaledTime + Mathf.Max(0.35f, reopenBlockDuration);
        Debug.Log($"[StoreUI] CloseStore() dipanggil. TargetPanel={TargetPanel?.name}");

        CloseDetailPanel(instant: true, playSfx: false);
        if (CanRunCoroutineOnSelf)
            StopAllCoroutines();

        detailAnimCoroutine = null;
        catalogLayoutCoroutine = null;
        cardGlideCoroutine = null;
        isClosingDetail = false;

        if (TargetPanel == null) return;

        if (wasOpen)
            StoreAudioController.Instance?.PlayCloseStoreSfx();

        if (!bypassPopupAnimatorOnClose && popupAnimator != null && TargetPanel.activeInHierarchy)
            popupAnimator.Close();

        TargetPanel.SetActive(false);
    }

    public void ShowTab(bool isSellTab)
    {
        isSellTabActive = isSellTab;
        CloseDetailPanel(instant: true, playSfx: false);
        RebuildCurrentTabCards();
        ResetScrollToTop();
    }

    public void SetPrototypeFishStock(List<FishStockEntry> entries)
    {
        fishInventoryCache.Clear();
        if (entries == null) return;

        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null && entries[i].fish != null && entries[i].count > 0)
                fishInventoryCache.Add(new FishStockEntry { fish = entries[i].fish, count = entries[i].count });
        }
        RefreshAll(preserveScroll: true);
    }

    public void SyncStockFromAquarium(bool refreshImmediately = true)
    {
        fishInventoryCache.Clear();

        AquariumStorageManager aquarium = AquariumStorageManager.Instance;
        DailyCycleAndMarketManager market = DailyCycleAndMarketManager.Instance;

        Dictionary<FishData, int> counts = new Dictionary<FishData, int>();

        if (aquarium != null && aquarium.StoredFish != null)
        {
            IReadOnlyList<StoredFishEntry> stored = aquarium.StoredFish;
            for (int i = 0; i < stored.Count; i++)
            {
                StoredFishEntry entry = stored[i];
                if (entry == null) continue;

                FishData fish = ResolveFishData(entry, market);
                if (fish == null) continue;

                counts[fish] = counts.TryGetValue(fish, out int c) ? c + 1 : 1;
            }
        }

        InventoryManager inv = InventoryManager.Instance;
        if (inv != null && inv.caughtFishes != null)
        {
            for (int i = 0; i < inv.caughtFishes.Count; i++)
            {
                FishData fish = inv.caughtFishes[i];
                if (fish == null) continue;

                counts[fish] = counts.TryGetValue(fish, out int c) ? c + 1 : 1;
            }
        }

        foreach (var pair in counts)
        {
            fishInventoryCache.Add(new FishStockEntry { fish = pair.Key, count = pair.Value });
        }

        if (refreshImmediately) RefreshAll(preserveScroll: true);
    }

    private static FishData ResolveFishData(StoredFishEntry entry, DailyCycleAndMarketManager market)
    {
        if (entry.sourceFishData != null)
            return entry.sourceFishData;

        if (market == null || market.allMarketFishes == null)
            return null;

        for (int i = 0; i < market.allMarketFishes.Count; i++)
        {
            FishData candidate = market.allMarketFishes[i];
            if (candidate == null) continue;

            if (string.Equals(candidate.fishName, entry.fishName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(candidate.name, entry.fishId, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool IsEntryMatchingFish(StoredFishEntry entry, FishData fish, DailyCycleAndMarketManager market)
    {
        if (entry == null || fish == null) return false;
        if (entry.sourceFishData == fish) return true;
        if (entry.sourceFishData != null) return false;

        return ResolveFishData(entry, market) == fish;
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
        RefreshAll(preserveScroll: true);
    }

    private void RefreshAll(bool preserveScroll)
    {
        if (!CanRunCoroutineOnSelf) return;
        if (goldText != null) goldText.text = $"{playerGold} G";
        if (sellAllFishButton != null) sellAllFishButton.interactable = fishInventoryCache.Count > 0;

        float prevScroll = (preserveScroll && catalogScrollRect != null)
            ? catalogScrollRect.verticalNormalizedPosition
            : 1f;

        RebuildCurrentTabCards();

        if (preserveScroll && catalogScrollRect != null && catalogScrollRect.content != null)
        {
            Canvas.ForceUpdateCanvases();
            catalogScrollRect.verticalNormalizedPosition = Mathf.Clamp01(prevScroll);
        }

        RevalidateSelectionAfterRefresh();
    }

    private void ClearSpawnedCards()
    {
        StopCardGlideAndRestoreGrid();

        for (int i = spawnedCards.Count - 1; i >= 0; i--)
        {
            GameObject card = spawnedCards[i];
            if (card != null)
                Destroy(card);
        }
        spawnedCards.Clear();
    }

    private void StopCardGlideAndRestoreGrid()
    {
        if (cardGlideCoroutine != null && CanRunCoroutineOnSelf)
            StopCoroutine(cardGlideCoroutine);
        cardGlideCoroutine = null;

        for (int i = 0; i < spawnedCards.Count; i++)
        {
            GameObject card = spawnedCards[i];
            if (card == null) continue;
            CanvasGroup cg = card.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
        }

        if (catalogGridLayout != null && !catalogGridLayout.enabled)
            catalogGridLayout.enabled = true;
    }

    private void EnsureScrollRectReady()
    {
        if (catalogScrollRect == null) return;

        catalogScrollRect.enabled = true;
        catalogScrollRect.horizontal = false;
        catalogScrollRect.vertical = true;
        catalogScrollRect.verticalScrollbar = null;

        if (catalogScrollRect.scrollSensitivity < 5f)
            catalogScrollRect.scrollSensitivity = 30f;

        if (catalogScrollRect.content == null && cardGridContainer is RectTransform gridRect)
            catalogScrollRect.content = gridRect;
    }

    private void RebuildCurrentTabCards()
    {
        if (isRebuildingCards) return;
        isRebuildingCards = true;

        ClearSpawnedCards();
        if (cardGridContainer == null)
        {
            isRebuildingCards = false;
            Debug.LogWarning("[StoreUI] cardGridContainer belum di-assign.");
            return;
        }

        if (isSellTabActive) BuildFishCards();
        else BuildTackleCards();

        RebuildScrollLayout();
        isRebuildingCards = false;
    }

    private void RebuildScrollLayout()
    {
        if (!CanRunCoroutineOnSelf) return;
        EnsureScrollRectReady();

        if (catalogGridLayout != null && !catalogGridLayout.enabled)
            catalogGridLayout.enabled = true;

        if (cardGridContainer != null && cardGridContainer is RectTransform gridRect)
            LayoutRebuilder.ForceRebuildLayoutImmediate(gridRect);

        if (catalogScrollRect != null && catalogScrollRect.content != null && catalogScrollRect.content != cardGridContainer)
            LayoutRebuilder.ForceRebuildLayoutImmediate(catalogScrollRect.content);

        Canvas.ForceUpdateCanvases();
    }

    private List<FishData> GetCatalogFishes()
    {
        DailyCycleAndMarketManager market = DailyCycleAndMarketManager.Instance;
        if (market != null && market.allMarketFishes != null && market.allMarketFishes.Count > 0)
            return market.allMarketFishes;

        if (fallbackMarketFishes != null && fallbackMarketFishes.Count > 0)
            return fallbackMarketFishes;

        return null;
    }

    private void BuildFishCards()
    {
        if (fishCardPrefab == null || cardGridContainer == null)
        {
            Debug.LogWarning($"[StoreUI] Missing ref -> prefab={fishCardPrefab != null}, container={cardGridContainer != null}");
            return;
        }

        List<FishStockEntry> displayList = new List<FishStockEntry>();
        List<FishData> catalog = GetCatalogFishes();

        if (catalog != null && catalog.Count > 0)
        {
            for (int i = 0; i < catalog.Count; i++)
            {
                FishData fish = catalog[i];
                if (fish == null) continue;

                FishStockEntry cached = fishInventoryCache.Find(e => e.fish == fish);
                int count = cached != null ? cached.count : 0;
                displayList.Add(new FishStockEntry { fish = fish, count = count });
            }
        }
        else
        {
            displayList.AddRange(fishInventoryCache);
        }

        for (int i = 0; i < displayList.Count; i++)
        {
            FishStockEntry entry = displayList[i];
            GameObject card = Instantiate(fishCardPrefab, cardGridContainer);
            card.SetActive(true);
            spawnedCards.Add(card);

            int price = GetFishPriceToday(entry.fish);
            string badge = entry.count > 0 ? $"x{entry.count}" : "0";
            BindCardVisual(card, entry.fish.fishName, $"{price} G", badge, entry.fish.fishIcon, () => SelectFish(entry));
        }
    }

    private void BuildTackleCards()
    {
        GameObject prefab = tackleCardPrefab != null ? tackleCardPrefab : fishCardPrefab;
        if (prefab == null) return;

        for (int i = 0; i < tackleCatalog.Count; i++)
        {
            ShopCatalogItem item = tackleCatalog[i];
            GameObject card = Instantiate(prefab, cardGridContainer);
            card.SetActive(true);
            spawnedCards.Add(card);

            BindCardVisual(card, item.itemName, $"{item.price} G", "Beli", item.icon, () => SelectTackle(item));
        }
    }

    private static void BindCardVisual(
        GameObject card,
        string title,
        string priceLabel,
        string badgeLabel,
        Sprite icon,
        UnityAction onClick)
    {
        var view = card.GetComponent<StoreCardItemUI>();
        if (view != null)
        {
            view.Bind(title, priceLabel, badgeLabel, icon, onClick);
        }
        else
        {
            TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length >= 1) texts[0].text = title;
            if (texts.Length >= 2) texts[1].text = priceLabel;
            if (texts.Length >= 3) texts[2].text = badgeLabel;

            Image img = card.GetComponentInChildren<Image>(true);
            if (img != null)
            {
                img.sprite = icon;
                img.enabled = icon != null;
            }
        }

        Button btn = card.GetComponent<Button>();
        if (btn == null) btn = card.GetComponentInChildren<Button>(true);
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(onClick);
        }
    }

    private void ApplyRarityVisual(FishData fish, bool isTackle)
    {
        Sprite spriteToUse = null;
        string fallbackLabel = isTackle ? "PERLENGKAPAN" : "IKAN";

        if (isTackle)
        {
            spriteToUse = raritySprites.tackleSprite;
        }
        else if (fish != null)
        {
            switch (fish.rarity)
            {
                case FishRarity.Rare:
                    spriteToUse = raritySprites.rareSprite;
                    fallbackLabel = "RARE";
                    break;
                case FishRarity.Unique:
                    spriteToUse = raritySprites.uniqueSprite;
                    fallbackLabel = "UNIQUE";
                    break;
                default:
                    spriteToUse = raritySprites.commonSprite;
                    fallbackLabel = "COMMON";
                    break;
            }
        }

        if (rarityImage != null)
        {
            if (spriteToUse != null)
            {
                rarityImage.sprite = spriteToUse;
                rarityImage.gameObject.SetActive(true);
            }
            else
            {
                rarityImage.gameObject.SetActive(false);
            }

            if (rarityText != null)
                rarityText.gameObject.SetActive(false);
        }
        else if (rarityText != null)
        {
            rarityText.gameObject.SetActive(true);
            rarityText.text = fallbackLabel;
        }
    }

    private void PopulateFishDetailContent(FishStockEntry entry)
    {
        if (confirmButtonLabel != null) confirmButtonLabel.text = "Jual";

        int unitPrice = GetFishPriceToday(entry.fish);
        float deltaPct = (entry.fish.rarity != FishRarity.Unique && entry.fish.basePrice > 0)
            ? ((unitPrice - entry.fish.basePrice) / (float)entry.fish.basePrice) * 100f
            : 0f;

        if (detailIcon != null)
        {
            detailIcon.sprite = entry.fish.fishIcon;
            detailIcon.enabled = entry.fish.fishIcon != null;
        }
        if (detailNameText != null) detailNameText.text = entry.fish.fishName;
        ApplyRarityVisual(entry.fish, isTackle: false);
        if (detailStockText != null) detailStockText.text = $"x{entry.count}";
        if (unitPriceText != null) unitPriceText.text = $"{unitPrice} G";
        if (trendPercentText != null) trendPercentText.text = $"{deltaPct:+0;-0;0}%";
        if (descText != null)
        {
            descText.text = string.IsNullOrWhiteSpace(entry.fish.description)
                ? "Jual ikan dari akuarium sesuai harga pasar hari ini."
                : entry.fish.description;
        }

        RefreshDetailQtyUI();
    }

    private void PopulateTackleDetailContent(ShopCatalogItem item)
    {
        if (confirmButtonLabel != null) confirmButtonLabel.text = "Beli";

        if (detailIcon != null)
        {
            detailIcon.sprite = item.icon;
            detailIcon.enabled = item.icon != null;
        }
        if (detailNameText != null) detailNameText.text = item.itemName;
        ApplyRarityVisual(null, isTackle: true);
        if (detailStockText != null) detailStockText.text = $"Saldo: {playerGold} G";
        if (unitPriceText != null) unitPriceText.text = $"{item.price} G";
        if (trendPercentText != null) trendPercentText.text = "";
        if (descText != null) descText.text = string.IsNullOrWhiteSpace(item.description) ? "Upgrade peralatan memancing." : item.description;

        RefreshDetailQtyUI();
    }

    private void SelectFish(FishStockEntry entry)
    {
        if (entry == null || entry.fish == null) return;

        bool alreadyOpen = detailPanel != null && detailPanel.activeSelf && !isClosingDetail;

        selectedKind = SelectedKind.Fish;
        selectedFishEntry = entry;
        selectedTackleItem = null;
        currentQty = entry.count > 0 ? 1 : 0;

        StoreAudioController.Instance?.PlaySelectFishSfx();

        if (!alreadyOpen)
            OpenDetailPanel(playSfx: true);

        PopulateFishDetailContent(entry);
    }

    private void SelectTackle(ShopCatalogItem item)
    {
        if (item == null) return;

        bool alreadyOpen = detailPanel != null && detailPanel.activeSelf && !isClosingDetail;

        selectedKind = SelectedKind.Tackle;
        selectedTackleItem = item;
        selectedFishEntry = null;

        int maxAffordable = item.price > 0 ? playerGold / item.price : 1;
        currentQty = maxAffordable > 0 ? 1 : 0;

        StoreAudioController.Instance?.PlaySelectFishSfx();

        if (!alreadyOpen)
            OpenDetailPanel(playSfx: true);

        PopulateTackleDetailContent(item);
    }

    private void ApplyCatalogDetailLayout(bool isDetailOpen, bool resetScrollToTop = false, bool instant = false)
    {
        float targetRight = -(isDetailOpen ? catalogRightWhenDetailOpen : catalogRightWhenDetailClosed);
        int targetCols = Mathf.Max(1, isDetailOpen ? columnsWhenOpen : columnsWhenClosed);
        Vector2 targetCell = isDetailOpen ? cellSizeWhenOpen : cellSizeWhenClosed;
        Vector2 targetSpacing = isDetailOpen ? spacingWhenOpen : spacingWhenClosed;

        if (catalogLayoutCoroutine != null && CanRunCoroutineOnSelf)
            StopCoroutine(catalogLayoutCoroutine);
        catalogLayoutCoroutine = null;

        if (instant || !CanRunCoroutineOnSelf || catalogLayoutAnimDuration <= 0.001f)
        {
            StopCardGlideAndRestoreGrid();
            if (catalogGridLayout != null)
            {
                catalogGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                catalogGridLayout.constraintCount = targetCols;
            }
            SetCatalogLayoutValues(targetRight, targetCell, targetSpacing);
            if (resetScrollToTop) ResetScrollToTop();
            return;
        }

        catalogLayoutCoroutine = StartCoroutine(AnimateCatalogLayout(targetRight, targetCols, targetCell, targetSpacing, resetScrollToTop));
    }

    private void SetCatalogLayoutValues(float rightOffsetX, Vector2 cellSize, Vector2 spacing)
    {
        if (catalogPanelRect != null)
        {
            Vector2 offsetMax = catalogPanelRect.offsetMax;
            offsetMax.x = rightOffsetX;
            catalogPanelRect.offsetMax = offsetMax;
        }

        if (catalogGridLayout != null)
        {
            catalogGridLayout.cellSize = cellSize;
            catalogGridLayout.spacing = spacing;
        }

        RebuildScrollLayout();
    }

    private Dictionary<RectTransform, Vector3> CaptureCardLocalPositions()
    {
        var map = new Dictionary<RectTransform, Vector3>();
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            GameObject card = spawnedCards[i];
            if (card == null || !card.activeInHierarchy) continue;
            if (card.transform is RectTransform rt)
                map[rt] = rt.localPosition;
        }
        return map;
    }

    private void StartCardGlide(Dictionary<RectTransform, Vector3> oldPositions)
    {
        if (oldPositions == null || oldPositions.Count == 0 || cardGlideDuration <= 0.001f || !CanRunCoroutineOnSelf)
            return;

        if (cardGlideCoroutine != null)
            StopCoroutine(cardGlideCoroutine);

        cardGlideCoroutine = StartCoroutine(GlideCardsCoroutine(oldPositions));
    }

    private IEnumerator GlideCardsCoroutine(Dictionary<RectTransform, Vector3> oldPositions)
    {
        RebuildScrollLayout();

        var items = new List<(RectTransform rt, Vector3 fromPos, Vector3 toPos, CanvasGroup cg, bool wrappedRow)>();
        foreach (var pair in oldPositions)
        {
            RectTransform rt = pair.Key;
            if (rt == null || !rt.gameObject.activeInHierarchy) continue;

            Vector3 toPos = rt.localPosition;
            Vector3 fromPos = pair.Value;
            if ((toPos - fromPos).sqrMagnitude < 1f) continue;

            bool wrappedRow = Mathf.Abs(toPos.y - fromPos.y) > 20f;
            CanvasGroup cg = fadeCardsOnRowWrap ? rt.GetComponent<CanvasGroup>() : null;
            if (fadeCardsOnRowWrap && cg == null && wrappedRow)
                cg = rt.gameObject.AddComponent<CanvasGroup>();

            items.Add((rt, fromPos, toPos, cg, wrappedRow));
        }

        if (items.Count == 0)
        {
            cardGlideCoroutine = null;
            yield break;
        }

        if (catalogGridLayout != null)
            catalogGridLayout.enabled = false;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, cardGlideDuration);

        while (elapsed < duration && CanRunCoroutineOnSelf)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = detailAnimCurve != null ? detailAnimCurve.Evaluate(t) : t;

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item.rt == null) continue;

                item.rt.localPosition = Vector3.LerpUnclamped(item.fromPos, item.toPos, eased);
                if (item.cg != null && item.wrappedRow)
                {
                    float dip = Mathf.Sin(t * Mathf.PI);
                    item.cg.alpha = Mathf.Lerp(1f, 0.35f, dip);
                }
            }

            yield return null;
        }

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item.rt != null) item.rt.localPosition = item.toPos;
            if (item.cg != null) item.cg.alpha = 1f;
        }

        if (catalogGridLayout != null)
        {
            catalogGridLayout.enabled = true;
            RebuildScrollLayout();
        }

        cardGlideCoroutine = null;
    }

    private IEnumerator AnimateCatalogLayout(
        float targetRightX,
        int targetCols,
        Vector2 targetCell,
        Vector2 targetSpacing,
        bool resetScrollToTop)
    {
        StopCardGlideAndRestoreGrid();

        float startRightX = catalogPanelRect != null ? catalogPanelRect.offsetMax.x : targetRightX;
        Vector2 startCell = catalogGridLayout != null ? catalogGridLayout.cellSize : targetCell;
        Vector2 startSpacing = catalogGridLayout != null ? catalogGridLayout.spacing : targetSpacing;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, catalogLayoutAnimDuration);
        bool switchedCols = false;

        while (elapsed < duration && CanRunCoroutineOnSelf)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = detailAnimCurve != null ? detailAnimCurve.Evaluate(t) : t;

            float curRightX = Mathf.LerpUnclamped(startRightX, targetRightX, eased);
            Vector2 curCell = Vector2.LerpUnclamped(startCell, targetCell, eased);
            Vector2 curSpacing = Vector2.LerpUnclamped(startSpacing, targetSpacing, eased);

            if (!switchedCols && t >= columnSwitchProgress && catalogGridLayout != null)
            {
                Dictionary<RectTransform, Vector3> oldPositions = CaptureCardLocalPositions();
                catalogGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                catalogGridLayout.constraintCount = targetCols;
                switchedCols = true;
                SetCatalogLayoutValues(curRightX, curCell, curSpacing);
                StartCardGlide(oldPositions);
            }
            else
            {
                SetCatalogLayoutValues(curRightX, curCell, curSpacing);
            }

            yield return null;
        }

        if (!switchedCols && catalogGridLayout != null)
        {
            Dictionary<RectTransform, Vector3> oldPositions = CaptureCardLocalPositions();
            catalogGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            catalogGridLayout.constraintCount = targetCols;
            SetCatalogLayoutValues(targetRightX, targetCell, targetSpacing);
            StartCardGlide(oldPositions);
        }
        else
        {
            SetCatalogLayoutValues(targetRightX, targetCell, targetSpacing);
        }

        if (resetScrollToTop) ResetScrollToTop();
        catalogLayoutCoroutine = null;
    }

    private void ResetScrollToTop()
    {
        if (catalogScrollRect == null || catalogScrollRect.content == null) return;
        RebuildScrollLayout();
        catalogScrollRect.verticalNormalizedPosition = 1f;
    }

    private void CacheDetailRestPosition()
    {
        if (detailPanelRect == null || hasDetailRestPos) return;
        detailRestAnchoredPos = detailPanelRect.anchoredPosition;
        detailRestOffsetMin = detailPanelRect.offsetMin;
        detailRestOffsetMax = detailPanelRect.offsetMax;
        hasDetailRestPos = true;
    }

    private bool IsDetailStretchedHorizontally()
    {
        return detailPanelRect != null &&
               !Mathf.Approximately(detailPanelRect.anchorMin.x, detailPanelRect.anchorMax.x);
    }

    private void RestoreDetailRestPosition()
    {
        if (!hasDetailRestPos || detailPanelRect == null) return;
        if (IsDetailStretchedHorizontally())
        {
            detailPanelRect.offsetMin = detailRestOffsetMin;
            detailPanelRect.offsetMax = detailRestOffsetMax;
        }
        else
        {
            detailPanelRect.anchoredPosition = detailRestAnchoredPos;
        }
    }

    private void SetDetailCanvasState(float alpha, bool interactable)
    {
        if (detailCanvasGroup == null) return;
        detailCanvasGroup.alpha = alpha;
        detailCanvasGroup.interactable = interactable;
        detailCanvasGroup.blocksRaycasts = interactable;
    }

    private void OpenDetailPanel(bool playSfx = true)
    {
        if (detailPanel == null) return;

        CacheDetailRestPosition();
        isClosingDetail = false;

        if (playSfx)
            StoreAudioController.Instance?.PlayOpenDetailPanelSfx();
        else
            StoreAudioController.Instance?.SetDetailPanelDucked(true);

        if (!detailPanel.activeSelf)
            detailPanel.SetActive(true);

        if (!CanRunCoroutineOnSelf)
        {
            ApplyCatalogDetailLayout(isDetailOpen: true, resetScrollToTop: false, instant: true);
            RestoreDetailRestPosition();
            SetDetailCanvasState(1f, true);
            return;
        }

        if (detailAnimCoroutine != null)
            StopCoroutine(detailAnimCoroutine);

        detailAnimCoroutine = StartCoroutine(AnimateDetailPanel(opening: true));
    }

    private void OnCloseDetailButtonClicked()
    {
        CloseDetailPanel(instant: false, playSfx: true);
    }

    public void CloseDetailPanel(bool instant = false, bool playSfx = false)
    {
        bool wasVisible = detailPanel != null && detailPanel.activeInHierarchy && !isClosingDetail;

        selectedKind = SelectedKind.None;
        selectedFishEntry = null;
        selectedTackleItem = null;
        currentQty = 0;

        if (playSfx && wasVisible)
            StoreAudioController.Instance?.PlayCloseDetailPanelSfx();
        else
            StoreAudioController.Instance?.SetDetailPanelDucked(false);

        if (detailPanel == null) return;
        CacheDetailRestPosition();

        if (instant || !CanRunCoroutineOnSelf || !detailPanel.activeInHierarchy || detailPanelRect == null)
        {
            if (detailAnimCoroutine != null && CanRunCoroutineOnSelf)
                StopCoroutine(detailAnimCoroutine);
            detailAnimCoroutine = null;
            isClosingDetail = false;
            RestoreDetailRestPosition();
            SetDetailCanvasState(0f, false);
            detailPanel.SetActive(false);
            ApplyCatalogDetailLayout(isDetailOpen: false, resetScrollToTop: false, instant: true);
            return;
        }

        if (isClosingDetail) return;
        isClosingDetail = true;

        if (detailAnimCoroutine != null)
            StopCoroutine(detailAnimCoroutine);

        detailAnimCoroutine = StartCoroutine(AnimateDetailPanel(opening: false));
    }

    private IEnumerator AnimateDetailPanel(bool opening)
    {
        if (opening)
            ApplyCatalogDetailLayout(isDetailOpen: true, resetScrollToTop: false, instant: false);

        bool stretched = IsDetailStretchedHorizontally();
        float enterShift = Mathf.Abs(detailEnterOffsetX);
        float exitShift = Mathf.Abs(detailExitOffsetX);

        Vector2 startPos = detailRestAnchoredPos;
        Vector2 endPos = detailRestAnchoredPos;

        Vector2 startMin = detailRestOffsetMin;
        Vector2 endMin = detailRestOffsetMin;
        Vector2 startMax = detailRestOffsetMax;
        Vector2 endMax = detailRestOffsetMax;

        if (stretched)
        {
            if (opening)
            {
                startMin = detailRestOffsetMin + new Vector2(enterShift, 0f);
                startMax = detailRestOffsetMax + new Vector2(enterShift, 0f);
            }
            else
            {
                startMin = detailPanelRect.offsetMin;
                startMax = detailPanelRect.offsetMax;
                endMin = detailRestOffsetMin + new Vector2(exitShift, 0f);
                endMax = detailRestOffsetMax + new Vector2(exitShift, 0f);
            }

            detailPanelRect.offsetMin = startMin;
            detailPanelRect.offsetMax = startMax;
        }
        else
        {
            startPos = opening
                ? detailRestAnchoredPos + new Vector2(enterShift, 0f)
                : detailPanelRect.anchoredPosition;
            endPos = opening
                ? detailRestAnchoredPos
                : detailRestAnchoredPos + new Vector2(exitShift, 0f);

            detailPanelRect.anchoredPosition = startPos;
        }

        float startAlpha = opening ? (fadeDetailPanel ? 0f : 1f) : (detailCanvasGroup != null ? detailCanvasGroup.alpha : 1f);
        float endAlpha = opening ? 1f : (fadeDetailPanel ? 0f : 1f);
        SetDetailCanvasState(startAlpha, opening);

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, detailAnimDuration);

        if (!opening && !expandCatalogAfterCloseAnim)
            ApplyCatalogDetailLayout(isDetailOpen: false, resetScrollToTop: false, instant: false);

        while (elapsed < duration && CanRunCoroutineOnSelf)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = detailAnimCurve != null ? detailAnimCurve.Evaluate(t) : t;

            if (stretched)
            {
                detailPanelRect.offsetMin = Vector2.LerpUnclamped(startMin, endMin, eased);
                detailPanelRect.offsetMax = Vector2.LerpUnclamped(startMax, endMax, eased);
            }
            else
            {
                detailPanelRect.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, eased);
            }

            if (fadeDetailPanel && detailCanvasGroup != null)
                detailCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, eased);

            yield return null;
        }

        if (stretched)
        {
            detailPanelRect.offsetMin = endMin;
            detailPanelRect.offsetMax = endMax;
        }
        else
        {
            detailPanelRect.anchoredPosition = endPos;
        }

        if (opening)
        {
            SetDetailCanvasState(1f, true);
        }
        else
        {
            SetDetailCanvasState(0f, false);
            detailPanel.SetActive(false);
            RestoreDetailRestPosition();
            ApplyCatalogDetailLayout(isDetailOpen: false, resetScrollToTop: false, instant: false);
            isClosingDetail = false;
        }

        detailAnimCoroutine = null;
    }

    private void OnMinusClicked()
    {
        int prevQty = currentQty;
        ChangeQty(-1);
        if (currentQty != prevQty)
            StoreAudioController.Instance?.PlayQuantityMinusSfx();
    }

    private void OnPlusClicked()
    {
        int prevQty = currentQty;
        ChangeQty(1);
        if (currentQty != prevQty)
            StoreAudioController.Instance?.PlayQuantityPlusSfx();
    }

    private void OnMaxClicked()
    {
        int prevQty = currentQty;
        SetMaxQty();
        if (currentQty != prevQty && currentQty > 0)
            StoreAudioController.Instance?.PlayQuantityMaxSfx();
    }

    private void ChangeQty(int delta)
    {
        int maxQty = GetMaxSelectableQty();
        if (maxQty <= 0)
        {
            currentQty = 0;
            RefreshDetailQtyUI();
            return;
        }

        currentQty = Mathf.Clamp(currentQty + delta, 1, maxQty);
        RefreshDetailQtyUI();
    }

    private void SetMaxQty()
    {
        currentQty = Mathf.Max(0, GetMaxSelectableQty());
        RefreshDetailQtyUI();
    }

    private int GetMaxSelectableQty()
    {
        if (selectedKind == SelectedKind.Fish && selectedFishEntry != null)
            return Mathf.Max(0, selectedFishEntry.count);

        if (selectedKind == SelectedKind.Tackle && selectedTackleItem != null && selectedTackleItem.price > 0)
            return Mathf.Max(0, playerGold / selectedTackleItem.price);

        return 0;
    }

    private void RefreshDetailQtyUI()
    {
        if (selectedKind == SelectedKind.None) return;

        int unitPrice = selectedKind == SelectedKind.Fish
            ? GetFishPriceToday(selectedFishEntry?.fish)
            : (selectedTackleItem?.price ?? 0);

        int maxQty = GetMaxSelectableQty();
        currentQty = Mathf.Clamp(currentQty, maxQty > 0 ? 1 : 0, maxQty);

        if (qtyText != null) qtyText.text = currentQty.ToString();
        if (totalPriceText != null) totalPriceText.text = $"{unitPrice * currentQty} G";
        if (confirmButton != null) confirmButton.interactable = maxQty > 0 && currentQty > 0;
        if (minusButton != null) minusButton.interactable = currentQty > 1;
        if (plusButton != null) plusButton.interactable = currentQty < maxQty;
        if (maxButton != null) maxButton.interactable = maxQty > 0;
    }

    private void RevalidateSelectionAfterRefresh()
    {
        if (detailPanel == null || !detailPanel.activeSelf || selectedKind == SelectedKind.None)
            return;

        if (selectedKind == SelectedKind.Fish)
        {
            var latest = selectedFishEntry != null
                ? fishInventoryCache.Find(e => e.fish == selectedFishEntry.fish)
                : null;
            if (latest == null || latest.count <= 0)
            {
                CloseDetailPanel(instant: true, playSfx: false);
                return;
            }
            selectedFishEntry = latest;
            if (detailStockText != null) detailStockText.text = $"x{latest.count}";
            if (unitPriceText != null) unitPriceText.text = $"{GetFishPriceToday(latest.fish)} G";
        }
        else if (selectedKind == SelectedKind.Tackle && selectedTackleItem != null)
        {
            if (detailStockText != null) detailStockText.text = $"Saldo: {playerGold} G";
        }

        RefreshDetailQtyUI();
    }

    private void ConfirmDetailAction()
    {
        if (currentQty <= 0) return;

        if (selectedKind == SelectedKind.Fish && selectedFishEntry != null && selectedFishEntry.fish != null)
        {
            SellFishQty(selectedFishEntry.fish, currentQty);
        }
        else if (selectedKind == SelectedKind.Tackle && selectedTackleItem != null)
        {
            BuyTackleQty(selectedTackleItem, currentQty);
        }
    }

    public void SellFishQty(FishData fish, int qty)
    {
        if (fish == null || qty <= 0) return;
        FishStockEntry entry = fishInventoryCache.Find(e => e.fish == fish);
        if (entry == null || entry.count < qty) return;

        int unitPrice = GetFishPriceToday(fish);
        int totalEarned = unitPrice * qty;

        RemoveFishFromAquarium(fish, qty);
        RemoveFishFromInventory(fish, qty);

        entry.count -= qty;
        playerGold += totalEarned;
        if (entry.count <= 0) fishInventoryCache.Remove(entry);

        StoreAudioController.Instance?.PlaySellFishSfx();
        onFishSold?.Invoke(fish, qty, totalEarned);
        RefreshAll(preserveScroll: true);
    }

    public void SellAllFish()
    {
        if (fishInventoryCache.Count == 0) return;

        int totalEarned = 0;
        for (int i = fishInventoryCache.Count - 1; i >= 0; i--)
        {
            FishStockEntry entry = fishInventoryCache[i];
            if (entry == null || entry.fish == null || entry.count <= 0) continue;

            int subtotal = GetFishPriceToday(entry.fish) * entry.count;
            totalEarned += subtotal;
            RemoveFishFromAquarium(entry.fish, entry.count);
            RemoveFishFromInventory(entry.fish, entry.count);
            onFishSold?.Invoke(entry.fish, entry.count, subtotal);
        }

        fishInventoryCache.Clear();
        playerGold += totalEarned;
        StoreAudioController.Instance?.PlaySellFishSfx();
        CloseDetailPanel(instant: true, playSfx: false);
        RefreshAll(preserveScroll: true);
    }

    private void RemoveFishFromAquarium(FishData fish, int qty)
    {
        AquariumStorageManager aquarium = AquariumStorageManager.Instance;
        if (aquarium == null || fish == null || qty <= 0) return;

        DailyCycleAndMarketManager market = DailyCycleAndMarketManager.Instance;
        int removed = 0;

        for (int i = aquarium.StoredFish.Count - 1; i >= 0 && removed < qty; i--)
        {
            if (IsEntryMatchingFish(aquarium.StoredFish[i], fish, market) && aquarium.TryRemoveFishAt(i, out _))
                removed++;
        }
    }

    private static void RemoveFishFromInventory(FishData fish, int qty)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null || fish == null || qty <= 0) return;
        inv.RemoveFishQty(fish, qty);
    }

    public void BuyTackleQty(ShopCatalogItem item, int qty)
    {
        if (item == null || qty <= 0) return;
        int totalCost = item.price * qty;
        if (playerGold < totalCost) return;

        playerGold -= totalCost;
        for (int i = 0; i < qty; i++)
            item.onPurchased?.Invoke();

        StoreAudioController.Instance?.PlaySellFishSfx();
        onTackleBought?.Invoke(item);
        RefreshAll(preserveScroll: true);
    }
}
