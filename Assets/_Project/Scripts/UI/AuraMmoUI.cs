using System.Collections.Generic;
using System.Linq;
using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Dungeon;
using AuraWorld.Player;
using AuraWorld.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AuraWorld.UI
{
    /// <summary>
    /// AURA WORLD Tam MMORPG Arayüz Sistemi (uGUI Canvas — sıfır OnGUI):
    /// - Sol üst: Karakter / HP / Stamina / XP / Yoldaş / Bölge rozeti
    /// - Üst bar: Altın / Elmas / Yıldız Tozu / CP + Modal kısayol butonları
    /// - Sağ üst: Canlı Aktif Görev Takipçisi
    /// - Sağ alt: Sınıfın gerçek 4 yeteneği + canlı cooldown sayacı
    /// - Üst orta (Zindan): Boss HP / Faz barı
    /// - Modallar: Profil [P] (6 yuva Kuşan/Çıkar + Unvanlar), Envanter [I] (24 slot + filtre),
    ///   Görev Tablosu [J], Zanaat [C], Yumurta & Sentez [K], Çağrı Sunağı [G], Dünya Pazarı [B]
    /// </summary>
    public class AuraMmoUI : MonoBehaviour
    {
        public enum ModalKind { None, Profile, Inventory, Quests, Crafting, Egg, Altar, Market }

        private Font _font;
        private Canvas _canvas;
        private PlayerController _player;
        private BossGolemAI _boss;
        private ModalKind _openModal = ModalKind.None;

        // HUD refs
        private Text _hudCharText, _hudHpText, _hudStamText, _hudXpText, _hudCompText, _hudZoneText;
        private Image _hudHpFill, _hudStamFill, _hudXpFill;
        private Text _topCurrencyText, _questTrackerText, _bossText, _toastText;
        private GameObject _bossBarRoot;
        private Image _bossHpFill;
        private readonly Text[] _skillLabels = new Text[4];
        private readonly Text[] _skillCdLabels = new Text[4];
        private float _toastTimer;

        // Modal container
        private GameObject _modalBackdrop;
        private Text _modalTitle;
        private RectTransform _modalBody;
        private string _invFilter = "Tümü";
        private int _selectedInvIndex = -1;
        private string _marketCat = "All";
        private LeaderboardCategory _lbCat = LeaderboardCategory.CombatPower;
        private string _altarLastLog = "İlk çağrınızı yaparak sınıf uyandırabilirsiniz.";

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            _player = FindAnyObjectByType<PlayerController>();
            _boss = FindAnyObjectByType<BossGolemAI>();

            EnsureEventSystem();
            BuildCanvas();
            BuildHud();
            BuildModalShell();

            GameState.Instance.CurrencyChanged += (_, __, ___) => RefreshAll();
            GameState.Instance.ClassChanged += _ => RefreshAll();
            GameState.Instance.CompanionUpdated += _ => RefreshAll();
            GameState.Instance.QuestCompleted += (_, __) => RefreshAll();
            GameState.Instance.InventoryChanged += () => { if (_openModal == ModalKind.Inventory || _openModal == ModalKind.Profile || _openModal == ModalKind.Crafting) RebuildModalContent(); RefreshHud(); };
            GameState.Instance.EggUpdated += RefreshAll;
            GameState.Instance.CombatModeChanged += _ => RefreshAll();
            GameState.Instance.NotificationRaised += (ch, msg) => ShowToast($"[{ch}] {msg}");

            if (_boss != null)
            {
                _boss.HpChanged += UpdateBossBar;
                _boss.BossDefeated += () => ShowToast("[Zindan] Ancient Stone Golem yenildi! Çıkış portalı açıldı.");
            }

            RefreshAll();
            ShowToast("Hoş geldin! [P] Profil · [I] Envanter · [J] Görevler · [C] Zanaat · [K] Yumurta · [G] Sunak · [B] Pazar");
        }

        private void Update()
        {
            HandleHotkeys();
            RefreshHudLive();
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null) _toastText.transform.parent.gameObject.SetActive(false);
            }
        }

        private void HandleHotkeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame && _openModal != ModalKind.None) { CloseModal(); return; }
            if (kb.pKey.wasPressedThisFrame) ToggleModal(ModalKind.Profile);
            else if (kb.iKey.wasPressedThisFrame) ToggleModal(ModalKind.Inventory);
            else if (kb.jKey.wasPressedThisFrame) ToggleModal(ModalKind.Quests);
            else if (kb.cKey.wasPressedThisFrame) ToggleModal(ModalKind.Crafting);
            else if (kb.kKey.wasPressedThisFrame) ToggleModal(ModalKind.Egg);
            else if (kb.gKey.wasPressedThisFrame) ToggleModal(ModalKind.Altar);
            else if (kb.bKey.wasPressedThisFrame) ToggleModal(ModalKind.Market);
        }

        public void ToggleModal(ModalKind kind)
        {
            if (_openModal == kind) { CloseModal(); return; }
            _openModal = kind;
            _selectedInvIndex = -1;
            if (_player != null) _player.InputBlocked = true;
            _modalBackdrop.SetActive(true);
            RebuildModalContent();
        }

        public void CloseModal()
        {
            _openModal = ModalKind.None;
            if (_player != null) _player.InputBlocked = false;
            if (_modalBackdrop != null) _modalBackdrop.SetActive(false);
        }

        private void ShowToast(string msg)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastText.transform.parent.gameObject.SetActive(true);
            _toastTimer = 4.2f;
        }

        private void RefreshAll()
        {
            RefreshHud();
            if (_openModal != ModalKind.None) RebuildModalContent();
        }

        private void RefreshHud()
        {
            var gs = GameState.Instance;
            string clsName = gs.ActiveClass != null ? gs.ActiveClass.displayName : "Savaşçı";
            _hudCharText.text = $"{gs.PlayerName}  •  Lv.{gs.PlayerLevel} {clsName}";
            _topCurrencyText.text = $"Altın: {gs.Gold}   |   Elmas: {gs.Diamonds}   |   Yıldız: {gs.StarDust}   |   CP: {gs.GetTotalCombatPower()}";

            string eggPct = gs.ActiveEgg != null ? $"{gs.ActiveEgg.incubationProgress:F0}%" : "0%";
            string compName = gs.ActiveCompanion != null ? $"{gs.ActiveCompanion.displayName} [{gs.ActiveCompanion.GetGradeLabel()}]" : "Yoldaş Yok";
            string modeTxt = gs.CombatMode switch
            {
                CompanionCombatMode.Swarm => "Sürü",
                CompanionCombatMode.ArmorFusion => "Zırh Füzyonu",
                _ => "Öncü"
            };
            _hudCompText.text = $"{compName} · Kuluçka: {eggPct} · Mod: {modeTxt}";

            var q = gs.GetCurrentActiveQuest();
            int done = gs.MandatoryQuests.Count(x => x.isCompleted);
            _questTrackerText.text = q != null
                ? $"AKTİF GÖREV ({done}/{gs.MandatoryQuests.Count})\n<color=#F6B73C>{q.title}</color>\n{q.objectiveDesc}"
                : $"<color=#35D67B>TÜM GÖREVLER TAMAMLANDI ({done}/{gs.MandatoryQuests.Count})</color>\nAura Kıtasının Efsanesisin!";

            for (int i = 0; i < 4; i++)
            {
                string skillName = (gs.ActiveClass != null && i < gs.ActiveClass.activeSkills.Count)
                    ? gs.ActiveClass.activeSkills[i]
                    : $"Yetenek {i + 1}";
                _skillLabels[i].text = $"[{i + 1}]\n{skillName}";
            }

            if (_bossBarRoot != null) _bossBarRoot.SetActive(_boss != null && !_boss.IsDead);
            if (_boss != null) UpdateBossBar(_boss.CurrentHp, _boss.MaxHp, _boss.CurrentPhase);
        }

        private void RefreshHudLive()
        {
            var gs = GameState.Instance;
            if (_player != null)
            {
                float hpRatio = Mathf.Clamp01(_player.Hp / Mathf.Max(1f, _player.MaxHp));
                _hudHpFill.fillAmount = hpRatio;
                _hudHpText.text = $"HP  {Mathf.CeilToInt(_player.Hp)} / {Mathf.CeilToInt(_player.MaxHp)}";

                float stRatio = Mathf.Clamp01(_player.Stamina / Mathf.Max(1f, _player.MaxStamina));
                _hudStamFill.fillAmount = stRatio;
                _hudStamText.text = $"SP  {Mathf.CeilToInt(_player.Stamina)} / {Mathf.CeilToInt(_player.MaxStamina)}";

                float dist = new Vector2(_player.transform.position.x, _player.transform.position.z).magnitude;
                if (_boss != null)
                {
                    _hudZoneText.text = "[Zindan • Golem Arenası]";
                    _hudZoneText.color = AuraPalette.VoidPurple;
                }
                else if (dist < 58f)
                {
                    _hudZoneText.text = "[Güvenli Bölge • Mavi]";
                    _hudZoneText.color = AuraPalette.ZoneSafeBlue;
                }
                else if (dist < 140f)
                {
                    _hudZoneText.text = "[Sınır Bölgesi • Sarı]";
                    _hudZoneText.color = AuraPalette.ZoneBorderYellow;
                }
                else
                {
                    _hudZoneText.text = "[Tehlikeli Bölge • Kırmızı (2x)]";
                    _hudZoneText.color = AuraPalette.ZoneDangerRed;
                }

                for (int i = 0; i < 4; i++)
                {
                    float cd = _player.GetSkillCooldownRemaining(i + 1);
                    _skillCdLabels[i].text = cd > 0.05f ? $"{cd:F1}s" : "";
                    _skillCdLabels[i].gameObject.SetActive(cd > 0.05f);
                }
            }

            float xpRatio = Mathf.Clamp01((float)gs.PlayerXp / Mathf.Max(1, gs.XpToNext));
            _hudXpFill.fillAmount = xpRatio;
            _hudXpText.text = $"XP  {gs.PlayerXp} / {gs.XpToNext}";
        }

        private void UpdateBossBar(int curr, int max, int phase)
        {
            if (_bossBarRoot == null) return;
            _bossBarRoot.SetActive(curr > 0);
            _bossHpFill.fillAmount = Mathf.Clamp01((float)curr / Mathf.Max(1, max));
            _bossText.text = $"ANCIENT STONE GOLEM  (Faz {phase})  —  {curr} / {max}";
        }

        // =========================================================================
        // MODAL BUILDERS
        // =========================================================================
        private void RebuildModalContent()
        {
            for (int i = _modalBody.childCount - 1; i >= 0; i--)
                Destroy(_modalBody.GetChild(i).gameObject);

            switch (_openModal)
            {
                case ModalKind.Profile:
                    _modalTitle.text = "KARAKTER / PROFİL & EKİPMAN  [P]";
                    BuildProfileModal();
                    break;
                case ModalKind.Inventory:
                    _modalTitle.text = "ENVANTER & EŞYA YÖNETİMİ  [I]";
                    BuildInventoryModal();
                    break;
                case ModalKind.Quests:
                    _modalTitle.text = "GÖREV TABLOSU & AURA KRONİĞİ  [J]";
                    BuildQuestsModal();
                    break;
                case ModalKind.Crafting:
                    _modalTitle.text = "ZANAAT & SİMYA TEZGAHI  [C]";
                    BuildCraftingModal();
                    break;
                case ModalKind.Egg:
                    _modalTitle.text = "AURA YUMURTASI, ÖZ & SENTEZ  [K]";
                    BuildEggModal();
                    break;
                case ModalKind.Altar:
                    _modalTitle.text = "SINIF ÇAĞRI SUNAĞI  [G]";
                    BuildAltarModal();
                    break;
                case ModalKind.Market:
                    _modalTitle.text = "DÜNYA PAZARI & SIRALAMA  [B]";
                    BuildMarketModal();
                    break;
            }
        }

        private void BuildProfileModal()
        {
            var gs = GameState.Instance;
            var cols = MakeRow(_modalBody, 14f, 480f);

            // LEFT: Stats + Companion + Titles
            var left = MakeCard(cols, 420f, 480f);
            var cls = gs.ActiveClass;
            AddLabel(left, $"<b>{gs.PlayerName}</b>  •  Seviye {gs.PlayerLevel}", 20, AuraPalette.SunGold);
            AddLabel(left, $"Sınıf: <b>{cls?.displayName}</b> ({cls?.GetRarityLabel()})\n{cls?.supportRoleDesc}", 14, AuraPalette.TextPrimary);
            AddLabel(left,
                $"Toplam Savaş Gücü (CP): <color=#38D8FF><b>{gs.GetTotalCombatPower()}</b></color>\n" +
                $"Kuşanılmış Ekipman: {gs.GetEquippedCount()} / 6\n" +
                $"Set Bonusu: {(gs.HasSetBonus() ? "<color=#35D67B>AKTİF (+%15 Hasar, +300 CP)</color>" : "Pasif (en az 3 parça kuşan)")}\n" +
                $"Saldırı Çarpanı: x{gs.GetAttackMultiplier():F2}", 14, AuraPalette.TextPrimary);

            var c = gs.ActiveCompanion;
            AddLabel(left, c != null
                ? $"<b>Yoldaş:</b> {c.displayName} [{c.GetGradeLabel()}]\nBağ: {c.bondPoints} | Saldırı: {c.baseAttack} | HP: {c.maxHp}\nUçuş Kilidi: {(c.CanFlyOrMount() ? "Açık" : "Kapalı")}"
                : "<b>Yoldaş:</b> Henüz bağlı yoldaş yok.", 13, AuraPalette.TextMuted);

            AddLabel(left, $"<b>Unvan Rezonans Yuvaları ({gs.ActiveTitles.Count}/{gs.MaxActiveTitleSlots})</b>", 14, AuraPalette.AuraCyan);
            foreach (var t in gs.EarnedTitles)
            {
                bool active = gs.ActiveTitles.Contains(t.id);
                var row = MakeRow(left, 6f, 34f);
                AddLabel(row, $"{(active ? "<color=#35D67B>[AKTİF]</color>" : "[Pasif]")} {t.name} (+{t.cpBonus} CP)", 13, AuraPalette.TextPrimary, 260f);
                string tid = t.id;
                MakeButton(row, active ? "Çıkar" : "Tak", 100f, 30f, active ? AuraPalette.EmberOrange : AuraPalette.AuraCyan, () =>
                {
                    ShowToast(gs.ToggleTitleSlot(tid));
                    RefreshAll();
                });
            }

            // RIGHT: 6 Equipment Slots with real UNEQUIP button!
            var right = MakeCard(cols, 420f, 480f);
            AddLabel(right, "<b>KUŞANILMIŞ EKİPMAN (6 YUVA)</b>", 16, AuraPalette.SunGold);
            AddLabel(right, "Eşya kuşanmak için [I] Envanter'den seçin; çıkarmak için 'Çıkar'a basın.", 12, AuraPalette.TextMuted);

            foreach (var kv in gs.EquippedSlots.ToList())
            {
                bool isEmpty = string.IsNullOrEmpty(kv.Value) || kv.Value == "Boş";
                var slotRow = MakeCard(right, 384f, 56f, true);
                AddLabel(slotRow, $"<color=#93A7C7>{kv.Key}:</color>\n<b>{(isEmpty ? "Boş" : kv.Value)}</b>", 14, isEmpty ? AuraPalette.TextMuted : AuraPalette.TextPrimary, 260f);
                if (!isEmpty)
                {
                    string slotKey = kv.Key;
                    MakeButton(slotRow, "Çıkar", 88f, 34f, AuraPalette.EmberOrange, () =>
                    {
                        ShowToast(gs.UnequipSlot(slotKey));
                        RefreshAll();
                    });
                }
            }
        }

        private void BuildInventoryModal()
        {
            var gs = GameState.Instance;
            var filterRow = MakeRow(_modalBody, 8f, 38f);
            foreach (var f in new[] { "Tümü", "Ekipman", "Tüketim", "Malzeme" })
            {
                string fv = f;
                MakeButton(filterRow, f, 120f, 34f, _invFilter == f ? AuraPalette.SunGold : AuraPalette.SlateBorder, () =>
                {
                    _invFilter = fv;
                    _selectedInvIndex = -1;
                    RebuildModalContent();
                });
            }

            var mainRow = MakeRow(_modalBody, 14f, 430f);

            // 24-slot Grid
            var gridCard = MakeCard(mainRow, 560f, 430f);
            var gridGo = new GameObject("BagGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(gridCard, false);
            var gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.sizeDelta = new Vector2(536f, 400f);
            var glg = gridGo.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(126f, 62f);
            glg.spacing = new Vector2(8f, 8f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;

            var filtered = new List<int>();
            for (int i = 0; i < gs.InventoryItems.Count; i++)
            {
                var it = gs.InventoryItems[i];
                bool isEquip = gs.EquippedSlots.ContainsKey(it.slot);
                bool match = _invFilter == "Tümü"
                    || (_invFilter == "Ekipman" && isEquip)
                    || (_invFilter == "Tüketim" && it.slot == "Tüketim")
                    || (_invFilter == "Malzeme" && it.slot == "Malzeme");
                if (match) filtered.Add(i);
            }

            for (int s = 0; s < 24; s++)
            {
                if (s < filtered.Count)
                {
                    int idx = filtered[s];
                    var it = gs.InventoryItems[idx];
                    Color col = _selectedInvIndex == idx ? AuraPalette.SunGold : (gs.EquippedSlots.ContainsKey(it.slot) ? AuraPalette.AuraCyan : AuraPalette.SlateBorder);
                    MakeButton(gridGo.transform, $"{it.name}\n<color=#93A7C7>{it.slot} · x{it.quantity}</color>", 126f, 62f, col, () =>
                    {
                        _selectedInvIndex = idx;
                        RebuildModalContent();
                    }, 11);
                }
                else
                {
                    MakeButton(gridGo.transform, "<color=#5B7396>[Boş]</color>", 126f, 62f, AuraPalette.DeepSapphire, null, 11);
                }
            }

            // Selected Item Inspector
            var insp = MakeCard(mainRow, 280f, 430f);
            AddLabel(insp, "<b>EŞYA DETAYI</b>", 16, AuraPalette.SunGold);
            if (_selectedInvIndex >= 0 && _selectedInvIndex < gs.InventoryItems.Count)
            {
                var it = gs.InventoryItems[_selectedInvIndex];
                bool isEquip = gs.EquippedSlots.ContainsKey(it.slot);
                AddLabel(insp, $"<b>{it.name}</b>\n\nTür/Yuva: {it.slot}\nAdet: x{it.quantity}\nCP Bonusu: +{it.cpBonus}", 14, AuraPalette.TextPrimary);
                string btnTxt = isEquip ? "KUŞAN" : (it.slot == "Tüketim" ? "KULLAN" : "ZANAATTA KULLAN");
                int useIdx = _selectedInvIndex;
                MakeButton(insp, btnTxt, 236f, 42f, isEquip ? AuraPalette.Emerald : AuraPalette.AuraCyan, () =>
                {
                    ShowToast(gs.UseOrEquipItem(useIdx));
                    _selectedInvIndex = -1;
                    RefreshAll();
                });
            }
            else
            {
                AddLabel(insp, "Soldaki 24 slotluk çantadan bir eşya seçin.", 13, AuraPalette.TextMuted);
            }
        }

        private void BuildQuestsModal()
        {
            var gs = GameState.Instance;
            var activeQ = gs.GetCurrentActiveQuest();
            int activeCh = activeQ != null ? activeQ.chapter : 999;

            foreach (var q in gs.MandatoryQuests)
            {
                bool done = q.isCompleted;
                bool isAct = q.chapter == activeCh;
                string badge = done ? "<color=#35D67B>[TAMAMLANDI]</color>" : (isAct ? "<color=#F6B73C>[AKTİF]</color>" : "<color=#5B7396>[KİLİTLİ]</color>");
                var card = MakeCard(_modalBody, 850f, 74f);
                AddLabel(card,
                    $"{badge}  <b>{q.title}</b>  <color=#93A7C7>(Rehber: {q.chapterSpeaker})</color>\n" +
                    $"<color=#EBF2FF>{q.objectiveDesc}</color>  ·  <color=#38D8FF>Ödül: {q.rewardDesc}</color>",
                    12, AuraPalette.TextPrimary, 820f);
            }
        }

        private void BuildCraftingModal()
        {
            var gs = GameState.Instance;
            foreach (var rec in CraftingSystem.Recipes)
            {
                int have = gs.GetItemQuantity(rec.requiredItemId);
                bool can = CraftingSystem.CanCraft(gs, rec);
                var row = MakeCard(_modalBody, 850f, 62f, true);
                AddLabel(row, $"<b>[{rec.category}] {rec.name}</b>  (+{rec.cpBonus} CP)\nGereken: {have}/{rec.requiredQuantity} {rec.requiredItemName}", 13, AuraPalette.TextPrimary, 660f);
                var rRef = rec;
                MakeButton(row, can ? "ÜRET" : "Yetersiz", 140f, 38f, can ? AuraPalette.Emerald : AuraPalette.SlateBorder, () =>
                {
                    CraftingSystem.TryCraft(gs, rRef, out string msg);
                    ShowToast(msg);
                    RefreshAll();
                });
            }
        }

        private void BuildEggModal()
        {
            var gs = GameState.Instance;
            var egg = gs.ActiveEgg;
            var card = MakeCard(_modalBody, 850f, 108f);
            if (egg != null)
            {
                AddLabel(card,
                    $"<b>{egg.eggName}</b>  (T{egg.synthesisTier})  ·  Element: {egg.GetElementLabel()}\n" +
                    $"Kuluçka: <b>{egg.incubationProgress:F1}%</b> {(egg.isHatched ? "<color=#35D67B>[ÇATLADI!]</color>" : "")}  ·  Kopyalanan Pasif: {egg.copiedPassive}\n" +
                    $"Yedek Yumurta: {gs.SpareEggs.Count}", 14, AuraPalette.TextPrimary);
            }

            var rowEss = MakeRow(_modalBody, 8f, 44f);
            foreach (var kv in gs.AuraEssences.ToList())
            {
                string ename = kv.Key;
                MakeButton(rowEss, $"{ename} (x{kv.Value})", 195f, 38f, kv.Value > 0 ? AuraPalette.AuraCyan : AuraPalette.SlateBorder, () =>
                {
                    ShowToast(gs.InjectEssenceIntoEgg(ename));
                    RefreshAll();
                }, 12);
            }

            var rowAct = MakeRow(_modalBody, 10f, 48f);
            MakeButton(rowAct, "YUMURTA SENTEZLE", 260f, 42f, AuraPalette.SunGold, () =>
            {
                ShowToast(gs.SynthesizeEggs());
                RefreshAll();
            });
            MakeButton(rowAct, "Öncü Mod", 150f, 42f, gs.CombatMode == CompanionCombatMode.Vanguard ? AuraPalette.Emerald : AuraPalette.SlateBorder, () => { gs.SetCombatMode(CompanionCombatMode.Vanguard); RefreshAll(); });
            MakeButton(rowAct, "Sürü Modu", 150f, 42f, gs.CombatMode == CompanionCombatMode.Swarm ? AuraPalette.Emerald : AuraPalette.SlateBorder, () => { gs.SetCombatMode(CompanionCombatMode.Swarm); RefreshAll(); });
            MakeButton(rowAct, "Zırh Füzyonu", 160f, 42f, gs.CombatMode == CompanionCombatMode.ArmorFusion ? AuraPalette.Emerald : AuraPalette.SlateBorder, () => { gs.SetCombatMode(CompanionCombatMode.ArmorFusion); RefreshAll(); });
        }

        private void BuildAltarModal()
        {
            var gs = GameState.Instance;
            var card = MakeCard(_modalBody, 850f, 110f);
            AddLabel(card,
                $"Aktif Sınıf: <color=#F6B73C><b>{gs.ActiveClass?.displayName}</b></color> ({gs.ActiveClass?.GetRarityLabel()})\n" +
                $"Oranlar: Temel %76 · Nadir %18 · Destansı %5 · Mistik %1\n" +
                $"Altın: {gs.Gold}  |  Elmas: {gs.Diamonds}", 14, AuraPalette.TextPrimary);

            var row = MakeRow(_modalBody, 14f, 52f);
            MakeButton(row, $"1x ÇAĞRI ({SummonAltarSystem.SingleCostGold} Altın)", 300f, 46f, AuraPalette.AuraCyan, () =>
            {
                var c = SummonAltarSystem.SummonOnce(gs);
                _altarLastLog = c != null ? $"Çağrı Sonucu: {c.displayName} ({c.GetRarityLabel()}) — {c.supportRoleDesc}" : "Yetersiz Altın!";
                ShowToast(_altarLastLog);
                RefreshAll();
            });
            MakeButton(row, $"10x ÇAĞRI ({SummonAltarSystem.TenCostDiamonds} Elmas)", 300f, 46f, AuraPalette.SunGold, () =>
            {
                var list = SummonAltarSystem.SummonTen(gs);
                _altarLastLog = list.Count > 0 ? "10x Çağrı: " + string.Join(", ", list.Select(x => x.displayName)) : "Yetersiz Elmas!";
                ShowToast(list.Count > 0 ? $"En nadir sınıf aktif edildi: {gs.ActiveClass?.displayName}" : "Yetersiz Elmas!");
                RefreshAll();
            });

            var res = MakeCard(_modalBody, 850f, 140f);
            AddLabel(res, _altarLastLog, 14, AuraPalette.TextPrimary, 820f);
        }

        private void BuildMarketModal()
        {
            var gs = GameState.Instance;
            var cols = MakeRow(_modalBody, 14f, 450f);

            var left = MakeCard(cols, 490f, 450f);
            AddLabel(left, "<b>DÜNYA PAZARI</b>", 15, AuraPalette.SunGold);
            var frow = MakeRow(left, 6f, 34f);
            foreach (var cat in new[] { "All", "Weapon", "Armor", "Potions" })
            {
                string cv = cat;
                MakeButton(frow, cat, 95f, 30f, _marketCat == cat ? AuraPalette.SunGold : AuraPalette.SlateBorder, () => { _marketCat = cv; RebuildModalContent(); }, 11);
            }
            foreach (var item in MarketSystem.QueryListings(_marketCat))
            {
                var r = MakeCard(left, 460f, 52f, true);
                AddLabel(r, $"[{item.grade}] <b>{item.name}</b> x{item.quantity}\n<color=#F6B73C>{item.price} {item.currency}</color> · +{item.cpBonus} CP", 12, AuraPalette.TextPrimary, 320f);
                var iref = item;
                MakeButton(r, "SATIN AL", 104f, 34f, AuraPalette.Emerald, () =>
                {
                    MarketSystem.TryPurchase(gs, iref, out string msg);
                    ShowToast(msg);
                    RefreshAll();
                }, 11);
            }

            var right = MakeCard(cols, 346f, 450f);
            AddLabel(right, "<b>SIRALAMA</b>", 15, AuraPalette.AuraCyan);
            var lrow = MakeRow(right, 4f, 32f);
            MakeButton(lrow, "CP", 72f, 28f, _lbCat == LeaderboardCategory.CombatPower ? AuraPalette.AuraCyan : AuraPalette.SlateBorder, () => { _lbCat = LeaderboardCategory.CombatPower; RebuildModalContent(); }, 11);
            MakeButton(lrow, "Sv.", 72f, 28f, _lbCat == LeaderboardCategory.LevelDungeon ? AuraPalette.AuraCyan : AuraPalette.SlateBorder, () => { _lbCat = LeaderboardCategory.LevelDungeon; RebuildModalContent(); }, 11);
            MakeButton(lrow, "Bağ", 72f, 28f, _lbCat == LeaderboardCategory.CompanionBond ? AuraPalette.AuraCyan : AuraPalette.SlateBorder, () => { _lbCat = LeaderboardCategory.CompanionBond; RebuildModalContent(); }, 11);
            foreach (var e in MarketSystem.GetLeaderboard(gs, _lbCat))
            {
                AddLabel(right, $"#{e.rank}  [{e.grade}]  <b>{e.username}</b> ({e.guild})  —  {e.score}", 13, AuraPalette.TextPrimary);
            }
        }

        // =========================================================================
        // UI PRIMITIVE FACTORIES
        // =========================================================================
        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(es);
        }

        private void BuildCanvas()
        {
            var go = new GameObject("AuraMmoCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void BuildHud()
        {
            // TOP BAR
            var top = MakePanel(_canvas.transform, "TopBar", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 44), AuraPalette.ObsidianNight, 0.92f);
            var th = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            th.padding = new RectOffset(14, 14, 4, 4);
            th.spacing = 6;
            th.childAlignment = TextAnchor.MiddleLeft;
            th.childForceExpandWidth = false;

            _topCurrencyText = AddLabel(top, "Altın: 1250", 14, AuraPalette.SunGold, 430f);
            MakeButton(top, "Profil [P]", 96f, 32f, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Profile), 12);
            MakeButton(top, "Envanter [I]", 104f, 32f, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Inventory), 12);
            MakeButton(top, "Görev [J]", 90f, 32f, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Quests), 12);
            MakeButton(top, "Zanaat [C]", 94f, 32f, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Crafting), 12);
            MakeButton(top, "Yumurta [K]", 102f, 32f, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Egg), 12);
            MakeButton(top, "Sunak [G]", 92f, 32f, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Altar), 12);
            MakeButton(top, "Pazar [B]", 90f, 32f, AuraPalette.DeepSapphire, () => ToggleModal(ModalKind.Market), 12);

            // TOP-LEFT CHARACTER CARD
            var stat = MakePanel(_canvas.transform, "CharStatus", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -56), new Vector2(300, 148), AuraPalette.ObsidianNight, 0.88f);
            var sv = stat.gameObject.AddComponent<VerticalLayoutGroup>();
            sv.padding = new RectOffset(12, 12, 10, 10);
            sv.spacing = 5;
            sv.childForceExpandHeight = false;

            _hudCharText = AddLabel(stat, "AuraMuhafizi • Lv.1", 15, AuraPalette.SunGold);
            (_hudHpFill, _hudHpText) = MakeBar(stat, AuraPalette.Emerald, 276f, 20f);
            (_hudStamFill, _hudStamText) = MakeBar(stat, AuraPalette.SunGold, 276f, 16f);
            (_hudXpFill, _hudXpText) = MakeBar(stat, AuraPalette.AuraCyan, 276f, 14f);
            _hudCompText = AddLabel(stat, "Yoldaş", 11, AuraPalette.TextPrimary);
            _hudZoneText = AddLabel(stat, "[Güvenli Bölge • Mavi]", 11, AuraPalette.ZoneSafeBlue);

            // TOP-RIGHT QUEST TRACKER
            var qt = MakePanel(_canvas.transform, "QuestTracker", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -56), new Vector2(310, 92), AuraPalette.ObsidianNight, 0.85f);
            var qv = qt.gameObject.AddComponent<VerticalLayoutGroup>();
            qv.padding = new RectOffset(12, 12, 8, 8);
            _questTrackerText = AddLabel(qt, "Aktif Görev", 12, AuraPalette.TextPrimary, 286f);

            // TOP-CENTER BOSS BAR
            var bossPanel = MakePanel(_canvas.transform, "BossBar", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(460, 56), AuraPalette.ObsidianNight, 0.90f);
            _bossBarRoot = bossPanel.gameObject;
            var bv = bossPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            bv.padding = new RectOffset(14, 14, 8, 8);
            bv.spacing = 4;
            _bossText = AddLabel(bossPanel, "ANCIENT STONE GOLEM", 13, AuraPalette.EmberOrange, 430f);
            (_bossHpFill, _) = MakeBar(bossPanel, AuraPalette.CrimsonDanger, 430f, 16f);
            _bossBarRoot.SetActive(false);

            // BOTTOM-RIGHT SKILL BAR
            var sb = MakePanel(_canvas.transform, "SkillBar", new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 14), new Vector2(490, 82), AuraPalette.ObsidianNight, 0.88f);
            var sh = sb.gameObject.AddComponent<HorizontalLayoutGroup>();
            sh.padding = new RectOffset(8, 8, 8, 8);
            sh.spacing = 8;
            sh.childAlignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < 4; i++)
            {
                int slot = i + 1;
                var btn = MakeButton(sb, "", 112f, 64f, AuraPalette.DeepSapphire, () => { if (_player != null) _player.TriggerSkillSlot(slot); }, 11);
                _skillLabels[i] = btn.GetComponentInChildren<Text>();
                var cdGo = new GameObject($"CD_{slot}", typeof(RectTransform), typeof(Text));
                cdGo.transform.SetParent(btn.transform, false);
                var cdRt = cdGo.GetComponent<RectTransform>();
                cdRt.anchorMin = Vector2.zero; cdRt.anchorMax = Vector2.one; cdRt.offsetMin = Vector2.zero; cdRt.offsetMax = Vector2.zero;
                _skillCdLabels[i] = cdGo.GetComponent<Text>();
                _skillCdLabels[i].font = _font;
                _skillCdLabels[i].fontSize = 20;
                _skillCdLabels[i].fontStyle = FontStyle.Bold;
                _skillCdLabels[i].color = AuraPalette.SunGold;
                _skillCdLabels[i].alignment = TextAnchor.MiddleCenter;
                cdGo.SetActive(false);
            }

            // BOTTOM-LEFT TOAST NOTIFICATION
            var toast = MakePanel(_canvas.transform, "Toast", new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(540, 40), AuraPalette.ObsidianNight, 0.90f);
            var tv = toast.gameObject.AddComponent<VerticalLayoutGroup>();
            tv.padding = new RectOffset(12, 12, 6, 6);
            _toastText = AddLabel(toast, "", 12, AuraPalette.AuraCyan, 516f);
            toast.gameObject.SetActive(false);
        }

        private void BuildModalShell()
        {
            _modalBackdrop = new GameObject("ModalBackdrop", typeof(RectTransform), typeof(Image));
            _modalBackdrop.transform.SetParent(_canvas.transform, false);
            var brt = _modalBackdrop.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            _modalBackdrop.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.72f);

            var panel = MakePanel(_modalBackdrop.transform, "ModalPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 580f), AuraPalette.ObsidianNight, 0.97f);
            var pv = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            pv.padding = new RectOffset(18, 18, 14, 16);
            pv.spacing = 10;
            pv.childForceExpandHeight = false;

            var header = MakeRow(panel, 10f, 40f);
            _modalTitle = AddLabel(header, "MODAL", 18, AuraPalette.SunGold, 760f);
            MakeButton(header, "✕ Kapat", 96f, 34f, AuraPalette.CrimsonDanger, CloseModal, 13);

            var bodyGo = new GameObject("ModalBody", typeof(RectTransform), typeof(VerticalLayoutGroup));
            bodyGo.transform.SetParent(panel, false);
            _modalBody = bodyGo.GetComponent<RectTransform>();
            _modalBody.sizeDelta = new Vector2(864f, 495f);
            var bv = bodyGo.GetComponent<VerticalLayoutGroup>();
            bv.spacing = 8;
            bv.childForceExpandHeight = false;

            _modalBackdrop.SetActive(false);
        }

        private RectTransform MakePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color col, float alpha)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            col.a = alpha;
            go.GetComponent<Image>().color = col;
            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(AuraPalette.AuraCyan.r, AuraPalette.AuraCyan.g, AuraPalette.AuraCyan.b, 0.45f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return rt;
        }

        private RectTransform MakeRow(Transform parent, float spacing, float height)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
            var hl = go.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = spacing;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childForceExpandWidth = false;
            return go.GetComponent<RectTransform>();
        }

        private RectTransform MakeCard(Transform parent, float w, float h, bool horizontal = false)
        {
            var go = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(AuraPalette.DeepSapphire.r, AuraPalette.DeepSapphire.g, AuraPalette.DeepSapphire.b, 0.94f);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = w; le.preferredHeight = h;
            if (horizontal)
            {
                var hl = go.AddComponent<HorizontalLayoutGroup>();
                hl.padding = new RectOffset(10, 10, 6, 6); hl.spacing = 8; hl.childAlignment = TextAnchor.MiddleLeft; hl.childForceExpandWidth = false;
            }
            else
            {
                var vl = go.AddComponent<VerticalLayoutGroup>();
                vl.padding = new RectOffset(12, 12, 10, 10); vl.spacing = 6; vl.childForceExpandHeight = false;
            }
            return go.GetComponent<RectTransform>();
        }

        private Text AddLabel(Transform parent, string text, int size, Color color, float preferredWidth = 0f)
        {
            var go = new GameObject("Lbl", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font; t.fontSize = size; t.color = color; t.text = text;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (preferredWidth > 0f) go.GetComponent<LayoutElement>().preferredWidth = preferredWidth;
            return t;
        }

        private Button MakeButton(Transform parent, string label, float w, float h, Color bg, System.Action onClick, int fontSize = 13)
        {
            var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = bg;
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = w; le.preferredHeight = h;
            var btn = go.GetComponent<Button>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            else btn.interactable = false;

            var tGo = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(go.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var t = tGo.GetComponent<Text>();
            t.font = _font; t.fontSize = fontSize; t.color = AuraPalette.TextPrimary;
            t.text = label; t.alignment = TextAnchor.MiddleCenter; t.supportRichText = true;
            return btn;
        }

        private (Image fill, Text label) MakeBar(Transform parent, Color fillColor, float w, float h)
        {
            var bg = new GameObject("BarBg", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            bg.transform.SetParent(parent, false);
            bg.GetComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.95f);
            var le = bg.GetComponent<LayoutElement>();
            le.preferredWidth = w; le.preferredHeight = h;

            var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            f.transform.SetParent(bg.transform, false);
            var frt = f.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            var img = f.GetComponent<Image>();
            img.color = fillColor;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;

            var tGo = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(bg.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var txt = tGo.GetComponent<Text>();
            txt.font = _font; txt.fontSize = 11; txt.fontStyle = FontStyle.Bold;
            txt.color = AuraPalette.TextPrimary; txt.alignment = TextAnchor.MiddleCenter;
            return (img, txt);
        }
    }
}
