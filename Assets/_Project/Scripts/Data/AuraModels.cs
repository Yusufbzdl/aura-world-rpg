using System;
using System.Collections.Generic;
using UnityEngine;

namespace AuraWorld.Data
{
    [Serializable]
    public class CompanionData
    {
        public string companionId = "aura_egg_001";
        public string displayName = "Mavi Bulut-Civciv";
        public string species = "Bulut-Civciv";
        public CompanionGrade grade = CompanionGrade.A;
        public CompanionElement element = CompanionElement.Wind;
        public int level = 1;
        public int bondPoints = 0;

        // AURA EGG günlük istatistikleri
        public int love = 10;
        public int intelligence = 10;
        public int agility = 10;
        public int charisma = 10;
        public int loyalty = 10;

        public int maxHp = 300;
        public int currentHp = 300;
        public int baseAttack = 40;

        public bool CanFlyOrMount() => grade >= CompanionGrade.BPlus;

        public string GetGradeLabel() => grade switch
        {
            CompanionGrade.BPlus => "B+",
            _ => grade.ToString()
        };

        public int CalculateCombatPower()
        {
            int gradeMult = 1 + (int)grade;
            int statSum = love + intelligence + agility + charisma + loyalty;
            return (level * 120 + baseAttack * 8 + statSum * 15 + bondPoints * 4) * gradeMult / 2;
        }
    }

    [Serializable]
    public class ClassData
    {
        public string classId = "warrior";
        public string displayName = "Savaşçı";
        public string englishName = "Warrior";
        public ClassRarity rarity = ClassRarity.Common;
        public string supportRoleDesc = "Düşman dikkatini üstüne çeker ve kalkan açar.";
        public List<string> activeSkills = new List<string>();
        public List<string> skillTags = new List<string>();

        public string GetRarityLabel() => rarity switch
        {
            ClassRarity.Common => "Temel",
            ClassRarity.Rare => "Nadir",
            ClassRarity.Epic => "Destansı",
            ClassRarity.Mythic => "Mistik",
            _ => "Temel"
        };
    }

    [Serializable]
    public class AuraEggData
    {
        public string eggId = "core_egg_001";
        public string eggName = "Çekirdek Bulut Yumurtası";
        public AuraElement element = AuraElement.WindCyan;
        public float incubationProgress = 35f;
        public bool isHatched = false;
        public bool isSoulBound = true;
        public int synthesisTier = 1;
        public string copiedPassive = "Yok";

        public string GetElementLabel() => element switch
        {
            AuraElement.WindCyan => "Rüzgâr",
            AuraElement.HolyGold => "Kutsal",
            AuraElement.SporeEmerald => "Doğa Sporu",
            AuraElement.MutationCrimson => "Kızıl Mutasyon",
            _ => "Rüzgâr"
        };

        public bool AdvanceIncubation(float gain)
        {
            if (isHatched) return false;
            incubationProgress = Mathf.Clamp(incubationProgress + gain, 0f, 100f);
            if (incubationProgress >= 100f)
            {
                isHatched = true;
                return true;
            }
            return false;
        }
    }

    [Serializable]
    public class QuestData
    {
        public int chapter;
        public string questId;
        public string title;
        public string chapterSpeaker;
        public string storyLore;
        public string objectiveDesc;
        public string rewardDesc;
        public string unlockedSystemKey;
        public bool isCompleted;
    }

    [Serializable]
    public class InventoryItem
    {
        public string id;
        public string name;
        public string slot;
        public int cpBonus;
        public int quantity;
        public string grade = "B";

        public InventoryItem() { }

        public InventoryItem(string id, string name, string slot, int cpBonus, int quantity = 1, string grade = "")
        {
            this.id = id;
            this.name = name;
            this.slot = slot;
            this.cpBonus = cpBonus;
            this.quantity = quantity;
            this.grade = string.IsNullOrEmpty(grade) ? InferGrade(cpBonus, slot) : grade;
        }

        public static string InferGrade(int cpBonus, string slot)
        {
            if (slot == "Malzeme") return "A";
            if (cpBonus >= 450) return "SSS";
            if (cpBonus >= 300) return "SS";
            if (cpBonus >= 180) return "S";
            if (cpBonus >= 110) return "A";
            return "B";
        }
    }

