using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class SceneSignpostZone : MonoBehaviour
{
    [Header("Tujuan Scene")]
    public string targetSceneName = "02_HomeRoom";
    public string destinationLabel = "Home Room";

    [Header("Indikator & Interaksi")]
    public GameObject indicatorObject;
    public TMP_Text indicatorText;
    public KeyCode interactKey = KeyCode.E;

    [Header("Audio Pintu")]
    public bool useDoorSfxWhenAvailable = true;

    private bool isPlayerNear = false;
    private bool isLoading = false;

    private void Start()
    {
        if (indicatorObject != null)
        {
            indicatorObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (!isPlayerNear || isLoading) return;

        if (Input.GetKeyDown(interactKey))
        {
            LoadTargetScene();
        }
    }

    public void LoadTargetScene()
    {
        if (string.IsNullOrEmpty(targetSceneName) || isLoading) return;
        isLoading = true;

        if (useDoorSfxWhenAvailable && HomeAudioController.Instance != null)
        {
            HomeAudioController.Instance.LoadSceneWithDoorSfx(targetSceneName);
            return;
        }

        if (SceneLoader.Instance != null)
        {
            SceneLoader.Instance.LoadScene(targetSceneName);
        }
        else
        {
            SceneManager.LoadScene(targetSceneName);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        isPlayerNear = true;
        if (indicatorText != null)
        {
            indicatorText.text = $"[{interactKey}] Ke {destinationLabel}";
        }
        if (indicatorObject != null)
        {
            indicatorObject.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        isPlayerNear = false;
        if (indicatorObject != null)
        {
            indicatorObject.SetActive(false);
        }
    }
}
