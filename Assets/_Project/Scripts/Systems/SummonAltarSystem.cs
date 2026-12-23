using System;
using System.Collections.Generic;
using System.Linq;
using AuraWorld.Core;
using AuraWorld.Data;

namespace AuraWorld.Systems
{
    /// <summary>
    /// Sınıf Seçimi & Çağrı Sunağı (Oranlar: Temel %76, Nadir %18, Destansı %5, Mistik %1).
    /// Pity garanti sistemi (10 çağrıda Destansı+, 50 çağrıda Mistik) ve sınıf koleksiyonu destekler.
    /// </summary>
    public static class SummonAltarSystem
    {
        public const int SingleCostGold = 100;
        public const int TenCostDiamonds = 1000;
        public const int EpicPityLimit = 10;
        public const int MythicPityLimit = 50;

        private static readonly System.Random DefaultRng = new System.Random();

        private static readonly Dictionary<ClassRarity, ClassData[]> ClassPool = new Dictionary<ClassRarity, ClassData[]>
        {
            [ClassRarity.Common] = new[]
            {
                Make("warrior", "Savaşçı", "Warrior", ClassRarity.Common, "Düşman dikkatini üstüne çeker ve kalkan açar.",
                    new[] { "Kalkan Duvarı", "Alev Kalkanı", "Dikkat Çekme", "Savaş Narası" },
                    new[] { "shield_wall", "flame_shield", "water_vortex", "star_crystal" }),
                Make("archer", "Okçu", "Archer", ClassRarity.Common, "Uzaktan işaret atışıyla yoldaşın kritik şansını artırır.",
                    new[] { "İşaret Atışı", "Rüzgar Oku", "Kritik Odak", "Yağmur Yaylımı" },
                    new[] { "mark_target", "water_vortex", "star_crystal", "shield_wall" }),
                Make("mage", "Büyücü", "Mage", ClassRarity.Common, "Alan kontrolü ve element kalkanı sağlar.",
                    new[] { "Element Kalkanı", "Buz Halkası", "Su Girdabı", "Mana Akışı" },
                    new[] { "shield_wall", "water_vortex", "water_vortex", "star_crystal" }),
                Make("assassin", "Suikastçı", "Assassin", ClassRarity.Common, "Düşman zırhını kırarak yoldaşa açık alan yaratır.",
                    new[] { "Zırh Kırma", "Gölge Adımı", "Zehirli Bıçak", "Ölümcül Açık" },
                    new[] { "mark_target", "flame_shield", "water_vortex", "star_crystal" })
            },
            [ClassRarity.Rare] = new[]
            {
                Make("runesmith", "Rün Demircisi", "Runesmith", ClassRarity.Rare, "Savaş ortasında yoldaşın saldırılarına geçici element büyüsü işler.",
                    new[] { "Ateş Rünü", "Buz Rünü", "Örs Darbesi", "Rün Kalkanı" },
                    new[] { "flame_shield", "water_vortex", "star_crystal", "shield_wall" }),
                Make("wind_bard", "Rüzgar Ozanı", "Wind Bard", ClassRarity.Rare, "Çaldığı melodilerle yoldaşın saldırı hızını ve enerjisini doldurur.",
                    new[] { "Hız Melodisi", "Enerji Akoru", "Fırtına Notaları", "Koro Kalkanı" },
                    new[] { "water_vortex", "star_crystal", "water_vortex", "shield_wall" }),
                Make("shadow_hunter", "Gölge Avcısı", "Shadow Hunter", ClassRarity.Rare, "Hedefi işaretleyip yoldaşın gölge takip hasarını artırır.",
                    new[] { "Gölge İzi", "Karanlık Tuzak", "Avcı İşareti", "Gece Perdesi" },
                    new[] { "mark_target", "star_crystal", "flame_shield", "shield_wall" })
            },
            [ClassRarity.Epic] = new[]
            {
                Make("time_keeper", "Zaman Bekçisi", "Time Keeper", ClassRarity.Epic, "Düşmanları yavaşlatır ve yoldaşın yetenek bekleme sürelerini sıfırlar.",
                    new[] { "Zaman Yavaşlatma", "Bekleme Sıfırlama", "Kronos Mührü", "Zaman Kayması" },
                    new[] { "water_vortex", "star_crystal", "shield_wall", "mark_target" }),
                Make("spirit_shaman", "Ruh Şamanı", "Spirit Shaman", ClassRarity.Epic, "Yoldaşla can havuzunu birleştirip ölümcül darbeleri paylaşır.",
                    new[] { "Ruh Bağı", "Can Paylaşımı", "Totem Koruması", "Ataların Çağrısı" },
                    new[] { "shield_wall", "water_vortex", "flame_shield", "star_crystal" }),
                Make("dragon_knight", "Ejder Şövalyesi", "Dragon Knight", ClassRarity.Epic, "Yoldaşa ejder aurası ve ağır zırh delme desteği verir.",
                    new[] { "Ejder Aurası", "Pullu Kalkan", "Zırh Delen Mızrak", "Ejder Kükremesi" },
                    new[] { "flame_shield", "shield_wall", "mark_target", "star_crystal" })
            },
            [ClassRarity.Mythic] = new[]
            {
                Make("star_architect", "Yıldız Mimarı", "Star Architect", ClassRarity.Mythic, "Savaş alanına enerji kristalleri ve destek kuleleri inşa ederek yoldaşını durdurulamaz bir güce ulaştırır.",
                    new[] { "Enerji Kristali", "Destek Kulesi", "Yıldız Kalkanı", "Galaktik Rezonans" },
                    new[] { "star_crystal", "mark_target", "shield_wall", "water_vortex" }),
                Make("void_sovereign", "Hiçlik Hükümdarı", "Void Sovereign", ClassRarity.Mythic, "Hiçlik yarıkları açarak düşman savunmasını sıfırlar ve yoldaş kombolarını katlar.",
                    new[] { "Hiçlik Yarığı", "Savunma Sıfırlama", "Karanlık Çekim", "Hiçlik Çöküşü" },
                    new[] { "star_crystal", "flame_shield", "water_vortex", "mark_target" })
            }
        };

