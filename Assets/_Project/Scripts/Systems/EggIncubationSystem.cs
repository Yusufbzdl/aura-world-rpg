using System;
using System.Collections.Generic;
using System.Linq;
using AuraWorld.Data;
using UnityEngine;

namespace AuraWorld.Systems
{
    [Serializable]
    public struct EggOdds
    {
        public float siradan;
        public float nadir;
        public float epik;
        public float efsanevi;
    }

    [Serializable]
    public class HatchOutcome
    {
        public YoldasSpeciesDefinition species;
        public YoldasElement primaryElement;
        public YoldasElement secondaryElement;
        public YoldasRarity rarity;
        public bool isHybrid;
        public bool usedPityGuarantee;
        public float rarityPowerBonusPct; // Maks. %10 adil fark!
        public string displayTitle;
    }

    [Serializable]
    public class KabukEggState
    {
        public const int MaxDailyFeedings = 3;
        public const int MaxFeedEffort = 30;
        public const int MaxQuestEffort = 30;
        public const int MaxMiniGameEffort = 20;
        public const int MaxBoosterEffort = 20;
        public const int LegendaryPityThreshold = 10;

        public string eggName = "Ysera-Nun'un Nabız Yumurtası";
        public string dayStamp = "";
        public int feedingsToday = 0;
        public int feedEffort = 0;
        public int questEffort = 0;
        public int miniGameEffort = 0;
        public int boosterEffort = 0;
        public float incubationProgress = 12f; // 0..100
        public float warmth = 65f;             // 0..100
        public float cleanliness = 80f;        // 0..100
        public bool isHatched = false;
        public bool hybridUnlocked = false;
        public int hatchPityCounter = 0;       // 10 yumurtada Efsanevi garanti!

        public Dictionary<YoldasElement, int> elementPoints = new Dictionary<YoldasElement, int>
        {
            [YoldasElement.Ates] = 0,
            [YoldasElement.Su] = 0,
            [YoldasElement.Toprak] = 0,
            [YoldasElement.Hava] = 0,
            [YoldasElement.Alaca] = 0
        };

        public Dictionary<string, int> boosterUses = new Dictionary<string, int>();

        public int TotalEffort => Mathf.Clamp(
            Mathf.Min(MaxFeedEffort, feedEffort)
            + Mathf.Min(MaxQuestEffort, questEffort)
            + Mathf.Min(MaxMiniGameEffort, miniGameEffort)
            + Mathf.Min(MaxBoosterEffort, boosterEffort), 0, 100);

        public void EnsureDailyReset(string todayStamp = null)
        {
            string stamp = string.IsNullOrEmpty(todayStamp) ? DateTime.UtcNow.ToString("yyyy-MM-dd") : todayStamp;
            if (dayStamp != stamp)
            {
                dayStamp = stamp;
                feedingsToday = 0;
            }
        }

        public YoldasElement GetDominantElement()
        {
            YoldasElement best = YoldasElement.Hava;
            int bestVal = -1;
            foreach (var kv in elementPoints)
            {
                if (kv.Value > bestVal)
                {
                    bestVal = kv.Value;
                    best = kv.Key;
                }
            }
            return bestVal <= 0 ? YoldasElement.Hava : best;
        }

        public (YoldasElement first, YoldasElement second, int diff) GetTopTwoElements()
        {
            var ordered = elementPoints.OrderByDescending(kv => kv.Value).ToList();
            if (ordered.Count < 2) return (YoldasElement.Hava, YoldasElement.Su, 999);
            return (ordered[0].Key, ordered[1].Key, ordered[0].Value - ordered[1].Value);
        }

        public bool CanRollHybrid()
        {
            if (!hybridUnlocked) return false;
            var top = GetTopTwoElements();
            return top.diff <= 5 && elementPoints[top.first] > 0 && elementPoints[top.second] > 0;
        }
    }

    /// <summary>
    /// KABUK YEMİNİ PDF Sayfa 4–5 Yumurta & Kuluçka Motoru.
    /// Adil tasarım: yumurta satılamaz, atılamaz, ölünce kaybolmaz, şansı gerçek parayla satılmaz.
    /// </summary>
    public static class EggIncubationSystem
    {
        public static EggOdds CalculateOdds(int effort)
        {
            if (effort >= 90) return new EggOdds { siradan = 20f, nadir = 42f, epik = 28f, efsanevi = 10f };
            if (effort >= 70) return new EggOdds { siradan = 35f, nadir = 40f, epik = 20f, efsanevi = 5f };
            if (effort >= 40) return new EggOdds { siradan = 55f, nadir = 32f, epik = 11f, efsanevi = 2f };
            return new EggOdds { siradan = 75f, nadir = 20f, epik = 4.5f, efsanevi = 0.5f };
        }

        public static float GetFairPowerBonusPct(YoldasRarity rarity) => rarity switch
        {
            YoldasRarity.Siradan => 0.00f,
            YoldasRarity.Nadir => 0.03f,
            YoldasRarity.Epik => 0.06f,
            YoldasRarity.Efsanevi => 0.10f, // PDF: Nadirlik güç farkı en fazla %10!
            _ => 0.00f
        };

