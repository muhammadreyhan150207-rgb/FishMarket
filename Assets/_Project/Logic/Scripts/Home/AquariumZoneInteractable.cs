using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class AquariumZoneInteractable : MonoBehaviour
{
    [Header("Referensi UI Akuarium")]
    [SerializeField] private GameObject aquariumPanel;
    [SerializeField] private UIPopupAnimator popupAnimator;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text capacityText;
    [SerializeField] private Transform inventoryListContainer;
    [SerializeField] private AquariumDragSlotUI inventorySlotPrefab;

    [Header("Audio Akuarium")]
    [SerializeField] private bool playOpenAquariumSfxOnOpen = true;

    [Header("Area Renang & Ikan UI")]
    [SerializeField] private RectTransform fishSwimArea;
    [SerializeField] private UIAquariumFishMover fishMoverPrefab;

    [Header("Pengaturan Interaksi")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private KeyCode legacyInteractKey = KeyCode.E;
    [SerializeField] private bool allowCloseWithEscape = true;

    private readonly List<UIAquariumFishMover> spawnedFishMovers = new List<UIAquariumFishMover>();
    private bool isPlayerInRange = false;
    private float interactCooldown = 0f;

    private void Awake()
    {
        ResolvePopupAnimator();

        if (aquariumPanel != null)
        {
            aquariumPanel.SetActive(false);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePanel);
        }
    }

    private void ResolvePopupAnimator()
    {
        if (popupAnimator == null && aquariumPanel != null)
        {
            popupAnimator = aquariumPanel.GetComponent<UIPopupAnimator>();
        }
    }

    private void OnEnable()
    {
        if (AquariumStorageManager.Instance != null)
        {
            AquariumStorageManager.Instance.OnAquariumChanged += RefreshUI;
        }
        RefreshUI();
    }

    private void OnDisable()
    {
        if (AquariumStorageManager.Instance != null)
        {
            AquariumStorageManager.Instance.OnAquariumChanged -= RefreshUI;
        }

        HomeAudioController.Instance?.SetAquariumOpen(false, playOpenSfx: false);
    }

    private void Update()
    {
        if (interactCooldown > 0f)
        {
            interactCooldown -= Time.unscaledDeltaTime;
        }

        bool isOpen = aquariumPanel != null && aquariumPanel.activeSelf;

        if (allowCloseWithEscape && isOpen && WasEscapePressed())
        {
            ClosePanel();
            return;
        }

        if (interactCooldown > 0f) return;

        if (isOpen && WasInteractKeyPressed())
        {
            ClosePanel();
            return;
        }

        if (isPlayerInRange && WasInteractKeyPressed())
        {
            OpenPanel();
        }
    }

    public void OpenPanel()
    {
        if (aquariumPanel == null) return;

        interactCooldown = 0.15f;
        aquariumPanel.transform.SetAsLastSibling();

        ResolvePopupAnimator();
        if (popupAnimator != null)
        {
            popupAnimator.Open();
        }
        else
        {
            aquariumPanel.SetActive(true);
        }

        HomeAudioController.Instance?.SetAquariumOpen(true, playOpenSfx: playOpenAquariumSfxOnOpen);
        RefreshUI();
    }

    public void ClosePanel()
    {
        if (aquariumPanel == null) return;

        HomeAudioController.Instance?.SetAquariumOpen(false, playOpenSfx: false);

        interactCooldown = 0.15f;
        ResolvePopupAnimator();

        if (popupAnimator != null && aquariumPanel.activeInHierarchy)
        {
            popupAnimator.Close();
        }
        else
        {
            aquariumPanel.SetActive(false);
        }
    }

    public void RefreshUI()
    {
        AquariumStorageManager manager = AquariumStorageManager.Instance;
        if (manager == null) return;

        if (capacityText != null)
        {
            capacityText.text = $"Akuarium: {manager.CurrentCount} / {manager.MaxCapacity}";
        }

        RefreshInventorySlots(manager);
        RefreshSwimmingFish(manager);
    }

    private void RefreshInventorySlots(AquariumStorageManager manager)
    {
        if (inventoryListContainer == null || inventorySlotPrefab == null) return;

        for (int i = inventoryListContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(inventoryListContainer.GetChild(i).gameObject);
        }

        var items = manager.SampleInventoryFish;
        for (int i = 0; i < items.Count; i++)
        {
            AquariumDragSlotUI slot = Instantiate(inventorySlotPrefab, inventoryListContainer);
            slot.BindFish(items[i]);
        }
    }

    private void RefreshSwimmingFish(AquariumStorageManager manager)
    {
        for (int i = spawnedFishMovers.Count - 1; i >= 0; i--)
        {
            if (spawnedFishMovers[i] != null)
            {
                Destroy(spawnedFishMovers[i].gameObject);
            }
        }
        spawnedFishMovers.Clear();

        if (fishSwimArea == null || fishMoverPrefab == null) return;

        Rect boundsRect = fishSwimArea.rect;
        var stored = manager.StoredFish;

        for (int i = 0; i < stored.Count; i++)
        {
            StoredFishEntry fish = stored[i];
            if (fish == null) continue;

            UIAquariumFishMover mover = Instantiate(fishMoverPrefab, fishSwimArea);
            Sprite spriteToUse = fish.swimSprite != null ? fish.swimSprite : fish.iconSprite;

            float posX = Random.Range(boundsRect.xMin * 0.7f, boundsRect.xMax * 0.7f);
            float posY = Random.Range(boundsRect.yMin * 0.7f, boundsRect.yMax * 0.7f);
            Vector2 startPos = new Vector2(posX, posY);

            mover.Initialize(fishSwimArea, spriteToUse, startPos);
            spawnedFishMovers.Add(mover);
        }
    }

    private bool IsPlayerObject(Collider2D other)
    {
        if (other == null) return false;
        if (other.CompareTag(playerTag)) return true;
        if (other.transform.root != null && other.transform.root.CompareTag(playerTag)) return true;
        return other.GetComponentInParent<PlayerController>() != null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayerObject(other)) isPlayerInRange = true;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (IsPlayerObject(other)) isPlayerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayerObject(other)) isPlayerInRange = false;
    }

    private bool WasInteractKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(legacyInteractKey)) return true;
#endif
        return false;
    }

    private bool WasEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
        return false;
    }
}
