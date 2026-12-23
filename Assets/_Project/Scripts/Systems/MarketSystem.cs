using System.Collections.Generic;
using System.Linq;
using AuraWorld.Core;
using AuraWorld.Data;

namespace AuraWorld.Systems
{
    /// <summary>
    /// KABUK YEMİNİ — Tilo'nun Kuluçka Dükkânı, Açık Artırma ve Takas Merkezi.
    /// ADİL TASARIM: Altınla besin, iksir ve ekipman satılır; yumurta şansı/güç gerçek parayla satılmaz!
    /// </summary>
    public static class MarketSystem
    {
        public static readonly IReadOnlyList<MarketListing> DefaultListings = new List<MarketListing>
        {
            // Yumurta Besinleri (Tilo'nun tezgâhı)
            new MarketListing("kor_biberi", "Kor Biberi", "B", "Food", "Besin", "Altın", 65, 0, 2, "+8 Ateş (Kor) elementi. Günde maks. 3 besleme sayılır."),
            new MarketListing("ay_yosunu", "Ay Yosunu", "B", "Food", "Besin", "Altın", 60, 0, 2, "+8 Su (Med) elementi. Balıkçılıktan da bulunur."),
            new MarketListing("kok_mantari", "Kök Mantarı", "B", "Food", "Besin", "Altın", 60, 0, 2, "+8 Toprak (Kök) elementi. Ormandan toplanır."),
            new MarketListing("bulut_meyvesi", "Bulut Meyvesi", "B", "Food", "Besin", "Altın", 70, 0, 2, "+8 Hava (Yel) elementi. Yüksek tepelerden bulunur."),
            new MarketListing("alaca_bal", "Alaca Bal", "A", "Food", "Besin", "Altın", 95, 0, 1, "+8 Alaca (Işık/Gölge) elementi. Gece etkinliklerinden."),

            // Ekipman & Silah
            new MarketListing("iron_bastard_sword", "Kıyıköy Çelik Kılıcı", "A", "Weapon", "Silah", "Altın", 340, 175, 1, "Muhafız ve gezginler için dengeli kılıç (+175 CP)."),
            new MarketListing("cosmic_warrior_sword", "Ysera Yemin Kılıcı", "S", "Weapon", "Silah", "Altın", 920, 290, 1, "Kadim rünlü kılıç — dengeli güç (+290 CP)."),
            new MarketListing("silver_vanguard_armor", "Sınır Muhafız Zırhı", "A", "Armor", "Zırh", "Altın", 420, 190, 1, "Çürümeye dirençli omuzlu zırh (+190 CP)."),
            new MarketListing("thunder_guardian_armor", "Deniz Kabuğu Plaka", "S", "Armor", "Zırh", "Altın", 780, 260, 1, "Hafif ve sağlam ileri seviye zırh (+260 CP)."),

            // İksirler & Bakım
            new MarketListing("ancient_energy_potion", "Şifa & Mana İksiri", "A", "Potions", "Tüketim", "Altın", 95, 0, 5, "Kullanıldığında +450 HP ve +55 SP/Mana yeniler."),
            new MarketListing("growth_potion", "Deneyim Özü", "A", "Potions", "Tüketim", "Altın", 180, 0, 2, "Kullanıldığında +120 XP kazandırır."),
            new MarketListing("companion_treat", "Yoldaş Ödül Maması", "B", "Potions", "Tüketim", "Altın", 80, 0, 3, "Yoldaşın bağ puanını +25 artırır."),

            // Malzeme & Aksesuar
            new MarketListing("star_steel", "Yıldız Çeliği", "A", "Crafting Crystals", "Malzeme", "Altın", 140, 0, 4, "Demircilik tariflerinde kullanılır."),
            new MarketListing("sky_ward_talisman", "Kıyı Rüzgârı Tılsımı", "S", "Accessories", "Tılsım", "Altın", 480, 210, 1, "Savaş dengesi ve bağ uyumu (+210 CP).")
        };

        public static List<MarketListing> QueryListings(string categoryFilter = "All", string searchQuery = "")
        {
            string normalized = NormalizeCategory(categoryFilter);
            string q = (searchQuery ?? string.Empty).Trim().ToLowerInvariant();
            return DefaultListings
                .Where(item => normalized == "All" || item.category == normalized)
                .Where(item => string.IsNullOrEmpty(q)
                    || item.name.ToLowerInvariant().Contains(q)
                    || (item.description != null && item.description.ToLowerInvariant().Contains(q)))
                .ToList();
        }

