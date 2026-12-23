using System;
using AuraWorld.Core;
using AuraWorld.Data;

namespace AuraWorld.Network
{
    /// <summary>
    /// AURA EGG Mobil Uygulama (C:\AURAEGG Flutter) Hesap & Yoldaş Aktarım Köprüsü.
    /// Kodda hiçbir API anahtarı veya sabit gizli belirteç tutulmaz.
    /// </summary>
    public class AuraEggBridgeService
    {
        public event Action<string, CompanionData> AccountLinked;
        public event Action<string> SyncFailed;

        public string LinkedAccountId { get; private set; } = string.Empty;
        public bool IsAuthenticated { get; private set; }

        public bool LinkMobileAccount(GameState state, string accountId, string authToken = "")
        {
            string cleanId = (accountId ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(cleanId))
            {
                SyncFailed?.Invoke("Geçersiz AURA EGG hesap kimliği.");
                return false;
            }

            if (cleanId.Length > 64)
            {
                SyncFailed?.Invoke("Hesap kimliği 64 karakteri geçemez.");
                return false;
            }

            LinkedAccountId = cleanId;
            IsAuthenticated = true;

            // Çevrimdışı / yerel geliştirme profili (ileride gerçek REST endpoint adaptörü bağlanacaktır).
            var companion = new CompanionData
            {
                companionId = "aura_egg_001",
                displayName = "Mavi Bulut-Civciv",
                species = "Bulut-Civciv",
                grade = CompanionGrade.A,
                element = CompanionElement.Wind,
                level = 12,
                bondPoints = 320,
                love = 18,
                intelligence = 16,
                agility = 20,
                charisma = 15,
                loyalty = 22,
                maxHp = 380,
                currentHp = 380,
                baseAttack = 62
            };

            state?.SetActiveCompanion(companion);
            AccountLinked?.Invoke(LinkedAccountId, companion);
            return true;
        }
    }
}
