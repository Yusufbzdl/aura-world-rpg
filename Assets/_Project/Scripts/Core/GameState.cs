using System;
using System.Collections.Generic;
using System.Linq;
using AuraWorld.Data;
using UnityEngine;

namespace AuraWorld.Core
{
    /// <summary>
    /// Merkezi oyun durumu, ekonomi, sınıf/yoldaş, 6 bölümlük hikâye zinciri,
    /// Aura Yumurtası (kuluçka/öz/sentez/otomatik yoldaş çıkarma), unvan rezonansı,
    /// gerçek CP bonuslu ekipman yuvaları, eşya satışı ve debounced kayıt yöneticisi.
    /// </summary>
    public class GameState
    {
        public static GameState Instance { get; private set; } = new GameState();

        public event Action<int, int, int> CurrencyChanged;
        public event Action<ClassData> ClassChanged;
        public event Action<CompanionData> CompanionUpdated;
        public event Action<int, string> QuestCompleted;
        public event Action<GameMode> ModeChanged;
        public event Action InventoryChanged;
        public event Action EggUpdated;
        public event Action<CompanionCombatMode> CombatModeChanged;
        public event Action<string, string> NotificationRaised; // (kanal, mesaj)
        public event Action<float, float> PlayerRestoreRequested; // (hp, stamina)
        public event Action<string, string> NpcDialogueRequested; // (speaker, line)
        public event Action<string> ModalOpenRequested; // "Altar", "Market", "Crafting", etc.

        public GameMode CurrentMode { get; private set; } = GameMode.Solo;
        public string PlayerName { get; set; } = "AuraMuhafizi";
        public int PlayerLevel { get; private set; } = 1;
        public int PlayerXp { get; private set; } = 0;
        public int XpToNext { get; private set; } = 100;

        public int Gold { get; private set; } = 1250;
        public int Diamonds { get; private set; } = 1050;
        public int StarDust { get; private set; } = 58;

        public bool StoryIntroShown { get; set; }
        public CompanionCombatMode CombatMode { get; private set; } = CompanionCombatMode.Vanguard;
        public int MaxActiveTitleSlots { get; private set; } = 5;
        public int AltarPityCount { get; private set; } = 0;

        public CompanionData ActiveCompanion { get; private set; }
        public ClassData ActiveClass { get; private set; }
        public List<string> UnlockedClassIds { get; } = new List<string>();
        public List<ClassData> LastAltarPulls { get; } = new List<ClassData>();
        public AuraEggData ActiveEgg { get; private set; }
        public List<AuraEggData> SpareEggs { get; } = new List<AuraEggData>();
        public List<QuestData> MandatoryQuests { get; } = new List<QuestData>();
        public List<InventoryItem> InventoryItems { get; } = new List<InventoryItem>();
        public Dictionary<string, string> EquippedSlots { get; } = new Dictionary<string, string>();
        public Dictionary<string, EquippedSlotEntry> EquippedGear { get; } = new Dictionary<string, EquippedSlotEntry>();
        public Dictionary<string, int> AuraEssences { get; } = new Dictionary<string, int>();
        public List<TitleEntry> EarnedTitles { get; } = new List<TitleEntry>();
        public List<string> ActiveTitles { get; } = new List<string>();
        public Dictionary<string, bool> UnlockedSystems { get; } = new Dictionary<string, bool>();

        public bool AutoSaveEnabled { get; set; } = false;
        public string CustomSavePath { get; set; }
        public bool HasPendingSave { get; private set; }
        public KabukYeminiProfile Kabuk { get; } = new KabukYeminiProfile();

        public GameState()
        {
            ResetToNewGame();
        }

        public static void ResetGlobalInstance()
        {
            Instance = new GameState();
        }

        public void ResetToNewGame()
        {
            CurrentMode = GameMode.Solo;
            PlayerName = "AuraMuhafizi";
            PlayerLevel = 1;
            PlayerXp = 0;
            XpToNext = 100;

            Gold = 1250;
            Diamonds = 1050;
            StarDust = 58;
            StoryIntroShown = false;
            CombatMode = CompanionCombatMode.Vanguard;
            MaxActiveTitleSlots = 5;
            AltarPityCount = 0;

            ActiveCompanion = null;
            ActiveClass = CreateDefaultWarriorClass();
            UnlockedClassIds.Clear();
            UnlockedClassIds.Add("warrior");
            LastAltarPulls.Clear();

            InitAuraEggs();
            InitQuests();
            InitInventoryAndSlots();
            InitEssencesAndTitles();
            InitUnlockedSystems();
            HasPendingSave = false;
        }

        public void RaiseDialogue(string speaker, string line) => NpcDialogueRequested?.Invoke(speaker, line);
        public void RequestOpenModal(string modalKey) => ModalOpenRequested?.Invoke(modalKey);

