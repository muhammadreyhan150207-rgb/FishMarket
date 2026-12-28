using UnityEngine;

public class StoreZoneInteractable : MonoBehaviour
{
    public enum StoreMode
    {
        FishMarket,
        TackleShop
    }

    [Header("Mode Lapak")]
    [SerializeField] private StoreMode mode = StoreMode.FishMarket;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private GameObject promptObject;

    [Header("Referensi UI")]
    [SerializeField] private StoreUI storeUI;

    private bool playerInRange;
    private float lastClosedTime = -999f;
    private bool wasStoreOpen;

    private void Awake()
    {
        if (promptObject != null)
            promptObject.SetActive(false);

        if (storeUI == null)
            storeUI = FindFirstObjectByType<StoreUI>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        if (storeUI == null)
            storeUI = FindFirstObjectByType<StoreUI>(FindObjectsInactive.Include);

        bool isOpenNow = storeUI != null && storeUI.IsOpen;
        if (wasStoreOpen && !isOpenNow)
            lastClosedTime = Time.unscaledTime;
        wasStoreOpen = isOpenNow;

        if (!playerInRange) return;

        if (Input.GetKeyDown(interactKey))
        {
            if (isOpenNow) return; // Biarkan StoreUI yang menutup pakai E
            if (Time.unscaledTime - lastClosedTime < 0.25f) return;

            if (storeUI != null)
            {
                if (promptObject != null)
                    promptObject.SetActive(false);

                storeUI.SyncStockFromAquarium(refreshImmediately: false);
                storeUI.OpenStore(mode);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = true;
        if (promptObject != null && (storeUI == null || !storeUI.IsOpen))
            promptObject.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = false;
        if (promptObject != null)
            promptObject.SetActive(false);
    }
}
