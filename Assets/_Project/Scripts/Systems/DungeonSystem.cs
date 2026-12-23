using System;
using System.Collections.Generic;
using System.Linq;
using AuraWorld.Core;
using AuraWorld.Data;
using UnityEngine;

namespace AuraWorld.Systems
{
    public enum DungeonDifficulty
    {
        Normal = 0,
        Zor = 1,
        Kabus = 2,
        Efsanevi = 3
    }

    [Serializable]
    public class DifficultySpec
    {
        public DungeonDifficulty difficulty;
        public string label;
        public int levelOffset;
        public float hpMult;
        public float atkMult;
        public float rewardMult;
        public float ancientDustChance; // Kadim Toz (+10 Emek Puanı)
        public bool grantsBalanceCharm;
        public Color color;
    }

    [Serializable]
    public class DungeonDefinition
    {
        public string id;
        public string name;
        public string regionName;
        public int chapter;
        public int baseRequiredLevel;
        public string bossName;
        public string bossTactic;
        public string sceneName;
        public int baseGoldReward;
        public int baseXpReward;
        public int baseBossHp;
        public int baseBossAtk;
        public bool isScenePlayable;
    }

    [Serializable]
    public class DungeonRunState
    {
        public bool isActive;
        public bool isCompleted;
        public string dungeonId = "";
        public string dungeonName = "";
        public string bossName = "";
        public string bossTactic = "";
        public DungeonDifficulty difficulty = DungeonDifficulty.Normal;
        public int requiredLevel = 1;
        public float hpMult = 1f;
        public float atkMult = 1f;
        public float rewardMult = 1f;
        public int scaledBossHp = 2200;
        public int scaledBossAtk = 85;
        public int goldReward = 200;
        public int xpReward = 180;
        public float elapsedSeconds = 0f;
    }

    [Serializable]
    public class DungeonClearRecord
    {
        public string dungeonId;
        public DungeonDifficulty difficulty;
        public int clearCount;
        public float bestTimeSeconds;
    }

    /// <summary>
    /// KABUK YEMİNİ — Zindan Sistemi:
    /// - 6 hikâye zindanı (PDF Sayfa 6 patron ve taktikleriyle birebir)
    /// - 4 zorluk derecesi (Normal, Zor, Kabus, Efsanevi)
    /// - Kesin seviye kısıtlaması (oyuncu seviyesi yetersizse giriş engellenir)
    /// - Zorluğa göre ölçeklenen boss HP/hasar ve ödül çarpanları (Altın, XP, Kadim Toz, Denge Tılsımı)
    /// - En iyi süre / temizleme kayıtları ve güvenli erken çıkış desteği
    /// </summary>
    public static class DungeonSystem
    {
        public static DungeonRunState ActiveRun { get; private set; } = new DungeonRunState();
        public static List<DungeonClearRecord> Records { get; } = new List<DungeonClearRecord>();

        public static readonly IReadOnlyList<DifficultySpec> Difficulties = new List<DifficultySpec>
        {
            new DifficultySpec
            {
                difficulty = DungeonDifficulty.Normal, label = "Normal", levelOffset = 0,
                hpMult = 1.0f, atkMult = 1.0f, rewardMult = 1.0f,
                ancientDustChance = 0.15f, grantsBalanceCharm = false,
                color = new Color(0.28f, 0.78f, 0.44f)
            },
            new DifficultySpec
            {
                difficulty = DungeonDifficulty.Zor, label = "Zor", levelOffset = 3,
                hpMult = 1.65f, atkMult = 1.35f, rewardMult = 1.55f,
                ancientDustChance = 0.35f, grantsBalanceCharm = false,
                color = new Color(0.26f, 0.64f, 0.98f)
            },
            new DifficultySpec
            {
                difficulty = DungeonDifficulty.Kabus, label = "Kabus", levelOffset = 6,
                hpMult = 2.50f, atkMult = 1.85f, rewardMult = 2.35f,
                ancientDustChance = 0.65f, grantsBalanceCharm = false,
                color = new Color(0.76f, 0.34f, 0.98f)
            },
            new DifficultySpec
            {
                difficulty = DungeonDifficulty.Efsanevi, label = "Efsanevi", levelOffset = 10,
                hpMult = 3.80f, atkMult = 2.50f, rewardMult = 3.50f,
                ancientDustChance = 1.00f, grantsBalanceCharm = true,
                color = new Color(0.98f, 0.68f, 0.18f)
            }
        };