        private static ClassData CreateDefaultWarriorClass()
        {
            return new ClassData
            {
                classId = "warrior",
                displayName = "Savaşçı",
                englishName = "Warrior",
                rarity = ClassRarity.Common,
                supportRoleDesc = "Düşman dikkatini üstüne çeker ve kalkan açar.",
                activeSkills = new List<string> { "Kalkan Duvarı", "Alev Kalkanı", "Dikkat Çekme", "Savaş Narası" },
                skillTags = new List<string> { "shield_wall", "flame_shield", "water_vortex", "star_crystal" }
            };
        }

        private void InitAuraEggs()
        {
            ActiveEgg = new AuraEggData
            {
                eggId = "core_egg_001",
                eggName = "Çekirdek Bulut Yumurtası",
                element = AuraElement.WindCyan,
                incubationProgress = 35f,
                isSoulBound = true,
                synthesisTier = 1,
                copiedPassive = "Yok"
            };

            SpareEggs.Clear();
            SpareEggs.Add(new AuraEggData
            {
                eggId = "spare_egg_01",
                eggName = "Kızıl Mutasyon Yumurtası",
                element = AuraElement.MutationCrimson,
                incubationProgress = 20f,
                isSoulBound = false,
                synthesisTier = 1
            });
        }

        private void InitInventoryAndSlots()
        {
            EquippedSlots.Clear();
            EquippedGear.Clear();

            SetEquippedInternal("Silah", "Başlangıç Demir Kılıcı", "starter_iron_sword", 100, "B");
            SetEquippedInternal("Zırh", "Acemi Muhafız Zırhı", "starter_novice_armor", 90, "B");
            SetEquippedInternal("Tılsım", "Boş", "", 0, "B");
            SetEquippedInternal("Yoldaş Eyeri", "Boş", "", 0, "B");
            SetEquippedInternal("Rün 1", "Boş", "", 0, "B");
            SetEquippedInternal("Rün 2", "Boş", "", 0, "B");

            InventoryItems.Clear();
            InventoryItems.Add(new InventoryItem("moon_crystal", "Ay Kristali", "Malzeme", 0, 10, "A"));
            InventoryItems.Add(new InventoryItem("star_steel", "Yıldız Çeliği", "Malzeme", 0, 4, "A"));
            InventoryItems.Add(new InventoryItem("ancient_energy_potion", "Kadim Enerji İksiri", "Tüketim", 0, 3, "S"));
            InventoryItems.Add(new InventoryItem("companion_treat", "Yoldaş Ödül Maması", "Tüketim", 0, 3, "B"));
            InventoryItems.Add(new InventoryItem("harmony_charm", "Yoldaş Uyum Tılsımı", "Tılsım", 180, 1, "S"));
        }

        private void SetEquippedInternal(string slot, string name, string itemId, int cpBonus, string grade)
        {
            bool empty = string.IsNullOrEmpty(name) || name == "Boş";
            EquippedSlots[slot] = empty ? "Boş" : name;
            EquippedGear[slot] = new EquippedSlotEntry(slot, empty ? "Boş" : name, empty ? "" : itemId, empty ? 0 : cpBonus, grade);
        }

        private void InitEssencesAndTitles()
        {
            AuraEssences.Clear();
            AuraEssences["Yansıtma Özü"] = 1;
            AuraEssences["Çoğalma Özü"] = 1;
            AuraEssences["Kopyalama Özü"] = 0;
            AuraEssences["Mutasyon Çekirdeği"] = 0;

            EarnedTitles.Clear();
            EarnedTitles.Add(new TitleEntry("hatch_master", "Kuluçka Çırağı", 180));
            EarnedTitles.Add(new TitleEntry("crystal_seeker", "Kristal Avcısı", 220));
            EarnedTitles.Add(new TitleEntry("parry_adept", "Rezonans Ustası", 260));

            ActiveTitles.Clear();
            ActiveTitles.Add("hatch_master");
        }

        private void InitUnlockedSystems()
        {
            UnlockedSystems.Clear();
            UnlockedSystems["blacksmith_workbench"] = false;
            UnlockedSystems["dungeon_finder"] = false;
            UnlockedSystems["alchemy_mining"] = false;
            UnlockedSystems["class_passive_tree"] = false;
            UnlockedSystems["sky_island_flight"] = false;
            UnlockedSystems["aura_legend_endgame"] = false;
        }

