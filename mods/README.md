# AURA WORLD Modlama & Yerel Yapay Zeka Mimarisi

Topluluk geliştiricileri `user://mods/<mod_adi>/mod.json` yapısı ile:
- Yeni zindan haritaları (ör. *Ancient Stone Golem* benzeri faz değiştiren bosslar)
- Yeni nadir sınıflar ve özel üretim tarifleri
- İsteğe bağlı yerel yapay zeka (**Ollama / Whisper**) yoldaş sesli komut modülleri

ekleyebilir. `ModLoader` autoload sınıfı başlangıçta modları tarar ve `dispatch_voice_command()` üzerinden sesli komut kancalarını tetikler.
