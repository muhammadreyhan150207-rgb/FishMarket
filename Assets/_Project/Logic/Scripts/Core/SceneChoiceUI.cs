using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneChoiceUI : MonoBehaviour
{
    public static SceneChoiceUI Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private RectTransform buttonContainer;
    [SerializeField] private Button choiceButtonPrefab;

    [Header("Audio Pintu (Home)")]
    [SerializeField] private bool useDoorSfxWhenAvailable = true;

    [Header("Audio Transisi Mandiri (Non-Home)")]
    [SerializeField] private AudioSource transitionAudioSource;
    [SerializeField] private AudioClip transitionSfx;
    [Range(0f, 1.5f)] [SerializeField] private float transitionVolume = 0.9f;
    [SerializeField] private float transitionDelay = 0.25f;

    private readonly List<GameObject> spawnedButtons = new List<GameObject>();
    private Canvas parentCanvas;
    private Coroutine transitionCoroutine;
    private bool isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (buttonContainer != null)
        {
            parentCanvas = buttonContainer.GetComponentInParent<Canvas>();
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
        }
        isTransitioning = false;
    }

    public void ShowChoices(
        List<SceneDestination> destinations,
        ChoicePositionMode mode = ChoicePositionMode.CanvasAnchoredPosition,
        Vector2 positionOrOffset = default,
        Vector3 triggerWorldPos = default)
    {
        if (isTransitioning) return;

        ClearButtons();

        if (panelRoot == null || buttonContainer == null || choiceButtonPrefab == null)
        {
            Debug.LogWarning("SceneChoiceUI: Referensi UI belum lengkap di Inspector.");
            return;
        }

        ApplyCustomPosition(mode, positionOrOffset, triggerWorldPos);

        foreach (SceneDestination dest in destinations)
        {
            if (string.IsNullOrWhiteSpace(dest.targetSceneName)) continue;

            Button btn = Instantiate(choiceButtonPrefab, buttonContainer);
            spawnedButtons.Add(btn.gameObject);

            TMP_Text tmpLabel = btn.GetComponentInChildren<TMP_Text>();
            if (tmpLabel != null)
            {
                tmpLabel.text = string.IsNullOrWhiteSpace(dest.buttonLabel) ? dest.targetSceneName : dest.buttonLabel;
            }
            else
            {
                Text legacyLabel = btn.GetComponentInChildren<Text>();
                if (legacyLabel != null)
                {
                    legacyLabel.text = string.IsNullOrWhiteSpace(dest.buttonLabel) ? dest.targetSceneName : dest.buttonLabel;
                }
            }

            string targetScene = dest.targetSceneName;
            btn.onClick.AddListener(() => GoToScene(targetScene));
        }

        panelRoot.SetActive(spawnedButtons.Count > 0);
    }

    private void ApplyCustomPosition(ChoicePositionMode mode, Vector2 positionOrOffset, Vector3 triggerWorldPos)
    {
        if (mode == ChoicePositionMode.WorldToCanvasOffset && parentCanvas != null)
        {
            Camera cam = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? Camera.main
                : (parentCanvas.worldCamera != null ? parentCanvas.worldCamera : Camera.main);

            if (cam != null)
            {
                Vector3 worldPoint = triggerWorldPos + new Vector3(positionOrOffset.x, positionOrOffset.y, 0f);
                Vector3 screenPoint = cam.WorldToScreenPoint(worldPoint);

                RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
                Camera eventCam = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cam;

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, eventCam, out Vector2 localPoint))
                {
                    buttonContainer.anchoredPosition = localPoint;
                    return;
                }
            }
        }

        buttonContainer.anchoredPosition = positionOrOffset;
    }

    public void HideChoices()
    {
        ClearButtons();
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void GoToScene(string sceneName)
    {
        if (isTransitioning || string.IsNullOrWhiteSpace(sceneName)) return;
        isTransitioning = true;

        HideChoices();

        if (useDoorSfxWhenAvailable && HomeAudioController.Instance != null)
        {
            HomeAudioController.Instance.LoadSceneWithDoorSfx(sceneName);
            return;
        }

        if (transitionAudioSource != null && transitionSfx != null)
        {
            transitionAudioSource.PlayOneShot(transitionSfx, transitionVolume);
            float delay = Mathf.Clamp(transitionDelay, 0f, transitionSfx.length);
            if (delay > 0f)
            {
                transitionCoroutine = StartCoroutine(LoadSceneAfterDelay(sceneName, delay));
                return;
            }
        }

        LoadSceneDirect(sceneName);
    }

    private IEnumerator LoadSceneAfterDelay(string sceneName, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        transitionCoroutine = null;
        LoadSceneDirect(sceneName);
    }

    private void LoadSceneDirect(string sceneName)
    {
        if (SceneLoader.Instance != null)
        {
            SceneLoader.Instance.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    private void ClearButtons()
    {
        foreach (GameObject go in spawnedButtons)
        {
            if (go != null) Destroy(go);
        }
        spawnedButtons.Clear();
    }
}