        public static string NormalizeCategory(string cat) => (cat ?? "All") switch
        {
            "Tümü" or "All" or "" => "All",
            "Besin" or "Food" => "Food",
            "Silah" or "Weapon" => "Weapon",
            "Zırh" or "Armor" => "Armor",
            "İksir" or "Potions" => "Potions",
            "Malzeme" or "Kristal" or "Crafting Crystals" => "Crafting Crystals",
            "Aksesuar" or "Accessories" => "Accessories",
            _ => cat
        };

        public static int GetSellUnitPrice(InventoryItem item)
        {
            if (item == null) return 0;
            if (item.slot == "Besin") return 20;
            if (item.slot == "Takviye") return 45;
            if (item.slot == "Malzeme") return 25;
            if (item.slot == "Tüketim") return 22;
            return System.Math.Max(40, item.cpBonus * 2);
        }

        public static bool TryPurchase(GameState state, MarketListing listing, out string message)
        {
            if (state == null || listing == null)
            {
                message = "Geçersiz ilan.";
                return false;
            }

            bool paid = listing.currency == "Altın"
                ? state.SpendGold(listing.price)
                : state.SpendDiamonds(listing.price);

            if (!paid)
            {
                message = $"Yetersiz {listing.currency}! ({listing.price} gerekli)";
                return false;
            }

            state.AddInventoryItem(listing.id, listing.name, listing.slot, listing.cpBonus, listing.quantity, listing.grade);
            message = $"{listing.name} (x{listing.quantity}) satın alındı ve çantaya eklendi!";
            return true;
        }

        public static List<LeaderboardEntry> GetLeaderboard(GameState state, LeaderboardCategory category)
        {
            string playerName = state != null ? state.PlayerName : "YeminTasiyan";
            int playerCp = state != null ? state.GetTotalCombatPower() : 0;
            int playerLevel = state != null ? state.PlayerLevel : 1;
            int companionBond = state?.ActiveCompanion != null ? state.ActiveCompanion.bondPoints : 0;
            int questsDone = state != null ? state.MandatoryQuests.Count(q => q.isCompleted) : 0;

            List<LeaderboardEntry> entries = category switch
            {
                LeaderboardCategory.CombatPower => new List<LeaderboardEntry>
                {
                    new LeaderboardEntry(1, playerName, "KIYIKÖY", "A", playerCp),
                    new LeaderboardEntry(2, "Seren", "AKKOR", "S", 2850),
                    new LeaderboardEntry(3, "KaptanDera", "SINIR", "S", 2640),
                    new LeaderboardEntry(4, "DenizA", "MEDRA", "A", 2180),
                    new LeaderboardEntry(5, "EgeF", "FİLİZ", "B+", 1840)
                },
                LeaderboardCategory.LevelDungeon => new List<LeaderboardEntry>
                {
                    new LeaderboardEntry(1, playerName, "KIYIKÖY", "A", playerLevel * 10 + questsDone),
                    new LeaderboardEntry(2, "Seren", "AKKOR", "S", 48),
                    new LeaderboardEntry(3, "KaptanDera", "SINIR", "S", 44),
                    new LeaderboardEntry(4, "ElifS", "FİLİZ", "A", 32),
                    new LeaderboardEntry(5, "KaanV", "KORLU", "B+", 24)
                },
                LeaderboardCategory.WeeklySpeedrun => new List<LeaderboardEntry>
                {
                    new LeaderboardEntry(1, playerName, "KIYIKÖY", "A", questsDone * 100),
                    new LeaderboardEntry(2, "EgeF", "FİLİZ", "S", 420),
                    new LeaderboardEntry(3, "Seren", "AKKOR", "S", 390),
                    new LeaderboardEntry(4, "DenizA", "MEDRA", "A", 260),
                    new LeaderboardEntry(5, "MerveY", "MEDLİ", "B", 150)
                },
                LeaderboardCategory.CompanionBond => new List<LeaderboardEntry>
                {
                    new LeaderboardEntry(1, playerName, "KIYIKÖY", "A", companionBond),
                    new LeaderboardEntry(2, "NineMaro", "ESKİ", "S", 320),
                    new LeaderboardEntry(3, "Seren", "AKKOR", "A", 210),
                    new LeaderboardEntry(4, "ElifS", "FİLİZ", "A", 145),
                    new LeaderboardEntry(5, "Tilo", "PAZAR", "B+", 80)
                },
                _ => new List<LeaderboardEntry>()
            };

            return entries
                .OrderByDescending(e => e.score)
                .Select((e, idx) => new LeaderboardEntry(idx + 1, e.username, e.guild, e.grade, e.score))
                .ToList();
        }
    }
}