        private void InitQuests()
        {
            MandatoryQuests.Clear();
            MandatoryQuests.Add(new QuestData
            {
                chapter = 1,
                questId = "ch1_first_gear",
                title = "Bölüm 1: Kül ve Örs",
                chapterSpeaker = "Demirci Usta",
                storyLore = "Gökyüzü Mührü çatladığından beri Başkent Aura Kalesi'nin dışındaki ormanlar vahşi rün enerjisiyle doldu. Surların dışına çıkmadan önce Demirci Usta'nın senin ve yoldaşın için hazırladığı ilk ekipmanı teslim almalısın.",
                objectiveDesc = "Başkent Aura Kalesi'ndeki Demirci Usta'ya git ve [E] ile konuş; başlangıç kılıcını ve tılsımını al.",
                rewardDesc = "Başlangıç Destek Kılıcı, Yoldaş Uyum Tılsımı, +150 Altın, +100 XP.",
                unlockedSystemKey = "blacksmith_workbench"
            });
            MandatoryQuests.Add(new QuestData
            {
                chapter = 2,
                questId = "ch2_first_dungeon",
                title = "Bölüm 2: Fısıltı Mağarası",
                chapterSpeaker = "Zindan Rehberi Lyra",
                storyLore = "Kalenin altındaki yeraltı rün damarlarını besleyen Fısıltı Mağarası'nda Kadim Taş Golem uyandı. Golem'in öfkesi kule kristallerini karartıyor; mağaraya girip onu durdurmalısın.",
                objectiveDesc = "Fısıltı Mağarası zindanına gir ([E]) ve Kadim Taş Golem'i yen.",
                rewardDesc = "Kadim Golem Yumurtası, +300 Altın, +250 XP ve zindan ustalığı.",
                unlockedSystemKey = "dungeon_finder"
            });
            MandatoryQuests.Add(new QuestData
            {
                chapter = 3,
                questId = "ch3_alchemy_crafting",
                title = "Bölüm 3: Ay Kristali Simyası",
                chapterSpeaker = "Simyacı Elara",
                storyLore = "Golem yenildi ancak Aura Yumurtan ile yoldaşının gerçek potansiyeline ulaşması için kıtanın doğal Ay Kristalleri gerekiyor. Simyacı Elara'nın tarifini kullanarak ilk Büyüme İksirini damıt.",
                objectiveDesc = "Açık dünyadan 10 Ay Kristali topla ve [C] Zanaat tezgahında Büyüme İksiri üret.",
                rewardDesc = "Simya ustalığı, +200 Altın, +200 XP.",
                unlockedSystemKey = "alchemy_mining"
            });
            MandatoryQuests.Add(new QuestData
            {
                chapter = 4,
                questId = "ch4_class_awakening",
                title = "Bölüm 4: Kader Sunağı",
                chapterSpeaker = "Arşivci Orin",
                storyLore = "Yumurtandaki Aura Rezonansı artık kadim sınıfları uyandıracak kadar güçlü. Başkent Meydanı'ndaki Çağrı Sunağı'na bağlanarak gerçek savaşçı kimliğini uyandır.",
                objectiveDesc = "Başkent Meydanı'ndaki Çağrı Sunağı'nı ([G] veya [E]) aç ve ilk sınıf çağrısını yap.",
                rewardDesc = "Sınıf pasif uyumu, +250 Elmas, +250 XP.",
                unlockedSystemKey = "class_passive_tree"
            });
            MandatoryQuests.Add(new QuestData
            {
                chapter = 5,
                questId = "ch5_sky_seal",
                title = "Bölüm 5: Gökyüzü Mührü",
                chapterSpeaker = "Nöbetçi Kaptan",
                storyLore = "Dört element düğümü yeniden hizalandı! Başkent Aura Kalesi'nin kuzeyindeki Tapınak Kulesi'nde kilitli duran Gökyüzü Mührü'nü kırarak gökleri yoldaşına aç.",
                objectiveDesc = "Kuzeydeki Gökyüzü Mührü Tapınağı'na ulaş ve mührü kır ([E]).",
                rewardDesc = "B+ Uçuş/Binek kilidi, 'Gökyüzü Fatihi' unvanı, +500 Altın, +300 Elmas.",
                unlockedSystemKey = "sky_island_flight"
            });
            MandatoryQuests.Add(new QuestData
            {
                chapter = 6,
                questId = "ch6_aura_legend",
                title = "Bölüm 6: Aura Kıtasının Efsanesi",
                chapterSpeaker = "Arşivci Orin",
                storyLore = "Gökyüzü Mührü kırıldı, fakat Hiçlik fırtınasının son kalıntısı olan Elit Rün Golemleri kuzey sınırında hâlâ tehdit oluşturuyor. Bir Elit Rün Golemi alt ederek kıtaya barışı getir!",
                objectiveDesc = "Açık dünyada en az 1 adet [Elit] Rün Golemi yenerek Aura Efsanesi ol.",
                rewardDesc = "'Aura Efsanesi' (+600 CP) Mitik Unvanı, +1000 Altın, +500 Elmas.",
                unlockedSystemKey = "aura_legend_endgame"
            });
        }

        public void SetGameMode(GameMode mode)
        {
            CurrentMode = mode;
            ModeChanged?.Invoke(mode);
        }

        public void SetActiveCompanion(CompanionData companion)
        {
            ActiveCompanion = companion;
            CompanionUpdated?.Invoke(companion);
            TriggerAutoSave();
        }

