using UnityEngine;

namespace AuraWorld.Core
{
    /// <summary>
    /// AURA WORLD Sanat Rehberi (docs/ART_BIBLE.md) tek kaynak renk paleti.
    /// Tüm materyaller, ışıklar, sis, VFX ve UI elemanları renkleri yalnızca buradan alır.
    /// </summary>
    public static class AuraPalette
    {
        // UI yüzeyler
        public static readonly Color ObsidianNight = Hex("#0B1220");
        public static readonly Color DeepSapphire = Hex("#131F35");
        public static readonly Color SlateBorder = Hex("#2B4166");
        public static readonly Color TextPrimary = Hex("#EBF2FF");
        public static readonly Color TextMuted = Hex("#93A7C7");

        // Vurgu ve element renkleri
        public static readonly Color AuraCyan = Hex("#38D8FF");
        public static readonly Color SunGold = Hex("#F6B73C");
        public static readonly Color EmberOrange = Hex("#FF6A2B");
        public static readonly Color Emerald = Hex("#35D67B");
        public static readonly Color VoidPurple = Hex("#9D5CFF");
        public static readonly Color CrimsonDanger = Hex("#E63946");

        // Atmosfer ve ışıklandırma
        public static readonly Color SunWarmIvory = Hex("#FFF2DC");
        public static readonly Color ShadowCoolSlate = Hex("#5B7396");
        public static readonly Color SkyDayTop = Hex("#3A83E8");
        public static readonly Color SkyDayHorizon = Hex("#C6DFF8");
        public static readonly Color SkyNightTop = Hex("#0D142E");
        public static readonly Color SkySunsetHorizon = Hex("#D6947A");
        public static readonly Color AmbientGroundWarm = Hex("#3A352E");
        public static readonly Color DungeonAmbient = Hex("#3D4E73");

        // Bölge renkleri (Albion risk katmanları)
        public static readonly Color ZoneSafeBlue = AuraCyan;
        public static readonly Color ZoneBorderYellow = SunGold;
        public static readonly Color ZoneDangerRed = EmberOrange;

        // Nadirlik renkleri
        public static Color GetRarityColor(AuraWorld.Data.ClassRarity rarity) => rarity switch
        {
            AuraWorld.Data.ClassRarity.Common => TextPrimary,
            AuraWorld.Data.ClassRarity.Rare => AuraCyan,
            AuraWorld.Data.ClassRarity.Epic => VoidPurple,
            AuraWorld.Data.ClassRarity.Mythic => SunGold,
            _ => TextPrimary
        };

        // Yumurta element renkleri
        public static Color GetElementColor(AuraWorld.Data.AuraElement element) => element switch
        {
            AuraWorld.Data.AuraElement.WindCyan => AuraCyan,
            AuraWorld.Data.AuraElement.HolyGold => SunGold,
            AuraWorld.Data.AuraElement.SporeEmerald => Emerald,
            AuraWorld.Data.AuraElement.MutationCrimson => CrimsonDanger,
            _ => AuraCyan
        };

        public static string ToHexRGB(Color color)
        {
            return ColorUtility.ToHtmlStringRGB(color);
        }

        private static Color Hex(string html)
        {
            return ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.magenta;
        }
    }
}
