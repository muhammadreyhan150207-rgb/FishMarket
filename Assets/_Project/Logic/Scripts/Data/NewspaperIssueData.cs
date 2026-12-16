using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewNewspaperIssue", menuName = "FishMarket/Newspaper Issue")]
public class NewspaperIssueData : ScriptableObject
{
    [Serializable]
    public struct SpecificFishPriceModifier
    {
        public FishData fish;
        [Tooltip("Pengali harga khusus ikan ini, misal 1.5 = naik 50%, 0.7 = turun 30%")]
        public float priceMultiplier;
    }

    [Header("1 & 2. Konten Berita Utama")]
    public string issueCode = "EDISI-01";
    public string headline = "Berita Utama Hari Ini";
    [TextArea(3, 6)]
    public string newsBody = "Isi berita lengkap mengenai kondisi pasar dan tangkapan ikan...";
    [Tooltip("Gambar ilustrasi berita (kotak kiri atas di desain koran)")]
    public Sprite newspaperArtwork;

    [Header("3 & 4. Cuaca & Prediksi Cuaca (Opsional)")]
    public bool overrideWeather = false;
    public DailyCycleAndMarketManager.WeatherType linkedWeather = DailyCycleAndMarketManager.WeatherType.Cerah;
    [Tooltip("Kosongkan jika ingin memakai teks prediksi cuaca otomatis dari tipe cuaca di DailyCycleAndMarketManager")]
    [TextArea(2, 4)]
    public string customForecastText;
    [Tooltip("Kosongkan jika ingin memakai ikon prediksi cuaca otomatis dari tipe cuaca")]
    public Sprite customForecastIcon;

    [Header("Pengali Harga Berdasarkan Rarity")]
    [Min(0f)] public float commonPriceMultiplier = 1.0f;
    [Min(0f)] public float rarePriceMultiplier = 1.2f;

    [Header("Pengali Harga Ikan Spesifik (Opsional)")]
    public List<SpecificFishPriceModifier> specificFishModifiers = new List<SpecificFishPriceModifier>();

    public float GetMultiplierForFish(FishData fish)
    {
        if (fish == null) return 1f;

        // Ikan Unique harganya selalu tetap sesuai basePrice
        if (fish.rarity == FishRarity.Unique)
            return 1f;

        float multiplier = fish.rarity switch
        {
            FishRarity.Common => commonPriceMultiplier,
            FishRarity.Rare => rarePriceMultiplier,
            _ => 1f
        };

        if (specificFishModifiers != null)
        {
            for (int i = 0; i < specificFishModifiers.Count; i++)
            {
                if (specificFishModifiers[i].fish == fish)
                {
                    multiplier *= specificFishModifiers[i].priceMultiplier;
                    break;
                }
            }
        }

        return Mathf.Max(0f, multiplier);
    }
}