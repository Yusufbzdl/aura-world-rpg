using System;
using System.Collections.Generic;
using AuraWorld.Data;
using UnityEngine;

namespace AuraWorld.Systems
{
    [Serializable]
    public class RaceDefinition
    {
        public RaceId id;
        public string displayName;
        public string heightRange;
        public string appearance;
        public string bonusLabel;
        public float xpBonusPct;
        public float gatherBonusPct;
        public float smithBonusPct;
        public float fishBonusPct;
        public Color skinTint;
    }

    [Serializable]
    public class SkillDefinition
    {
        public int slot; // 1..8
        public string id;
        public string name;
        public float cooldown;
        public float manaCost;
        public float powerMult;
        public float radius;
        public bool isHeal;
        public bool isShield;
        public bool isBackstab;
        public string vfxTag;
    }

    [Serializable]
    public class HeroClassDefinition
    {
        public HeroClassId id;
        public string displayName;
        public string role;
        public string weaponDesc;
        public string stanceDesc;
        public Color accentColor;
        public List<SkillDefinition> skills = new List<SkillDefinition>();
    }

    [Serializable]
    public class EggFoodDefinition
    {
        public string id;
        public string name;
        public YoldasElement element;
        public int elementGain;
        public string sourceDesc;
        public Color tint;
    }

    [Serializable]
    public class EggBoosterDefinition
    {
        public string id;
        public string name;
        public string sourceDesc;
        public string effectDesc;
        public int maxUses;
        public int effortGain;
        public float timeReducePct;
        public bool unlocksHybrid;
    }

    [Serializable]
    public class YoldasSpeciesDefinition
    {
        public string id;
        public string name;
        public YoldasElement element;
        public YoldasRarity rarity;
        public bool canFly;
        public Color primaryColor;
        public Color accentColor;
    }

    [Serializable]
    public class RegionDefinition
    {
        public RegionId id;
        public string name;
        public int chapter;
        public string levelRange;
        public string mobsDesc;
        public string bossName;
        public string bossTactic;
        public Color ambientColor;
        public Color fogColor;
        public bool hasDecayOverlay;
    }

    /// <summary>
    /// KABUK YEMİNİ v1.0 PDF Tasarım Dokümanı tek doğruluk kaynağı kataloğu:
    /// 4 Irk, 5 Sınıf (her biri 8 yetenek), 5 Element × 4 Nadirlik = 20 Yoldaş türü,
    /// 5 Besin, 4 Takviye ve 6 Bölge/Patron tanımı.
    /// </summary>
    public static class KabukYeminiCatalog
    {
        public static readonly IReadOnlyList<RaceDefinition> Races = new List<RaceDefinition>
        {
            new RaceDefinition
            {
                id = RaceId.Insan, displayName = "İnsan", heightRange = "160–190 cm",
                appearance = "Dengeli yapı; çeşitli ten/saç renkleri, yara izi ve sakal seçenekleri.",
                bonusLabel = "Görev deneyimi +%3", xpBonusPct = 0.03f,
                skinTint = new Color(0.86f, 0.72f, 0.60f)
            },
            new RaceDefinition
            {
                id = RaceId.Filiz, displayName = "Filiz", heightRange = "155–185 cm",
                appearance = "İnce ve uzun; yaprak saçlar, ağaç kabuğu desenleri, sivri kulaklar.",
                bonusLabel = "Toplayıcılık +%5", gatherBonusPct = 0.05f,
                skinTint = new Color(0.60f, 0.78f, 0.56f)
            },
            new RaceDefinition
            {
                id = RaceId.Korlu, displayName = "Korlu", heightRange = "170–200 cm",
                appearance = "İri yapı; kızıl-bronz ten, küçük boynuzlar, kor gibi parlayan gözler.",
                bonusLabel = "Demircilik +%5", smithBonusPct = 0.05f,
                skinTint = new Color(0.76f, 0.44f, 0.34f)
            },
            new RaceDefinition
            {
                id = RaceId.Medli, displayName = "Medli", heightRange = "160–185 cm",
                appearance = "Atletik yapı; mavi-gri ten, yanaklarda pullar, su altında uzun nefes.",
                bonusLabel = "Balıkçılık +%5 & Uzun Nefes", fishBonusPct = 0.05f,
                skinTint = new Color(0.50f, 0.68f, 0.78f)
            }
        };

