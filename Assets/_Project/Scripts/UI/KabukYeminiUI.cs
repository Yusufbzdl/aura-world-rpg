using System;
using System.Collections.Generic;
using System.Linq;
using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Dungeon;
using AuraWorld.Player;
using AuraWorld.Systems;
using AuraWorld.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AuraWorld.UI
{
    /// <summary>
    /// KABUK YEMİNİ v1.0 Tam Arayüz Sistemi (PDF Sayfa 7 Taslağına Birebir + ScrollRect + Erişilebilirlik):
    /// - Sol üst: Portre + Seviye + Can / Mana / Dayanıklılık / Deneyim + altında Yumurta/Yoldaş Nabız Halkası
    /// - Üst orta: Pusula / Hedef Canı (Boss / Düşman)
    /// - Sağ üst: Mini Harita (Saat + Hava durumu + Bölge) + altında Görev Takibi
    /// - Sol alt: Sohbet kutusu (Genel | Parti | Lonca) + canlı NPC Diyalog bandı
    /// - Alt orta: 1–8 Yetenek Çubuğu (sınıfın gerçek 8 yeteneği + canlı cooldown!)
    /// - Sağ alt: Menü (Çanta [I] | Kuluçka [K] | Harita [M] | Yoldaş [P] | Tilo [B] | Meslek [C] | Görev [J])
    /// - Pencereler: ScrollRect korumalı, sıfır taşma, sıfır gacha, şeffaf Emek/Şans tablosu,
    ///   besleme (günlük 3/3), Isıt/Ritim/Temizlik mini oyunları, yumurta çatlatma + isim verme!
    /// </summary>
    public class KabukYeminiUI : MonoBehaviour
    {
        public enum ModalKind { None, Inventory, Egg, Map, Companion, Market, Crafting, Quests, Dungeon, Settings }

        private Font _font;
        private Canvas _canvas;
        private CanvasScaler _scaler;
        private PlayerController _player;
        private DevKiskacBossAI _kiskacBoss;
        private BossGolemAI _golemBoss;
        private ModalKind _openModal = ModalKind.None;

        // HUD refs
        private Text _charHeader, _hpTxt, _manaTxt, _stamTxt, _xpTxt, _eggPulseTxt;
        private Image _hpFill, _manaFill, _stamFill, _xpFill, _eggPulseRing;
        private Text _compassTxt, _targetTxt, _miniMapTxt, _questTxt, _interactTxt, _dialogueTxt, _chatTxt;
        private GameObject _targetRoot, _interactRoot, _dialogueRoot;
        private Image _targetFill;
        private readonly Text[] _skillLabels = new Text[8];
        private readonly Text[] _skillCds = new Text[8];

        // Modal refs
        private GameObject _modalBackdrop;
        private Text _modalTitle;
        private RectTransform _modalContent;

        // UI state
        private string _invFilter = "Tümü";
        private int _selectedInvIdx = -1;
        private string _marketTab = "Al"; // "Al" | "Sat" | "Sıralama"
        private string _marketCat = "Tümü";
        private string _marketSearch = "";
        private LeaderboardCategory _lbCat = LeaderboardCategory.CombatPower;
        private string _chatChannel = "Genel";
        private readonly List<string> _chatLines = new List<string>();
        private float _dialogueTimer;
        private float _gameClockHours = 9.25f;
        private string _lastStatusMsg = "";
        private string _pendingNameInput = "Rüzgâr";
        private HatchOutcome _lastHatchOutcome;
        private DungeonDifficulty _selectedDifficulty = DungeonDifficulty.Normal;

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            _player = FindAnyObjectByType<PlayerController>();
            _kiskacBoss = FindAnyObjectByType<DevKiskacBossAI>();
            _golemBoss = FindAnyObjectByType<BossGolemAI>();

            GameState.Instance.Kabuk.SeedStarterEggSupplies(GameState.Instance);

            EnsureEventSystem();
            BuildCanvas();
            BuildHud();
            BuildModalShell();

            GameState.Instance.CurrencyChanged += (_, __, ___) => RefreshHud();
            GameState.Instance.InventoryChanged += () => { RefreshHud(); if (_openModal == ModalKind.Inventory || _openModal == ModalKind.Crafting || _openModal == ModalKind.Market) RebuildModal(); };
            GameState.Instance.QuestCompleted += (_, __) => RefreshHud();
            GameState.Instance.NotificationRaised += (ch, msg) => PushChat(ch, msg);
            GameState.Instance.NpcDialogueRequested += ShowDialogue;
            GameState.Instance.ModalOpenRequested += key =>
            {
                if (Enum.TryParse<ModalKind>(key, true, out var mk)) OpenModal(mk);
            };

            PushChat("Sistem", "Kıyıköy'e hoş geldin Yemin Taşıyan! [F] ile konuş · [K] Kuluçka · [I] Çanta · [M] Harita · [B] Tilo.");
            PushChat("Genel", "Nine Maro: Yıkık tapınaktaki yumurtanın nabzı hâlâ atıyor...");
            ShowDialogue("Nine Maro", "Hoş geldin evlat! [F] ile yanıma gel ya da [K] ile yumurtanı besleyip ısıt.");
            RefreshHud();
        }

        private void Update()
        {
            HandleHotkeys();
            _gameClockHours = (_gameClockHours + Time.deltaTime * 0.08f) % 24f;
            DungeonSystem.TickActiveRun(Time.deltaTime);
            RefreshHudLive();

            if (_dialogueTimer > 0f)
            {
                _dialogueTimer -= Time.deltaTime;
                if (_dialogueTimer <= 0f && _dialogueRoot != null) _dialogueRoot.SetActive(false);
            }
        }

        private void HandleHotkeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            // Don't fire hotkeys while typing inside an InputField!
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null)
                return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (_openModal != ModalKind.None) CloseModal();
                else OpenModal(ModalKind.Settings);
                return;
            }
            if (kb.iKey.wasPressedThisFrame) ToggleModal(ModalKind.Inventory);
            else if (kb.kKey.wasPressedThisFrame) ToggleModal(ModalKind.Egg);
            else if (kb.mKey.wasPressedThisFrame) ToggleModal(ModalKind.Map);
            else if (kb.pKey.wasPressedThisFrame) ToggleModal(ModalKind.Companion);
            else if (kb.bKey.wasPressedThisFrame) ToggleModal(ModalKind.Market);
            else if (kb.cKey.wasPressedThisFrame) ToggleModal(ModalKind.Crafting);
            else if (kb.jKey.wasPressedThisFrame) ToggleModal(ModalKind.Quests);
            else if (kb.zKey.wasPressedThisFrame) ToggleModal(ModalKind.Dungeon);
        }

        public void ToggleModal(ModalKind kind)
        {
            if (_openModal == kind) CloseModal();
            else OpenModal(kind);
        }

        public void OpenModal(ModalKind kind)
        {
            _openModal = kind;
            _selectedInvIdx = -1;
            if (_player != null) _player.InputBlocked = true;
            _modalBackdrop.SetActive(true);
            RebuildModal();
        }

        public void CloseModal()
        {
            _openModal = ModalKind.None;
            if (_player != null) _player.InputBlocked = false;
            if (_modalBackdrop != null) _modalBackdrop.SetActive(false);
        }

        private void PushChat(string channel, string text)
        {
            _chatLines.Add($"<color=#F6B73C>[{channel}]</color> {text}");
            if (_chatLines.Count > 5) _chatLines.RemoveAt(0);
            if (_chatTxt != null) _chatTxt.text = string.Join("\n", _chatLines);
        }

        private void ShowDialogue(string speaker, string line)
        {
            if (_dialogueTxt == null) return;
            _dialogueTxt.text = $"<color=#F6B73C><b>{speaker}:</b></color> {line}";
            _dialogueRoot.SetActive(true);
            _dialogueTimer = 6.0f;
            PushChat("Hikâye", $"{speaker}: {line}");
        }

        // =========================================================================
        // HUD LIVE UPDATES
        // =========================================================================
        private void RefreshHud()
        {
            var gs = GameState.Instance;
            var k = gs.Kabuk;
            var cls = k.GetClassDef();
            var race = k.GetRaceDef();

            _charHeader.text = $"<b>{gs.PlayerName}</b>  •  Sv.{gs.PlayerLevel}  <color=#8DD8FF>{race.displayName} {cls.displayName}</color>";

            var q = gs.GetCurrentActiveQuest();
            int done = gs.MandatoryQuests.Count(x => x.isCompleted);
            _questTxt.text = q != null
                ? $"<b>GÖREV TAKİBİ ({done}/6)</b>\n<color=#F6B73C>{q.title}</color>\n{q.objectiveDesc}"
                : "<color=#35D67B><b>TÜM GÖREVLER TAMAM!</b></color>\nAervan'ın Efsanesi Oldun.";

            for (int i = 0; i < 8; i++)
            {
                string sn = (cls != null && i < cls.skills.Count) ? cls.skills[i].name : $"Yetenek {i + 1}";
                _skillLabels[i].text = $"<color=#F6B73C>{i + 1}</color>\n{sn}";
            }
        }

        private void RefreshHudLive()
        {
            var gs = GameState.Instance;
            var egg = gs.Kabuk.egg;

            if (_player != null)
            {
                _hpFill.fillAmount = Mathf.Clamp01(_player.Hp / Mathf.Max(1f, _player.MaxHp));
                _hpTxt.text = $"Can  {Mathf.CeilToInt(_player.Hp)} / {Mathf.CeilToInt(_player.MaxHp)}";

                _manaFill.fillAmount = Mathf.Clamp01(_player.Mana / Mathf.Max(1f, _player.MaxMana));
                _manaTxt.text = $"Mana  {Mathf.CeilToInt(_player.Mana)} / {Mathf.CeilToInt(_player.MaxMana)}";

                _stamFill.fillAmount = Mathf.Clamp01(_player.Stamina / Mathf.Max(1f, _player.MaxStamina));
                _stamTxt.text = $"SP {Mathf.CeilToInt(_player.Stamina)}  {(gs.Kabuk.walkToggleActive ? "[Yürü]" : "[Koş]")}  {(_player.IsInCombat ? "<color=#FF5555>[Savaş]</color>" : "")}";

                float yaw = _player.transform.eulerAngles.y;
                string card = yaw < 45 || yaw >= 315 ? "K" : yaw < 135 ? "D" : yaw < 225 ? "G" : "B";
                _compassTxt.text = $"Pusula: <b>{card}</b>  ({yaw:F0}°)   ·   Altın: <color=#F6B73C>{gs.Gold}</color>   ·   CP: <color=#38D8FF>{gs.GetTotalCombatPower()}</color>";

                // Target HP bar (Dev Kıskaç / Golem / Mob)
                if (_kiskacBoss != null && !_kiskacBoss.IsDead && Vector3.Distance(_player.transform.position, _kiskacBoss.transform.position) < 28f)
                {
                    _targetRoot.SetActive(true);
                    _targetFill.fillAmount = Mathf.Clamp01((float)_kiskacBoss.CurrentHp / Mathf.Max(1, _kiskacBoss.MaxHp));
                    _targetTxt.text = $"DEV KISKAÇ (Faz {_kiskacBoss.CurrentPhase}) — Arkasına Geç!   {_kiskacBoss.CurrentHp}/{_kiskacBoss.MaxHp}";
                }
                else if (_golemBoss != null && !_golemBoss.IsDead)
                {
                    _targetRoot.SetActive(true);
                    _targetFill.fillAmount = Mathf.Clamp01((float)_golemBoss.CurrentHp / Mathf.Max(1, _golemBoss.MaxHp));
                    _targetTxt.text = $"KADİM GOLEM (Faz {_golemBoss.CurrentPhase})   {_golemBoss.CurrentHp}/{_golemBoss.MaxHp}";
                }
                else if (!string.IsNullOrEmpty(_player.ActiveTargetName) && _player.ActiveTargetMaxHp > 0)
                {
                    _targetRoot.SetActive(true);
                    _targetFill.fillAmount = Mathf.Clamp01((float)_player.ActiveTargetHp / _player.ActiveTargetMaxHp);
                    _targetTxt.text = $"{_player.ActiveTargetName}   {_player.ActiveTargetHp}/{_player.ActiveTargetMaxHp}";
                }
                else _targetRoot.SetActive(false);

                for (int i = 0; i < 8; i++)
                {
                    float cd = _player.GetSkillCooldownRemaining(i + 1);
                    _skillCds[i].gameObject.SetActive(cd > 0.05f);
                    if (cd > 0.05f) _skillCds[i].text = $"{cd:F1}";
                }
            }

            _xpFill.fillAmount = Mathf.Clamp01((float)gs.PlayerXp / Mathf.Max(1, gs.XpToNext));
            _xpTxt.text = $"XP  {gs.PlayerXp} / {gs.XpToNext}";

            // Egg / Companion pulse ring (PDF Page 7!)
            float pulseSpeed = 1.6f + (egg.incubationProgress / 100f) * 3.8f;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * pulseSpeed);
            Color elCol = KabukYeminiCatalog.GetElementColor(egg.GetDominantElement());
            _eggPulseRing.color = new Color(elCol.r, elCol.g, elCol.b, pulse);
            if (egg.isHatched && !string.IsNullOrEmpty(gs.Kabuk.yoldasSpeciesName))
            {
                string nm = string.IsNullOrEmpty(gs.Kabuk.yoldasCustomName) ? gs.Kabuk.yoldasSpeciesName : gs.Kabuk.yoldasCustomName;
                _eggPulseTxt.text = $"<b>{nm}</b> · {gs.Kabuk.GetYoldasStageLabel(gs.PlayerLevel)}\nBağ: {gs.Kabuk.yoldasBond} · [P] Yoldaş";
            }
            else
            {
                _eggPulseTxt.text = $"<b>Yumurta Nabzı</b>  %{egg.incubationProgress:F0}\nEmek: {egg.TotalEffort}/100 · Besleme: {egg.feedingsToday}/3 · [K]";
            }

            // Minimap clock + weather (+ live dungeon timer!)
            int hh = Mathf.FloorToInt(_gameClockHours);
            int mm = Mathf.FloorToInt((_gameClockHours - hh) * 60f);
            string weather = (hh >= 6 && hh < 18) ? "Güneşli Sabah" : (hh < 21 ? "Kıyı Esintisi" : "Fırtına Gecesi");
            if (DungeonSystem.ActiveRun != null && DungeonSystem.ActiveRun.isActive && SceneManager.GetActiveScene().name.Contains("Dungeon"))
            {
                var r = DungeonSystem.ActiveRun;
                var sp = DungeonSystem.GetDifficulty(r.difficulty);
                _miniMapTxt.text = $"<b>{r.dungeonName}</b>\nZorluk: <color=#{ColorUtility.ToHtmlStringRGB(sp.color)}>{sp.label}</color>\nSüre: {r.elapsedSeconds:F0} sn  ·  [Z] Çık";
            }
            else
            {
                string sceneTag = SceneManager.GetActiveScene().name.Contains("Dungeon") ? "Zindan Arenası" : "Kıyıköy · Aervan";
                _miniMapTxt.text = $"<b>{sceneTag}</b>\nSaat: {hh:00}:{mm:00}\nHava: {weather}\n[M] Harita · [Z] Zindan";
            }

            // Interact prompt
            var nearest = NpcInteractable.NearestActive;
            if (nearest != null && _openModal == ModalKind.None)
            {
                _interactRoot.SetActive(true);
                _interactTxt.text = nearest.PromptText;
            }
            else _interactRoot.SetActive(false);
        }

        // =========================================================================
        // MODAL CONTENT BUILDERS (ALL SCROLLABLE — ZERO OVERFLOW!)
        // =========================================================================
        private void RebuildModal()
        {
            for (int i = _modalContent.childCount - 1; i >= 0; i--)
                Destroy(_modalContent.GetChild(i).gameObject);

            switch (_openModal)
            {
                case ModalKind.Egg: _modalTitle.text = "KULUÇKA & YUMURTA (OYUNUN KALBİ)  [K]"; BuildEggModal(); break;
                case ModalKind.Inventory: _modalTitle.text = "ENVANTER & ÖZEL YUMURTA YUVASI  [I]"; BuildInventoryModal(); break;
                case ModalKind.Companion: _modalTitle.text = "KARAKTER & YOLDAŞ  [P]"; BuildCompanionModal(); break;
                case ModalKind.Market: _modalTitle.text = "TİLO'NUN KULUÇKA DÜKKÂNI & PAZAR  [B]"; BuildMarketModal(); break;
                case ModalKind.Crafting: _modalTitle.text = "5 MESLEK & ZANAAT TEZGAHI  [C]"; BuildCraftingModal(); break;
                case ModalKind.Quests: _modalTitle.text = "GÖREVLER & 6 BÖLÜMLÜK HİKÂYE  [J]"; BuildQuestsModal(); break;
                case ModalKind.Dungeon: _modalTitle.text = "ZİNDANLAR, SEVİYE & ZORLUK  [Z]"; BuildDungeonModal(); break;
                case ModalKind.Map: _modalTitle.text = "AERVAN DÜNYA HARİTASI  [M]"; BuildMapModal(); break;
                case ModalKind.Settings: _modalTitle.text = "AYARLAR, KONTROLLER & ERİŞİLEBİLİRLİK  [ESC]"; BuildSettingsModal(); break;
            }
        }

        private void BuildEggModal()
        {
            var gs = GameState.Instance;
            var egg = gs.Kabuk.egg;
            var odds = EggIncubationSystem.CalculateOdds(egg.TotalEffort);

            var top = MakeCard(_modalContent, 840f, 118f);
            Color ec = KabukYeminiCatalog.GetElementColor(egg.GetDominantElement());
            AddLbl(top,
                $"<b>{egg.eggName}</b>  —  Baskın Element: <color=#{ColorUtility.ToHtmlStringRGB(ec)}>{KabukYeminiCatalog.GetElementName(egg.GetDominantElement())}</color>\n" +
                $"Kuluçka: <b>%{egg.incubationProgress:F0}</b>  |  Isı: %{egg.warmth:F0}  |  Temizlik: %{egg.cleanliness:F0}  |  Günlük Besleme: <b>{egg.feedingsToday}/3</b>\n" +
                $"<b>Emek Puanı: {egg.TotalEffort}/100</b>  (Besleme {egg.feedEffort}/30 · Görev {egg.questEffort}/30 · Mini Oyun {egg.miniGameEffort}/20 · Takviye {egg.boosterEffort}/20)\n" +
                $"<color=#93A7C7>Adil Kural: Yumurta satılamaz/kaybolmaz; 10 yumurtada Efsanevi garanti ({egg.hatchPityCounter}/10). Şans satılmaz!</color>",
                12, AuraPalette.TextPrimary, 810f);

            // Transparent Odds Table (PDF Page 4!)
            var oddsCard = MakeCard(_modalContent, 840f, 52f, true);
            AddLbl(oddsCard,
                $"<b>Şans Tablosu:</b>  " +
                $"<color=#B8C6DB>Sıradan %{odds.siradan:F1}</color>   ·   " +
                $"<color=#4AAEFF>Nadir %{odds.nadir:F1}</color>   ·   " +
                $"<color=#C45CFF>Epik %{odds.epik:F1}</color>   ·   " +
                $"<color=#F6B73C>Efsanevi %{odds.efsanevi:F1}</color>   " +
                $"{(egg.CanRollHybrid() ? "<color=#35D67B>[MELEZ AÇIK!]</color>" : (egg.hybridUnlocked ? "[2 elementi 5 puan içine getir]" : ""))}",
                13, AuraPalette.TextPrimary, 810f);

            // 5 Foods Row
            AddLbl(_modalContent, "<b>1. Besle (5 Element Besini — Günde Maks. 3 Besleme):</b>", 13, AuraPalette.SunGold, 820f);
            var fRow = MakeRow(_modalContent, 6f, 56f);
            foreach (var food in KabukYeminiCatalog.EggFoods)
            {
                var fd = food;
                int qty = gs.GetItemQuantity(fd.id);
                MakeBtn(fRow, $"{fd.name}\n<color=#EBF2FF>x{qty} · +8</color>", 162f, 52f, qty > 0 ? fd.tint * 0.65f : AuraPalette.SlateBorder, () =>
                {
                    LocalAuthorityService.Instance.ValidateAndFeedEgg(egg, fd, gs, out string msg);
                    _lastStatusMsg = msg;
                    ShowDialogue("Kuluçka", msg);
                    RebuildModal();
                }, 11);
            }

            // 3 Mini-games Row
            AddLbl(_modalContent, "<b>2. Mini Oyunlar (Isıtma / Ritim / Temizlik — Maks. 20 Emek):</b>", 13, AuraPalette.AuraCyan, 820f);
            var mgRow = MakeRow(_modalContent, 10f, 44f);
            MakeBtn(mgRow, "Isıt (Sıcaklık +22)", 210f, 38f, new Color(0.82f, 0.36f, 0.16f), () => { _lastStatusMsg = EggIncubationSystem.PlayMiniGame(egg, "isitma"); ShowDialogue("Kuluçka", _lastStatusMsg); RebuildModal(); });
            MakeBtn(mgRow, "Ritim Tut (Denge)", 210f, 38f, new Color(0.24f, 0.56f, 0.86f), () => { _lastStatusMsg = EggIncubationSystem.PlayMiniGame(egg, "ritim"); ShowDialogue("Kuluçka", _lastStatusMsg); RebuildModal(); });
            MakeBtn(mgRow, "Kabuğu Temizle", 210f, 38f, new Color(0.22f, 0.68f, 0.48f), () => { _lastStatusMsg = EggIncubationSystem.PlayMiniGame(egg, "temizlik"); ShowDialogue("Kuluçka", _lastStatusMsg); RebuildModal(); });

            // 4 Boosters Row
            AddLbl(_modalContent, "<b>3. Takviyeler (Yalnızca oynayarak kazanılır — Maks. 20 Emek):</b>", 13, AuraPalette.SunGold, 820f);
            var bRow = MakeRow(_modalContent, 8f, 52f);
            foreach (var boost in KabukYeminiCatalog.EggBoosters)
            {
                var bs = boost;
                int qty = gs.GetItemQuantity(bs.id);
                MakeBtn(bRow, $"{bs.name} (x{qty})\n<color=#CBD8EC>{bs.effectDesc}</color>", 202f, 48f, qty > 0 ? AuraPalette.DeepSapphire : AuraPalette.SlateBorder, () =>
                {
                    LocalAuthorityService.Instance.ValidateAndApplyBooster(egg, bs, gs, out string msg);
                    _lastStatusMsg = msg;
                    ShowDialogue("Kuluçka", msg);
                    RebuildModal();
                }, 10);
            }

            // Hatch & Rename Section
            var hCard = MakeCard(_modalContent, 840f, 78f, true);
            if (!egg.isHatched)
            {
                bool ready = egg.incubationProgress >= 100f;
                AddLbl(hCard, ready ? "<color=#35D67B><b>YUMURTA ÇATLAMAYA HAZIR!</b></color> Yoldaşını dünyaya getir." : $"Çatlamaya kalan kuluçka: <b>%{Mathf.Max(0, 100 - egg.incubationProgress):F0}</b> (Besle / Mini Oyun / Görev ile hızlandır.)", 13, AuraPalette.TextPrimary, 540f);
                MakeBtn(hCard, ready ? "YUMURTAYI ÇATLAT!" : "Hazır Değil", 260f, 46f, ready ? AuraPalette.SunGold : AuraPalette.SlateBorder, () =>
                {
                    var res = LocalAuthorityService.Instance.ValidateAndHatchEgg(egg, out string err);
                    if (res != null)
                    {
                        _lastHatchOutcome = res;
                        gs.Kabuk.yoldasSpeciesId = res.species.id;
                        gs.Kabuk.yoldasSpeciesName = res.displayTitle;
                        gs.Kabuk.yoldasElement = res.primaryElement;
                        gs.Kabuk.yoldasRarity = res.rarity;
                        gs.Kabuk.yoldasIsHybrid = res.isHybrid;
                        gs.Kabuk.yoldasCanFly = res.species.canFly;
                        gs.SetActiveCompanion(new CompanionData
                        {
                            companionId = res.species.id,
                            displayName = res.displayTitle,
                            species = res.species.name,
                            grade = res.rarity == YoldasRarity.Efsanevi ? CompanionGrade.S : CompanionGrade.BPlus,
                            level = gs.PlayerLevel,
                            bondPoints = 20,
                            baseAttack = Mathf.RoundToInt(42 * (1f + res.rarityPowerBonusPct))
                        });
                        ShowDialogue("Yumurta Çatladı!", $"{res.displayTitle} ({KabukYeminiCatalog.GetRarityName(res.rarity)}) doğdu! [P] Yoldaş ekranında isim verebilirsin.");
                    }
                    else ShowDialogue("Kuluçka", err);
                    RebuildModal();
                });
            }
            else
            {
                AddLbl(hCard, $"<color=#35D67B><b>DOĞAN YOLDAŞ:</b></color> {gs.Kabuk.yoldasSpeciesName}  ({KabukYeminiCatalog.GetRarityName(gs.Kabuk.yoldasRarity)})", 14, AuraPalette.TextPrimary, 560f);
                MakeBtn(hCard, "Yoldaş Ekranını Aç [P]", 240f, 42f, AuraPalette.AuraCyan, () => OpenModal(ModalKind.Companion));
            }

            if (!string.IsNullOrEmpty(_lastStatusMsg))
                AddLbl(_modalContent, $"<i>Son işlem: {_lastStatusMsg}</i>", 12, AuraPalette.AuraCyan, 820f);
        }

        private void BuildInventoryModal()
        {
            var gs = GameState.Instance;
            var egg = gs.Kabuk.egg;

            // TOP SPECIAL PROTECTED EGG SLOT (PDF Page 4 & 7!)
            var eggSlot = MakeCard(_modalContent, 840f, 56f, true);
            AddLbl(eggSlot, $"<b>[ÖZEL YUVA · KORUMALI]</b>  {egg.eggName}  ·  Kuluçka %{egg.incubationProgress:F0}  ·  Emek {egg.TotalEffort}/100  <color=#93A7C7>(Satılamaz / Kaybolmaz)</color>", 12, AuraPalette.SunGold, 650f);
            MakeBtn(eggSlot, "Kuluçka [K]", 150f, 36f, AuraPalette.AuraCyan, () => OpenModal(ModalKind.Egg), 12);

            // Filter row
            var fRow = MakeRow(_modalContent, 6f, 34f);
            foreach (var f in new[] { "Tümü", "Ekipman", "Besin", "Takviye", "Tüketim", "Malzeme" })
            {
                string fv = f;
                MakeBtn(fRow, f, 112f, 30f, _invFilter == f ? AuraPalette.SunGold : AuraPalette.SlateBorder, () => { _invFilter = fv; _selectedInvIdx = -1; RebuildModal(); }, 11);
            }

            var mainRow = MakeRow(_modalContent, 12f, 360f);
            var gridCard = MakeCard(mainRow, 548f, 360f);
            var gridGo = new GameObject("BagGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(gridCard, false);
            var glg = gridGo.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(124f, 52f);
            glg.spacing = new Vector2(7f, 7f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;

            var filtered = new List<int>();
            for (int i = 0; i < gs.InventoryItems.Count; i++)
            {
                var it = gs.InventoryItems[i];
                bool isEq = gs.EquippedSlots.ContainsKey(it.slot);
                if (_invFilter == "Tümü" || (_invFilter == "Ekipman" && isEq) || it.slot == _invFilter)
                    filtered.Add(i);
            }

            for (int s = 0; s < 24; s++)
            {
                if (s < filtered.Count)
                {
                    int idx = filtered[s];
                    var it = gs.InventoryItems[idx];
                    Color bg = _selectedInvIdx == idx ? AuraPalette.SunGold * 0.85f : GradeColor(it.grade) * 0.42f;
                    MakeBtn(gridGo.transform, $"[{it.grade}] {it.name}\n<color=#EBF2FF>x{it.quantity}</color>", 124f, 52f, bg, () => { _selectedInvIdx = idx; RebuildModal(); }, 10);
                }
                else MakeBtn(gridGo.transform, "<color=#5B7396>[Boş]</color>", 124f, 52f, AuraPalette.DeepSapphire, null, 10);
            }

            // Right inspector with real CP delta + Use/Equip + Sell!
            var insp = MakeCard(mainRow, 280f, 360f);
            AddLbl(insp, "<b>EŞYA DETAYI</b>", 15, AuraPalette.SunGold);
            if (_selectedInvIdx >= 0 && _selectedInvIdx < gs.InventoryItems.Count)
            {
                var it = gs.InventoryItems[_selectedInvIdx];
                bool isEq = gs.EquippedSlots.ContainsKey(it.slot);
                int delta = isEq ? (it.cpBonus - gs.GetEquippedSlotCp(it.slot)) : 0;
                string deltaTxt = isEq ? $"\nFark: <color={(delta >= 0 ? "#35D67B" : "#FF6666")}>{(delta >= 0 ? "+" : "")}{delta} CP</color>" : "";
                int sellPx = MarketSystem.GetSellUnitPrice(it);

                AddLbl(insp, $"<b>{it.name}</b>  [{it.grade}]\nTür: {it.slot}\nAdet: x{it.quantity}\nCP: +{it.cpBonus}{deltaTxt}", 13, AuraPalette.TextPrimary);
                int idxUse = _selectedInvIdx;
                string btnLbl = isEq ? "KUŞAN" : (it.slot == "Besin" || it.slot == "Takviye" ? "KULUÇKAYA GİT" : (it.slot == "Tüketim" ? "KULLAN" : "ZANAAT [C]"));
                MakeBtn(insp, btnLbl, 248f, 38f, AuraPalette.Emerald, () =>
                {
                    if (it.slot == "Besin" || it.slot == "Takviye") { OpenModal(ModalKind.Egg); return; }
                    if (it.slot == "Malzeme") { OpenModal(ModalKind.Crafting); return; }
                    string m = gs.UseOrEquipItem(idxUse);
                    ShowDialogue("Envanter", m);
                    _selectedInvIdx = -1;
                    RebuildModal();
                }, 12);
                MakeBtn(insp, $"SAT (+{sellPx} Altın)", 248f, 34f, AuraPalette.EmberOrange, () =>
                {
                    string m = gs.SellInventoryItem(idxUse, 1);
                    ShowDialogue("Tilo", m);
                    _selectedInvIdx = -1;
                    RebuildModal();
                }, 12);
            }
            else AddLbl(insp, "Soldaki 24 slotluk çantadan bir eşya seç.\n\nKuşanılmış ekipmanları çıkarmak için [P] Karakter/Yoldaş penceresini aç.", 12, AuraPalette.TextMuted);
        }

        private void BuildCompanionModal()
        {
            var gs = GameState.Instance;
            var k = gs.Kabuk;
            var cols = MakeRow(_modalContent, 12f, 460f);

            var left = MakeCard(cols, 412f, 460f);
            AddLbl(left, $"<b>{gs.PlayerName}</b>  •  Sv.{gs.PlayerLevel}", 18, AuraPalette.SunGold);
            AddLbl(left, $"Irk: <b>{k.GetRaceDef().displayName}</b> ({k.GetRaceDef().bonusLabel})\nSınıf: <b>{k.GetClassDef().displayName}</b> — {k.GetClassDef().weaponDesc}\nDuruş: {k.GetClassDef().stanceDesc}\nToplam CP: <color=#38D8FF><b>{gs.GetTotalCombatPower()}</b></color>", 13, AuraPalette.TextPrimary);

            AddLbl(left, "<b>KUŞANILMIŞ EKİPMAN (6 YUVA)</b>", 14, AuraPalette.SunGold);
            foreach (var kv in gs.EquippedSlots.ToList())
            {
                bool empty = string.IsNullOrEmpty(kv.Value) || kv.Value == "Boş";
                int cp = gs.GetEquippedSlotCp(kv.Key);
                var r = MakeCard(left, 384f, 42f, true);
                AddLbl(r, $"{kv.Key}: <b>{(empty ? "Boş" : $"{kv.Value} (+{cp})")}</b>", 12, empty ? AuraPalette.TextMuted : AuraPalette.TextPrimary, 270f);
                if (!empty)
                {
                    string sk = kv.Key;
                    MakeBtn(r, "Çıkar", 80f, 28f, AuraPalette.EmberOrange, () => { ShowDialogue("Ekipman", gs.UnequipSlot(sk)); RebuildModal(); }, 11);
                }
            }

            var right = MakeCard(cols, 412f, 460f);
            AddLbl(right, "<b>YOLDAŞ BİLGİSİ & BAĞ</b>", 16, AuraPalette.AuraCyan);
            if (gs.ActiveCompanion != null)
            {
                string nm = string.IsNullOrEmpty(k.yoldasCustomName) ? gs.ActiveCompanion.displayName : k.yoldasCustomName;
                AddLbl(right,
                    $"Adı: <b>{nm}</b>\nTür: {k.yoldasSpeciesName}\nElement: {KabukYeminiCatalog.GetElementName(k.yoldasElement)}\nNadirlik: {KabukYeminiCatalog.GetRarityName(k.yoldasRarity)} (Adil güç farkı maks. %10)\nEvre: <b>{k.GetYoldasStageLabel(gs.PlayerLevel)}</b>\nBağ Puanı: {gs.ActiveCompanion.bondPoints}",
                    13, AuraPalette.TextPrimary);

                var nameIn = MakeInput(right, "Yoldaşına isim ver...", _pendingNameInput, 360f, 36f);
                MakeBtn(right, "İSMİ KAYDET", 200f, 36f, AuraPalette.Emerald, () =>
                {
                    if (!string.IsNullOrWhiteSpace(nameIn.text))
                    {
                        k.yoldasCustomName = nameIn.text.Trim();
                        gs.ActiveCompanion.displayName = k.yoldasCustomName;
                        ShowDialogue("Yoldaş", $"Yoldaşının yeni adı: {k.yoldasCustomName}!");
                        RebuildModal();
                    }
                }, 12);
                AddLbl(right, "<i>İpucu: Binek için [R] tuşuna bas (savaşta binilmez).</i>", 11, AuraPalette.TextMuted);
            }
            else
            {
                AddLbl(right, "Henüz yumurtan çatlamadı!\n[K] Kuluçka ekranından yumurtanı besleyip ısıtarak ilk yoldaşını doğurabilirsin.", 13, AuraPalette.TextMuted);
                MakeBtn(right, "Kuluçka Ekranına Git [K]", 260f, 40f, AuraPalette.SunGold, () => OpenModal(ModalKind.Egg));
            }
        }

        private void BuildMarketModal()
        {
            var gs = GameState.Instance;
            var tabs = MakeRow(_modalContent, 8f, 36f);
            foreach (var t in new[] { "Al", "Sat", "Sıralama" })
            {
                string tv = t;
                MakeBtn(tabs, t == "Al" ? "Tilo'dan Satın Al" : (t == "Sat" ? "Eşya Sat" : "Sıralama Tablosu"), 180f, 32f,
                    _marketTab == t ? AuraPalette.SunGold : AuraPalette.SlateBorder, () => { _marketTab = tv; RebuildModal(); }, 12);
            }

            if (_marketTab == "Al")
            {
                var frow = MakeRow(_modalContent, 6f, 32f);
                foreach (var c in new[] { "Tümü", "Besin", "Silah", "Zırh", "İksir", "Malzeme", "Aksesuar" })
                {
                    string cv = c;
                    MakeBtn(frow, c, 94f, 28f, _marketCat == c ? AuraPalette.AuraCyan : AuraPalette.SlateBorder, () => { _marketCat = cv; RebuildModal(); }, 11);
                }
                var sRow = MakeRow(_modalContent, 8f, 34f);
                var search = MakeInput(sRow, "Eşya ara...", _marketSearch, 420f, 30f);
                MakeBtn(sRow, "Ara", 90f, 30f, AuraPalette.DeepSapphire, () => { _marketSearch = search.text; RebuildModal(); }, 11);

                foreach (var item in MarketSystem.QueryListings(_marketCat, _marketSearch))
                {
                    var r = MakeCard(_modalContent, 835f, 56f, true);
                    AddLbl(r, $"<color=#{ColorUtility.ToHtmlStringRGB(GradeColor(item.grade))}>[{item.grade}]</color> <b>{item.name}</b> x{item.quantity}   ·   <color=#F6B73C>{item.price} {item.currency}</color>\n<color=#93A7C7>{item.description}</color>", 12, AuraPalette.TextPrimary, 660f);
                    var iref = item;
                    MakeBtn(r, "SATIN AL", 130f, 36f, AuraPalette.Emerald, () =>
                    {
                        MarketSystem.TryPurchase(gs, iref, out string msg);
                        ShowDialogue("Tilo", msg);
                        RebuildModal();
                    }, 11);
                }
            }
            else if (_marketTab == "Sat")
            {
                AddLbl(_modalContent, "<b>Çantandaki Eşyaları Altına Sat</b> (Yumurta özel yuvada olduğu için satılamaz!)", 12, AuraPalette.TextMuted, 820f);
                for (int i = 0; i < gs.InventoryItems.Count; i++)
                {
                    var it = gs.InventoryItems[i];
                    int unit = MarketSystem.GetSellUnitPrice(it);
                    int idx = i;
                    var r = MakeCard(_modalContent, 835f, 48f, true);
                    AddLbl(r, $"[{it.grade}] <b>{it.name}</b> (x{it.quantity})  ·  Birim: <color=#F6B73C>{unit} Altın</color>", 12, AuraPalette.TextPrimary, 640f);
                    MakeBtn(r, $"1 Sat (+{unit})", 150f, 32f, AuraPalette.EmberOrange, () =>
                    {
                        ShowDialogue("Tilo", gs.SellInventoryItem(idx, 1));
                        RebuildModal();
                    }, 11);
                }
            }
            else
            {
                var lrow = MakeRow(_modalContent, 8f, 34f);
                MakeBtn(lrow, "Savaş Gücü", 150f, 30f, _lbCat == LeaderboardCategory.CombatPower ? AuraPalette.AuraCyan : AuraPalette.SlateBorder, () => { _lbCat = LeaderboardCategory.CombatPower; RebuildModal(); }, 11);
                MakeBtn(lrow, "Seviye & Görev", 150f, 30f, _lbCat == LeaderboardCategory.LevelDungeon ? AuraPalette.AuraCyan : AuraPalette.SlateBorder, () => { _lbCat = LeaderboardCategory.LevelDungeon; RebuildModal(); }, 11);
                MakeBtn(lrow, "Haftalık Hız", 150f, 30f, _lbCat == LeaderboardCategory.WeeklySpeedrun ? AuraPalette.AuraCyan : AuraPalette.SlateBorder, () => { _lbCat = LeaderboardCategory.WeeklySpeedrun; RebuildModal(); }, 11);
                MakeBtn(lrow, "Yoldaş Bağı", 150f, 30f, _lbCat == LeaderboardCategory.CompanionBond ? AuraPalette.AuraCyan : AuraPalette.SlateBorder, () => { _lbCat = LeaderboardCategory.CompanionBond; RebuildModal(); }, 11);

                foreach (var e in MarketSystem.GetLeaderboard(gs, _lbCat))
                {
                    var r = MakeCard(_modalContent, 835f, 42f, true);
                    AddLbl(r, $"<b>#{e.rank}</b>   [{e.grade}]   <b>{e.username}</b>   ({e.guild})   —   <color=#38D8FF>{e.score}</color>", 13, AuraPalette.TextPrimary, 780f);
                }
            }
        }

        private void BuildCraftingModal()
        {
            var gs = GameState.Instance;
            foreach (var rec in CraftingSystem.Recipes)
            {
                int have = gs.GetItemQuantity(rec.requiredItemId);
                bool can = CraftingSystem.CanCraft(gs, rec);
                var row = MakeCard(_modalContent, 835f, 58f, true);
                AddLbl(row, $"<color=#F6B73C>[{rec.category}]</color> <b>{rec.name}</b> {(rec.cpBonus > 0 ? $"(+{rec.cpBonus} CP)" : "")}\nGereken: {have}/{rec.requiredQuantity} {rec.requiredItemName}", 12, AuraPalette.TextPrimary, 660f);
                var rf = rec;
                MakeBtn(row, can ? "ÜRET" : "Yetersiz", 136f, 36f, can ? AuraPalette.Emerald : AuraPalette.SlateBorder, () =>
                {
                    CraftingSystem.TryCraft(gs, rf, out string msg);
                    ShowDialogue("Zanaat", msg);
                    RebuildModal();
                }, 12);
            }
        }

        private void BuildQuestsModal()
        {
            var gs = GameState.Instance;
            var act = gs.GetCurrentActiveQuest();
            int actCh = act != null ? act.chapter : 999;
            var summaries = gs.Kabuk.BuildSixChapterSummaries();

            for (int i = 0; i < gs.MandatoryQuests.Count; i++)
            {
                var q = gs.MandatoryQuests[i];
                string badge = q.isCompleted ? "<color=#35D67B>[TAMAM]</color>" : (q.chapter == actCh ? "<color=#F6B73C>[AKTİF]</color>" : "<color=#6F85A6>[SONRAKİ]</color>");
                var card = MakeCard(_modalContent, 835f, 78f);
                AddLbl(card, $"{badge}  <b>{(i < summaries.Count ? summaries[i] : q.title)}</b>\n<color=#CBD8EC>Görev: {q.objectiveDesc}</color>\n<color=#38D8FF>Ödül: {q.rewardDesc}</color>", 12, AuraPalette.TextPrimary, 810f);
            }
        }

        private void BuildDungeonModal()
        {
            var gs = GameState.Instance;
            var spec = DungeonSystem.GetDifficulty(_selectedDifficulty);

            // Active run banner (with safe early exit!)
            if (DungeonSystem.ActiveRun != null && DungeonSystem.ActiveRun.isActive && SceneManager.GetActiveScene().name.Contains("Dungeon"))
            {
                var run = DungeonSystem.ActiveRun;
                var ab = MakeCard(_modalContent, 835f, 62f, true);
                AddLbl(ab, $"<b>AKTİF ZİNDAN:</b> {run.dungeonName} [{DungeonSystem.GetDifficulty(run.difficulty).label}]  ·  Süre: {run.elapsedSeconds:F0} sn\n<i>Taktik: {run.bossTactic}</i>", 12, AuraPalette.SunGold, 610f, 44f);
                MakeBtn(ab, "Kıyıköy'e Dön", 180f, 38f, AuraPalette.CrimsonDanger, () =>
                {
                    DungeonSystem.AbandonActiveRun();
                    CloseModal();
                    SceneManager.LoadScene("03_Kiyikoy");
                }, 12);
            }

            // Difficulty tabs (Normal / Zor / Kabus / Efsanevi)
            var dCard = MakeCard(_modalContent, 835f, 92f);
            AddLbl(dCard, $"<b>Zorluk Derecesi Seç</b>  (Mevcut Seviyen: <color=#F6B73C><b>Sv.{gs.PlayerLevel}</b></color>)", 13, AuraPalette.TextPrimary, 805f, 20f);
            var dRow = MakeRow(dCard, 8f, 34f);
            foreach (var d in DungeonSystem.Difficulties)
            {
                var dv = d.difficulty;
                bool active = _selectedDifficulty == dv;
                MakeBtn(dRow, $"{d.label} (+Sv.{d.levelOffset})", 194f, 32f, active ? d.color : AuraPalette.SlateBorder, () =>
                {
                    _selectedDifficulty = dv;
                    RebuildModal();
                }, 12);
            }
            AddLbl(dCard,
                $"Seçili: <color=#{ColorUtility.ToHtmlStringRGB(spec.color)}><b>{spec.label}</b></color>   ·   " +
                $"Boss HP: <b>x{spec.hpMult:F2}</b>   ·   Hasar: <b>x{spec.atkMult:F2}</b>   ·   Ödül/XP: <b>x{spec.rewardMult:F2}</b>   ·   " +
                $"Kadim Toz: <b>%{spec.ancientDustChance * 100:F0}</b>" +
                (spec.grantsBalanceCharm ? "   ·   <color=#35D67B>+ Denge Tılsımı</color>" : ""),
                11, AuraPalette.TextPrimary, 805f, 18f);

            // All 6 Story Dungeons with strict level gates
            foreach (var dng in DungeonSystem.Dungeons)
            {
                int req = DungeonSystem.GetRequiredLevel(dng, _selectedDifficulty);
                bool canEnter = DungeonSystem.CanEnter(gs.PlayerLevel, dng, _selectedDifficulty, out string reason);
                var rec = DungeonSystem.GetRecord(dng.id, _selectedDifficulty);

                int estGold = Mathf.RoundToInt(dng.baseGoldReward * spec.rewardMult);
                int estXp = Mathf.RoundToInt(dng.baseXpReward * spec.rewardMult);
                int estHp = Mathf.RoundToInt(dng.baseBossHp * spec.hpMult);

                string badge = canEnter
                    ? $"<color=#35D67B>[AÇIK · Sv.{req}+]</color>"
                    : (!dng.isScenePlayable ? "<color=#93A7C7>[YAKINDA]</color>" : $"<color=#FF6666>[KİLİTLİ · Sv.{req} Gerekli]</color>");
                string recTxt = rec != null ? $"  ·  Rekor: {rec.clearCount}x ({rec.bestTimeSeconds:F0} sn)" : "";

                var card = MakeCard(_modalContent, 835f, 84f, true);
                AddLbl(card,
                    $"{badge}  <b>Bölüm {dng.chapter}: {dng.name}</b>  <color=#8DD8FF>({dng.regionName})</color>{recTxt}\n" +
                    $"Patron: <b>{dng.bossName}</b> (HP {estHp})  ·  Ödül: <color=#F6B73C>{estGold} Altın</color>, <color=#38D8FF>{estXp} XP</color>\n" +
                    $"<i>Taktik: {dng.bossTactic}</i>",
                    11, AuraPalette.TextPrimary, 660f, 68f);

                var dRef = dng;
                var diffRef = _selectedDifficulty;
                MakeBtn(card, canEnter ? "GİR" : (!dng.isScenePlayable ? "Yakında" : $"Sv.{req}"), 136f, 40f,
                    canEnter ? spec.color : AuraPalette.SlateBorder,
                    canEnter ? (Action)(() =>
                    {
                        if (DungeonSystem.TryStartRun(gs, dRef, diffRef, out string msg))
                        {
                            CloseModal();
                            SceneManager.LoadScene(dRef.sceneName);
                        }
                        else ShowDialogue("Zindan", msg);
                    }) : null, 12);
            }
        }

        private void BuildMapModal()
        {
            AddLbl(_modalContent, "<b>Aervan Kıtası — 6 Ana Bölge & Hızlı Seyahat</b>", 14, AuraPalette.SunGold, 820f);
            foreach (var r in KabukYeminiCatalog.Regions)
            {
                var card = MakeCard(_modalContent, 835f, 68f, true);
                AddLbl(card,
                    $"<b>Bölüm {r.chapter}: {r.name}</b> ({r.levelRange})  ·  Canavarlar: {r.mobsDesc}\n" +
                    $"<color=#FF8866>Patron: {r.bossName}</color> — <i>Taktik: {r.bossTactic}</i>",
                    12, AuraPalette.TextPrimary, 640f);
                bool playableNow = r.id == RegionId.Kiyikoy;
                MakeBtn(card, playableNow ? "Buradasın / Git" : "Yakında", 150f, 36f, playableNow ? AuraPalette.Emerald : AuraPalette.SlateBorder, playableNow ? (Action)(() =>
                {
                    CloseModal();
                    if (SceneManager.GetActiveScene().name != "03_Kiyikoy")
                        SceneManager.LoadScene("03_Kiyikoy");
                }) : null, 11);
            }
        }

        private void BuildSettingsModal()
        {
            var k = GameState.Instance.Kabuk;
            var ctrl = MakeCard(_modalContent, 835f, 128f);
            AddLbl(ctrl,
                "<b>KONTROLLER (KABUK YEMİNİ):</b>\n" +
                "• <b>WASD</b>: Hareket · <b>Caps Lock</b>: Yürü/Koş (2 / 5 m/sn) · <b>Shift</b>: Depar (7,5 m/sn)\n" +
                "• <b>Space</b>: Zıpla / Sv.30+ Süzül · <b>Ctrl</b>: Kaçınma · <b>Q</b>: Savunma · <b>R</b>: Binek (savaşta kapalı)\n" +
                "• <b>Sol Tık</b>: 3'lü Kombo · <b>Sağ Tık</b>: Kamera · <b>1–8</b>: Yetenekler · <b>F</b>: Etkileşim\n" +
                "• <b>I</b>: Envanter · <b>K</b>: Kuluçka · <b>M</b>: Harita · <b>P</b>: Karakter/Yoldaş · <b>B</b>: Tilo · <b>C</b>: Meslek · <b>J</b>: Görev",
                12, AuraPalette.TextPrimary, 805f);

            var acc = MakeCard(_modalContent, 835f, 96f);
            AddLbl(acc, $"<b>ERİŞİLEBİLİRLİK:</b>  Yazı Boyutu: %{k.uiTextScale * 100:F0}  ·  Efekt Azaltma: {(k.reducedVfx ? "Açık" : "Kapalı")}  ·  Renk Modu: {k.colorBlindMode}", 13, AuraPalette.AuraCyan, 805f);
            var r = MakeRow(acc, 8f, 36f);
            MakeBtn(r, "Efekt Azaltma", 150f, 32f, k.reducedVfx ? AuraPalette.Emerald : AuraPalette.SlateBorder, () => { k.reducedVfx = !k.reducedVfx; RebuildModal(); }, 11);
            MakeBtn(r, "Renk Körlüğü Modu", 170f, 32f, AuraPalette.DeepSapphire, () => { k.colorBlindMode = (ColorBlindMode)(((int)k.colorBlindMode + 1) % 4); RebuildModal(); }, 11);
            MakeBtn(r, "Yazı %100 / %115", 160f, 32f, AuraPalette.DeepSapphire, () =>
            {
                k.uiTextScale = k.uiTextScale > 1.05f ? 1.0f : 1.15f;
                if (_scaler != null) _scaler.referenceResolution = k.uiTextScale > 1.05f ? new Vector2(1120, 630) : new Vector2(1280, 720);
                RebuildModal();
            }, 11);
            MakeBtn(r, "Kaydet", 120f, 32f, AuraPalette.SunGold, () => { GameState.Instance.SaveNow(); ShowDialogue("Sistem", "Oyun kaydedildi."); }, 11);
        }

        // =========================================================================
        // UI BUILDERS (PDF PAGE 7 EXACT LAYOUT!)
        // =========================================================================
        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(es);
        }

        private void BuildCanvas()
        {
            var go = new GameObject("KabukYeminiCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            _scaler = go.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1280f, 720f);
            _scaler.matchWidthOrHeight = 0.5f;
        }

        private void BuildHud()
        {
            // 1. TOP-LEFT: Portrait + Level + HP / Mana / SP / XP (generous heights — zero overlap!)
            var tl = MakePanel(_canvas.transform, "PortraitHud", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(308, 138), AuraPalette.ObsidianNight, 0.90f);
            var tlv = tl.gameObject.AddComponent<VerticalLayoutGroup>();
            tlv.padding = new RectOffset(10, 10, 8, 8); tlv.spacing = 4;
            tlv.childControlWidth = true; tlv.childControlHeight = true;
            tlv.childForceExpandWidth = true; tlv.childForceExpandHeight = false;
            _charHeader = AddLbl(tl, "YeminTaşıyan • Sv.1", 12, AuraPalette.SunGold, 288f, 22f);
            (_hpFill, _hpTxt) = MakeBar(tl, new Color(0.18f, 0.78f, 0.42f), 288f, 19f);
            (_manaFill, _manaTxt) = MakeBar(tl, new Color(0.20f, 0.56f, 0.96f), 288f, 17f);
            (_stamFill, _stamTxt) = MakeBar(tl, new Color(0.92f, 0.70f, 0.22f), 288f, 16f);
            (_xpFill, _xpTxt) = MakeBar(tl, new Color(0.56f, 0.38f, 0.98f), 288f, 15f);

            // 1b. BELOW TOP-LEFT: Egg / Companion Pulse Ring (proper HorizontalLayoutGroup directly on panel!)
            var ep = MakePanel(_canvas.transform, "EggPulseHud", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -158), new Vector2(308, 56), AuraPalette.ObsidianNight, 0.88f);
            var eph = ep.gameObject.AddComponent<HorizontalLayoutGroup>();
            eph.padding = new RectOffset(10, 10, 8, 8); eph.spacing = 10;
            eph.childAlignment = TextAnchor.MiddleLeft;
            eph.childControlWidth = false; eph.childControlHeight = false;
            eph.childForceExpandWidth = false; eph.childForceExpandHeight = false;
            var ringGo = new GameObject("PulseRing", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            ringGo.transform.SetParent(ep, false);
            var rle = ringGo.GetComponent<LayoutElement>(); rle.preferredWidth = 36; rle.preferredHeight = 36;
            ringGo.GetComponent<RectTransform>().sizeDelta = new Vector2(36, 36);
            _eggPulseRing = ringGo.GetComponent<Image>();
            _eggPulseRing.sprite = MakeCircleSprite(64);
            _eggPulseRing.color = AuraPalette.AuraCyan;
            var epBtn = ringGo.AddComponent<Button>();
            epBtn.onClick.AddListener(() => ToggleModal(ModalKind.Egg));
            _eggPulseTxt = AddLbl(ep, "Yumurta Nabzı", 11, AuraPalette.TextPrimary, 238f, 40f);
            _eggPulseTxt.rectTransform.sizeDelta = new Vector2(238f, 40f);

            // 2. TOP-CENTER: Compass + Target HP
            var tc = MakePanel(_canvas.transform, "CompassBar", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(460, 32), AuraPalette.ObsidianNight, 0.86f);
            _compassTxt = AddLbl(tc, "Pusula: K", 12, AuraPalette.TextPrimary, 440f, 30f);
            _compassTxt.alignment = TextAnchor.MiddleCenter;
            _compassTxt.rectTransform.anchorMin = Vector2.zero; _compassTxt.rectTransform.anchorMax = Vector2.one;
            _compassTxt.rectTransform.offsetMin = Vector2.zero; _compassTxt.rectTransform.offsetMax = Vector2.zero;

            var tgt = MakePanel(_canvas.transform, "TargetBar", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(440, 48), AuraPalette.ObsidianNight, 0.92f);
            _targetRoot = tgt.gameObject;
            var tv = tgt.gameObject.AddComponent<VerticalLayoutGroup>();
            tv.padding = new RectOffset(10, 10, 6, 6); tv.spacing = 4;
            tv.childControlWidth = true; tv.childControlHeight = true; tv.childForceExpandHeight = false;
            _targetTxt = AddLbl(tgt, "Hedef", 12, AuraPalette.EmberOrange, 420f, 18f);
            (_targetFill, _) = MakeBar(tgt, AuraPalette.CrimsonDanger, 420f, 14f);
            _targetRoot.SetActive(false);

            // 3. TOP-RIGHT: Minimap (clock/weather) + Quest Tracker below (zero spillover!)
            var mm = MakePanel(_canvas.transform, "MiniMapBox", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -12), new Vector2(246, 98), AuraPalette.DeepSapphire, 0.92f);
            var mmv = mm.gameObject.AddComponent<VerticalLayoutGroup>();
            mmv.padding = new RectOffset(12, 12, 8, 8);
            mmv.childControlWidth = true; mmv.childControlHeight = true; mmv.childForceExpandHeight = false;
            _miniMapTxt = AddLbl(mm, "Kıyıköy", 12, AuraPalette.TextPrimary, 222f, 82f);

            var qt = MakePanel(_canvas.transform, "QuestTracker", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -118), new Vector2(246, 126), AuraPalette.ObsidianNight, 0.88f);
            var qtv = qt.gameObject.AddComponent<VerticalLayoutGroup>();
            qtv.padding = new RectOffset(12, 12, 8, 8);
            qtv.childControlWidth = true; qtv.childControlHeight = true; qtv.childForceExpandHeight = false;
            _questTxt = AddLbl(qt, "Görev", 11, AuraPalette.TextPrimary, 222f, 110f);

            // CENTER-BOTTOM INTERACT PROMPT ([F])
            var ip = MakePanel(_canvas.transform, "InteractPrompt", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 198), new Vector2(390, 36), AuraPalette.ObsidianNight, 0.94f);
            _interactRoot = ip.gameObject;
            _interactTxt = AddLbl(ip, "[F] Konuş", 13, AuraPalette.SunGold, 370f, 34f);
            _interactTxt.alignment = TextAnchor.MiddleCenter;
            _interactTxt.rectTransform.anchorMin = Vector2.zero; _interactTxt.rectTransform.anchorMax = Vector2.one;
            _interactTxt.rectTransform.offsetMin = Vector2.zero; _interactTxt.rectTransform.offsetMax = Vector2.zero;
            _interactRoot.SetActive(false);

            // NPC DIALOGUE BANNER (above skill bar — never overlaps!)
            var dlg = MakePanel(_canvas.transform, "NpcDialogue", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 122), new Vector2(600, 62), AuraPalette.ObsidianNight, 0.95f);
            _dialogueRoot = dlg.gameObject;
            var dlv = dlg.gameObject.AddComponent<VerticalLayoutGroup>();
            dlv.padding = new RectOffset(14, 14, 8, 8);
            dlv.childControlWidth = true; dlv.childControlHeight = true; dlv.childForceExpandHeight = false;
            _dialogueTxt = AddLbl(dlg, "", 12, AuraPalette.TextPrimary, 572f, 46f);
            _dialogueRoot.SetActive(false);

            // 4. BOTTOM-LEFT: Chat (Genel | Parti | Lonca) — clean Mask prevents overflow!
            var ch = MakePanel(_canvas.transform, "ChatBox", new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 12), new Vector2(316, 142), AuraPalette.ObsidianNight, 0.88f);
            var chv = ch.gameObject.AddComponent<VerticalLayoutGroup>();
            chv.padding = new RectOffset(10, 10, 8, 8); chv.spacing = 6;
            chv.childControlWidth = true; chv.childControlHeight = true; chv.childForceExpandHeight = false;
            var cTabs = MakeRow(ch, 5f, 22f);
            foreach (var c in new[] { "Genel", "Parti", "Lonca" })
            {
                string cv = c;
                MakeBtn(cTabs, c, 70f, 22f, _chatChannel == c ? AuraPalette.AuraCyan : AuraPalette.DeepSapphire, () => { _chatChannel = cv; PushChat(cv, $"{cv} kanalı seçildi."); }, 10);
            }
            _chatTxt = AddLbl(ch, "", 10, AuraPalette.TextPrimary, 296f, 96f);

            // 5. BOTTOM-CENTER: 1–8 Skill Hotbar (wider buttons + BestFit!)
            var sb = MakePanel(_canvas.transform, "SkillBar8", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(612, 68), AuraPalette.ObsidianNight, 0.92f);
            var sh = sb.gameObject.AddComponent<HorizontalLayoutGroup>();
            sh.padding = new RectOffset(6, 6, 6, 6); sh.spacing = 4; sh.childAlignment = TextAnchor.MiddleCenter;
            sh.childControlWidth = false; sh.childControlHeight = false;
            for (int i = 0; i < 8; i++)
            {
                int slot = i + 1;
                var btn = MakeBtn(sb, "", 71f, 54f, AuraPalette.DeepSapphire, () => { if (_player != null) _player.TriggerSkillSlot(slot); }, 9);
                _skillLabels[i] = btn.GetComponentInChildren<Text>();
                _skillLabels[i].resizeTextForBestFit = true; _skillLabels[i].resizeTextMinSize = 8; _skillLabels[i].resizeTextMaxSize = 11;
                var cdGo = new GameObject($"CD_{slot}", typeof(RectTransform), typeof(Text));
                cdGo.transform.SetParent(btn.transform, false);
                var cdRt = cdGo.GetComponent<RectTransform>();
                cdRt.anchorMin = Vector2.zero; cdRt.anchorMax = Vector2.one; cdRt.offsetMin = Vector2.zero; cdRt.offsetMax = Vector2.zero;
                _skillCds[i] = cdGo.GetComponent<Text>();
                _skillCds[i].font = _font; _skillCds[i].fontSize = 18; _skillCds[i].fontStyle = FontStyle.Bold;
                _skillCds[i].color = AuraPalette.SunGold; _skillCds[i].alignment = TextAnchor.MiddleCenter;
                cdGo.SetActive(false);
            }

            // 6. BOTTOM-RIGHT: Clean 3x3 Menu Grid (including Zindan [Z]!)
            var mn = MakePanel(_canvas.transform, "MenuCluster", new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 12), new Vector2(304, 108), AuraPalette.ObsidianNight, 0.90f);
            var mg = mn.gameObject.AddComponent<GridLayoutGroup>();
            mg.padding = new RectOffset(6, 6, 6, 6); mg.spacing = new Vector2(4, 4);
            mg.cellSize = new Vector2(94, 29); mg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; mg.constraintCount = 3;
            MakeBtn(mn, "Çanta [I]", 94, 29, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Inventory), 10);
            MakeBtn(mn, "Kuluçka [K]", 94, 29, new Color(0.18f, 0.48f, 0.56f), () => ToggleModal(ModalKind.Egg), 10);
            MakeBtn(mn, "Zindan [Z]", 94, 29, new Color(0.48f, 0.20f, 0.46f), () => ToggleModal(ModalKind.Dungeon), 10);
            MakeBtn(mn, "Harita [M]", 94, 29, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Map), 10);
            MakeBtn(mn, "Yoldaş [P]", 94, 29, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Companion), 10);
            MakeBtn(mn, "Tilo [B]", 94, 29, new Color(0.46f, 0.34f, 0.14f), () => ToggleModal(ModalKind.Market), 10);
            MakeBtn(mn, "Meslek [C]", 94, 29, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Crafting), 10);
            MakeBtn(mn, "Görev [J]", 94, 29, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Quests), 10);
            MakeBtn(mn, "Ayar [Esc]", 94, 29, AuraPalette.SlateBorder, () => ToggleModal(ModalKind.Settings), 10);
        }

        private void BuildModalShell()
        {
            _modalBackdrop = new GameObject("ModalBackdrop", typeof(RectTransform), typeof(Image));
            _modalBackdrop.transform.SetParent(_canvas.transform, false);
            var brt = _modalBackdrop.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            _modalBackdrop.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.74f);

            var panel = MakePanel(_modalBackdrop.transform, "ModalPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 588f), AuraPalette.ObsidianNight, 0.97f);
            var pv = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            pv.padding = new RectOffset(16, 16, 12, 14); pv.spacing = 8; pv.childForceExpandHeight = false;

            var hdr = MakeRow(panel, 10f, 38f);
            _modalTitle = AddLbl(hdr, "MODAL", 16, AuraPalette.SunGold, 760f);
            MakeBtn(hdr, "✕ Kapat", 96f, 32f, AuraPalette.CrimsonDanger, CloseModal, 12);

            // SCROLLRECT BODY — ZERO OVERFLOW EVER!
            var scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect), typeof(LayoutElement));
            scrollGo.transform.SetParent(panel, false);
            scrollGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.02f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;
            var sle = scrollGo.GetComponent<LayoutElement>(); sle.preferredWidth = 868f; sle.preferredHeight = 510f;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            _modalContent = contentGo.GetComponent<RectTransform>();
            _modalContent.anchorMin = new Vector2(0, 1); _modalContent.anchorMax = new Vector2(1, 1);
            _modalContent.pivot = new Vector2(0.5f, 1); _modalContent.anchoredPosition = Vector2.zero;
            _modalContent.sizeDelta = new Vector2(0, 510);

            var cv = contentGo.GetComponent<VerticalLayoutGroup>();
            cv.spacing = 7; cv.padding = new RectOffset(4, 4, 4, 14); cv.childForceExpandHeight = false; cv.childControlWidth = false;
            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = scrollGo.GetComponent<RectTransform>();
            sr.content = _modalContent;
            sr.horizontal = false; sr.vertical = true; sr.scrollSensitivity = 28f;

            _modalBackdrop.SetActive(false);
        }

        private static Sprite MakeCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float r = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float a = Mathf.Clamp01((r - d) * 0.4f);
                    float ring = (d > r * 0.68f && d < r * 0.96f) ? 1.0f : 0.42f;
                    tex.SetPixel(x, y, new Color(ring, ring, ring, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Color GradeColor(string g) => g switch
        {
            "SSS" or "SS" => new Color(0.98f, 0.72f, 0.22f),
            "S" => new Color(0.76f, 0.36f, 0.98f),
            "A" => new Color(0.26f, 0.68f, 1.0f),
            _ => new Color(0.56f, 0.66f, 0.78f)
        };

        private RectTransform MakePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color col, float alpha)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            col.a = alpha;
            go.GetComponent<Image>().color = col;
            var o = go.GetComponent<Outline>();
            o.effectColor = new Color(AuraPalette.AuraCyan.r, AuraPalette.AuraCyan.g, AuraPalette.AuraCyan.b, 0.42f);
            o.effectDistance = new Vector2(1.2f, -1.2f);
            return rt;
        }

        private RectTransform MakeRow(Transform parent, float spacing, float h)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>(); le.preferredHeight = h; le.minHeight = h;
            var hl = go.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = spacing; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = false; hl.childControlHeight = false;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            return go.GetComponent<RectTransform>();
        }

        private RectTransform MakeCard(Transform parent, float w, float h, bool horizontal = false)
        {
            var go = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(AuraPalette.DeepSapphire.r, AuraPalette.DeepSapphire.g, AuraPalette.DeepSapphire.b, 0.94f);
            var le = go.GetComponent<LayoutElement>(); le.preferredWidth = w; le.minWidth = w; le.preferredHeight = h; le.minHeight = h;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            if (horizontal)
            {
                var hl = go.AddComponent<HorizontalLayoutGroup>();
                hl.padding = new RectOffset(10, 10, 6, 6); hl.spacing = 8; hl.childAlignment = TextAnchor.MiddleLeft;
                hl.childControlWidth = false; hl.childControlHeight = false;
                hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            }
            else
            {
                var vl = go.AddComponent<VerticalLayoutGroup>();
                vl.padding = new RectOffset(12, 12, 8, 8); vl.spacing = 5;
                vl.childControlWidth = true; vl.childControlHeight = true;
                vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            }
            return go.GetComponent<RectTransform>();
        }

        private Text AddLbl(Transform parent, string text, int size, Color col, float prefW = 0f, float prefH = 0f)
        {
            var go = new GameObject("Lbl", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font; t.fontSize = size; t.color = col; t.text = text;
            t.supportRichText = true;
            t.lineSpacing = 1.15f;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            var le = go.GetComponent<LayoutElement>();
            if (prefW > 0f) { le.preferredWidth = prefW; le.minWidth = prefW; }
            if (prefH > 0f) { le.preferredHeight = prefH; le.minHeight = prefH; }
            else
            {
                var csf = go.AddComponent<ContentSizeFitter>();
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(prefW > 0f ? prefW : 240f, prefH > 0f ? prefH : 28f);
            return t;
        }

        private Button MakeBtn(Transform parent, string label, float w, float h, Color bg, Action onClick, int fontSize = 12)
        {
            var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = bg;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            var le = go.GetComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = h; le.minWidth = w; le.minHeight = h;
            var btn = go.GetComponent<Button>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            else btn.interactable = false;

            var tGo = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(go.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(3, 1); trt.offsetMax = new Vector2(-3, -1);
            var t = tGo.GetComponent<Text>();
            t.font = _font; t.fontSize = fontSize; t.color = AuraPalette.TextPrimary;
            t.text = label; t.alignment = TextAnchor.MiddleCenter; t.supportRichText = true;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 8; t.resizeTextMaxSize = fontSize;
            return btn;
        }

        private InputField MakeInput(Transform parent, string placeholder, string initial, float w, float h)
        {
            var go = new GameObject("Input", typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.16f, 0.96f);
            var le = go.GetComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = h;

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(go.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(8, 2); trt.offsetMax = new Vector2(-8, -2);
            var txt = tGo.GetComponent<Text>();
            txt.font = _font; txt.fontSize = 13; txt.color = AuraPalette.TextPrimary; txt.alignment = TextAnchor.MiddleLeft;

            var pGo = new GameObject("PH", typeof(RectTransform), typeof(Text));
            pGo.transform.SetParent(go.transform, false);
            var prt = pGo.GetComponent<RectTransform>();
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = new Vector2(8, 2); prt.offsetMax = new Vector2(-8, -2);
            var ph = pGo.GetComponent<Text>();
            ph.font = _font; ph.fontSize = 12; ph.color = AuraPalette.TextMuted; ph.text = placeholder; ph.alignment = TextAnchor.MiddleLeft;

            var inf = go.GetComponent<InputField>();
            inf.textComponent = txt;
            inf.placeholder = ph;
            inf.text = initial ?? "";
            return inf;
        }

        private (Image fill, Text label) MakeBar(Transform parent, Color fillCol, float w, float h)
        {
            var bg = new GameObject("BarBg", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            bg.transform.SetParent(parent, false);
            bg.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.11f, 0.96f);
            var le = bg.GetComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = h; le.minHeight = h;
            bg.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);

            var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            f.transform.SetParent(bg.transform, false);
            var frt = f.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            var img = f.GetComponent<Image>();
            img.color = fillCol; img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillAmount = 1f;

            var tGo = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(bg.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var txt = tGo.GetComponent<Text>();
            txt.font = _font; txt.fontSize = 10; txt.fontStyle = FontStyle.Bold;
            txt.color = AuraPalette.TextPrimary; txt.alignment = TextAnchor.MiddleCenter;
            return (img, txt);
        }
    }
}