        public static bool TryFeed(KabukEggState egg, EggFoodDefinition food, string todayStamp, out string msg)
        {
            if (egg == null || food == null) { msg = "Geçersiz besin."; return false; }
            if (egg.isHatched) { msg = "Yumurta zaten çatladı!"; return false; }

            egg.EnsureDailyReset(todayStamp);
            if (egg.feedingsToday >= KabukEggState.MaxDailyFeedings)
            {
                msg = $"Günlük besleme sınırı doldu ({KabukEggState.MaxDailyFeedings}/{KabukEggState.MaxDailyFeedings}). Yarın tekrar dene!";
                return false;
            }

            egg.feedingsToday++;
            egg.elementPoints[food.element] = egg.elementPoints.TryGetValue(food.element, out int cur) ? cur + food.elementGain : food.elementGain;
            egg.feedEffort = Mathf.Min(KabukEggState.MaxFeedEffort, egg.feedEffort + 6);
            egg.incubationProgress = Mathf.Clamp(egg.incubationProgress + 12f, 0f, 100f);
            msg = $"{food.name} verildi! (+{food.elementGain} {KabukYeminiCatalog.GetElementName(food.element)}, +6 Emek · {egg.feedingsToday}/3)";
            return true;
        }

        public static bool TryApplyBooster(KabukEggState egg, EggBoosterDefinition booster, out string msg)
        {
            if (egg == null || booster == null) { msg = "Geçersiz takviye."; return false; }
            if (egg.isHatched) { msg = "Yumurta zaten çatladı!"; return false; }

            int used = egg.boosterUses.TryGetValue(booster.id, out int u) ? u : 0;
            if (used >= booster.maxUses)
            {
                msg = $"{booster.name} kullanım sınırına ulaştı ({used}/{booster.maxUses}).";
                return false;
            }

            egg.boosterUses[booster.id] = used + 1;
            if (booster.timeReducePct > 0f)
                egg.incubationProgress = Mathf.Clamp(egg.incubationProgress + booster.timeReducePct * 100f, 0f, 100f);
            if (booster.effortGain > 0)
                egg.boosterEffort = Mathf.Min(KabukEggState.MaxBoosterEffort, egg.boosterEffort + booster.effortGain);
            if (booster.unlocksHybrid)
                egg.hybridUnlocked = true;

            msg = $"{booster.name} uygulandı: {booster.effectDesc}";
            return true;
        }

        public static string PlayMiniGame(KabukEggState egg, string kind)
        {
            if (egg == null || egg.isHatched) return "Yumurta kuluçkada değil.";
            int gain = 4;
            switch (kind)
            {
                case "isitma":
                    egg.warmth = Mathf.Clamp(egg.warmth + 22f, 0f, 100f);
                    break;
                case "temizlik":
                    egg.cleanliness = Mathf.Clamp(egg.cleanliness + 25f, 0f, 100f);
                    break;
                default: // "ritim"
                    egg.warmth = Mathf.Clamp(egg.warmth + 10f, 0f, 100f);
                    egg.cleanliness = Mathf.Clamp(egg.cleanliness + 10f, 0f, 100f);
                    break;
            }
            egg.miniGameEffort = Mathf.Min(KabukEggState.MaxMiniGameEffort, egg.miniGameEffort + gain);
            egg.incubationProgress = Mathf.Clamp(egg.incubationProgress + 6f, 0f, 100f);
            return $"{kind.ToUpperInvariant()} tamamlandı! (Emek: {egg.TotalEffort}/100 · Kuluçka: %{egg.incubationProgress:F0})";
        }

        public static void AddQuestEffort(KabukEggState egg, int amount = 10)
        {
            if (egg == null || egg.isHatched) return;
            egg.questEffort = Mathf.Min(KabukEggState.MaxQuestEffort, egg.questEffort + amount);
            egg.incubationProgress = Mathf.Clamp(egg.incubationProgress + 16f, 0f, 100f);
        }

        public static HatchOutcome Hatch(KabukEggState egg, Func<double> nextDouble = null)
        {
            var rng = nextDouble ?? (() => UnityEngine.Random.value);
            var odds = CalculateOdds(egg.TotalEffort);
            double roll = rng() * 100.0;

            bool pity = egg.hatchPityCounter + 1 >= KabukEggState.LegendaryPityThreshold;
            YoldasRarity rar;
            if (pity) rar = YoldasRarity.Efsanevi;
            else if (roll < odds.efsanevi) rar = YoldasRarity.Efsanevi;
            else if (roll < odds.efsanevi + odds.epik) rar = YoldasRarity.Epik;
            else if (roll < odds.efsanevi + odds.epik + odds.nadir) rar = YoldasRarity.Nadir;
            else rar = YoldasRarity.Siradan;

            var top = egg.GetTopTwoElements();
            bool hybrid = egg.CanRollHybrid() && rng() < 0.45;
            var species = KabukYeminiCatalog.FindSpecies(top.first, rar);

            egg.isHatched = true;
            egg.incubationProgress = 100f;
            if (rar == YoldasRarity.Efsanevi) egg.hatchPityCounter = 0;
            else egg.hatchPityCounter++;

            string title = hybrid
                ? $"Melez {species.name} ({KabukYeminiCatalog.GetElementName(top.first)} + {KabukYeminiCatalog.GetElementName(top.second)})"
                : species.name;

            return new HatchOutcome
            {
                species = species,
                primaryElement = top.first,
                secondaryElement = hybrid ? top.second : top.first,
                rarity = rar,
                isHybrid = hybrid,
                usedPityGuarantee = pity,
                rarityPowerBonusPct = GetFairPowerBonusPct(rar),
                displayTitle = title
            };
        }
    }
}
