using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class NewsZoneInteractable : MonoBehaviour
{
    [Header("Referensi UI Koran")]
    [SerializeField] private DailyNewsUI dailyNewsUI;
    [SerializeField] private GameObject interactPromptUI;

    [Header("Notifikasi Koran Baru (!)")]
    [SerializeField] private GameObject unreadIndicator;
    [SerializeField] private bool showIndicatorOnDayOne = true;
    [SerializeField] private bool animateIndicatorBobbing = true;
    [SerializeField] private float bobSpeed = 3.5f;
    [SerializeField] private float bobAmplitude = 0.08f;

    [Header("Pengaturan Interaksi")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private KeyCode legacyInteractKey = KeyCode.E;
    [SerializeField] private bool allowCloseWithEscape = true;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLog = false;

    private bool isPlayerInRange = false;
    private int lastReadDay = -1;
    private bool isSubscribed = false;
    private float interactCooldown = 0f;
    private Vector3 indicatorBaseLocalPos;
    private Coroutine ensureOpenRoutine;

    private void Awake()
    {
        ResolveDailyNewsUI();

        if (interactPromptUI != null)
        {
            interactPromptUI.SetActive(false);
        }

        if (unreadIndicator != null)
        {
            indicatorBaseLocalPos = unreadIndicator.transform.localPosition;
        }
    }

    private void ResolveDailyNewsUI()
    {
        if (dailyNewsUI == null)
        {
            dailyNewsUI = FindFirstObjectByType<DailyNewsUI>(FindObjectsInactive.Include);
        }
    }

    private void Start()
    {
        ResolveDailyNewsUI();
        SubscribeToDayEvents();

        int currentDay = GetCurrentDay();
        if (!showIndicatorOnDayOne)
        {
            lastReadDay = currentDay;
        }

        UpdateUnreadIndicator();
    }

    private void OnEnable()
    {
        ResolveDailyNewsUI();
        SubscribeToDayEvents();
        UpdateUnreadIndicator();
    }

    private void OnDisable()
    {
        UnsubscribeFromDayEvents();
    }

    private void SubscribeToDayEvents()
    {
        if (isSubscribed || DailyCycleAndMarketManager.Instance == null) return;

        DailyCycleAndMarketManager.Instance.OnDayChanged += HandleDayChanged;
        DailyCycleAndMarketManager.Instance.OnDailyStateUpdated += UpdateUnreadIndicator;
        isSubscribed = true;
    }

    private void UnsubscribeFromDayEvents()
    {
        if (!isSubscribed) return;

        if (DailyCycleAndMarketManager.Instance != null)
        {
            DailyCycleAndMarketManager.Instance.OnDayChanged -= HandleDayChanged;
            DailyCycleAndMarketManager.Instance.OnDailyStateUpdated -= UpdateUnreadIndicator;
        }
        isSubscribed = false;
    }

    private void Update()
    {
        if (interactCooldown > 0f)
        {
            interactCooldown -= Time.unscaledDeltaTime;
        }

        if (animateIndicatorBobbing && unreadIndicator != null && unreadIndicator.activeSelf)
        {
            float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            unreadIndicator.transform.localPosition = indicatorBaseLocalPos + new Vector3(0f, offsetY, 0f);
        }

        ResolveDailyNewsUI();
        if (dailyNewsUI == null) return;

        bool isOpen = dailyNewsUI.IsOpen();

        if (allowCloseWithEscape && isOpen && WasEscapePressed())
        {
            CloseNewspaper();
            return;
        }

        if (interactCooldown > 0f) return;

        if (isOpen && WasInteractKeyPressed())
        {
            CloseNewspaper();
            return;
        }

        if (!isPlayerInRange) return;

        if (WasInteractKeyPressed())
        {
            OpenNewspaper();
        }
    }

    private void HandleDayChanged()
    {
        UpdateUnreadIndicator();
    }

    private int GetCurrentDay()
    {
        if (DailyCycleAndMarketManager.Instance != null)
        {
            return DailyCycleAndMarketManager.Instance.currentDay;
        }
        return 1;
    }

    private void UpdateUnreadIndicator()
    {
        if (unreadIndicator == null) return;

        int currentDay = GetCurrentDay();
        bool hasUnreadNews = currentDay > lastReadDay;

        unreadIndicator.SetActive(hasUnreadNews);
        if (hasUnreadNews)
        {
            unreadIndicator.transform.localPosition = indicatorBaseLocalPos;
        }
    }

    public void OpenNewspaper()
    {
        ResolveDailyNewsUI();
        if (dailyNewsUI == null)
        {
            if (enableDebugLog)
                Debug.LogWarning("[NewsZone] dailyNewsUI NULL saat OpenNewspaper!");
            return;
        }

        interactCooldown = 0.15f;
        lastReadDay = GetCurrentDay();

        if (unreadIndicator != null)
        {
            unreadIndicator.SetActive(false);
        }

        if (interactPromptUI != null)
        {
            interactPromptUI.SetActive(false);
        }

        dailyNewsUI.OpenPanel();

        if (ensureOpenRoutine != null)
        {
            StopCoroutine(ensureOpenRoutine);
        }
        if (gameObject.activeInHierarchy)
        {
            ensureOpenRoutine = StartCoroutine(EnsurePanelOpenNextFrame());
        }

        if (enableDebugLog)
        {
            Debug.Log($"[NewsZone] OpenNewspaper selesai | Day={GetCurrentDay()} | IsOpen={dailyNewsUI.IsOpen()}");
        }
    }

    private IEnumerator EnsurePanelOpenNextFrame()
    {
        yield return null;
        if (dailyNewsUI != null && !dailyNewsUI.IsOpen())
        {
            dailyNewsUI.EnsureOpen();
        }
        ensureOpenRoutine = null;
    }

    public void CloseNewspaper()
    {
        if (ensureOpenRoutine != null)
        {
            StopCoroutine(ensureOpenRoutine);
            ensureOpenRoutine = null;
        }

        ResolveDailyNewsUI();
        if (dailyNewsUI == null) return;

        interactCooldown = 0.15f;
        dailyNewsUI.ClosePanel();

        if (interactPromptUI != null && isPlayerInRange)
        {
            interactPromptUI.SetActive(true);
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
        if (!IsPlayerObject(other)) return;

        isPlayerInRange = true;
        if (interactPromptUI != null && dailyNewsUI != null && !dailyNewsUI.IsOpen())
        {
            interactPromptUI.SetActive(true);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!IsPlayerObject(other)) return;

        isPlayerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayerObject(other)) return;

        isPlayerInRange = false;
        if (interactPromptUI != null)
        {
            interactPromptUI.SetActive(false);
        }
    }

    private bool WasInteractKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            return true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(legacyInteractKey))
        {
            return true;
        }
#endif
        return false;
    }

    private bool WasEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            return true;
        }
#endif
        return false;
    }
}