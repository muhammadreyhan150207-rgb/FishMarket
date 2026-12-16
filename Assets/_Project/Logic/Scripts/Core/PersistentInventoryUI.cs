using UnityEngine;

public class PersistentInventoryUI : MonoBehaviour
{
    public static PersistentInventoryUI Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }
}