        public void RecordAltarPull(ClassData pulled)
        {
            if (pulled == null) return;
            if (!UnlockedClassIds.Contains(pulled.classId))
                UnlockedClassIds.Add(pulled.classId);

            if (pulled.rarity == ClassRarity.Mythic) AltarPityCount = 0;
            else AltarPityCount++;

            LastAltarPulls.Add(pulled);
            if (LastAltarPulls.Count > 10) LastAltarPulls.RemoveAt(0);
            MarkDirty();
        }

        public void SetActiveClass(ClassData newClass)
        {
            if (newClass == null) return;
            ActiveClass = newClass;
            if (!UnlockedClassIds.Contains(newClass.classId))
                UnlockedClassIds.Add(newClass.classId);
            ClassChanged?.Invoke(newClass);
            TriggerAutoSave();
        }

        public void SetCombatMode(CompanionCombatMode newMode)
        {
            CombatMode = newMode;
            CombatModeChanged?.Invoke(newMode);
            MarkDirty();
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
            MarkDirty();
        }

        public void AddDiamonds(int amount)
        {
            if (amount <= 0) return;
            Diamonds += amount;
            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
            MarkDirty();
        }

        public bool SpendGold(int amount)
        {
            if (amount <= 0 || Gold < amount) return false;
            Gold -= amount;
            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
            MarkDirty();
            return true;
        }

        public bool SpendDiamonds(int amount)
        {
            if (amount <= 0 || Diamonds < amount) return false;
            Diamonds -= amount;
            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
            MarkDirty();
            return true;
        }

        public bool GrantXp(int amount)
        {
            if (amount <= 0) return false;
            PlayerXp += amount;
            bool leveledUp = false;

            while (PlayerXp >= XpToNext)
            {
                PlayerXp -= XpToNext;
                PlayerLevel++;
                XpToNext = Mathf.Max(100, (int)(XpToNext * 1.4f));

                if (ActiveCompanion != null)
                {
                    ActiveCompanion.level = PlayerLevel;
                    ActiveCompanion.baseAttack += 6;
                    ActiveCompanion.maxHp += 30;
                    ActiveCompanion.currentHp = ActiveCompanion.maxHp;
                    CompanionUpdated?.Invoke(ActiveCompanion);
                }

                leveledUp = true;
                NotificationRaised?.Invoke("Sistem", $"SEVİYE ATLADINIZ! Yeni Seviye: {PlayerLevel} (CP: {GetTotalCombatPower()})");
                PlayerRestoreRequested?.Invoke(9999f, 999f);
            }

            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
            MarkDirty();
            return leveledUp;
        }

        public bool CompleteQuestChapter(int chapter)
        {
            if (chapter > 1)
            {
                var prev = MandatoryQuests.FirstOrDefault(q => q.chapter == chapter - 1);
                if (prev == null || !prev.isCompleted) return false;
            }

            var quest = MandatoryQuests.FirstOrDefault(q => q.chapter == chapter);
            if (quest == null || quest.isCompleted) return false;

            quest.isCompleted = true;
            if (!string.IsNullOrEmpty(quest.unlockedSystemKey))
            {
                UnlockedSystems[quest.unlockedSystemKey] = true;
            }

            GrantChapterRewards(chapter);
            QuestCompleted?.Invoke(chapter, quest.unlockedSystemKey);

            var next = GetCurrentActiveQuest();
            if (next != null)
            {
                NotificationRaised?.Invoke("Hikâye", $"Yeni Bölüm Açıldı → {next.title}: {next.objectiveDesc}");
            }
            else
            {
                NotificationRaised?.Invoke("Hikâye", "TEBRİKLER! Aura Kıtası'nın tüm ana hikâye bölümlerini tamamladınız!");
            }

            TriggerAutoSave();
            return true;
        }

        private void GrantChapterRewards(int chapter)
        {
            switch (chapter)
            {
                case 1:
                    AddInventoryItem("starter_support_sword", "Başlangıç Destek Kılıcı", "Silah", 140, 1, "A");
                    AddInventoryItem("companion_charm", "Yoldaş Uyum Tılsımı", "Yoldaş Eyeri", 120, 1, "A");
                    Gold += 150;
                    GrantXp(100);
                    break;
                case 2:
                    Gold += 300;
                    GrantXp(250);
                    break;
                case 3:
                    Gold += 200;
                    GrantXp(200);
                    break;
                case 4:
                    Diamonds += 250;
                    GrantXp(250);
                    break;
                case 5:
                    Gold += 500;
                    Diamonds += 300;
                    GrantXp(400);
                    UnlockTitle("sky_conqueror", "Gökyüzü Fatihi", 420);
                    if (ActiveCompanion != null && ActiveCompanion.grade < CompanionGrade.BPlus)
                    {
                        ActiveCompanion.grade = CompanionGrade.BPlus;
                        CompanionUpdated?.Invoke(ActiveCompanion);
                    }
                    break;
                case 6:
                    Gold += 1000;
                    Diamonds += 500;
                    GrantXp(600);
                    UnlockTitle("aura_legend", "Aura Efsanesi", 600);
                    break;
            }
            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
        }

