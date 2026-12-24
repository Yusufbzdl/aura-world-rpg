<div align="center">

# ⚔️ AURA WORLD RPG — Kabuk Yemini

**Unity 6 (C# · Universal Render Pipeline) ile geliştirilen; yoldaş kuluçka sistemi, element komboları, çok katmanlı zindanlar ve açık dünya keşfini birleştiren 3D PC Aksiyon-RPG oyunu.**

![Unity](https://img.shields.io/badge/Unity_6-000000?style=flat-square&logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=flat-square&logo=csharp&logoColor=white)
![URP](https://img.shields.io/badge/Render_Pipeline-URP-5C2D91?style=flat-square)
![Blender](https://img.shields.io/badge/3D_Pipeline-Blender_%26_Python-F5792A?style=flat-square&logo=blender&logoColor=white)

</div>

---

## 🌟 Öne Çıkan Sistemler / Key Features

- **🥚 AURA EGG Köprüsü & Kuluçka (`AuraEggBridgeService`, `EggIncubationSystem`):** [**Aura Egg**](https://github.com/Yusufbzdl/aura-egg) mobil günlük uygulamasındaki 10 günlük kişisel gelişim serüveninden doğan eşsiz ruh yoldaşını PC dünyasına aktarma ve birlikte savaşma.
- **⚔️ Kahraman Sınıfları & Element Komboları (`PlayerController`, `ElementalComboSystem`):** Şövalye, Okçu, Suikastçı, Büyücü ve Demirci sınıfları; yetenek görsel efektleri (`SkillVFXService`) ve element sinerjileri.
- **🏰 Seviye Kısıtlamalı & 4 Zorluk Dereceli Zindanlar (`DungeonSystem`):** Golem Zindanı (`BossGolemAI`) ve Kıyıköy Dev Kıskaç Boss karşılaşmaları (`DevKiskacBossAI`) ile aşamalı zorluk ve ganimet mekanikleri.
- **🌍 Yaşayan Açık Dünya (`03_Kiyikoy`, `02_AuraWorldHub`):** Dinamik gece-gündüz döngüsü (`DayNightController`), parça tabanlı arazi akışı (`TerrainChunkStreamer`), PBR materyal paleti (`KabukPBR`), NPC etkileşimleri, Gökyüzü Mührü Tapınağı ve Çağrı Sunağı (`SummonAltarSystem`).
- **⚒️ Üretim ve Pazar Ekonomisi (`CraftingSystem`, `MarketSystem`):** Kaynak toplama (`CollectibleNode`), demirci üretimi ve oyuncu pazar sistemi.

---

## 🗂️ Proje Mimarisi / Project Structure

```text
Assets/_Project/
├── Art/                    # Karakterler, Kıyıköy yapıları, çevre modelleri ve KabukPBR materyalleri
├── Audio/                  # Ses ve atmosfer varlıkları
├── Data/                   # URP Global Volume profilleri ve oyun veri varlıkları
├── Prefabs/                # Oyuncu, yoldaş, düşman ve çevre prefabları
├── Scenes/
│   ├── 01_Login.unity              # Giriş ve AURA EGG bağlantı ekranı
│   ├── 02_CharacterCreate.unity    # Sınıf ve karakter oluşturma ekranı
│   ├── 02_AuraWorldHub.unity       # Ana merkez (Hub) sahnesi
│   ├── 03_Kiyikoy.unity            # Kabuk Yemini açık dünya kıyı kasabası
│   └── 03_DungeonGolem.unity       # Çok zorluklu Golem zindanı
└── Scripts/
    ├── Companion/          # CompanionAI, FloatingEggVisual
    ├── Core/               # GameState, SaveSystem, KabukYeminiProfile
    ├── Dungeon/            # BossGolemAI, DevKiskacBossAI, EnemyAI
    ├── Editor/             # Sahne oluşturucu, PBR görsel doğrulayıcı ve build araçları
    ├── Network/            # AuraEggBridgeService
    ├── Player/             # PlayerController
    ├── Systems/            # Dungeon, Crafting, EggIncubation, ElementalCombo, Market, SummonAltar
    ├── UI/                 # KabukYeminiUI, CharacterCreateUI, AuraMmoUI, LoginScreenUI
    └── World/              # DayNightController, TerrainChunkStreamer, DungeonPortalTrigger, NPC
```

---

## 🚀 Kurulum ve Çalıştırma / Getting Started

1. **Unity Hub** üzerinden **Unity 6 (`6000.7.1f1` veya uyumlu Unity 6 LTS)** sürümünü yükleyin.
2. Depoyu klonlayın ve proje kök dizinini Unity Hub'a ekleyin:
   ```bash
   git clone https://github.com/Yusufbzdl/aura-world-rpg.git
   ```
3. Projeyi açtıktan sonra `Assets/_Project/Scenes/01_Login.unity` sahnesini yükleyip **Play** tuşuyla başlatın.
