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

    [Serializable]
    public struct WeatherForecastVisual
    {
        public WeatherType weather;
        public Sprite forecastIcon;
        [TextArea(2, 4)]
        public string accurateForecastText;
        [TextArea(2, 4)]
        public string misleadingForecastText;
    }

    public struct NewspaperTableRow
    {
        public FishData fish;
        public string fishName;
        public int currentPrice;
        public PriceTrend trend;
    }

    [Header("Waktu & Hari")]
    public int currentDay = 1;
    [Tooltip("Durasi 1 hari dalam detik (300 detik = 5 menit)")]
    public float dayDurationSeconds = 300f;
    public float elapsedDayTime = 0f;
    public bool runClockAutomatically = false;
    [Tooltip("Reset ke Day 1 setiap kali mulai Play")]
    public bool resetToDayOneOnPlay = true;

    [Header("Cuaca Hari Ini & Besok")]
    public WeatherType currentWeather = WeatherType.Cerah;
    public WeatherType tomorrowWeather = WeatherType.Cerah;
    public List<WeatherType> possibleWeathers = new List<WeatherType>
    {
        WeatherType.Cerah,
        WeatherType.Berangin,
        WeatherType.Hujan,
        WeatherType.Kabut
    };
    [Range(0f, 1f)]
    [Tooltip("0.7 = 70% prediksi sesuai cuaca besok, 30% mengecoh")]
    public float forecastAccuracyChance = 0.7f;
    public List<WeatherForecastVisual> weatherForecasts = new List<WeatherForecastVisual>();

    private bool isTodayForecastAccurate = true;
    private WeatherType displayedForecastWeather = WeatherType.Cerah;

    [Header("Database Ikan (5 Common, 4 Rare, 1 Unique)")]
    public List<FishData> allMarketFishes = new List<FishData>();

    [Header("Sistem Koran Harian & Chart Tren")]
    public List<NewspaperIssueData> newspaperPool = new List<NewspaperIssueData>();
    public NewspaperIssueData currentNewspaper;
    [Tooltip("Panjang 1 minggu dalam hari (standar 7 hari)")]
    public int weekLengthDays = 7;
    [Tooltip("Batas maksimal muncul berita baru dalam 1 minggu")]
    public int maxNewIssuesPerWeek = 3;
    [Tooltip("Jeda minimal sebelum berita yang sama boleh muncul lagi")]
    public int newspaperCooldownDays = 7;
    public Sprite chartUpSprite;
    public Sprite chartDownSprite;

    private readonly Dictionary<NewspaperIssueData, int> lastShownDayMap = new Dictionary<NewspaperIssueData, int>();
    private readonly Dictionary<int, List<NewspaperIssueData>> weeklyIssuedNewsMap = new Dictionary<int, List<NewspaperIssueData>>();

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

        if (resetToDayOneOnPlay)
        {
            currentDay = 1;
            elapsedDayTime = 0f;
            lastShownDayMap.Clear();
            weeklyIssuedNewsMap.Clear();
            currentNewspaper = null;
        }

        if ((currentNewspaper == null || resetToDayOneOnPlay) && newspaperPool != null && newspaperPool.Count > 0)
        {
            InitializeFirstDay();
            OnDailyStateUpdated?.Invoke();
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

    private void InitializeFirstDay()
    {
        currentWeather = RollRandomWeather();
        tomorrowWeather = RollRandomWeather();
        SelectNewspaperForDay(currentDay);
        PrepareForecastForTomorrow();
    }

    [ContextMenu("Sleep To Next Day")]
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

        currentWeather = tomorrowWeather;
        tomorrowWeather = RollRandomWeather();

        SelectNewspaperForDay(currentDay);
        PrepareForecastForTomorrow();

        OnDayChanged?.Invoke();
        OnDailyStateUpdated?.Invoke();
    }

    private WeatherType RollRandomWeather()
    {
        if (possibleWeathers == null || possibleWeathers.Count == 0)
            return WeatherType.Cerah;

        int index = UnityEngine.Random.Range(0, possibleWeathers.Count);
        return possibleWeathers[index];
    }

    private void PrepareForecastForTomorrow()
    {
        isTodayForecastAccurate = UnityEngine.Random.value <= forecastAccuracyChance;

        if (isTodayForecastAccurate)
        {
            displayedForecastWeather = tomorrowWeather;
            return;
        }

        List<WeatherType> decoyPool = new List<WeatherType>();
        if (possibleWeathers != null && possibleWeathers.Count > 0)
        {
            for (int i = 0; i < possibleWeathers.Count; i++)
            {
                if (possibleWeathers[i] != tomorrowWeather)
                    decoyPool.Add(possibleWeathers[i]);
            }
        }

        if (decoyPool.Count > 0)
        {
            displayedForecastWeather = decoyPool[UnityEngine.Random.Range(0, decoyPool.Count)];
        }
        else
        {
            displayedForecastWeather = tomorrowWeather;
        }
    }

    private int GetWeekIndex(int dayNumber)
    {
        int safeWeekLength = Mathf.Max(1, weekLengthDays);
        return (Mathf.Max(1, dayNumber) - 1) / safeWeekLength;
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

        int currentWeek = GetWeekIndex(dayNumber);
        if (!weeklyIssuedNewsMap.TryGetValue(currentWeek, out List<NewspaperIssueData> weekIssues))
        {
            weekIssues = new List<NewspaperIssueData>();
            weeklyIssuedNewsMap[currentWeek] = weekIssues;
        }

        int maxAllowed = Mathf.Max(1, maxNewIssuesPerWeek);
        bool canIntroduceNewIssue = weekIssues.Count < maxAllowed;

        NewspaperIssueData chosen = null;

        if (canIntroduceNewIssue)
        {
            List<NewspaperIssueData> freshEligible = new List<NewspaperIssueData>();
            for (int i = 0; i < validIssues.Count; i++)
            {
                NewspaperIssueData candidate = validIssues[i];
                if (weekIssues.Contains(candidate)) continue;

                if (!lastShownDayMap.TryGetValue(candidate, out int lastDay) || (dayNumber - lastDay) >= newspaperCooldownDays)
                {
                    freshEligible.Add(candidate);
                }
            }

            if (freshEligible.Count == 0)
            {
                for (int i = 0; i < validIssues.Count; i++)
                {
                    NewspaperIssueData candidate = validIssues[i];
                    if (!weekIssues.Contains(candidate))
                    {
                        freshEligible.Add(candidate);
                    }
                }
            }

            if (freshEligible.Count > 0)
            {
                chosen = freshEligible[UnityEngine.Random.Range(0, freshEligible.Count)];
                weekIssues.Add(chosen);
            }
        }

        if (chosen == null)
        {
            if (weekIssues.Count > 0)
            {
                chosen = weekIssues[UnityEngine.Random.Range(0, weekIssues.Count)];
            }
            else if (currentNewspaper != null)
            {
                chosen = currentNewspaper;
            }
            else
            {
                chosen = validIssues[0];
            }
        }

        currentNewspaper = chosen;
        lastShownDayMap[chosen] = dayNumber;

        if (chosen.overrideWeather)
        {
            currentWeather = chosen.linkedWeather;
        }
    }

    public (Sprite icon, string text) GetForecastDisplay()
    {
        Sprite icon = null;
        string text = $"Prakiraan esok: cuaca diperkirakan {displayedForecastWeather}.";

        if (weatherForecasts != null)
        {
            for (int i = 0; i < weatherForecasts.Count; i++)
            {
                if (weatherForecasts[i].weather == displayedForecastWeather)
                {
                    icon = weatherForecasts[i].forecastIcon;

                    string chosenText = isTodayForecastAccurate
                        ? weatherForecasts[i].accurateForecastText
                        : weatherForecasts[i].misleadingForecastText;

                    if (!string.IsNullOrWhiteSpace(chosenText))
                        text = chosenText;
                    break;
                }
            }
        }

        if (currentNewspaper != null)
        {
            if (currentNewspaper.customForecastIcon != null)
                icon = currentNewspaper.customForecastIcon;
            if (!string.IsNullOrWhiteSpace(currentNewspaper.customForecastText))
                text = currentNewspaper.customForecastText;
        }

        return (icon, text);
    }

    public int GetCurrentFishPrice(FishData fish)
    {
        if (fish == null) return 0;

        if (fish.rarity == FishRarity.Unique)
            return Mathf.Max(1, fish.basePrice);

        float multiplier = 1f;
        if (currentNewspaper != null)
        {
            multiplier = currentNewspaper.GetMultiplierForFish(fish);
        }

        return Mathf.Max(1, Mathf.RoundToInt(fish.basePrice * multiplier));
    }

    public PriceTrend GetFishPriceTrend(FishData fish)
    {
        if (fish == null || fish.rarity == FishRarity.Unique)
            return PriceTrend.Stabil;

        int todayPrice = GetCurrentFishPrice(fish);
        if (todayPrice > fish.basePrice) return PriceTrend.Naik;
        if (todayPrice < fish.basePrice) return PriceTrend.Turun;
        return PriceTrend.Stabil;
    }

    public List<NewspaperTableRow> GetNewspaperTableRows()
    {
        List<NewspaperTableRow> rows = new List<NewspaperTableRow>();
        if (allMarketFishes == null || allMarketFishes.Count == 0) return rows;

        List<FishData> commons = new List<FishData>();
        List<FishData> rares = new List<FishData>();

        for (int i = 0; i < allMarketFishes.Count; i++)
        {
            FishData f = allMarketFishes[i];
            if (f == null) continue;

            if (f.rarity == FishRarity.Common) commons.Add(f);
            else if (f.rarity == FishRarity.Rare) rares.Add(f);
        }

        int dayOffset = Mathf.Max(0, currentDay - 1);

        AddRotatedRarityRows(commons, dayOffset, 3, rows);
        AddRotatedRarityRows(rares, dayOffset, 3, rows);

        return rows;
    }

    private void AddRotatedRarityRows(List<FishData> sourceList, int offset, int maxCount, List<NewspaperTableRow> targetRows)
    {
        if (sourceList.Count == 0 || maxCount <= 0) return;

        int countToTake = Mathf.Min(maxCount, sourceList.Count);
        for (int i = 0; i < countToTake; i++)
        {
            FishData fish = sourceList[(offset + i) % sourceList.Count];
            targetRows.Add(new NewspaperTableRow
            {
                fish = fish,
                fishName = fish.fishName,
                currentPrice = GetCurrentFishPrice(fish),
                trend = GetFishPriceTrend(fish)
            });
        }
    }

    public float GetDayProgress01()
    {
        if (dayDurationSeconds <= 0f) return 0f;
        return Mathf.Clamp01(elapsedDayTime / dayDurationSeconds);
    }
}