        public QuestData GetCurrentActiveQuest()
        {
            return MandatoryQuests.FirstOrDefault(q => !q.isCompleted);
        }

        public void UnlockTitle(string titleId, string titleName, int cpBonus)
        {
            if (EarnedTitles.Any(t => t.id == titleId)) return;
            EarnedTitles.Add(new TitleEntry(titleId, titleName, cpBonus));
            EggUpdated?.Invoke();
            MarkDirty();
        }

        public string ToggleTitleSlot(string titleId)
        {
            if (ActiveTitles.Contains(titleId))
            {
                ActiveTitles.Remove(titleId);
                CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
                MarkDirty();
                return "Unvan pasif yuvadan çıkarıldı.";
            }
            if (ActiveTitles.Count >= MaxActiveTitleSlots)
            {
                return $"Aktif Rezonans Yuvası dolu! (Maks: {MaxActiveTitleSlots})";
            }
            if (!EarnedTitles.Any(t => t.id == titleId))
            {
                return "Bu unvan henüz kazanılmadı.";
            }
            ActiveTitles.Add(titleId);
            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
            MarkDirty();
            return "Unvan aktif rezonans yuvasına takıldı!";
        }

        public int GetEquippedCount()
        {
            return EquippedSlots.Values.Count(v => !string.IsNullOrEmpty(v) && v != "Boş");
        }

        public int GetEquippedGearCpTotal()
        {
            int total = 0;
            foreach (var kv in EquippedSlots)
            {
                if (string.IsNullOrEmpty(kv.Value) || kv.Value == "Boş") continue;
                if (EquippedGear.TryGetValue(kv.Key, out var entry) && entry.cpBonus > 0)
                    total += entry.cpBonus;
                else
                    total += 120;
            }
            return total;
        }

        public int GetEquippedSlotCp(string slotName)
        {
            if (string.IsNullOrEmpty(slotName)) return 0;
            if (EquippedSlots.TryGetValue(slotName, out var name) && !string.IsNullOrEmpty(name) && name != "Boş")
            {
                if (EquippedGear.TryGetValue(slotName, out var entry) && entry.cpBonus > 0)
                    return entry.cpBonus;
                return 120;
            }
            return 0;
        }

        public bool HasSetBonus() => GetEquippedCount() >= 3;

        public float GetAttackMultiplier()
        {
            float setMult = HasSetBonus() ? 1.15f : 1.0f;
            int weaponCp = GetEquippedSlotCp("Silah");
            float weaponMult = 1.0f + Mathf.Clamp(weaponCp / 1000f, 0f, 1.5f);
            return setMult * weaponMult;
        }

        public int GetTotalCombatPower()
        {
            int companionCp = ActiveCompanion != null ? ActiveCompanion.CalculateCombatPower() : 0;
            int gearCp = GetEquippedGearCpTotal() + (HasSetBonus() ? 300 : 0);
            int titleCp = EarnedTitles.Where(t => ActiveTitles.Contains(t.id)).Sum(t => t.cpBonus);
            float synthMult = ActiveEgg != null ? 1.0f + (ActiveEgg.synthesisTier - 1) * 0.25f : 1.0f;
            return (int)(((PlayerLevel * 250) + gearCp + titleCp) * synthMult) + companionCp;
        }

        public void AdvanceEggIncubation(float damageDealtOrTaken)
        {
            if (ActiveEgg == null) return;
            float gain = Mathf.Clamp(damageDealtOrTaken * 0.03f, 0.5f, 12.0f);
            bool hatchedNow = ActiveEgg.AdvanceIncubation(gain);
            if (hatchedNow)
            {
                HatchActiveEggToCompanion();
            }
            EggUpdated?.Invoke();
            MarkDirty();
        }