        public static List<ClassData> GetAllClasses()
        {
            var list = new List<ClassData>();
            foreach (var kv in ClassPool)
            {
                foreach (var c in kv.Value) list.Add(Clone(c));
            }
            return list;
        }

        public static ClassData FindById(string classId)
        {
            foreach (var kv in ClassPool)
            {
                var hit = kv.Value.FirstOrDefault(c => c.classId == classId);
                if (hit != null) return Clone(hit);
            }
            return null;
        }

        public static ClassData RollSingle(Func<double> nextDouble = null, ClassRarity? forcedMinRarity = null)
        {
            double roll = (nextDouble != null ? nextDouble() : DefaultRng.NextDouble()) * 100.0;
            ClassRarity rarity = roll < 1.0 ? ClassRarity.Mythic
                : roll < 6.0 ? ClassRarity.Epic
                : roll < 24.0 ? ClassRarity.Rare
                : ClassRarity.Common;

            if (forcedMinRarity.HasValue && rarity < forcedMinRarity.Value)
                rarity = forcedMinRarity.Value;

            var candidates = ClassPool[rarity];
            int idx = (int)Math.Floor((nextDouble != null ? nextDouble() : DefaultRng.NextDouble()) * candidates.Length);
            if (idx >= candidates.Length) idx = candidates.Length - 1;
            if (idx < 0) idx = 0;

            return Clone(candidates[idx]);
        }

        public static ClassData SummonOnce(GameState state, Func<double> nextDouble = null)
        {
            if (state == null || !state.SpendGold(SingleCostGold)) return null;
            ClassRarity? guarantee = (state.AltarPityCount + 1 >= MythicPityLimit)
                ? ClassRarity.Mythic
                : ((state.AltarPityCount + 1) % EpicPityLimit == 0 ? ClassRarity.Epic : (ClassRarity?)null);

            var result = RollSingle(nextDouble, guarantee);
            state.RecordAltarPull(result);
            state.SetActiveClass(result);
            state.CompleteQuestChapter(4);
            return result;
        }

        public static List<ClassData> SummonTen(GameState state, Func<double> nextDouble = null)
        {
            var results = new List<ClassData>();
            if (state == null || !state.SpendDiamonds(TenCostDiamonds)) return results;

            for (int i = 0; i < 10; i++)
            {
                ClassRarity? guarantee = null;
                if (state.AltarPityCount + 1 >= MythicPityLimit) guarantee = ClassRarity.Mythic;
                else if (i == 9 && !results.Any(r => r.rarity >= ClassRarity.Epic)) guarantee = ClassRarity.Epic;

                var pull = RollSingle(nextDouble, guarantee);
                state.RecordAltarPull(pull);
                results.Add(pull);
            }

            var best = results[0];
            for (int i = 1; i < results.Count; i++)
            {
                if (results[i].rarity > best.rarity) best = results[i];
            }

            state.SetActiveClass(best);
            state.CompleteQuestChapter(4);
            return results;
        }

        private static ClassData Make(
            string id, string tr, string en, ClassRarity rarity, string role, string[] skills, string[] tags)
        {
            return new ClassData
            {
                classId = id,
                displayName = tr,
                englishName = en,
                rarity = rarity,
                supportRoleDesc = role,
                activeSkills = new List<string>(skills),
                skillTags = new List<string>(tags)
            };
        }

        private static ClassData Clone(ClassData src)
        {
            return new ClassData
            {
                classId = src.classId,
                displayName = src.displayName,
                englishName = src.englishName,
                rarity = src.rarity,
                supportRoleDesc = src.supportRoleDesc,
                activeSkills = new List<string>(src.activeSkills),
                skillTags = new List<string>(src.skillTags)
            };
        }
    }
}
