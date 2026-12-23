# AURA WORLD — Sanat Rehberi (Art Bible)

> **Durum:** Kullanıcı tarafından onaylandı (`2026-12-23`)
> **Motor:** Unity `6000.7.1f1 LTS` (URP 3D — Windows + Android)
> **Üretim Hattı:** Ücretsiz CC0 kaynaklar (*KayKit*, *Quaternius*, *Poly Haven*, *Kenney*, *Mixamo*, *Game-Icons*) + **Blender 5.3.1** (Tripo 3D kredi bakiyesi `0` olduğu için devre dışı)

---

## 1. Stil İfadesi (Style Statement)

> *"Stilize Yüksek-Fantazi (Stylized PBR): Temiz ve okunaklı siluetler, yumuşak PBR pürüzlülük/normal hissi, sıcak güneş ışığı ile soğuk gölge kontrastı ve tüm çerçeveyi (karakter, çevre, yapı, efekt, UI) aynı renk ailesinde birleştiren bütünlüklü bir dünya."*

**Yasaklanan Varsayılanlar:**
- `Default-Material` / düz gri `Color.gray` yüzeyler
- Unity varsayılan skybox'ı
- Karakter/Boss/Portal/Kristal için ilkel `Cube`/`Sphere`/`Cylinder` yer tutucular (Blender 5.3.1 geçişi tamamlanana kadar yalnızca gri-kutu bloklama için işaretli tutulabilir)
- Aynı sahnede ham fotogerçekçi model + düşük poligon stilize model karmaşası

---

## 2. Merkezi Renk Paleti (`Palette.cs` Tek Kaynak)

Tüm materyaller, ışık renkleri, sis, partiküller ve UI elemanları `Assets/_Project/Scripts/Core/AuraPalette.cs` üzerinden bu değerleri okur:

| Rol | İsim | Hex | Kullanım |
| :--- | :--- | :--- | :--- |
| **UI Arka Plan (Ana)** | Obsidyen Gece | `#0B1220` | Modallar, üst bar, sohbet, kart zeminleri |
| **UI Yüzey (İkincil)** | Derin Safir | `#131F35` | İç kartlar, slot kutuları, giriş alanları |
| **Ana Vurgu / Aura** | Aura Camgöbeği | `#38D8FF` | Rüzgâr/Kristal elementi, Gökyüzü Mührü, seçili UI |
| **Ödül / Etkileşim** | Güneş Altını | `#F6B73C` | Efsanevi/ödül, görev oku, hover kenarlık, altın |
| **Tehlike / Ateş** | Kor Turuncusu | `#FF6A2B` | Hasar, tehlike bölgesi, demirci örsü, boss uyarısı |
| **Doğa / İyileşme** | Zümrüt | `#35D67B` | Can (HP), güvenli/tamamlandı, simya, doğa |
| **Zindan / Mistik** | Hiçlik Moru | `#9D5CFF` | Portallar, elit yaratıklar, mistik nadirlik |
| **Güneş Ana Işık** | Sıcak Fildişi | `#FFF2DC` | Gündüz `DirectionalLight` (asla saf `#FFFFFF` değil) |
| **Gölge / Ambient** | Soğuk Arduvaz | `#5B7396` | Gölgelerin ölü gri yerine canlı mavi-gri kalması |

---

## 3. Atmosfer & Işıklandırma (URP)

- **Ana Işık:** Tek yönlü (`DirectionalLight`), `#FFF2DC`, yoğunluk `1.2`, yükseklik açısı `40°–48°`, yumuşak gölgeler aktif, gölge mesafesi `90m` (masaüstü) / `50m` (Android).
- **Ortam Işığı (Gradient Ambient):** Gökyüzü `#6AA4E8` · Ekvator `#B9C8DC` · Zemin `#3A352E`.
- **Global Volume (HDR Açık):**
  - `Tonemapping`: **ACES**
  - `Bloom`: `intensity = 0.35`, `threshold = 1.05`, `scatter = 0.65` (yalnızca rün/kristal/büyü parlamaları)
  - `Vignette`: `intensity = 0.22`, `smoothness = 0.40`
  - `Color Adjustments`: `saturation = +8`, `contrast = +6`
  - **Zindan Local Volume:** Daha soğuk ortam (`#3D4E73`), düşük pozlama (`-0.25`), hafif mor-mavi sis ve sıcak meşale `PointLight` kontrastı.

---

## 4. Tipografi & UI Dili

- **Çerçeve:** `UI Toolkit` (UXML + USS custom properties ile tek merkezden tema) veya `uGUI + TextMeshPro` *(ilk sahne kurulumunda seçilip kilitlenecektir)*.
- **Font Ailesi (OFL, Türkçe tam destek):** Başlıklar *Cinzel* / *Cormorant*, gövde ve sayılar *Inter* / *Manrope*.
- **İkonografi:** Game-Icons.net (CC BY 3.0) + Blender render 3D eşya/yetenek portreleri.
- **Responsive Hedefler:** Masaüstü (`1280×720` – `3840×2160`) ve Mobil (`20:9` dokunmatik sanal joystick + aksiyon butonları).

---

## 5. Asset Üretim Kanalı Kuralları

| Kategori | Birincil Kanal | Bütçe / Poly Hedefi (LOD0) |
| :--- | :--- | :--- |
| Başkent Aura Kalesi, Gökyüzü Mührü, Portal, Sunak | **Blender 5.3.1** (`.glb`/`.fbx`) | 1.5k – 12k tri / modül |
| Ancient Stone Golem Boss, Rün Golemi, Kristal Elemental | **Blender 5.3.1** (rigli + animasyonlu) | Boss 8k–15k tri · Normal 2.5k–6k tri |
| Oyuncu Sınıfları & NPC'ler | Mevcut **KayKit** + **Blender 5.3.1** aksesuar | 2k – 5k tri |
| Çevre Prop & Zindan Modülleri | Mevcut **KayKit** + **Poly Haven CC0** (optimize) | 300 – 3k tri |
| Aura Yumurtası & Yoldaş | **Blender 5.3.1** (T1–T4 evrim aşamaları) | 1.5k – 4k tri |
| UI İkonları & Sesler | **Game-Icons**, **Freesound/Kenney/Sonniss CC0** | — |
