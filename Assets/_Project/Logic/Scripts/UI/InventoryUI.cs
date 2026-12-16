using System.Collections;
using UnityEngine;

public class InventoryUI : MonoBehaviour
{
    [Header("UI Panel Settings")]
    public GameObject inventoryPanel;

    [Header("Slot Grid Settings")]
    public Transform slotContainer;
    public GameObject slotPrefab;

    [Header("Slide Animation Settings")]
    public float slideDuration = 0.25f;
    public float enterFromLeftOffset = -450f; // Mulai dari kiri lalu geser ke kanan ke posisi normal
    public float exitToLeftOffset = -450f;  // Menutup keluar ke arah kiri

    private RectTransform panelRect;
    private Vector2 shownPosition;
    private Coroutine slideCoroutine;
    private bool isOpen = false;

    private void Awake()
    {
        if (inventoryPanel != null)
        {
            panelRect = inventoryPanel.GetComponent<RectTransform>();
            shownPosition = panelRect.anchoredPosition;
        }
    }

    private void Start()
    {
        if (inventoryPanel != null)
        {
            isOpen = false;
            inventoryPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += HandleInventoryChanged;
        }
    }

    private void OnDisable()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= HandleInventoryChanged;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleInventory();
        }
    }

    private void HandleInventoryChanged()
    {
        if (inventoryPanel != null && inventoryPanel.activeSelf)
        {
            UpdateInventoryDisplay();
        }
    }

    public void ToggleInventory()
    {
        if (inventoryPanel == null) return;

        if (isOpen)
        {
            CloseInventory();
        }
        else
        {
            OpenInventory();
        }
    }

    public void OpenInventory()
    {
        if (inventoryPanel == null || panelRect == null) return;

        isOpen = true;
        UpdateInventoryDisplay();

        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
        }

        slideCoroutine = StartCoroutine(SlidePanel(true));
    }

    public void CloseInventory()
    {
        if (inventoryPanel == null || panelRect == null) return;

        isOpen = false;

        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
        }

        slideCoroutine = StartCoroutine(SlidePanel(false));
    }

    private IEnumerator SlidePanel(bool opening)
    {
        inventoryPanel.SetActive(true);

        Vector2 startPos;
        Vector2 targetPos;

        if (opening)
        {
            // Mulai dari kiri (minus) lalu geser ke kanan menuju shownPosition
            startPos = new Vector2(shownPosition.x + enterFromLeftOffset, shownPosition.y);
            targetPos = shownPosition;
        }
        else
        {
            // Mulai dari posisi sekarang lalu geser ke kiri (minus)
            startPos = panelRect.anchoredPosition;
            targetPos = new Vector2(shownPosition.x + exitToLeftOffset, shownPosition.y);
        }

        panelRect.anchoredPosition = startPos;
        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            panelRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, smoothT);
            yield return null;
        }

        panelRect.anchoredPosition = targetPos;

        if (!opening)
        {
            inventoryPanel.SetActive(false);
            panelRect.anchoredPosition = shownPosition;
        }

        slideCoroutine = null;
    }

    public void UpdateInventoryDisplay()
    {
        if (slotContainer == null || slotPrefab == null) return;

        foreach (Transform child in slotContainer)
        {
            Destroy(child.gameObject);
        }

        if (InventoryManager.Instance == null) return;

        InventoryManager.Instance.EnsureSlotCount();

        foreach (FishData fish in InventoryManager.Instance.caughtFishes)
        {
            GameObject newSlot = Instantiate(slotPrefab, slotContainer);
            InventorySlotUI slotScript = newSlot.GetComponent<InventorySlotUI>();

            if (slotScript != null)
            {
                slotScript.SetSlot(fish);
            }
        }
    }
}