        public static readonly IReadOnlyList<HeroClassDefinition> Classes = new List<HeroClassDefinition>
        {
            new HeroClassDefinition
            {
                id = HeroClassId.Muhafiz, displayName = "Muhafız", role = "Tank",
                weaponDesc = "Kalkan & Kılıç", stanceDesc = "Ağır ve sağlam duruş",
                accentColor = new Color(0.24f, 0.60f, 0.96f),
                skills = new List<SkillDefinition>
                {
                    Sk(1, "shield_strike", "Kalkan Darbesi", 2.5f, 10, 1.15f, 3.6f, "shield_wall"),
                    Sk(2, "shield_wall", "Kalkan Duvarı", 7.0f, 20, 0f, 3.0f, "shield_wall", isShield: true),
                    Sk(3, "taunt_shout", "Meydan Okuma", 8.0f, 18, 0.8f, 7.0f, "flame_shield"),
                    Sk(4, "cleave", "Geniş Biçiş", 4.5f, 16, 1.5f, 4.2f, "flame_shield"),
                    Sk(5, "iron_resolve", "Demir İrade", 12.0f, 25, 0f, 2.5f, "star_crystal", isHeal: true),
                    Sk(6, "charge", "Kalkan Atılışı", 6.5f, 18, 1.35f, 4.0f, "water_vortex"),
                    Sk(7, "oath_slam", "Yemin Çarpışı", 9.0f, 28, 1.9f, 5.2f, "star_crystal"),
                    Sk(8, "bastion", "Kabuk Kalesi", 16.0f, 35, 0f, 4.5f, "shield_wall", isShield: true)
                }
            },
            new HeroClassDefinition
            {
                id = HeroClassId.GolgeAvci, displayName = "Gölge Avcı", role = "Yakın Hasar",
                weaponDesc = "Çift Hançer", stanceDesc = "Alçak ve çevik duruş",
                accentColor = new Color(0.76f, 0.24f, 0.34f),
                skills = new List<SkillDefinition>
                {
                    Sk(1, "twin_cut", "Çift Kesik", 2.0f, 10, 1.25f, 3.2f, "mark_target"),
                    Sk(2, "backstab", "Arkadan Vuruş", 4.5f, 18, 2.35f, 3.4f, "mark_target", isBackstab: true),
                    Sk(3, "stealth", "Görünmezlik", 11.0f, 24, 0f, 2.5f, "water_vortex", isShield: true),
                    Sk(4, "shadow_step", "Gölge Adımı", 5.5f, 15, 1.1f, 3.8f, "star_crystal"),
                    Sk(5, "poison_blade", "Zehirli Bıçak", 6.0f, 16, 1.6f, 3.4f, "mark_target"),
                    Sk(6, "fan_daggers", "Hançer Yelpazesi", 7.0f, 22, 1.45f, 5.2f, "flame_shield"),
                    Sk(7, "rupture", "Zırh Yaran", 8.5f, 25, 2.0f, 3.8f, "mark_target", isBackstab: true),
                    Sk(8, "eclipse", "Alaca İnfaz", 15.0f, 35, 2.8f, 4.8f, "star_crystal")
                }
            },
            new HeroClassDefinition
            {
                id = HeroClassId.Okcu, displayName = "Okçu", role = "Uzak Hasar",
                weaponDesc = "Yay & Sadak", stanceDesc = "Odaklanmış nişancı duruşu",
                accentColor = new Color(0.28f, 0.78f, 0.44f),
                skills = new List<SkillDefinition>
                {
                    Sk(1, "swift_arrow", "Seri Ok", 1.8f, 8, 1.15f, 8.0f, "water_vortex"),
                    Sk(2, "arrow_rain", "Ok Yağmuru", 6.5f, 24, 1.85f, 7.5f, "mark_target"),
                    Sk(3, "trap", "Kök Tuzağı", 8.0f, 18, 1.2f, 5.0f, "shield_wall"),
                    Sk(4, "mark", "Avcı İşareti", 7.0f, 15, 0.9f, 9.0f, "mark_target"),
                    Sk(5, "wind_shot", "Yel Oku", 4.5f, 14, 1.55f, 9.5f, "water_vortex"),
                    Sk(6, "pierce", "Delici Atış", 6.0f, 20, 1.95f, 10.0f, "star_crystal"),
                    Sk(7, "leap_back", "Geri Sıçrama", 7.5f, 16, 1.0f, 4.0f, "water_vortex", isShield: true),
                    Sk(8, "sky_volley", "Gökyüzü Yaylımı", 14.0f, 34, 2.6f, 8.5f, "star_crystal")
                }
            },
            new HeroClassDefinition
            {
                id = HeroClassId.Buyucu, displayName = "Büyücü", role = "Alan Hasarı",
                weaponDesc = "Element Asası", stanceDesc = "Dik ve sakin duruş",
                accentColor = new Color(0.62f, 0.36f, 0.98f),
                skills = new List<SkillDefinition>
                {
                    Sk(1, "fireball", "Ateş Topu", 2.8f, 14, 1.5f, 6.5f, "flame_shield"),
                    Sk(2, "frost_ring", "Buz Halkası", 6.0f, 22, 1.35f, 6.0f, "water_vortex"),
                    Sk(3, "arcane_bolt", "Ysera Oku", 2.2f, 10, 1.2f, 7.5f, "star_crystal"),
                    Sk(4, "ember_wave", "Kor Dalgası", 7.5f, 26, 1.85f, 6.5f, "flame_shield"),
                    Sk(5, "mana_shield", "Mana Kalkanı", 10.0f, 20, 0f, 3.0f, "shield_wall", isShield: true),
                    Sk(6, "gale", "Fırtına Vorteksi", 8.5f, 28, 1.95f, 7.0f, "water_vortex"),
                    Sk(7, "meteor", "Akkor Meteor", 12.0f, 36, 2.5f, 7.2f, "flame_shield"),
                    Sk(8, "shell_nova", "Kabuk Patlaması", 16.0f, 42, 3.0f, 8.5f, "star_crystal")
                }
            },
            new HeroClassDefinition
            {
                id = HeroClassId.Sifaci, displayName = "Şifacı", role = "Destek",
                weaponDesc = "Çan & Asa", stanceDesc = "Huzurlu ve dengeli duruş",
                accentColor = new Color(0.96f, 0.78f, 0.30f),
                skills = new List<SkillDefinition>
                {
                    Sk(1, "light_wave", "Işık Dalgası", 3.0f, 14, 0f, 5.5f, "star_crystal", isHeal: true),
                    Sk(2, "bell_smite", "Çan Tınısı", 2.4f, 10, 1.1f, 5.8f, "star_crystal"),
                    Sk(3, "mend_bond", "Bağ Şifası", 5.5f, 18, 0f, 6.0f, "water_vortex", isHeal: true),
                    Sk(4, "purify", "Çürüme Arındırma", 9.0f, 22, 0.6f, 6.5f, "shield_wall", isShield: true),
                    Sk(5, "sanctuary", "Kutsal Alan", 12.0f, 30, 0f, 7.0f, "star_crystal", isHeal: true),
                    Sk(6, "sun_beam", "Güneş Huzmesi", 6.5f, 20, 1.55f, 6.0f, "flame_shield"),
                    Sk(7, "guardian_hymn", "Muhafız İlahisi", 11.0f, 28, 0f, 6.5f, "shield_wall", isShield: true),
                    Sk(8, "revive_oath", "Diriltme Yemini", 20.0f, 40, 0f, 7.5f, "star_crystal", isHeal: true)
                }
            }
        };