        public CompanionData HatchActiveEggToCompanion()
        {
            if (ActiveEgg == null) return ActiveCompanion;
            ActiveEgg.isHatched = true;
            ActiveEgg.incubationProgress = 100f;

            CompanionElement el = ActiveEgg.element switch
            {
                AuraElement.HolyGold => CompanionElement.Crystal,
                AuraElement.SporeEmerald => CompanionElement.Earth,
                AuraElement.MutationCrimson => CompanionElement.Fire,
                _ => CompanionElement.Wind
            };

            string compName = ActiveEgg.element switch
            {
                AuraElement.HolyGold => "Güneş Kanadı",
                AuraElement.SporeEmerald => "Zümrüt Ruhu",
                AuraElement.MutationCrimson => "Kızıl Anka",
                _ => "Mavi Bulut-Civciv"
            };

            if (ActiveCompanion == null)
            {
                ActiveCompanion = new CompanionData
                {
                    companionId = $"hatched_{ActiveEgg.eggId}",
                    displayName = compName,
                    species = ActiveEgg.eggName,
                    grade = ActiveEgg.synthesisTier >= 2 ? CompanionGrade.S : CompanionGrade.BPlus,
                    element = el,
                    level = Mathf.Max(1, PlayerLevel),
                    bondPoints = 20,
                    baseAttack = 45 + (ActiveEgg.synthesisTier - 1) * 20,
                    maxHp = 320 + (ActiveEgg.synthesisTier - 1) * 120,
                    currentHp = 320 + (ActiveEgg.synthesisTier - 1) * 120
                };
                NotificationRaised?.Invoke("Yoldaş", $"AURA YUMURTASI ÇATLADI! {compName} [{ActiveCompanion.GetGradeLabel()}] seninle bağlandı! [E] Binek hazır.");
            }
            else
            {
                ActiveCompanion.bondPoints += 35;
                ActiveCompanion.baseAttack += 8;
                NotificationRaised?.Invoke("Yoldaş", $"Yumurta rezonansı {ActiveCompanion.displayName} ile birleşti! (+35 Bağ, +8 Saldırı)");
            }

            CompanionUpdated?.Invoke(ActiveCompanion);
            EggUpdated?.Invoke();
            TriggerAutoSave();
            return ActiveCompanion;
        }

        public void ExtractEssence(string essenceName, int amount = 1)
        {
            if (amount <= 0 || string.IsNullOrEmpty(essenceName)) return;
            AuraEssences[essenceName] = AuraEssences.TryGetValue(essenceName, out int curr) ? curr + amount : amount;
            EggUpdated?.Invoke();
            MarkDirty();
        }

        public string InjectEssenceIntoEgg(string essenceName)
        {
            if (ActiveEgg == null || !AuraEssences.TryGetValue(essenceName, out int qty) || qty <= 0)
            {
                return $"Yetersiz {essenceName}!";
            }

            AuraEssences[essenceName] = qty - 1;
            ActiveEgg.copiedPassive = essenceName;
            if (essenceName == "Yansıtma Özü") ActiveEgg.element = AuraElement.HolyGold;
            else if (essenceName == "Çoğalma Özü") ActiveEgg.element = AuraElement.SporeEmerald;
            else if (essenceName == "Mutasyon Çekirdeği") ActiveEgg.element = AuraElement.MutationCrimson;

            AdvanceEggIncubation(450f);
            return $"{essenceName} yumurtaya enjekte edildi! (Kuluçka ilerledi)";
        }

        public void AddSpareEgg(string name = "Yabani Aura Yumurtası", AuraElement element = AuraElement.SporeEmerald)
        {
            SpareEggs.Add(new AuraEggData
            {
                eggId = $"egg_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                eggName = name,
                element = element,
                isSoulBound = false,
                synthesisTier = 1
            });
            EggUpdated?.Invoke();
            MarkDirty();
        }

        public string SynthesizeEggs()
        {
            if (ActiveEgg == null || SpareEggs.Count == 0)
            {
                return "Sentez için en az 1 yedek yumurta gerekli!";
            }

            SpareEggs.RemoveAt(SpareEggs.Count - 1);
            ActiveEgg.synthesisTier++;
            ActiveEgg.eggName = $"Mutasyonlu Aura Yumurtası T{ActiveEgg.synthesisTier}";
            EggUpdated?.Invoke();
            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
            TriggerAutoSave();
            return $"Sentez Başarılı! Yumurta Kademesi: T{ActiveEgg.synthesisTier}";
        }

        public int GetItemQuantity(string itemId)
        {
            var found = InventoryItems.FirstOrDefault(i => i.id == itemId);
            return found != null ? found.quantity : 0;
        }

        public void AddInventoryItem(string id, string name, string slot, int cpBonus, int quantity = 1, string grade = "")
        {
            if (quantity <= 0 || string.IsNullOrEmpty(id)) return;
            var existing = InventoryItems.FirstOrDefault(i => i.id == id);
            if (existing != null)
            {
                existing.quantity += quantity;
            }
            else
            {
                InventoryItems.Add(new InventoryItem(id, name, slot, cpBonus, quantity, grade));
            }
            InventoryChanged?.Invoke();
            MarkDirty();
        }

        public bool ConsumeInventoryItem(string itemId, int quantity)
        {
            if (quantity <= 0) return false;
            var existing = InventoryItems.FirstOrDefault(i => i.id == itemId);
            if (existing == null || existing.quantity < quantity) return false;

            existing.quantity -= quantity;
            if (existing.quantity <= 0) InventoryItems.Remove(existing);
            InventoryChanged?.Invoke();
            MarkDirty();
            return true;
        }

        public string SellInventoryItem(int index, int quantity = 1)
        {
            if (index < 0 || index >= InventoryItems.Count || quantity <= 0) return "Geçersiz eşya.";
            var item = InventoryItems[index];
            int qty = Mathf.Min(quantity, item.quantity);
            int unitPrice = Systems.MarketSystem.GetSellUnitPrice(item);
            int totalGold = unitPrice * qty;
            string name = item.name;
            if (!ConsumeInventoryItem(item.id, qty)) return "Eşya satılamadı.";
            AddGold(totalGold);
            return $"{name} (x{qty}) satıldı (+{totalGold} Altın).";
        }

