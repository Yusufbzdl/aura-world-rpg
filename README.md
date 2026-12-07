# AURA WORLD — Açık Kaynak PC Açık Dünya Aksiyon-RPG

**AURA WORLD**, oyuncuyu AURA EGG mobil uygulamasındaki 10 günlük günlüğünden doğan tek ve eşsiz ruh yoldaşıyla maceraya çıkaran, **Godot 4.3+ (MIT Lisansı)** tabanlı bir PC Aksiyon-RPG projesidir.

## Klasör Yapısı

- `project.godot` — Godot 4.3+ proje ayarları, girdi haritası (`WASD`, `1-4`, `Q`, `E`) ve Autoload tanımları
- `scripts/autoload/`
  - `game_state.gd` — Ekonomi, aktif sınıf/yoldaş, zorunlu başlangıç görev zinciri (Bölüm 1–5)
  - `aura_egg_bridge.gd` — AURA EGG mobil hesap ve yoldaş veri aktarımı köprüsü
  - `network_manager.gd` — Solo, Co-op (2–4 kişi) ve Açık Dünya Sunucusu (Hub) ağ yöneticisi
  - `mod_loader.gd` — Topluluk modları ve isteğe bağlı yerel AI (Ollama/Whisper) sesli komut kancası
- `scripts/resources/` — `CompanionData`, `ClassData`, `ItemData`, `QuestData` kaynak modelleri
- `scripts/systems/` — `SummonAltar` (Çağrı Sunağı), `ElementalCombo`, `MarketLeaderboard`
- `scenes/` — `main.tscn`, `login_mode_select.tscn`, `aura_world_hub.tscn`, `player.tscn`, `companion.tscn`, `hud.tscn`
- `server/` — Açık kaynak sunucu protokolü şeması (`protocol.json`)
- `mods/` — Topluluk modlama ve yerel AI dokümantasyonu

## Çalıştırma

1. **Godot 4.3+** (Standard / Forward+) ile `c:\AURAEGG PC\project.godot` dosyasını açın.
2. `F5` ile projeyi başlatın (`scenes/main.tscn`).
3. Giriş ekranından **Yoldaşı Aktar** diyerek demo AURA EGG canlısını (`Mavi Bulut-Civciv`) yükleyin ve **Solo / Co-op / Hub** modlarından birini seçerek dünyaya girin.
