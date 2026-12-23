using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DailyNewsUI : MonoBehaviour
{
    [Header("Panel Utama")]
    [SerializeField] private GameObject newsPanelRoot;
    [SerializeField] private Button closeButton;
    [SerializeField] private UIPopupAnimator popupAnimator;

    [Header("Header & Konten Koran")]
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text issueCodeText;
    [SerializeField] private TMP_Text headlineText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Image newspaperArtworkImage;

    [Header("Prediksi Cuaca Esok Hari")]
    [SerializeField] private Image forecastIconImage;
    [SerializeField] private TMP_Text forecastText;

    [Header("Tabel Harga Pasar")]
    [SerializeField] private Transform marketRowsContainer;
    [SerializeField] private GameObject marketRowPrefab;
    [SerializeField] private bool stripLeadingIkanPrefix = true;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLog = false;

    private readonly List<GameObject> spawnedRows = new List<GameObject>();
    private bool isSubscribed = false;
    private bool hasInitializedClosedState = false;

    public GameObject TargetPanelObject
    {
        get { return newsPanelRoot != null ? newsPanelRoot : gameObject; }
    }

    public bool IsOpen()
    {
        return TargetPanelObject.activeSelf && TargetPanelObject.activeInHierarchy;
    }

    private void Awake()
    {
        ResolvePopupAnimator();

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePanel);
        }

        if (!hasInitializedClosedState)
        {
            hasInitializedClosedState = true;
            TargetPanelObject.SetActive(false);
        }
    }

    private void ResolvePopupAnimator()
    {
        if (popupAnimator == null && TargetPanelObject != null)
        {
            popupAnimator = TargetPanelObject.GetComponent<UIPopupAnimator>();
        }
    }

    private void Start()
    {
        SubscribeToManagerIfReady();
    }

    private void OnEnable()
    {
        SubscribeToManagerIfReady();
        if (TargetPanelObject.activeSelf)
        {
            RefreshUI();
        }
    }

    private void OnDisable()
    {
        UnsubscribeFromManager();
    }

    private void SubscribeToManagerIfReady()
    {
        if (isSubscribed || DailyCycleAndMarketManager.Instance == null) return;

        DailyCycleAndMarketManager.Instance.OnDailyStateUpdated += HandleManagerStateUpdated;
        DailyCycleAndMarketManager.Instance.OnDayChanged += HandleManagerStateUpdated;
        isSubscribed = true;
    }

    private void UnsubscribeFromManager()
    {
        if (!isSubscribed) return;

        if (DailyCycleAndMarketManager.Instance != null)
        {
            DailyCycleAndMarketManager.Instance.OnDailyStateUpdated -= HandleManagerStateUpdated;
            DailyCycleAndMarketManager.Instance.OnDayChanged -= HandleManagerStateUpdated;
        }
        isSubscribed = false;
    }

    private void HandleManagerStateUpdated()
    {
        if (TargetPanelObject.activeSelf)
        {
            RefreshUI();
        }
    }

    private void ActivateAncestors(Transform target)
    {
        if (target == null) return;
        Transform current = target.parent;
        while (current != null)
        {
            if (!current.gameObject.activeSelf)
            {
                current.gameObject.SetActive(true);
            }
            current = current.parent;
        }
    }

    public void OpenPanel()
    {
        bool wasClosed = !TargetPanelObject.activeInHierarchy;

        GameObject panel = TargetPanelObject;
        ActivateAncestors(panel.transform);

        if (newsPanelRoot != null && newsPanelRoot != gameObject)
        {
            gameObject.SetActive(true);
        }

        panel.transform.SetAsLastSibling();

        if (marketRowsContainer != null && !marketRowsContainer.gameObject.activeSelf)
        {
            marketRowsContainer.gameObject.SetActive(true);
        }

        ResolvePopupAnimator();
        if (popupAnimator != null)
        {
            popupAnimator.Open();
        }
        else
        {
            panel.SetActive(true);
        }

        if (wasClosed)
        {
            HomeAudioController.Instance?.PlayOpenNewspaperSfx();
        }

        SubscribeToManagerIfReady();
        RefreshUI();
        Canvas.ForceUpdateCanvases();

        if (enableDebugLog)
        {
            Debug.Log($"[DailyNewsUI] OpenPanel | target={panel.name} | activeSelf={panel.activeSelf} | activeInHierarchy={panel.activeInHierarchy}");
        }
    }

    public void EnsureOpen()
    {
        GameObject panel = TargetPanelObject;
        if (panel == null) return;

        ActivateAncestors(panel.transform);
        if (!panel.activeSelf)
        {
            ResolvePopupAnimator();
            if (popupAnimator != null)
            {
                popupAnimator.Open();
            }
            else
            {
                panel.SetActive(true);
            }

            HomeAudioController.Instance?.PlayOpenNewspaperSfx();

            panel.transform.SetAsLastSibling();
            RefreshUI();
            Canvas.ForceUpdateCanvases();
        }
    }

    public void ClosePanel()
    {
        ResolvePopupAnimator();
        if (popupAnimator != null && TargetPanelObject.activeInHierarchy)
        {
            popupAnimator.Close();
        }
        else
        {
            TargetPanelObject.SetActive(false);
        }
    }

    public void RefreshUI()
    {
        SubscribeToManagerIfReady();

        DailyCycleAndMarketManager manager = DailyCycleAndMarketManager.Instance;
        if (manager == null) return;

        if (dayText != null)
        {
            dayText.text = $"Hari ke-{manager.currentDay}";
        }

        NewspaperIssueData issue = manager.currentNewspaper;
        if (issue != null)
        {
            if (issueCodeText != null)
                issueCodeText.text = string.IsNullOrWhiteSpace(issue.issueCode) ? "EDISI HARIAN" : issue.issueCode;

            if (headlineText != null)
                headlineText.text = issue.headline;

            if (bodyText != null)
                bodyText.text = issue.newsBody;

            if (newspaperArtworkImage != null)
            {
                newspaperArtworkImage.sprite = issue.newspaperArtwork;
                newspaperArtworkImage.enabled = issue.newspaperArtwork != null;
            }
        }

        var forecast = manager.GetForecastDisplay();
        if (forecastIconImage != null)
        {
            forecastIconImage.sprite = forecast.icon;
            forecastIconImage.enabled = forecast.icon != null;
        }

        if (forecastText != null)
        {
            forecastText.text = forecast.text;
        }

        RebuildMarketRows(manager);
    }

    private string FormatFishName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            return string.Empty;

        string trimmed = rawName.Trim();
        if (!stripLeadingIkanPrefix)
            return trimmed;

        if (trimmed.StartsWith("Ikan ", StringComparison.OrdinalIgnoreCase))
        {
            string withoutPrefix = trimmed.Substring(5).Trim();
            return string.IsNullOrEmpty(withoutPrefix) ? trimmed : withoutPrefix;
        }

        return trimmed;
    }

    private void ClearMarketRows()
    {
        for (int i = spawnedRows.Count - 1; i >= 0; i--)
        {
            if (spawnedRows[i] != null)
            {
                spawnedRows[i].SetActive(false);
                Destroy(spawnedRows[i]);
            }
        }
        spawnedRows.Clear();

        if (marketRowsContainer != null)
        {
            for (int i = marketRowsContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = marketRowsContainer.GetChild(i);
                if (child != null)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }
        }
    }

    private void RebuildMarketRows(DailyCycleAndMarketManager manager)
    {
        ClearMarketRows();

        if (marketRowsContainer == null || marketRowPrefab == null) return;

        List<DailyCycleAndMarketManager.NewspaperTableRow> rows = manager.GetNewspaperTableRows();
        for (int i = 0; i < rows.Count; i++)
        {
            GameObject rowObj = Instantiate(marketRowPrefab, marketRowsContainer);
            rowObj.SetActive(true);
            spawnedRows.Add(rowObj);

            TMP_Text[] texts = rowObj.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length >= 2)
            {
                texts[0].text = FormatFishName(rows[i].fishName);
                texts[1].text = $"{rows[i].currentPrice} G";
            }

            Image[] images = rowObj.GetComponentsInChildren<Image>(true);
            if (images.Length > 0)
            {
                Image trendImg = images[images.Length - 1];
                if (rows[i].trend == DailyCycleAndMarketManager.PriceTrend.Naik && manager.chartUpSprite != null)
                {
                    trendImg.sprite = manager.chartUpSprite;
                    trendImg.enabled = true;
                }
                else if (rows[i].trend == DailyCycleAndMarketManager.PriceTrend.Turun && manager.chartDownSprite != null)
                {
                    trendImg.sprite = manager.chartDownSprite;
                    trendImg.enabled = true;
                }
                else
                {
                    trendImg.enabled = false;
                }
            }
        }
    }
}