        public static readonly IReadOnlyList<DungeonDefinition> Dungeons = new List<DungeonDefinition>
        {
            new DungeonDefinition
            {
                id = "kiyi_magarasi", name = "Kıyı Mağarası", regionName = "Kıyıköy",
                chapter = 1, baseRequiredLevel = 1, bossName = "Kadim Taş Golem & Dev Kıskaç",
                bossTactic = "Arkasına geçerek vur ve yer sarsıntısından [Ctrl] ile kaç!",
                sceneName = "03_DungeonGolem", baseGoldReward = 260, baseXpReward = 220,
                baseBossHp = 2200, baseBossAtk = 85, isScenePlayable = true
            },
            new DungeonDefinition
            {
                id = "mantar_magarasi", name = "Mantar Mağarası", regionName = "Yeşilorman",
                chapter = 2, baseRequiredLevel = 10, bossName = "Kök Ana Bozulmuş",
                bossTactic = "Önce parlayan kökleri yak; zehirli mantar halkalarından uzak dur.",
                sceneName = "03_DungeonGolem", baseGoldReward = 420, baseXpReward = 380,
                baseBossHp = 3600, baseBossAtk = 115, isScenePlayable = true
            },
            new DungeonDefinition
            {
                id = "gomulu_sehir", name = "Gömülü Şehir", regionName = "Akkor Çölü",
                chapter = 3, baseRequiredLevel = 20, bossName = "Zincir Bekçisi",
                bossTactic = "Kor'un zincirlerini kırarak savunma kalkanını düşür.",
                sceneName = "03_DungeonGolem", baseGoldReward = 650, baseXpReward = 580,
                baseBossHp = 5200, baseBossAtk = 148, isScenePlayable = false
            },
            new DungeonDefinition
            {
                id = "buz_kutuphanesi", name = "Buz Kütüphanesi", regionName = "Aksivri Dağları",
                chapter = 4, baseRequiredLevel = 30, bossName = "Donmuş Arşivci",
                bossTactic = "Buz fırtınasında ateşlerin yanında durarak ısın.",
                sceneName = "03_DungeonGolem", baseGoldReward = 920, baseXpReward = 820,
                baseBossHp = 7400, baseBossAtk = 185, isScenePlayable = false
            },
            new DungeonDefinition
            {
                id = "batik_saray", name = "Batık Saray", regionName = "Medra Denizi",
                chapter = 5, baseRequiredLevel = 40, bossName = "Kraliyet Ahtapotu",
                bossTactic = "Kolları sırayla kes; girdap fazında nefesini koru.",
                sceneName = "03_DungeonGolem", baseGoldReward = 1280, baseXpReward = 1150,
                baseBossHp = 10200, baseBossAtk = 225, isScenePlayable = false
            },
            new DungeonDefinition
            {
                id = "kabuk_cukuru", name = "Kabuk Çukuru", regionName = "Kabuk Çukuru",
                chapter = 6, baseRequiredLevel = 50, bossName = "İçi Boş Kral Vorun",
                bossTactic = "3 aşamalı son savaş; mor Çürüme patlamalarında [Q] savunma aç.",
                sceneName = "03_DungeonGolem", baseGoldReward = 1900, baseXpReward = 1700,
                baseBossHp = 14800, baseBossAtk = 275, isScenePlayable = false
            }
        };

        public static DifficultySpec GetDifficulty(DungeonDifficulty diff) => Difficulties[(int)diff];

        public static DungeonDefinition FindDungeon(string id) => Dungeons.FirstOrDefault(d => d.id == id);

        public static int GetRequiredLevel(DungeonDefinition dungeon, DungeonDifficulty diff)
        {
            if (dungeon == null) return 999;
            return dungeon.baseRequiredLevel + GetDifficulty(diff).levelOffset;
        }

        public static bool CanEnter(int playerLevel, DungeonDefinition dungeon, DungeonDifficulty diff, out string reason)
        {
            if (dungeon == null)
            {
                reason = "Geçersiz zindan.";
                return false;
            }
            if (!dungeon.isScenePlayable)
            {
                reason = $"{dungeon.name} ({dungeon.regionName}) sonraki bölüm güncellemesinde açılacak.";
                return false;
            }
            int req = GetRequiredLevel(dungeon, diff);
            if (playerLevel < req)
            {
                reason = $"Seviye yetersiz! {dungeon.name} [{GetDifficulty(diff).label}] için en az Sv.{req} gerekir (Mevcut: Sv.{playerLevel}).";
                return false;
            }
            reason = $"Girişe hazır (Sv.{req}+).";
            return true;
        }