    [Serializable]
    public class EquippedSlotEntry
    {
        public string slotName;
        public string itemName;
        public string itemId;
        public int cpBonus;
        public string grade;

        public EquippedSlotEntry() { }
        public EquippedSlotEntry(string slotName, string itemName, string itemId = "", int cpBonus = 0, string grade = "B")
        {
            this.slotName = slotName;
            this.itemName = itemName;
            this.itemId = itemId;
            this.cpBonus = cpBonus;
            this.grade = grade;
        }
    }

    [Serializable]
    public class EssenceEntry
    {
        public string essenceName;
        public int amount;

        public EssenceEntry() { }
        public EssenceEntry(string essenceName, int amount)
        {
            this.essenceName = essenceName;
            this.amount = amount;
        }
    }

    [Serializable]
    public class TitleEntry
    {
        public string id;
        public string name;
        public int cpBonus;

        public TitleEntry() { }
        public TitleEntry(string id, string name, int cpBonus)
        {
            this.id = id;
            this.name = name;
            this.cpBonus = cpBonus;
        }
    }

    [Serializable]
    public class SaveData
    {
        public int schemaVersion = 2;
        public long savedUnixSeconds;

        public string playerName = "AuraMuhafizi";
        public int playerLevel = 1;
        public int playerXp = 0;
        public int xpToNext = 100;

        public int gold = 1250;
        public int diamonds = 1050;
        public int starDust = 58;

        public bool storyIntroShown;
        public CompanionCombatMode combatMode = CompanionCombatMode.Vanguard;
        public int maxActiveTitleSlots = 5;
        public int altarPityCount = 0;

        public CompanionData activeCompanion;
        public ClassData activeClass;
        public List<string> unlockedClassIds = new List<string>();
        public AuraEggData activeEgg;
        public List<AuraEggData> spareEggs = new List<AuraEggData>();
        public List<QuestData> quests = new List<QuestData>();
        public List<InventoryItem> inventory = new List<InventoryItem>();
        public List<EquippedSlotEntry> equippedSlots = new List<EquippedSlotEntry>();
        public List<EssenceEntry> essences = new List<EssenceEntry>();
        public List<TitleEntry> earnedTitles = new List<TitleEntry>();
        public List<string> activeTitles = new List<string>();
        public List<string> unlockedSystems = new List<string>();
    }

    [Serializable]
    public class CraftingRecipe
    {
        public string id;
        public string name;
        public string category;
        public string slot;
        public string requiredItemId;
        public string requiredItemName;
        public int requiredQuantity;
        public int cpBonus;
        public int questChapterTrigger;

        public CraftingRecipe(
            string id,
            string name,
            string category,
            string slot,
            string requiredItemId,
            string requiredItemName,
            int requiredQuantity,
            int cpBonus,
            int questChapterTrigger = 0)
        {
            this.id = id;
            this.name = name;
            this.category = category;
            this.slot = slot;
            this.requiredItemId = requiredItemId;
            this.requiredItemName = requiredItemName;
            this.requiredQuantity = requiredQuantity;
            this.cpBonus = cpBonus;
            this.questChapterTrigger = questChapterTrigger;
        }
    }

    [Serializable]
    public class MarketListing
    {
        public string id;
        public string name;
        public string grade;
        public string category;
        public string slot;
        public string currency; // "Altın" veya "Elmas"
        public int price;
        public int cpBonus;
        public int quantity;
        public string description;

        public MarketListing(
            string id,
            string name,
            string grade,
            string category,
            string slot,
            string currency,
            int price,
            int cpBonus,
            int quantity = 1,
            string description = "")
        {
            this.id = id;
            this.name = name;
            this.grade = grade;
            this.category = category;
            this.slot = slot;
            this.currency = currency;
            this.price = price;
            this.cpBonus = cpBonus;
            this.quantity = quantity;
            this.description = description;
        }
    }

    [Serializable]
    public class LeaderboardEntry
    {
        public int rank;
        public string username;
        public string guild;
        public string grade;
        public int score;

        public LeaderboardEntry(int rank, string username, string guild, string grade, int score)
        {
            this.rank = rank;
            this.username = username;
            this.guild = guild;
            this.grade = grade;
            this.score = score;
        }
    }
}
