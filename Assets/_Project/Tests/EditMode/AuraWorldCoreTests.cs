using System;
using System.IO;
using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Network;
using AuraWorld.Systems;
using NUnit.Framework;

namespace AuraWorld.Tests
{
    public class AuraWorldCoreTests
    {
        private GameState _state;
        private string _tempSavePath;

        [SetUp]
        public void SetUp()
        {
            _state = new GameState();
            _tempSavePath = Path.Combine(Path.GetTempPath(), $"aura_test_{Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void TearDown()
        {
            SaveSystem.Delete(_tempSavePath);
        }

        [Test]
        public void QuestChain_EnforcesSequentialOrder()
        {
            Assert.IsFalse(_state.CompleteQuestChapter(2), "Bölüm 1 tamamlanmadan Bölüm 2 açılamamalı.");
            Assert.IsFalse(_state.CompleteQuestChapter(5), "Bölüm 5 atlanamamalı.");

            Assert.IsTrue(_state.CompleteQuestChapter(1));
            Assert.IsTrue(_state.UnlockedSystems["blacksmith_workbench"]);
            Assert.IsTrue(_state.CompleteQuestChapter(2));
            Assert.IsTrue(_state.UnlockedSystems["dungeon_finder"]);
            Assert.IsFalse(_state.CompleteQuestChapter(2), "Aynı bölüm iki kez tamamlanamamalı.");
        }

        [Test]
        public void MarketPurchase_AddsItemToInventory_AndValidatesBalance()
        {
            var listing = new MarketListing("test_sword", "Test Kılıcı", "A", "Weapon", "Silah", "Altın", 500, 120, 1);
            int beforeGold = _state.Gold;

            bool ok = MarketSystem.TryPurchase(_state, listing, out string msg);
            Assert.IsTrue(ok, msg);
            Assert.AreEqual(beforeGold - 500, _state.Gold);
            Assert.AreEqual(1, _state.GetItemQuantity("test_sword"), "Satın alınan eşya envantere eklenmeli.");

            var expensive = new MarketListing("too_exp", "Aşırı Pahalı", "SSS", "Weapon", "Silah", "Elmas", 99999, 999, 1);
            Assert.IsFalse(MarketSystem.TryPurchase(_state, expensive, out _));
            Assert.AreEqual(0, _state.GetItemQuantity("too_exp"));
        }

        [Test]
        public void CraftingSystem_ConsumesMaterials_AndUnlocksChapter3()
        {
            Assert.IsTrue(_state.CompleteQuestChapter(1));
            Assert.IsTrue(_state.CompleteQuestChapter(2));

            var growthPotion = System.Linq.Enumerable.First(CraftingSystem.Recipes, r => r.id == "growth_potion");
            Assert.IsTrue(CraftingSystem.CanCraft(_state, growthPotion));
            Assert.IsTrue(CraftingSystem.TryCraft(_state, growthPotion, out _));
            Assert.AreEqual(10 - growthPotion.requiredQuantity, _state.GetItemQuantity("moon_crystal"));
            Assert.AreEqual(1, _state.GetItemQuantity("growth_potion"));
            Assert.IsTrue(_state.MandatoryQuests[2].isCompleted, "Bölüm 3 üretim sonrası tamamlanmalı.");
            Assert.IsTrue(CraftingSystem.TryCraft(_state, growthPotion, out _));
            Assert.IsFalse(CraftingSystem.TryCraft(_state, growthPotion, out _), "Malzeme bittiğinde tekrar üretilememeli.");
        }

        [Test]
        public void ElementalCombo_TriggersMatchingElement()
        {
            var comp = new CompanionData { element = CompanionElement.Wind, baseAttack = 100 };
            var hit = ElementalComboSystem.Evaluate("water_vortex", comp);
            Assert.IsTrue(hit.Triggered);
            Assert.AreEqual(240, hit.Damage);
            Assert.AreEqual("Fırtına Patlaması", hit.ComboName);

            var miss = ElementalComboSystem.Evaluate("flame_shield", comp);
            Assert.IsFalse(miss.Triggered);
        }

        [Test]
        public void SummonAltar_UsesRealClassPool_AndCostsCurrency()
        {
            Assert.IsTrue(_state.CompleteQuestChapter(1));
            Assert.IsTrue(_state.CompleteQuestChapter(2));
            Assert.IsTrue(_state.CompleteQuestChapter(3));

            int goldBefore = _state.Gold;
            int callCount = 0;
            double FakeMythic() => callCount++ == 0 ? 0.005 : 0.0; // %1 altı -> Mythic

            var cls = SummonAltarSystem.SummonOnce(_state, FakeMythic);
            Assert.IsNotNull(cls);
            Assert.AreEqual(ClassRarity.Mythic, cls.rarity);
            Assert.AreEqual(goldBefore - SummonAltarSystem.SingleCostGold, _state.Gold);
            Assert.AreEqual(4, cls.activeSkills.Count);
            Assert.AreEqual(4, cls.skillTags.Count);
            Assert.IsTrue(_state.MandatoryQuests[3].isCompleted, "Bölüm 4 ilk çağrıda tamamlanmalı.");
        }

        [Test]
        public void EggEssenceAndSynthesis_UpdatesTierAndProgress()
        {
            int beforeTier = _state.ActiveEgg.synthesisTier;
            int beforeSpare = _state.SpareEggs.Count;

            string synMsg = _state.SynthesizeEggs();
            StringAssert.Contains("Başarılı", synMsg);
            Assert.AreEqual(beforeTier + 1, _state.ActiveEgg.synthesisTier);
            Assert.AreEqual(beforeSpare - 1, _state.SpareEggs.Count);

            float prevProgress = _state.ActiveEgg.incubationProgress;
            string essMsg = _state.InjectEssenceIntoEgg("Yansıtma Özü");
            StringAssert.Contains("enjekte", essMsg);
            Assert.AreEqual(AuraElement.HolyGold, _state.ActiveEgg.element);
            Assert.Greater(_state.ActiveEgg.incubationProgress, prevProgress);
        }

        [Test]
        public void SaveSystem_RoundTripsState_AndRecoversFromBackup()
        {
            _state.PlayerName = "TestMuhafiz";
            _state.AddGold(777);
            _state.CompleteQuestChapter(1);
            _state.AddInventoryItem("test_gem", "Test Mücevheri", "Malzeme", 0, 5);
            Assert.IsTrue(_state.SaveNow(_tempSavePath));

            // İkinci kayıt .bak yedeği oluşturur
            _state.AddGold(100);
            Assert.IsTrue(_state.SaveNow(_tempSavePath));
            Assert.IsTrue(File.Exists(_tempSavePath + ".bak"));

            var loaded = new GameState();
            Assert.IsTrue(loaded.LoadNow(out _, _tempSavePath));
            Assert.AreEqual("TestMuhafiz", loaded.PlayerName);
            Assert.AreEqual(_state.Gold, loaded.Gold);
            Assert.AreEqual(5, loaded.GetItemQuantity("test_gem"));
            Assert.IsTrue(loaded.MandatoryQuests[0].isCompleted);

            // Ana dosyayı bozup yedekten kurtarmayı doğrula
            File.WriteAllText(_tempSavePath, "{BOZUK_JSON");
            var recovered = new GameState();
            Assert.IsTrue(recovered.LoadNow(out string recMsg, _tempSavePath));
            StringAssert.Contains(".bak", recMsg);
            Assert.AreEqual("TestMuhafiz", recovered.PlayerName);
        }

        [Test]
        public void AuraEggBridge_RejectsEmptyId_AndLinksValidCompanion()
        {
            var bridge = new AuraEggBridgeService();
            Assert.IsFalse(bridge.LinkMobileAccount(_state, "   "));
            Assert.IsFalse(bridge.IsAuthenticated);

            Assert.IsTrue(bridge.LinkMobileAccount(_state, "AURA_USER_42"));
            Assert.IsTrue(bridge.IsAuthenticated);
            Assert.IsNotNull(_state.ActiveCompanion);
            Assert.AreEqual(CompanionGrade.A, _state.ActiveCompanion.grade);
            Assert.IsTrue(_state.ActiveCompanion.CanFlyOrMount());
        }

        [Test]
        public void AuraPalette_HasValidNonDefaultColors()
        {
            Assert.AreEqual("38D8FF", AuraPalette.ToHexRGB(AuraPalette.AuraCyan));
            Assert.AreEqual("F6B73C", AuraPalette.ToHexRGB(AuraPalette.SunGold));
            Assert.AreEqual("0B1220", AuraPalette.ToHexRGB(AuraPalette.ObsidianNight));
        }

        [Test]
        public void PlayerController_MapsEveryClassToKayKitModel()
        {
            Assert.AreEqual("knight", AuraWorld.Player.PlayerController.ResolveModelKeyForClass("warrior"));
            Assert.AreEqual("knight", AuraWorld.Player.PlayerController.ResolveModelKeyForClass("dragon_knight"));
            Assert.AreEqual("mage", AuraWorld.Player.PlayerController.ResolveModelKeyForClass("mage"));
            Assert.AreEqual("mage", AuraWorld.Player.PlayerController.ResolveModelKeyForClass("star_architect"));
            Assert.AreEqual("barbarian", AuraWorld.Player.PlayerController.ResolveModelKeyForClass("runesmith"));
            Assert.AreEqual("rogue_hooded", AuraWorld.Player.PlayerController.ResolveModelKeyForClass("archer"));
            Assert.AreEqual("rogue", AuraWorld.Player.PlayerController.ResolveModelKeyForClass("assassin"));
        }

        [Test]
        public void EquipAndUnequip_MovesItemBetweenInventoryAndSlots()
        {
            int idx = _state.InventoryItems.FindIndex(i => i.id == "harmony_charm");
            Assert.GreaterOrEqual(idx, 0);
            string eqMsg = _state.UseOrEquipItem(idx);
            StringAssert.Contains("kuşanıldı", eqMsg);
            Assert.AreEqual("Yoldaş Uyum Tılsımı", _state.EquippedSlots["Tılsım"]);
            Assert.AreEqual(0, _state.GetItemQuantity("harmony_charm"));

            string uqMsg = _state.UnequipSlot("Tılsım");
            StringAssert.Contains("çıkarıldı", uqMsg);
            Assert.AreEqual("Boş", _state.EquippedSlots["Tılsım"]);
            Assert.GreaterOrEqual(_state.InventoryItems.FindIndex(i => i.name == "Yoldaş Uyum Tılsımı"), 0);
        }
    }
}