        public static readonly IReadOnlyList<EggFoodDefinition> EggFoods = new List<EggFoodDefinition>
        {
            new EggFoodDefinition { id = "kor_biberi", name = "Kor Biberi", element = YoldasElement.Ates, elementGain = 8, sourceDesc = "Çöl, volkan böcekleri", tint = new Color(0.98f, 0.36f, 0.16f) },
            new EggFoodDefinition { id = "ay_yosunu", name = "Ay Yosunu", element = YoldasElement.Su, elementGain = 8, sourceDesc = "Balık tutma (Kıyıköy)", tint = new Color(0.20f, 0.78f, 0.98f) },
            new EggFoodDefinition { id = "kok_mantari", name = "Kök Mantarı", element = YoldasElement.Toprak, elementGain = 8, sourceDesc = "Toplayıcılık (Yeşilorman)", tint = new Color(0.32f, 0.78f, 0.40f) },
            new EggFoodDefinition { id = "bulut_meyvesi", name = "Bulut Meyvesi", element = YoldasElement.Hava, elementGain = 8, sourceDesc = "Yüksek tepeler", tint = new Color(0.76f, 0.90f, 1.0f) },
            new EggFoodDefinition { id = "alaca_bal", name = "Alaca Bal", element = YoldasElement.Alaca, elementGain = 8, sourceDesc = "Gece etkinlikleri", tint = new Color(0.78f, 0.44f, 0.98f) }
        };

