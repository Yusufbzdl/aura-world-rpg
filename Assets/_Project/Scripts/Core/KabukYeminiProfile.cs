using System;
using System.Collections.Generic;
using AuraWorld.Data;
using AuraWorld.Systems;
using UnityEngine;

namespace AuraWorld.Core
{
    /// <summary>
    /// KABUK YEMİNİ v1.0 Karakter Yaratma, Yumurta/Kuluçka, Hikâye Seçimleri,
    /// Erişilebilirlik ve 3 Son verilerini yöneten merkezi profil.
    /// </summary>
    [Serializable]
    public class KabukYeminiProfile
    {
        public RaceId race = RaceId.Insan;
        public HeroClassId heroClass = HeroClassId.Muhafiz;
        public string hairStyle = "Orta";
        public string bodyBuild = "Dengeli";
        public float heightScale = 1.0f;
        public Color skinColor = new Color(0.86f, 0.72f, 0.60f);
        public Color hairColor = new Color(0.24f, 0.16f, 0.10f);
        public bool hasScar = false;

        public KabukEggState egg = new KabukEggState();
        public string yoldasCustomName = "";
        public YoldasElement yoldasElement = YoldasElement.Hava;
        public YoldasRarity yoldasRarity = YoldasRarity.Siradan;
        public string yoldasSpeciesId = "";
        public string yoldasSpeciesName = "";
        public bool yoldasIsHybrid = false;
        public bool yoldasCanFly = false;
        public int yoldasBond = 0;

        // Hikâye seçimleri & sonlar
        public string chapter3KorChoice = "";     // "absorb_kor" | "free_kor"
        public string chapter4MaroChoice = "";    // "forgive_maro" | "reject_maro"
        public StoryEnding ending = StoryEnding.None;

        // Erişilebilirlik ayarları (PDF Sayfa 7)
        public ColorBlindMode colorBlindMode = ColorBlindMode.Normal;
        public float uiTextScale = 1.0f;
        public bool reducedVfx = false;
        public bool walkToggleActive = false;

        public YoldasStage GetYoldasStage(int playerLevel)
        {
            if (playerLevel >= 40) return YoldasStage.Yetiskin;
            if (playerLevel >= 20) return YoldasStage.Genc;
            return YoldasStage.Yavru;
        }

        public string GetYoldasStageLabel(int playerLevel) => GetYoldasStage(playerLevel) switch
        {
            YoldasStage.Yetiskin => "Yetişkin (Binek)",
            YoldasStage.Genc => "Genç",
            _ => "Yavru"
        };

        public RaceDefinition GetRaceDef() => KabukYeminiCatalog.GetRace(race);
        public HeroClassDefinition GetClassDef() => KabukYeminiCatalog.GetClass(heroClass);

        public void ResetToDefault()
        {
            race = RaceId.Insan;
            heroClass = HeroClassId.Muhafiz;
            hairStyle = "Orta";
            bodyBuild = "Dengeli";
            heightScale = 1.0f;
            skinColor = KabukYeminiCatalog.GetRace(RaceId.Insan).skinTint;
            hairColor = new Color(0.24f, 0.16f, 0.10f);
            hasScar = false;

            egg = new KabukEggState();
            yoldasCustomName = "";
            yoldasElement = YoldasElement.Hava;
            yoldasRarity = YoldasRarity.Siradan;
            yoldasSpeciesId = "";
            yoldasSpeciesName = "";
            yoldasIsHybrid = false;
            yoldasCanFly = false;
            yoldasBond = 0;

            chapter3KorChoice = "";
            chapter4MaroChoice = "";
            ending = StoryEnding.None;
            walkToggleActive = false;
        }

        public void SeedStarterEggSupplies(GameState gs)
        {
            if (gs == null) return;
            if (gs.GetItemQuantity("kor_biberi") == 0) gs.AddInventoryItem("kor_biberi", "Kor Biberi", "Besin", 0, 2, "B");
            if (gs.GetItemQuantity("ay_yosunu") == 0) gs.AddInventoryItem("ay_yosunu", "Ay Yosunu", "Besin", 0, 3, "B");
            if (gs.GetItemQuantity("kok_mantari") == 0) gs.AddInventoryItem("kok_mantari", "Kök Mantarı", "Besin", 0, 2, "B");
            if (gs.GetItemQuantity("bulut_meyvesi") == 0) gs.AddInventoryItem("bulut_meyvesi", "Bulut Meyvesi", "Besin", 0, 2, "B");
            if (gs.GetItemQuantity("alaca_bal") == 0) gs.AddInventoryItem("alaca_bal", "Alaca Bal", "Besin", 0, 1, "A");
            if (gs.GetItemQuantity("isi_tasi") == 0) gs.AddInventoryItem("isi_tasi", "Isı Taşı", "Takviye", 0, 1, "A");
            if (gs.GetItemQuantity("kabuk_cilasi") == 0) gs.AddInventoryItem("kabuk_cilasi", "Kabuk Cilası", "Takviye", 0, 1, "A");
            if (gs.GetItemQuantity("denge_tilsimi") == 0) gs.AddInventoryItem("denge_tilsimi", "Denge Tılsımı", "Takviye", 0, 1, "S");
        }

        public List<string> BuildSixChapterSummaries() => new List<string>
        {
            "Bölüm 1: İlk Nabız (Sv. 1–10 · Kıyıköy) — Nine Maro ile yumurtayı ısıt ve besle; Dev Kıskaç'ı yen.",
            "Bölüm 2: Köklerin Fısıltısı (Sv. 10–20 · Yeşilorman) — Kök Ana Bozulmuş'u yen; yumurta çatlar ve yoldaşına isim verirsin.",
            "Bölüm 3: Kum ve Kül (Sv. 20–30 · Akkor Çölü) — Seren ile karşılaş; Kor'un gücünü aktar veya Kor'u özgür bırak.",
            "Bölüm 4: Buzdaki Hatıralar (Sv. 30–40 · Aksivri Dağları) — Ailenin sırrını öğren; Nine Maro'yu affet veya reddet.",
            "Bölüm 5: Batık Başkent (Sv. 40–50 · Medra Denizi) — Kraliyet Ahtapotu'nu yen; Kaptan Dera ordusunu birleştirir.",
            "Bölüm 6: İçi Boş Taht (Sv. 50–60 · Kabuk Çukuru) — İçi Boş Kral Vorun'la son savaş (Merhamet / Adalet / Yeni Yemin)."
        };
    }
}
