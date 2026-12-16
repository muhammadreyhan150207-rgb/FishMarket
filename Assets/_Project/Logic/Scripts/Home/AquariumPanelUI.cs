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

    [Header("Pengaturan Ikan Berenang di UI")]
    public float defaultMoveSpeedX = 45f;
    public float defaultBobAmplitudeY = 10f;
    public float defaultBobFrequencyY = 2.5f;
    public bool spriteFacesRightByDefault = true;
    [Range(0.1f, 3f)] public float fishScaleMultiplier = 1f;

    private readonly List<GameObject> spawnedFishObjects = new List<GameObject>();
    private readonly List<GameObject> spawnedSlotObjects = new List<GameObject>();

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
    }

    public void RefreshAquariumView()
    {
        ClearSpawnedFish();
        ClearSpawnedSlots();

        if (AquariumStorageManager.Instance == null) return;

        UpdateCapacityLabel();
        RefreshInventoryList();
        RefreshSwimmingFish();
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

    private void RefreshSwimmingFish()
    {
        if (aquariumDropZone == null) return;

        IReadOnlyList<StoredFishEntry> fishes = AquariumStorageManager.Instance.StoredFish;
        Rect area = aquariumDropZone.rect;

        for (int i = 0; i < fishes.Count; i++)
        {
            StoredFishEntry fish = fishes[i];
            if (fish == null) continue;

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
            img.raycastTarget = false;

            UIAquariumFishMover mover = fishObj.GetComponent<UIAquariumFishMover>();
            mover.moveSpeedX = defaultMoveSpeedX;
            mover.bobAmplitudeY = defaultBobAmplitudeY;
            mover.bobFrequencyY = defaultBobFrequencyY;
            mover.spriteFacesRightByDefault = spriteFacesRightByDefault;

            float padX = Mathf.Max(20f, area.width * 0.25f);
            float padY = Mathf.Max(20f, area.height * 0.25f);
            float randomX = Random.Range(area.xMin + padX, area.xMax - padX);
            float randomY = Random.Range(area.yMin + padY, area.yMax - padY);

            mover.Initialize(aquariumDropZone, spriteToUse, new Vector2(randomX, randomY));
            fishObj.transform.localScale = Vector3.one * fishScaleMultiplier;

            spawnedFishObjects.Add(fishObj);
        }
    }

    private void UpdateCapacityLabel()
    {
        if (capacityText == null || AquariumStorageManager.Instance == null) return;
        capacityText.text = $"{AquariumStorageManager.Instance.CurrentCount} / {AquariumStorageManager.Instance.MaxCapacity}";
    }

    private void ClearSpawnedFish()
    {
        for (int i = 0; i < spawnedFishObjects.Count; i++)
        {
            if (spawnedFishObjects[i] != null)
            {
                Destroy(spawnedFishObjects[i]);
            }
        }
        spawnedFishObjects.Clear();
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