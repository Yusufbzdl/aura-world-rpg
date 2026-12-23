# AURA WORLD — Unity 6.7 LTS Teknik Mimari Planı

> **Önceki Godot 4.3 Referansı:** `c:\AURAEGG PC\_legacy_godot\` (korunuyor, Git commit `ccd2c32`)
> **Kullanılmayan Büyük Modeller Yedeği:** `C:\AURAEGG_PC_UnusedBackup\` (`534,81 MB`)

---

## 1. Klasör Yapısı (`Assets/_Project/`)

```text
Assets/
  _Project/
    Art/
      Characters/        # KayKit + oyuncu sınıf modelleri + Yoldaş
      Creatures/         # Blender Boss Golem, Rün Golemi, Kristal Elemental
      Environment/       # Modüler köy, kale, zindan, ağaç/kaya/ot
      Eggs/              # Aura Yumurtası T1-T4 aşamaları
      Textures/          # Poly Haven PBR (normalize edilmiş)
      Materials/         # URP Lit / Stylized Shader materyalleri
      Shaders/           # Terrain splat, Su, Rüzgâr foliage, Aura/Rim glow
      UI/                # İkonlar, fontlar, tema stilleri
    Audio/
      Music/             # Başkent, Açık Dünya, Zindan, Boss
      SFX/               # Savaş, büyü, parry, UI, toplama
      Ambient/           # Rüzgâr, ateş, göl, mağara
      AuraAudioMixer.mixer
    Data/                # ScriptableObject veri tanımları (Sınıflar, Görevler, Tarifler, Eşyalar)
    Prefabs/             # Player, Companion, Enemies, Boss, Collectibles, Portals, Buildings
    Scenes/
      00_Boot.unity
      01_MainMenu.unity
      02_AuraWorldHub.unity
      03_DungeonGolem.unity
    Scripts/
      Core/              # AuraPalette, GameState, SaveSystem, EventBus, SceneLoader
      Data/              # ClassDefinition, QuestDefinition, CompanionData, AuraEggData, ItemDefinition
      Systems/           # SummonAltarSystem, ElementalComboSystem, CraftingSystem, MarketSystem, ModLoader
      Player/            # PlayerController, PlayerCombat, PlayerClassVisuals, TouchInputBridge
      Companion/         # CompanionAI, FloatingEggVisual
      World/             # TerrainChunkStreamer, VillageBuilder, DayNightController, EncounterSpawner
      Dungeon/           # DungeonArenaController, BossGolemAI
      UI/                # HUDController, ModalManager, StoryJournal, Inventory, Crafting, EggSynthesis, Map, Altar, Market, Settings
      Audio/             # AudioManager (AudioMixer Master/Music/SFX/Ambient/UI)
      VFX/               # SkillVFXService, DamageNumberPool, HitStopCameraShake
      Network/           # NetworkService (ENet/NGO/Mirror soyutlaması) & AuraEggBridgeService
```

---

## 2. Godot → Unity Birebir Sistem Eşleştirmesi (ve İyileştirmeler)

| Godot 4.3 (`_legacy_godot/`) | Unity 6.7 LTS (`Assets/_Project/`) | Yapılacak Mimari İyileştirme |
| :--- | :--- | :--- |
| `game_state.gd` (443 satır) | `GameState.cs` + `SaveSystem.cs` | Gerçek JSON/atomik `persistentDataPath` kayıt/yükleme + sürüm migrasyonu |
| `aura_world_hub.gd` (909 satır monolit) | `TerrainChunkStreamer`, `VillageBuilder`, `DayNightController`, `EncounterSpawner` | Tek sorumluluk ilkesi, GPU instancing (`DrawMeshInstanced`), eğim bazlı arazi shader'ı |
| `player.gd` (493 satır) | `PlayerController`, `PlayerCombat`, `PlayerClassVisuals` | Unity `Input System` (Klavye/Fare + Mobil Dokunmatik), gerçek sınıf modeli/silah değişimi, hit-stop & kamera sarsıntısı |
| `companion.gd` | `CompanionAI.cs` | 3 savaş modu (`Vanguard`, `Swarm`, `ArmorFusion`), uçuş/süzülme yumuşatması |
| `boss_golem.gd` (`BoxMesh`) | `BossGolemAI.cs` + Blender `.glb` | Rigli/animasyonlu boss, Faz 2 özel saldırı koreografisi, telegraphed AoE decal |
| `wild_enemy.gd` (`BoxMesh`) | `EnemyAI.cs` + Blender/KayKit modeller | Object pooling, state machine (Patrol/Chase/Telegraph/Attack/Stagger) |
| `sound_fx.gd` (sinüs dalgası) | `AudioManager.cs` + `AudioMixer` | Gerçek müzik + 3D SFX + ambiyans + ses ayar kaydırıcıları |
| `market_leaderboard_ui.gd` (envantere eklemiyor) | `MarketSystem.cs` + UI | Satın alınan eşya envantere gerçekten eklenir, validasyonlu ekonomi |
| `world_map_ui.gd` (Bölüm 5 atlama kısayolu) | `WorldMapController.cs` | Hikâye atlama açığı kaldırıldı, gerçek keşif noktası tabanlı hızlı seyahat |
| `ui_theme.gd` (her refresh'te stylebox tahsisi) | Merkezi UI Tema + SVG ikon + OFL font | Sıfır gereksiz bellek tahsisi, boş/yükleniyor/hata durumları |
| `aura_egg_bridge.gd` (demo TODO) | `AuraEggBridgeService.cs` | Yapılandırılabilir API adaptörü + çevrimdışı güvenli demo profili (`C:\AURAEGG` Flutter şemasıyla uyumlu) |

---

## 3. Aşama 1 Tamamlanma Kriterleri
- Unity `6000.7.1f1 LTS` + `URP 3D` + `Android` kurulumunun tamamlanması ve `c:\AURAEGG PC` kökünde çalışır hale getirilmesi.
- `AuraPalette.cs`, `SaveSystem.cs`, `GameState.cs`, tüm veri modelleri (`Class`, `Companion`, `AuraEgg`, `Quest`, `Item`), `SummonAltarSystem`, `ElementalComboSystem`, `MarketSystem` (envantere ekleme düzeltmeli), `CraftingSystem` ve `AudioManager` iskeletinin sıfır derleme hatasıyla oluşturulması.
- **Edit Mode Unit Test** doğrulaması (Save/Load bütünlüğü, Görev zinciri sırası, Sentez/Öz, Elemental Kombo, Pazar satın alma → envanter, Çağrı Sunağı oran/maliyet).
- `unity command console status` → **0 hata**.
- İlk temiz Git restore noktası.