        public static readonly IReadOnlyList<EggBoosterDefinition> EggBoosters = new List<EggBoosterDefinition>
        {
            new EggBoosterDefinition { id = "isi_tasi", name = "Isı Taşı", sourceDesc = "Günlük görev", effectDesc = "Kuluçka süresi %10 kısalır", maxUses = 5, timeReducePct = 0.10f },
            new EggBoosterDefinition { id = "kabuk_cilasi", name = "Kabuk Cilası", sourceDesc = "Zanaat", effectDesc = "+5 Emek Puanı (maks. 2 kez)", maxUses = 2, effortGain = 5 },
            new EggBoosterDefinition { id = "kadim_toz", name = "Kadim Toz", sourceDesc = "Zindan sonu", effectDesc = "+10 Emek Puanı (1 kez)", maxUses = 1, effortGain = 10 },
            new EggBoosterDefinition { id = "denge_tilsimi", name = "Denge Tılsımı", sourceDesc = "Nadir görev", effectDesc = "Melez tür çıkma şansı açar", maxUses = 1, unlocksHybrid = true }
        };

        public static readonly IReadOnlyList<YoldasSpeciesDefinition> YoldasSpecies = new List<YoldasSpeciesDefinition>
        {
            // Ateş (Kor)
            Sp("kor_tilkisi", "Kor Tilkisi", YoldasElement.Ates, YoldasRarity.Siradan, false, new Color(0.95f, 0.42f, 0.18f), new Color(1f, 0.78f, 0.3f)),
            Sp("lav_kaplani", "Lav Kaplanı", YoldasElement.Ates, YoldasRarity.Nadir, false, new Color(0.88f, 0.28f, 0.12f), new Color(1f, 0.65f, 0.15f)),
            Sp("alev_grifonu", "Alev Grifonu", YoldasElement.Ates, YoldasRarity.Epik, true, new Color(0.98f, 0.35f, 0.15f), new Color(1f, 0.85f, 0.35f)),
            Sp("gunes_ejderi", "Güneş Ejderi", YoldasElement.Ates, YoldasRarity.Efsanevi, true, new Color(1f, 0.55f, 0.12f), new Color(1f, 0.92f, 0.48f)),
            // Su (Med)
            Sp("dere_semenderi", "Dere Semenderi", YoldasElement.Su, YoldasRarity.Siradan, false, new Color(0.22f, 0.72f, 0.90f), new Color(0.75f, 0.95f, 1f)),
            Sp("inci_kaplumbagasi", "İnci Kaplumbağası", YoldasElement.Su, YoldasRarity.Nadir, false, new Color(0.18f, 0.58f, 0.82f), new Color(0.92f, 0.96f, 1f)),
            Sp("sis_yilani", "Sis Yılanı", YoldasElement.Su, YoldasRarity.Epik, true, new Color(0.26f, 0.82f, 0.95f), new Color(0.82f, 0.96f, 1f)),
            Sp("okyanus_leviathani", "Okyanus Leviathanı", YoldasElement.Su, YoldasRarity.Efsanevi, true, new Color(0.08f, 0.42f, 0.78f), new Color(0.32f, 0.92f, 1f)),
            // Toprak (Kök)
            Sp("yosun_ayisi", "Yosun Ayısı", YoldasElement.Toprak, YoldasRarity.Siradan, false, new Color(0.34f, 0.62f, 0.32f), new Color(0.65f, 0.88f, 0.42f)),
            Sp("kristal_geyik", "Kristal Geyik", YoldasElement.Toprak, YoldasRarity.Nadir, false, new Color(0.28f, 0.70f, 0.48f), new Color(0.45f, 0.98f, 0.82f)),
            Sp("dag_golemi", "Dağ Golemi", YoldasElement.Toprak, YoldasRarity.Epik, false, new Color(0.48f, 0.46f, 0.42f), new Color(0.45f, 0.92f, 0.52f)),
            Sp("dunya_ejderi", "Dünya Ejderi", YoldasElement.Toprak, YoldasRarity.Efsanevi, true, new Color(0.22f, 0.56f, 0.28f), new Color(0.94f, 0.78f, 0.28f)),
            // Hava (Yel)
            Sp("ruzgar_kusu", "Rüzgar Kuşu", YoldasElement.Hava, YoldasRarity.Siradan, true, new Color(0.64f, 0.88f, 0.98f), new Color(0.95f, 0.98f, 1f)),
            Sp("firtina_sahini", "Fırtına Şahini", YoldasElement.Hava, YoldasRarity.Nadir, true, new Color(0.42f, 0.76f, 0.96f), new Color(0.96f, 0.88f, 0.38f)),
            Sp("bulut_vasagi", "Bulut Vaşağı", YoldasElement.Hava, YoldasRarity.Epik, false, new Color(0.76f, 0.86f, 0.98f), new Color(0.38f, 0.92f, 1f)),
            Sp("gok_ejderi", "Gök Ejderi", YoldasElement.Hava, YoldasRarity.Efsanevi, true, new Color(0.32f, 0.82f, 1f), new Color(1f, 0.94f, 0.60f)),
            // Alaca (Işık/Gölge)
            Sp("alaca_kedi", "Alaca Kedi", YoldasElement.Alaca, YoldasRarity.Siradan, false, new Color(0.48f, 0.32f, 0.72f), new Color(0.98f, 0.82f, 0.42f)),
            Sp("ay_kurdu", "Ay Kurdu", YoldasElement.Alaca, YoldasRarity.Nadir, false, new Color(0.38f, 0.34f, 0.62f), new Color(0.76f, 0.86f, 1f)),
            Sp("yildiz_ati", "Yıldız Atı", YoldasElement.Alaca, YoldasRarity.Epik, true, new Color(0.28f, 0.22f, 0.56f), new Color(0.95f, 0.84f, 0.48f)),
            Sp("anka", "Anka", YoldasElement.Alaca, YoldasRarity.Efsanevi, true, new Color(0.92f, 0.36f, 0.62f), new Color(1f, 0.88f, 0.36f))
        };