        public string UseOrEquipItem(int index)
        {
            if (index < 0 || index >= InventoryItems.Count) return string.Empty;
            var item = InventoryItems[index];

            if (EquippedSlots.ContainsKey(item.slot))
            {
                EquippedSlotEntry prevEntry = EquippedGear.TryGetValue(item.slot, out var e) ? e : null;
                string prevName = EquippedSlots.TryGetValue(item.slot, out var pn) ? pn : "Boş";
                string prevId = (prevEntry != null && !string.IsNullOrEmpty(prevEntry.itemId))
                    ? prevEntry.itemId
                    : $"gear_{prevName.ToLowerInvariant().Replace(' ', '_')}";
                int prevCp = prevEntry != null && prevEntry.cpBonus > 0 ? prevEntry.cpBonus : 120;
                string prevGrade = prevEntry != null && !string.IsNullOrEmpty(prevEntry.grade) ? prevEntry.grade : "B";

                SetEquippedInternal(item.slot, item.name, item.id, item.cpBonus, item.grade);
                ConsumeInventoryItem(item.id, 1);

                if (!string.IsNullOrEmpty(prevName) && prevName != "Boş")
                {
                    AddInventoryItem(prevId, prevName, item.slot, prevCp, 1, prevGrade);
                }
                InventoryChanged?.Invoke();
                CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
                TriggerAutoSave();
                return $"{item.name} (+{item.cpBonus} CP) → {item.slot} yuvasına kuşanıldı.";
            }

            if (item.id == "ancient_energy_potion")
            {
                ConsumeInventoryItem(item.id, 1);
                PlayerRestoreRequested?.Invoke(450f, 55f);
                return "Kadim Enerji İksiri içildi! (+450 HP, +55 SP)";
            }

            if (item.id == "companion_treat")
            {
                if (ActiveCompanion == null)
                {
                    return "Önce [K] Yumurta ekranından bir yoldaş çıkarın veya bağlayın.";
                }
                ActiveCompanion.bondPoints += 25;
                ConsumeInventoryItem(item.id, 1);
                CompanionUpdated?.Invoke(ActiveCompanion);
                return $"{ActiveCompanion.displayName} ödül mamasını yedi! (+25 Bağ Puanı)";
            }

            if (item.id == "growth_potion")
            {
                ConsumeInventoryItem(item.id, 1);
                GrantXp(120);
                return "Büyüme İksiri içildi! (+120 XP)";
            }

            return "Malzeme: Üretim (Zanaat [C]) ekranında kullanılır.";
        }

        public string UnequipSlot(string slotName)
        {
            if (!EquippedSlots.TryGetValue(slotName, out string current) || string.IsNullOrEmpty(current) || current == "Boş")
            {
                return $"{slotName} yuvası zaten boş.";
            }

            EquippedSlotEntry prevEntry = EquippedGear.TryGetValue(slotName, out var e) ? e : null;
            string restoreId = (prevEntry != null && !string.IsNullOrEmpty(prevEntry.itemId))
                ? prevEntry.itemId
                : $"gear_{current.ToLowerInvariant().Replace(' ', '_')}";
            int restoreCp = (prevEntry != null && prevEntry.cpBonus > 0) ? prevEntry.cpBonus : 120;
            string restoreGrade = (prevEntry != null && !string.IsNullOrEmpty(prevEntry.grade)) ? prevEntry.grade : "B";

            SetEquippedInternal(slotName, "Boş", "", 0, "B");
            AddInventoryItem(restoreId, current, slotName, restoreCp, 1, restoreGrade);
            InventoryChanged?.Invoke();
            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
            TriggerAutoSave();
            return $"{current} ({slotName}) çıkarıldı ve envantere eklendi.";
        }

        public SaveData ExportSaveData()
        {
            var data = new SaveData
            {
                schemaVersion = SaveSystem.CurrentSchemaVersion,
                playerName = PlayerName,
                playerLevel = PlayerLevel,
                playerXp = PlayerXp,
                xpToNext = XpToNext,
                gold = Gold,
                diamonds = Diamonds,
                starDust = StarDust,
                storyIntroShown = StoryIntroShown,
                combatMode = CombatMode,
                maxActiveTitleSlots = MaxActiveTitleSlots,
                altarPityCount = AltarPityCount,
                activeCompanion = ActiveCompanion,
                activeClass = ActiveClass,
                unlockedClassIds = new List<string>(UnlockedClassIds),
                activeEgg = ActiveEgg,
                spareEggs = new List<AuraEggData>(SpareEggs),
                quests = new List<QuestData>(MandatoryQuests),
                inventory = new List<InventoryItem>(InventoryItems),
                equippedSlots = EquippedSlots.Select(kv =>
                {
                    EquippedGear.TryGetValue(kv.Key, out var entry);
                    return new EquippedSlotEntry(
                        kv.Key,
                        kv.Value,
                        entry != null ? entry.itemId : "",
                        entry != null ? entry.cpBonus : 0,
                        entry != null && !string.IsNullOrEmpty(entry.grade) ? entry.grade : "B");
                }).ToList(),
                essences = AuraEssences.Select(kv => new EssenceEntry(kv.Key, kv.Value)).ToList(),
                earnedTitles = new List<TitleEntry>(EarnedTitles),
                activeTitles = new List<string>(ActiveTitles),
                unlockedSystems = UnlockedSystems.Where(kv => kv.Value).Select(kv => kv.Key).ToList()
            };
            return data;
        }

