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

    private void Awake()
    {
        if (promptObject != null)
            promptObject.SetActive(false);

        if (storeUI == null)
            storeUI = FindFirstObjectByType<StoreUI>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        if (!playerInRange) return;

        if (Input.GetKeyDown(interactKey))
        {
            if (storeUI == null)
                storeUI = FindFirstObjectByType<StoreUI>(FindObjectsInactive.Include);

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