        public static readonly IReadOnlyList<RegionDefinition> Regions = new List<RegionDefinition>
        {
            new RegionDefinition
            {
                id = RegionId.Kiyikoy, name = "Kıyıköy", chapter = 1, levelRange = "Sv. 1–10",
                mobsDesc = "Yaban Domuzu, Çürümüş Yengeç", bossName = "Dev Kıskaç", bossTactic = "Arkasına geçerek saldır!",
                ambientColor = new Color(0.55f, 0.78f, 0.92f), fogColor = new Color(0.72f, 0.88f, 0.94f), hasDecayOverlay = false
            },
            new RegionDefinition
            {
                id = RegionId.Yesilorman, name = "Yeşilorman", chapter = 2, levelRange = "Sv. 10–20",
                mobsDesc = "Zehirli Mantar, Dikenli Kurt", bossName = "Kök Ana Bozulmuş", bossTactic = "Önce parlayan kökleri yak!",
                ambientColor = new Color(0.32f, 0.58f, 0.42f), fogColor = new Color(0.38f, 0.60f, 0.46f), hasDecayOverlay = true
            },
            new RegionDefinition
            {
                id = RegionId.AkkorColu, name = "Akkor Çölü", chapter = 3, levelRange = "Sv. 20–30",
                mobsDesc = "Akrep, Kum Hortlağı", bossName = "Zincir Bekçisi", bossTactic = "Kor'un zincirlerini kır!",
                ambientColor = new Color(0.92f, 0.68f, 0.42f), fogColor = new Color(0.88f, 0.64f, 0.42f), hasDecayOverlay = false
            },
            new RegionDefinition
            {
                id = RegionId.AksivriDagları, name = "Aksivri Dağları", chapter = 4, levelRange = "Sv. 30–40",
                mobsDesc = "Buz Trolü, Kar Cadısı", bossName = "Donmuş Arşivci", bossTactic = "Ateşlerin yanında dur!",
                ambientColor = new Color(0.68f, 0.84f, 0.98f), fogColor = new Color(0.78f, 0.90f, 0.98f), hasDecayOverlay = false
            },
            new RegionDefinition
            {
                id = RegionId.MedraDenizi, name = "Medra Denizi", chapter = 5, levelRange = "Sv. 40–50",
                mobsDesc = "Derin Avcılar, Batık Şövalyeler", bossName = "Kraliyet Ahtapotu", bossTactic = "Kolları paylaşarak kes!",
                ambientColor = new Color(0.18f, 0.46f, 0.68f), fogColor = new Color(0.14f, 0.36f, 0.54f), hasDecayOverlay = false
            },
            new RegionDefinition
            {
                id = RegionId.KabukCukuru, name = "Kabuk Çukuru", chapter = 6, levelRange = "Sv. 50–60",
                mobsDesc = "Boşluk Yaratıkları", bossName = "İçi Boş Kral Vorun", bossTactic = "3 aşamalı son savaş!",
                ambientColor = new Color(0.32f, 0.22f, 0.42f), fogColor = new Color(0.18f, 0.14f, 0.26f), hasDecayOverlay = true
            }
        };