        public void ImportSaveData(SaveData data)
        {
            if (data == null) return;

            PlayerName = string.IsNullOrWhiteSpace(data.playerName) ? "AuraMuhafizi" : data.playerName;
            PlayerLevel = Mathf.Max(1, data.playerLevel);
            PlayerXp = Mathf.Max(0, data.playerXp);
            XpToNext = Mathf.Max(100, data.xpToNext);
            Gold = Mathf.Max(0, data.gold);
            Diamonds = Mathf.Max(0, data.diamonds);
            StarDust = Mathf.Max(0, data.starDust);
            StoryIntroShown = data.storyIntroShown;
            CombatMode = data.combatMode;
            MaxActiveTitleSlots = Mathf.Clamp(data.maxActiveTitleSlots, 5, 15);
            AltarPityCount = Mathf.Max(0, data.altarPityCount);

            ActiveCompanion = data.activeCompanion;
            ActiveClass = data.activeClass ?? CreateDefaultWarriorClass();
            UnlockedClassIds.Clear();
            if (data.unlockedClassIds != null && data.unlockedClassIds.Count > 0)
                UnlockedClassIds.AddRange(data.unlockedClassIds);
            if (!UnlockedClassIds.Contains(ActiveClass.classId))
                UnlockedClassIds.Add(ActiveClass.classId);

            ActiveEgg = data.activeEgg;

            SpareEggs.Clear();
            if (data.spareEggs != null) SpareEggs.AddRange(data.spareEggs);

            if (data.quests != null && data.quests.Count > 0)
            {
                MandatoryQuests.Clear();
                MandatoryQuests.AddRange(data.quests);
            }

            InventoryItems.Clear();
            if (data.inventory != null) InventoryItems.AddRange(data.inventory);

            if (data.equippedSlots != null && data.equippedSlots.Count > 0)
            {
                EquippedSlots.Clear();
                EquippedGear.Clear();
                foreach (var entry in data.equippedSlots)
                {
                    int cp = entry.cpBonus > 0 ? entry.cpBonus : (entry.itemName != "Boş" ? 120 : 0);
                    SetEquippedInternal(entry.slotName, entry.itemName, entry.itemId ?? "", cp, string.IsNullOrEmpty(entry.grade) ? "B" : entry.grade);
                }
            }

            if (data.essences != null && data.essences.Count > 0)
            {
                AuraEssences.Clear();
                foreach (var entry in data.essences)
                    AuraEssences[entry.essenceName] = entry.amount;
            }

            if (data.earnedTitles != null && data.earnedTitles.Count > 0)
            {
                EarnedTitles.Clear();
                EarnedTitles.AddRange(data.earnedTitles);
            }

            ActiveTitles.Clear();
            if (data.activeTitles != null) ActiveTitles.AddRange(data.activeTitles);

            InitUnlockedSystems();
            if (data.unlockedSystems != null)
            {
                foreach (var key in data.unlockedSystems)
                    UnlockedSystems[key] = true;
            }

            CurrencyChanged?.Invoke(Gold, Diamonds, StarDust);
            ClassChanged?.Invoke(ActiveClass);
            if (ActiveCompanion != null) CompanionUpdated?.Invoke(ActiveCompanion);
            InventoryChanged?.Invoke();
            EggUpdated?.Invoke();
            CombatModeChanged?.Invoke(CombatMode);
        }

        public bool SaveNow(string customFullPath = null)
        {
            HasPendingSave = false;
            return SaveSystem.Save(ExportSaveData(), customFullPath ?? CustomSavePath);
        }

        public void FlushPendingSave()
        {
            if (AutoSaveEnabled && HasPendingSave)
            {
                SaveNow();
            }
        }

        public bool LoadNow(out string statusMessage, string customFullPath = null)
        {
            var data = SaveSystem.Load(out statusMessage, customFullPath ?? CustomSavePath);
            if (data == null) return false;
            ImportSaveData(data);
            return true;
        }

        private void MarkDirty()
        {
            if (AutoSaveEnabled) HasPendingSave = true;
        }

        private void TriggerAutoSave()
        {
            if (AutoSaveEnabled)
            {
                SaveNow();
            }
        }
    }
}
