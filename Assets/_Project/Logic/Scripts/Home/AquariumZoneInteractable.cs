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
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text capacityText;
    [SerializeField] private Transform inventoryListContainer;
    [SerializeField] private AquariumDragSlotUI inventorySlotPrefab;

    [Header("Pengaturan Interaksi")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private KeyCode legacyInteractKey = KeyCode.E;
    [SerializeField] private bool allowCloseWithEscape = true;

    private bool isPlayerInRange = false;
    private float interactCooldown = 0f;

    private void Awake()
    {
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
        aquariumPanel.SetActive(true);
        aquariumPanel.transform.SetAsLastSibling();
        RefreshUI();
    }

    public void ClosePanel()
    {
        if (aquariumPanel == null) return;
        interactCooldown = 0.15f;
        aquariumPanel.SetActive(false);
    }

    public void RefreshUI()
    {
        AquariumStorageManager manager = AquariumStorageManager.Instance;
        if (manager == null) return;

        if (capacityText != null)
        {
            capacityText.text = $"Akuarium: {manager.CurrentCount} / {manager.MaxCapacity}";
        }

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