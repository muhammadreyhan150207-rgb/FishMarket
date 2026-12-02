using UnityEngine;

public class AquariumInteractable : MonoBehaviour
{
    [Header("Pengaturan Tombol & UI")]
    public KeyCode interactKey = KeyCode.E;
    public GameObject aquariumPanel;
    public GameObject interactPrompt;

    private bool playerInRange;

    private void Start()
    {
        if (aquariumPanel != null) aquariumPanel.SetActive(false);
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private void Update()
    {
        if (!playerInRange) return;

        if (Input.GetKeyDown(interactKey) && aquariumPanel != null)
        {
            bool nextState = !aquariumPanel.activeSelf;
            aquariumPanel.SetActive(nextState);
            if (interactPrompt != null) interactPrompt.SetActive(!nextState);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = true;
        if (interactPrompt != null && (aquariumPanel == null || !aquariumPanel.activeSelf))
        {
            interactPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
        if (aquariumPanel != null) aquariumPanel.SetActive(false);
    }
}