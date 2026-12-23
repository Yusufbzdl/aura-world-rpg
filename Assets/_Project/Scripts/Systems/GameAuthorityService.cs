using System;
using AuraWorld.Core;
using AuraWorld.Data;

namespace AuraWorld.Systems
{
    /// <summary>
    /// Sunucu-Yetkili Mimari Arayüzü (PDF Sayfa 8: PostgreSQL + hile önlemi).
    /// Şu an ücretsiz/yerel doğrulayıcı olarak çalışır; ileride tek noktadan PostgreSQL/REST sunucusuna bağlanır.
    /// </summary>
    public interface IGameAuthorityService
    {
        bool IsRemoteConnected { get; }
        string BackendModeLabel { get; }
        bool ValidateAndFeedEgg(KabukEggState egg, EggFoodDefinition food, GameState state, out string message);
        bool ValidateAndApplyBooster(KabukEggState egg, EggBoosterDefinition booster, GameState state, out string message);
        HatchOutcome ValidateAndHatchEgg(KabukEggState egg, out string error);
        bool ValidateQuestChoice(int chapter, string choiceId, out string summary);
    }

    public sealed class LocalAuthorityService : IGameAuthorityService
    {
        public static readonly LocalAuthorityService Instance = new LocalAuthorityService();

        public bool IsRemoteConnected => false;
        public string BackendModeLabel => "Yerel Doğrulama (PostgreSQL Hazır)";

        public bool ValidateAndFeedEgg(KabukEggState egg, EggFoodDefinition food, GameState state, out string message)
        {
            if (egg == null || food == null || state == null)
            {
                message = "Eksik veri.";
                return false;
            }
            if (state.GetItemQuantity(food.id) <= 0)
            {
                message = $"Çantanda {food.name} yok! ({food.sourceDesc})";
                return false;
            }
            if (!EggIncubationSystem.TryFeed(egg, food, DateTime.UtcNow.ToString("yyyy-MM-dd"), out message))
                return false;

            state.ConsumeInventoryItem(food.id, 1);
            return true;
        }

        public bool ValidateAndApplyBooster(KabukEggState egg, EggBoosterDefinition booster, GameState state, out string message)
        {
            if (egg == null || booster == null || state == null)
            {
                message = "Eksik veri.";
                return false;
            }
            if (state.GetItemQuantity(booster.id) <= 0)
            {
                message = $"Çantanda {booster.name} yok! ({booster.sourceDesc})";
                return false;
            }
            if (!EggIncubationSystem.TryApplyBooster(egg, booster, out message))
                return false;

            state.ConsumeInventoryItem(booster.id, 1);
            return true;
        }

        public HatchOutcome ValidateAndHatchEgg(KabukEggState egg, out string error)
        {
            if (egg == null) { error = "Yumurta bulunamadı."; return null; }
            if (egg.isHatched) { error = "Yumurta zaten çatladı."; return null; }
            if (egg.incubationProgress < 100f)
            {
                error = $"Kuluçka henüz tamamlanmadı (%{egg.incubationProgress:F0}/100).";
                return null;
            }
            error = null;
            return EggIncubationSystem.Hatch(egg);
        }

        public bool ValidateQuestChoice(int chapter, string choiceId, out string summary)
        {
            summary = (chapter, choiceId) switch
            {
                (3, "absorb_kor") => "Kor'un ateş gücü yoldaşına aktarıldı; Seren saygıyla geri çekildi.",
                (3, "free_kor") => "Kor özgür bırakıldı! Kadim Ateş Yemini yeniden canlandı.",
                (4, "forgive_maro") => "Nine Maro'yu affettin; sana gizli kuluçka notlarını verdi.",
                (4, "reject_maro") => "Nine Maro'yu reddettin; Kaptan Dera'nın güveni arttı.",
                (6, "merhamet") => "Son 1 — MERHAMET: Vorun'a kızının anısını gösterdin; huzura kavuştu.",
                (6, "adalet") => "Son 2 — ADALET: İçi Boş Kral yok edildi; Kadim Yoldaşlar özgür!",
                (6, "yeni_yemin") => "Gizli Son 3 — YENİ YEMİN: Yoldaşınla Aervan mührünün koruyucusu oldun!",
                _ => "Seçim kaydedildi."
            };
            return true;
        }
    }
}
