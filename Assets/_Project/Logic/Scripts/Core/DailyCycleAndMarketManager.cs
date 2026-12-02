using System;
using System.Collections.Generic;
using UnityEngine;

public class DailyCycleAndMarketManager : MonoBehaviour
{
    public static DailyCycleAndMarketManager Instance { get; private set; }

    public enum WeatherType
    {
        Cerah,
        Berangin,
        Hujan,
        Kabut
    }

    public enum PriceTrend
    {
        Turun = -1,
        Stabil = 0,
        Naik = 1
    }

    [Header("Waktu & Hari")]
    public int currentDay = 1;
    [Tooltip("Durasi 1 hari dalam detik (300 detik = 5 menit)")]
    public float dayDurationSeconds = 300f;
    public float elapsedDayTime = 0f;
    public bool runClockAutomatically = true;

    [Header("Cuaca")]
    public WeatherType currentWeather = WeatherType.Cerah;
    public List<WeatherType> possibleWeathers = new List<WeatherType>
    {
        WeatherType.Cerah,
        WeatherType.Berangin,
        WeatherType.Hujan,
        WeatherType.Kabut
    };

    [Header("Database Ikan (Untuk Tabel Koran & Market)")]
    public List<FishData> allMarketFishes = new List<FishData>();

    [Header("Sistem Koran Harian")]
    public List<NewspaperIssueData> newspaperPool = new List<NewspaperIssueData>();
    public NewspaperIssueData currentNewspaper;
    [Tooltip("Berapa hari jeda minimal sebelum berita yang sama boleh muncul lagi (7 = 1 minggu)")]
    public int newspaperCooldownDays = 7;

    // Mencatat hari terakhir masing-masing koran muncul
    private readonly Dictionary<NewspaperIssueData, int> lastShownDayMap = new Dictionary<NewspaperIssueData, int>();

    public event Action OnDayChanged;
    public event Action OnDailyStateUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (currentNewspaper == null && newspaperPool != null && newspaperPool.Count > 0)
        {
            RollNewWeather();
            SelectNewspaperForDay(currentDay);
        }
    }

    private void Update()
    {
        if (!runClockAutomatically || dayDurationSeconds <= 0f) return;

        elapsedDayTime += Time.deltaTime;
        if (elapsedDayTime >= dayDurationSeconds)
        {
            elapsedDayTime -= dayDurationSeconds;
            AdvanceToNextDay(resetTimeToMorning: false);
        }
    }

    public void SleepToNextDay()
    {
        AdvanceToNextDay(resetTimeToMorning: true);
    }

    public void AdvanceToNextDay(bool resetTimeToMorning = true)
    {
        currentDay++;

        if (resetTimeToMorning)
        {
            elapsedDayTime = 0f;
        }

        RollNewWeather();
        SelectNewspaperForDay(currentDay);

        OnDayChanged?.Invoke();
        OnDailyStateUpdated?.Invoke();
    }

    private void RollNewWeather()
    {
        if (possibleWeathers == null || possibleWeathers.Count == 0)
        {
            currentWeather = WeatherType.Cerah;
            return;
        }

        int index = UnityEngine.Random.Range(0, possibleWeathers.Count);
        currentWeather = possibleWeathers[index];
    }

    private void SelectNewspaperForDay(int dayNumber)
    {
        if (newspaperPool == null || newspaperPool.Count == 0)
        {
            currentNewspaper = null;
            return;
        }

        List<NewspaperIssueData> validIssues = newspaperPool.FindAll(issue => issue != null);
        if (validIssues.Count == 0)
        {
            currentNewspaper = null;
            return;
        }

        // 1. Cari semua koran yang belum pernah muncul ATAU sudah melewati jeda cooldown (misal >= 7 hari)
        List<NewspaperIssueData> eligibleIssues = new List<NewspaperIssueData>();
        for (int i = 0; i < validIssues.Count; i++)
        {
            NewspaperIssueData candidate = validIssues[i];
            if (!lastShownDayMap.TryGetValue(candidate, out int lastDay))
            {
                eligibleIssues.Add(candidate);
            }
            else if ((dayNumber - lastDay) >= newspaperCooldownDays)
            {
                eligibleIssues.Add(candidate);
            }
        }

        // 2. Fallback pengaman: jika semua koran masih kena cooldown, pilih yang paling lama tidak muncul
        if (eligibleIssues.Count == 0)
        {
            int oldestDay = int.MaxValue;
            NewspaperIssueData oldestIssue = validIssues[0];

            for (int i = 0; i < validIssues.Count; i++)
            {
                NewspaperIssueData candidate = validIssues[i];
                int lastDay = lastShownDayMap.TryGetValue(candidate, out int d) ? d : -999;
                if (lastDay < oldestDay)
                {
                    oldestDay = lastDay;
                    oldestIssue = candidate;
                }
            }

            eligibleIssues.Add(oldestIssue);
        }

        // 3. Acak dari kandidat yang lolos filter
        NewspaperIssueData chosen = eligibleIssues[UnityEngine.Random.Range(0, eligibleIssues.Count)];
        currentNewspaper = chosen;
        lastShownDayMap[chosen] = dayNumber;

        // 4. Jika koran ini mengunci cuaca tertentu (misal berita hujan), sinkronkan cuaca hari ini
        if (chosen.overrideWeather)
        {
            currentWeather = chosen.linkedWeather;
        }
    }

    /// <summary>
    /// Sumber harga tunggal untuk UI Koran di Home maupun saat menjual ikan di Scene Market.
    /// </summary>
    public int GetCurrentFishPrice(FishData fish)
    {
        if (fish == null) return 0;

        float multiplier = 1f;
        if (currentNewspaper != null)
        {
            multiplier = currentNewspaper.GetMultiplierForFish(fish);
        }

        return Mathf.Max(1, Mathf.RoundToInt(fish.basePrice * multiplier));
    }

    /// <summary>
    /// Menentukan apakah harga ikan hari ini Naik, Turun, atau Stabil dibanding basePrice.
    /// </summary>
    public PriceTrend GetFishPriceTrend(FishData fish)
    {
        if (fish == null) return PriceTrend.Stabil;

        int todayPrice = GetCurrentFishPrice(fish);
        if (todayPrice > fish.basePrice) return PriceTrend.Naik;
        if (todayPrice < fish.basePrice) return PriceTrend.Turun;
        return PriceTrend.Stabil;
    }

    public float GetDayProgress01()
    {
        if (dayDurationSeconds <= 0f) return 0f;
        return Mathf.Clamp01(elapsedDayTime / dayDurationSeconds);
    }
}