        public static RaceDefinition GetRace(RaceId id) => Races[(int)id];
        public static HeroClassDefinition GetClass(HeroClassId id) => Classes[(int)id];
        public static RegionDefinition GetRegion(RegionId id) => Regions[(int)id];

        public static string GetElementName(YoldasElement e) => e switch
        {
            YoldasElement.Ates => "Ateş (Kor)",
            YoldasElement.Su => "Su (Med)",
            YoldasElement.Toprak => "Toprak (Kök)",
            YoldasElement.Hava => "Hava (Yel)",
            YoldasElement.Alaca => "Alaca (Işık/Gölge)",
            _ => "Hava"
        };

        public static Color GetElementColor(YoldasElement e) => e switch
        {
            YoldasElement.Ates => new Color(0.98f, 0.38f, 0.16f),
            YoldasElement.Su => new Color(0.18f, 0.78f, 0.98f),
            YoldasElement.Toprak => new Color(0.34f, 0.80f, 0.40f),
            YoldasElement.Hava => new Color(0.76f, 0.92f, 1.0f),
            YoldasElement.Alaca => new Color(0.78f, 0.42f, 0.98f),
            _ => Color.white
        };

        public static string GetRarityName(YoldasRarity r) => r switch
        {
            YoldasRarity.Siradan => "Sıradan",
            YoldasRarity.Nadir => "Nadir",
            YoldasRarity.Epik => "Epik",
            YoldasRarity.Efsanevi => "Efsanevi",
            _ => "Sıradan"
        };

        public static Color GetRarityColor(YoldasRarity r) => r switch
        {
            YoldasRarity.Siradan => new Color(0.72f, 0.78f, 0.86f),
            YoldasRarity.Nadir => new Color(0.28f, 0.68f, 1.0f),
            YoldasRarity.Epik => new Color(0.76f, 0.36f, 0.98f),
            YoldasRarity.Efsanevi => new Color(0.98f, 0.74f, 0.22f),
            _ => Color.white
        };

        public static YoldasSpeciesDefinition FindSpecies(YoldasElement el, YoldasRarity rar)
        {
            foreach (var sp in YoldasSpecies)
                if (sp.element == el && sp.rarity == rar) return sp;
            return YoldasSpecies[0];
        }

        private static SkillDefinition Sk(
            int slot, string id, string name, float cd, float mana, float mult, float rad, string vfx,
            bool isHeal = false, bool isShield = false, bool isBackstab = false)
        {
            return new SkillDefinition
            {
                slot = slot, id = id, name = name, cooldown = cd, manaCost = mana,
                powerMult = mult, radius = rad, vfxTag = vfx,
                isHeal = isHeal, isShield = isShield, isBackstab = isBackstab
            };
        }

        private static YoldasSpeciesDefinition Sp(
            string id, string name, YoldasElement el, YoldasRarity rar, bool canFly, Color p, Color a)
        {
            return new YoldasSpeciesDefinition
            {
                id = id, name = name, element = el, rarity = rar, canFly = canFly, primaryColor = p, accentColor = a
            };
        }
    }
}
