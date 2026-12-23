using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Systems;
using NUnit.Framework;

namespace AuraWorld.Tests
{
    public class KabukYeminiTests
    {
        [Test]
        public void Catalog_HasPdfExactCounts()
        {
            Assert.AreEqual(4, KabukYeminiCatalog.Races.Count);
            Assert.AreEqual(5, KabukYeminiCatalog.Classes.Count);
            foreach (var c in KabukYeminiCatalog.Classes)
                Assert.AreEqual(8, c.skills.Count, $"Sınıf {c.displayName} 8 yeteneğe sahip olmalı.");
            Assert.AreEqual(5, KabukYeminiCatalog.EggFoods.Count);
            Assert.AreEqual(4, KabukYeminiCatalog.EggBoosters.Count);
            Assert.AreEqual(20, KabukYeminiCatalog.YoldasSpecies.Count);
            Assert.AreEqual(6, KabukYeminiCatalog.Regions.Count);
        }

        [Test]
        public void EggFeeding_EnforcesDailyLimitOfThree_AndAddsElement()
        {
            var egg = new KabukEggState();
            var pepper = KabukYeminiCatalog.EggFoods[0]; // Kor Biberi (+8 Ateş)

            Assert.IsTrue(EggIncubationSystem.TryFeed(egg, pepper, "2026-12-23", out _));
            Assert.IsTrue(EggIncubationSystem.TryFeed(egg, pepper, "2026-12-23", out _));
            Assert.IsTrue(EggIncubationSystem.TryFeed(egg, pepper, "2026-12-23", out _));
            Assert.IsFalse(EggIncubationSystem.TryFeed(egg, pepper, "2026-12-23", out _));

            Assert.AreEqual(24, egg.elementPoints[YoldasElement.Ates]);
            Assert.AreEqual(YoldasElement.Ates, egg.GetDominantElement());
            Assert.AreEqual(18, egg.feedEffort);
        }

        [Test]
        public void EggOdds_MatchPdfTable_AndPowerCapIsTenPercent()
        {
            var low = EggIncubationSystem.CalculateOdds(20);
            Assert.AreEqual(75f, low.siradan);
            Assert.AreEqual(0.5f, low.efsanevi);

            var mid = EggIncubationSystem.CalculateOdds(78);
            Assert.AreEqual(35f, mid.siradan);
            Assert.AreEqual(40f, mid.nadir);
            Assert.AreEqual(20f, mid.epik);
            Assert.AreEqual(5f, mid.efsanevi);

            var max = EggIncubationSystem.CalculateOdds(95);
            Assert.AreEqual(10f, max.efsanevi);
            Assert.AreEqual(0.10f, EggIncubationSystem.GetFairPowerBonusPct(YoldasRarity.Efsanevi));
        }

        [Test]
        public void EggHatch_RespectsHybridRule_AndTenEggLegendaryPity()
        {
            var egg = new KabukEggState { hatchPityCounter = 9, hybridUnlocked = true };
            egg.elementPoints[YoldasElement.Ates] = 16;
            egg.elementPoints[YoldasElement.Su] = 16; // diff == 0 <= 5
            Assert.IsTrue(egg.CanRollHybrid());

            var outcome = EggIncubationSystem.Hatch(egg, () => 0.10);
            Assert.AreEqual(YoldasRarity.Efsanevi, outcome.rarity);
            Assert.IsTrue(outcome.usedPityGuarantee);
            Assert.IsTrue(outcome.isHybrid);
            Assert.AreEqual(0, egg.hatchPityCounter);
        }

        [Test]
        public void EquippedGearCp_AndSell_AndPotion_WorkCorrectly()
        {
            var gs = new GameState();
            int baseCp = gs.GetTotalCombatPower();

            gs.AddInventoryItem("cosmic_warrior_sword", "Ysera Yemin Kılıcı", "Silah", 290, 1, "S");
            int swordIdx = gs.InventoryItems.FindIndex(i => i.id == "cosmic_warrior_sword");
            gs.UseOrEquipItem(swordIdx);

            // Starter sword was 100 CP, new sword is 290 CP => +190 CP delta!
            Assert.AreEqual(baseCp + 190, gs.GetTotalCombatPower());

            // Unequipping preserves exact 290 CP back into inventory
            gs.UnequipSlot("Silah");
            var returned = gs.InventoryItems.Find(i => i.name == "Ysera Yemin Kılıcı");
            Assert.IsNotNull(returned);
            Assert.AreEqual(290, returned.cpBonus);

            // Selling grants gold
            int goldBefore = gs.Gold;
            int sellIdx = gs.InventoryItems.FindIndex(i => i.id == "moon_crystal");
            gs.SellInventoryItem(sellIdx, 2);
            Assert.Greater(gs.Gold, goldBefore);

            // Drinking healing potion raises restore event
            bool healed = false;
            gs.PlayerRestoreRequested += (hp, sp) => { if (hp > 0 && sp > 0) healed = true; };
            int potIdx = gs.InventoryItems.FindIndex(i => i.id == "ancient_energy_potion");
            gs.UseOrEquipItem(potIdx);
            Assert.IsTrue(healed);
        }

        [Test]
        public void MarketLeaderboards_HaveFiveEntriesInEveryCategory()
        {
            var gs = new GameState();
            Assert.AreEqual(5, MarketSystem.GetLeaderboard(gs, LeaderboardCategory.CombatPower).Count);
            Assert.AreEqual(5, MarketSystem.GetLeaderboard(gs, LeaderboardCategory.LevelDungeon).Count);
            Assert.AreEqual(5, MarketSystem.GetLeaderboard(gs, LeaderboardCategory.WeeklySpeedrun).Count);
            Assert.AreEqual(5, MarketSystem.GetLeaderboard(gs, LeaderboardCategory.CompanionBond).Count);
        }
    }
}
