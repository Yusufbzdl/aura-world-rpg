using AuraWorld.Core;
using AuraWorld.Systems;
using NUnit.Framework;

namespace AuraWorld.Tests
{
    public class DungeonSystemTests
    {
        [SetUp]
        public void SetUp()
        {
            DungeonSystem.ClearRecordsForTests();
        }

        [Test]
        public void Dungeons_MatchPdfCountAndLevelGates()
        {
            Assert.AreEqual(6, DungeonSystem.Dungeons.Count);
            Assert.AreEqual(4, DungeonSystem.Difficulties.Count);

            var kiyi = DungeonSystem.FindDungeon("kiyi_magarasi");
            Assert.AreEqual(1, DungeonSystem.GetRequiredLevel(kiyi, DungeonDifficulty.Normal));
            Assert.AreEqual(4, DungeonSystem.GetRequiredLevel(kiyi, DungeonDifficulty.Zor));
            Assert.AreEqual(7, DungeonSystem.GetRequiredLevel(kiyi, DungeonDifficulty.Kabus));
            Assert.AreEqual(11, DungeonSystem.GetRequiredLevel(kiyi, DungeonDifficulty.Efsanevi));
        }

        [Test]
        public void LevelGate_BlocksUnderleveledEntry_AndAllowsEligible()
        {
            var gs = new GameState(); // Sv. 1
            var kiyi = DungeonSystem.FindDungeon("kiyi_magarasi");
            var mantar = DungeonSystem.FindDungeon("mantar_magarasi"); // Sv. 10

            Assert.IsTrue(DungeonSystem.CanEnter(gs.PlayerLevel, kiyi, DungeonDifficulty.Normal, out _));
            Assert.IsFalse(DungeonSystem.CanEnter(gs.PlayerLevel, kiyi, DungeonDifficulty.Zor, out string zorReason));
            StringAssert.Contains("Sv.4", zorReason);
            Assert.IsFalse(DungeonSystem.TryStartRun(gs, mantar, DungeonDifficulty.Normal, out string mReason));
            StringAssert.Contains("Sv.10", mReason);
        }

        [Test]
        public void DifficultyMultipliers_ScaleBossStatsAndRewards()
        {
            var gs = new GameState();
            gs.GrantXp(15000); // Level up past Sv. 11
            Assert.GreaterOrEqual(gs.PlayerLevel, 11);

            var kiyi = DungeonSystem.FindDungeon("kiyi_magarasi");
            Assert.IsTrue(DungeonSystem.TryStartRun(gs, kiyi, DungeonDifficulty.Normal, out _));
            int normHp = DungeonSystem.ActiveRun.scaledBossHp;
            int normGold = DungeonSystem.ActiveRun.goldReward;

            Assert.IsTrue(DungeonSystem.TryStartRun(gs, kiyi, DungeonDifficulty.Efsanevi, out _));
            Assert.Greater(DungeonSystem.ActiveRun.scaledBossHp, normHp * 3);
            Assert.Greater(DungeonSystem.ActiveRun.goldReward, normGold * 3);
        }

        [Test]
        public void CompleteActiveRun_GrantsScaledRewards_AndRecordsBestTime()
        {
            var gs = new GameState();
            gs.GrantXp(15000);
            int goldBefore = gs.Gold;
            var kiyi = DungeonSystem.FindDungeon("kiyi_magarasi");

            Assert.IsTrue(DungeonSystem.TryStartRun(gs, kiyi, DungeonDifficulty.Efsanevi, out _));
            DungeonSystem.TickActiveRun(42.5f);

            string summary = DungeonSystem.CompleteActiveRun(gs, () => 0.0);
            StringAssert.Contains("Efsanevi", summary);
            StringAssert.Contains("Kadim Toz", summary);
            StringAssert.Contains("Denge Tılsımı", summary);
            Assert.Greater(gs.Gold, goldBefore);
            Assert.IsFalse(DungeonSystem.ActiveRun.isActive);
            Assert.IsTrue(DungeonSystem.ActiveRun.isCompleted);

            var rec = DungeonSystem.GetRecord("kiyi_magarasi", DungeonDifficulty.Efsanevi);
            Assert.IsNotNull(rec);
            Assert.AreEqual(1, rec.clearCount);
            Assert.AreEqual(42.5f, rec.bestTimeSeconds, 0.01f);
        }

        [Test]
        public void UnreleasedRegionDungeon_IsBlockedWithClearMessage()
        {
            var gs = new GameState();
            var col = DungeonSystem.FindDungeon("gomulu_sehir");
            Assert.IsFalse(DungeonSystem.CanEnter(60, col, DungeonDifficulty.Normal, out string msg));
            StringAssert.Contains("sonraki bölüm", msg);
        }

        [Test]
        public void AbandonActiveRun_ResetsStateSafely()
        {
            var gs = new GameState();
            var kiyi = DungeonSystem.FindDungeon("kiyi_magarasi");
            Assert.IsTrue(DungeonSystem.TryStartRun(gs, kiyi, DungeonDifficulty.Normal, out _));
            DungeonSystem.AbandonActiveRun();
            Assert.IsFalse(DungeonSystem.ActiveRun.isActive);
        }
    }
}