        public static bool TryStartRun(GameState state, DungeonDefinition dungeon, DungeonDifficulty diff, out string message)
        {
            if (state == null)
            {
                message = "Oyun durumu bulunamadı.";
                return false;
            }
            if (!CanEnter(state.PlayerLevel, dungeon, diff, out message))
                return false;

            var spec = GetDifficulty(diff);
            ActiveRun = new DungeonRunState
            {
                isActive = true,
                isCompleted = false,
                dungeonId = dungeon.id,
                dungeonName = dungeon.name,
                bossName = dungeon.bossName,
                bossTactic = dungeon.bossTactic,
                difficulty = diff,
                requiredLevel = GetRequiredLevel(dungeon, diff),
                hpMult = spec.hpMult,
                atkMult = spec.atkMult,
                rewardMult = spec.rewardMult,
                scaledBossHp = Mathf.RoundToInt(dungeon.baseBossHp * spec.hpMult),
                scaledBossAtk = Mathf.RoundToInt(dungeon.baseBossAtk * spec.atkMult),
                goldReward = Mathf.RoundToInt(dungeon.baseGoldReward * spec.rewardMult),
                xpReward = Mathf.RoundToInt(dungeon.baseXpReward * spec.rewardMult),
                elapsedSeconds = 0f
            };
            message = $"{dungeon.name} [{spec.label}] başlatıldı! (Boss HP: {ActiveRun.scaledBossHp})";
            return true;
        }

        public static void TickActiveRun(float dt)
        {
            if (ActiveRun != null && ActiveRun.isActive && !ActiveRun.isCompleted && dt > 0f)
                ActiveRun.elapsedSeconds += dt;
        }

        public static string CompleteActiveRun(GameState state, Func<double> nextDouble = null)
        {
            if (ActiveRun == null || !ActiveRun.isActive || ActiveRun.isCompleted)
                return string.Empty;

            ActiveRun.isCompleted = true;
            ActiveRun.isActive = false;
            var spec = GetDifficulty(ActiveRun.difficulty);
            var rng = nextDouble ?? (() => UnityEngine.Random.value);

            int gold = ActiveRun.goldReward;
            int xp = ActiveRun.xpReward;
            var extras = new List<string>();

            if (state != null)
            {
                state.AddGold(gold);
                state.GrantXp(xp);
                state.AddInventoryItem("moon_crystal", "Ay Kristali", "Malzeme", 0, 2 + (int)ActiveRun.difficulty, "A");
                EggIncubationSystem.AddQuestEffort(state.Kabuk.egg, 10 + (int)ActiveRun.difficulty * 3);

                if (rng() < spec.ancientDustChance)
                {
                    state.AddInventoryItem("kadim_toz", "Kadim Toz", "Takviye", 0, 1, "S");
                    extras.Add("Kadim Toz");
                }
                if (spec.grantsBalanceCharm)
                {
                    state.AddInventoryItem("denge_tilsimi", "Denge Tılsımı", "Takviye", 0, 1, "S");
                    extras.Add("Denge Tılsımı");
                }
                if (ActiveRun.dungeonId == "kiyi_magarasi")
                    state.CompleteQuestChapter(2);
            }

            RecordClear(ActiveRun.dungeonId, ActiveRun.difficulty, ActiveRun.elapsedSeconds);
            string bonusTxt = extras.Count > 0 ? " + " + string.Join(", ", extras) : "";
            return $"{ActiveRun.dungeonName} [{spec.label}] temizlendi! (+{gold} Altın, +{xp} XP{bonusTxt})";
        }

        public static void AbandonActiveRun()
        {
            ActiveRun = new DungeonRunState();
        }

        public static void ClearRecordsForTests()
        {
            Records.Clear();
            ActiveRun = new DungeonRunState();
        }

        public static DungeonClearRecord GetRecord(string dungeonId, DungeonDifficulty diff)
        {
            return Records.FirstOrDefault(r => r.dungeonId == dungeonId && r.difficulty == diff);
        }

        private static void RecordClear(string dungeonId, DungeonDifficulty diff, float timeSec)
        {
            var existing = GetRecord(dungeonId, diff);
            if (existing == null)
            {
                Records.Add(new DungeonClearRecord
                {
                    dungeonId = dungeonId,
                    difficulty = diff,
                    clearCount = 1,
                    bestTimeSeconds = timeSec
                });
            }
            else
            {
                existing.clearCount++;
                if (existing.bestTimeSeconds <= 0f || (timeSec > 0f && timeSec < existing.bestTimeSeconds))
                    existing.bestTimeSeconds = timeSec;
            }
        }
    }
}
