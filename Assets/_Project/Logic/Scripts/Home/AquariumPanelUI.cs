using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AquariumPanelUI : MonoBehaviour
{
    [Header("Referensi UI Akuarium")]
    public RectTransform aquariumDropZone;
    public RectTransform inventoryListContainer;
    public RectTransform terumbuKarangOverlay;
    public TMP_Text capacityText;
    public GameObject inventorySlotPrefab;
    [SerializeField] private UIPopupAnimator popupAnimator;

    [Header("Audio Akuarium")]
    [SerializeField] private bool playOpenAquariumSfxOnOpen = true;

    [Header("Pengaturan Ikan Berenang di UI")]
    public float defaultMoveSpeedX = 45f;
    public float defaultBobAmplitudeY = 10f;
    public float defaultBobFrequencyY = 2.5f;
    public bool spriteFacesRightByDefault = true;
    [Range(0.1f, 3f)] public float fishScaleMultiplier = 1f;
    public float fishPaddingX = 12f;
    public float fishPaddingY = 12f;

    [Header("Efek Ikan di Dalam Air")]
    [Tooltip("Warna tint agar ikan terlihat menyatu di dalam air/kaca")]
    public Color fishUnderwaterTint = new Color(0.75f, 0.90f, 1f, 0.85f);

    private readonly Dictionary<StoredFishEntry, GameObject> spawnedFishMap = new Dictionary<StoredFishEntry, GameObject>();
    private readonly List<GameObject> spawnedSlotObjects = new List<GameObject>();

    private void Awake()
    {
        if (popupAnimator == null)
        {
            popupAnimator = GetComponent<UIPopupAnimator>();
        }
    }

    private void OnEnable()
    {
        if (AquariumStorageManager.Instance != null)
        {
            AquariumStorageManager.Instance.OnAquariumChanged += RefreshAquariumView;
        }

        RefreshAquariumView();
    }

    private void OnDisable()
    {
        if (AquariumStorageManager.Instance != null)
        {
            AquariumStorageManager.Instance.OnAquariumChanged -= RefreshAquariumView;
        }

        // Jaga-jaga kalau panel ditutup langsung lewat SetActive(false) / animasi luar
        HomeAudioController.Instance?.SetAquariumOpen(false, playOpenSfx: false);
    }

    public void OpenPanel()
    {
        if (popupAnimator == null)
            popupAnimator = GetComponent<UIPopupAnimator>();

        transform.SetAsLastSibling();

        if (popupAnimator != null)
        {
            popupAnimator.Open();
        }
        else
        {
            gameObject.SetActive(true);
        }

        HomeAudioController.Instance?.SetAquariumOpen(true, playOpenSfx: playOpenAquariumSfxOnOpen);
        RefreshAquariumView();
    }

    public void ClosePanel()
    {
        HomeAudioController.Instance?.SetAquariumOpen(false, playOpenSfx: false);

        if (popupAnimator == null)
            popupAnimator = GetComponent<UIPopupAnimator>();

        if (popupAnimator != null && gameObject.activeInHierarchy)
        {
            popupAnimator.Close();
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    public void RefreshAquariumView()
    {
        ClearSpawnedSlots();

        if (AquariumStorageManager.Instance == null) return;

        UpdateCapacityLabel();
        RefreshInventoryList();
        SyncSwimmingFish();
    }

    private void RefreshInventoryList()
    {
        if (inventoryListContainer == null || AquariumStorageManager.Instance == null) return;

        List<StoredFishEntry> availableFish = AquariumStorageManager.Instance.SampleInventoryFish;
        if (availableFish == null) return;

        for (int i = 0; i < availableFish.Count; i++)
        {
            StoredFishEntry fish = availableFish[i];
            if (fish == null) continue;

            GameObject slotObj;
            if (inventorySlotPrefab != null)
            {
                slotObj = Instantiate(inventorySlotPrefab, inventoryListContainer);
            }
            else
            {
                slotObj = new GameObject($"FishSlot_{fish.fishName}_{i}", typeof(RectTransform), typeof(Image));
                slotObj.transform.SetParent(inventoryListContainer, false);

                RectTransform rt = slotObj.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(180f, 44f);

                Image bg = slotObj.GetComponent<Image>();
                bg.color = new Color(1f, 1f, 1f, 0.2f);

                GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                textObj.transform.SetParent(slotObj.transform, false);
                RectTransform textRt = textObj.GetComponent<RectTransform>();
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = new Vector2(8f, 2f);
                textRt.offsetMax = new Vector2(-8f, -2f);

                TMP_Text tmp = textObj.GetComponent<TMP_Text>();
                tmp.fontSize = 18;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.raycastTarget = false;
            }

            AquariumDragSlotUI dragSlot = slotObj.GetComponent<AquariumDragSlotUI>();
            if (dragSlot == null)
            {
                dragSlot = slotObj.AddComponent<AquariumDragSlotUI>();
            }

            if (dragSlot.labelText == null)
            {
                dragSlot.labelText = slotObj.GetComponentInChildren<TMP_Text>();
            }

            dragSlot.BindFish(fish);
            spawnedSlotObjects.Add(slotObj);
        }
    }

    private void SyncSwimmingFish()
    {
        if (aquariumDropZone == null) return;

        IReadOnlyList<StoredFishEntry> fishes = AquariumStorageManager.Instance.StoredFish;
        HashSet<StoredFishEntry> currentSet = new HashSet<StoredFishEntry>();

        Rect area = aquariumDropZone.rect;
        for (int i = 0; i < fishes.Count; i++)
        {
            StoredFishEntry fish = fishes[i];
            if (fish == null) continue;

            currentSet.Add(fish);

            if (spawnedFishMap.ContainsKey(fish) && spawnedFishMap[fish] != null)
            {
                continue;
            }

            Sprite spriteToUse = fish.swimSprite != null ? fish.swimSprite : fish.iconSprite;
            if (spriteToUse == null) continue;

            GameObject fishObj = new GameObject($"AquariumFish_{fish.fishName}_{i}", typeof(RectTransform), typeof(Image), typeof(UIAquariumFishMover));
            fishObj.transform.SetParent(aquariumDropZone, false);

            if (terumbuKarangOverlay != null && terumbuKarangOverlay.parent == aquariumDropZone)
            {
                int overlayIndex = terumbuKarangOverlay.GetSiblingIndex();
                fishObj.transform.SetSiblingIndex(Mathf.Max(0, overlayIndex));
            }

            Image img = fishObj.GetComponent<Image>();
            img.raycastTarget = true;
            img.color = fishUnderwaterTint;

            Button btn = fishObj.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            StoredFishEntry capturedFish = fish;
            btn.onClick.AddListener(() =>
            {
                if (AquariumStorageManager.Instance != null)
                {
                    AquariumStorageManager.Instance.TryReturnFishToOwner(capturedFish);
                }
            });

            UIAquariumFishMover mover = fishObj.GetComponent<UIAquariumFishMover>();
            mover.moveSpeedX = defaultMoveSpeedX;
            mover.bobAmplitudeY = defaultBobAmplitudeY;
            mover.bobFrequencyY = defaultBobFrequencyY;
            mover.spriteFacesRightByDefault = spriteFacesRightByDefault;
            mover.paddingX = fishPaddingX;
            mover.paddingY = fishPaddingY;

            float padX = Mathf.Max(20f, area.width * 0.25f);
            float padY = Mathf.Max(20f, area.height * 0.25f);
            float randomX = Random.Range(area.xMin + padX, area.xMax - padX);
            float randomY = Random.Range(area.yMin + padY, area.yMax - padY);

            mover.Initialize(aquariumDropZone, spriteToUse, new Vector2(randomX, randomY), fishScaleMultiplier);

            spawnedFishMap[fish] = fishObj;
        }

        List<StoredFishEntry> toRemove = new List<StoredFishEntry>();
        foreach (var kvp in spawnedFishMap)
        {
            if (!currentSet.Contains(kvp.Key) || kvp.Value == null)
            {
                if (kvp.Value != null)
                {
                    Destroy(kvp.Value);
                }
                toRemove.Add(kvp.Key);
            }
        }

        for (int i = 0; i < toRemove.Count; i++)
        {
            spawnedFishMap.Remove(toRemove[i]);
        }
    }

    private void UpdateCapacityLabel()
    {
        if (capacityText == null || AquariumStorageManager.Instance == null) return;
        capacityText.text = $"{AquariumStorageManager.Instance.CurrentCount} / {AquariumStorageManager.Instance.MaxCapacity}";
    }

    private void ClearSpawnedSlots()
    {
        for (int i = 0; i < spawnedSlotObjects.Count; i++)
        {
            if (spawnedSlotObjects[i] != null)
            {
                Destroy(spawnedSlotObjects[i]);
            }
        }
        spawnedSlotObjects.Clear();
    }
}
