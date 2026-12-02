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

    [Header("Konten Koran")]
    public string issueCode = "EDISI-01";
    public string headline = "Berita Utama Hari Ini";
    [TextArea(3, 6)]
    public string newsBody = "Isi berita lengkap mengenai kondisi pasar dan tangkapan ikan...";
    [Tooltip("Gambar ilustrasi berita (kotak kiri atas di desain koran)")]
    public Sprite newspaperArtwork;

    [Header("Cuaca Terkait Berita (Opsional)")]
    public bool overrideWeather = false;
    public DailyCycleAndMarketManager.WeatherType linkedWeather = DailyCycleAndMarketManager.WeatherType.Cerah;

    [Header("Pengali Harga Berdasarkan Rarity")]
    [Min(0f)] public float commonPriceMultiplier = 1.0f;
    [Min(0f)] public float rarePriceMultiplier = 1.2f;
    [Min(0f)] public float uniquePriceMultiplier = 1.5f;

    [Header("Pengali Harga Ikan Spesifik (Opsional)")]
    public List<SpecificFishPriceModifier> specificFishModifiers = new List<SpecificFishPriceModifier>();

    public float GetMultiplierForFish(FishData fish)
    {
        if (fish == null) return 1f;

        float multiplier = fish.rarity switch
        {
            FishRarity.Common => commonPriceMultiplier,
            FishRarity.Rare => rarePriceMultiplier,
            FishRarity.Unique => uniquePriceMultiplier,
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