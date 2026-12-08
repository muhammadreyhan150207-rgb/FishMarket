using UnityEngine;

public class DayManager : MonoBehaviour
{
    public static DayManager Instance { get; private set; }

    [SerializeField] private int startingDay = 1;
    public int CurrentDay { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        CurrentDay = startingDay;
    }

    public void AdvanceDay()
    {
        CurrentDay++;
        // Nanti di sini bisa sekalian memicu generate/update Daily News baru untuk hari aktif
    }
}