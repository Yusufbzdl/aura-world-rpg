using AuraWorld.Core;
using AuraWorld.Data;
using AuraWorld.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AuraWorld.UI
{
    /// <summary>
    /// KABUK YEMİNİ — Karakter Yaratma Ekranı (PDF Sayfa 7 & 8 — Sıfır yazı çakışması):
    /// Solda 4 Irk, 5 Sınıf, boy/yara/isim seçenekleri; ortada döndürülebilen gerçek 3B model!
    /// </summary>
    public class CharacterCreateUI : MonoBehaviour
    {
        [SerializeField] private Transform modelStage;
        [SerializeField] private GameObject knightPrefab;
        [SerializeField] private GameObject magePrefab;
        [SerializeField] private GameObject archerPrefab;
        [SerializeField] private GameObject assassinPrefab;
        [SerializeField] private RuntimeAnimatorController animController;

        private Font _font;
        private GameObject _currentPreview;
        private RectTransform _leftPanel;
        private InputField _nameInput;
        private float _yaw = 0f; // Hero FBXs face local -Z (directly toward camera at z = -3.6)

        public void Configure(Transform stage, GameObject knight, GameObject mage, GameObject archer, GameObject assassin, RuntimeAnimatorController ctrl)
        {
            modelStage = stage;
            knightPrefab = knight;
            magePrefab = mage;
            archerPrefab = archer;
            assassinPrefab = assassin;
            animController = ctrl;
        }

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            BuildUi();
            SpawnPreviewModel();
        }

        private void Update()
        {
            if (modelStage == null) return;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                _yaw -= mouse.delta.ReadValue().x * 0.5f;
            else
                _yaw += Time.deltaTime * 14f;
            modelStage.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        private void SpawnPreviewModel()
        {
            if (modelStage == null) return;
            if (_currentPreview != null) Destroy(_currentPreview);

            var k = GameState.Instance.Kabuk;
            GameObject prefab = k.heroClass switch
            {
                HeroClassId.Buyucu or HeroClassId.Sifaci => magePrefab,
                HeroClassId.Okcu => archerPrefab,
                HeroClassId.GolgeAvci => assassinPrefab,
                _ => knightPrefab
            };
            if (prefab == null) return;

            _currentPreview = Instantiate(prefab, modelStage);
            _currentPreview.transform.localPosition = Vector3.zero;
            _currentPreview.transform.localRotation = Quaternion.identity;
            _currentPreview.transform.localScale = Vector3.one * Mathf.Clamp(k.heightScale, 0.88f, 1.14f);

            var anim = _currentPreview.GetComponentInChildren<Animator>();
            if (anim != null && animController != null)
            {
                anim.runtimeAnimatorController = animController;
                anim.applyRootMotion = false;
                anim.Play("Idle", 0, 0f);
            }
        }

        private void BuildUi()
        {
            var cGo = new GameObject("CharCreateCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = cGo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cGo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280, 720);
            sc.matchWidthOrHeight = 0.5f;

            _leftPanel = new GameObject("LeftPanel", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            _leftPanel.SetParent(c.transform, false);
            _leftPanel.anchorMin = new Vector2(0, 0.5f); _leftPanel.anchorMax = new Vector2(0, 0.5f); _leftPanel.pivot = new Vector2(0, 0.5f);
            _leftPanel.anchoredPosition = new Vector2(24, 0); _leftPanel.sizeDelta = new Vector2(468, 650);
            var bg = AuraPalette.ObsidianNight; bg.a = 0.92f;
            _leftPanel.GetComponent<Image>().color = bg;
            _leftPanel.GetComponent<Outline>().effectColor = AuraPalette.AuraCyan * 0.55f;

            var vl = _leftPanel.GetComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(20, 20, 18, 18);
            vl.spacing = 9;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            RebuildPanel();
        }

        private void RebuildPanel()
        {
            string savedName = _nameInput != null ? _nameInput.text : GameState.Instance.PlayerName;
            for (int i = _leftPanel.childCount - 1; i >= 0; i--) Destroy(_leftPanel.GetChild(i).gameObject);

            var k = GameState.Instance.Kabuk;
            AddLbl(_leftPanel, "<b>KARAKTER YARAT</b>", 24, AuraPalette.SunGold, 32);
            AddLbl(_leftPanel, "<i>Sağdaki alanı sürükleyerek 3B modeli döndürebilirsin.</i>", 11, AuraPalette.TextMuted, 20);

            AddLbl(_leftPanel, "<b>Karakter İsmi:</b>", 13, AuraPalette.TextPrimary, 22);
            _nameInput = MakeInput(_leftPanel, savedName, 36);

            AddLbl(_leftPanel, "<b>1. Irk Seç (4 Irk):</b>", 13, AuraPalette.SunGold, 22);
            var rRow = MakeRow(_leftPanel, 6, 36);
            foreach (var r in KabukYeminiCatalog.Races)
            {
                var rid = r.id;
                MakeBtn(rRow, r.displayName, 0, 34, k.race == rid ? AuraPalette.SunGold : AuraPalette.DeepSapphire, () =>
                {
                    k.race = rid; k.skinColor = r.skinTint; RebuildPanel();
                }, 12, true);
            }
            AddLbl(_leftPanel, $"<color=#38D8FF><b>{k.GetRaceDef().bonusLabel}</b></color>\n{k.GetRaceDef().appearance}", 11, AuraPalette.TextPrimary, 44);

            AddLbl(_leftPanel, "<b>2. Sınıf Seç (5 Dengeli Sınıf):</b>", 13, AuraPalette.SunGold, 22);
            var cRow = MakeRow(_leftPanel, 5, 36);
            foreach (var cls in KabukYeminiCatalog.Classes)
            {
                var cid = cls.id;
                MakeBtn(cRow, cls.displayName, 0, 34, k.heroClass == cid ? cls.accentColor : AuraPalette.DeepSapphire, () =>
                {
                    k.heroClass = cid; SpawnPreviewModel(); RebuildPanel();
                }, 10, true);
            }
            var cd = k.GetClassDef();
            AddLbl(_leftPanel, $"Rol: <b>{cd.role}</b>  ·  Silah: <b>{cd.weaponDesc}</b>\nDuruş: {cd.stanceDesc}", 11, AuraPalette.TextPrimary, 40);

            AddLbl(_leftPanel, "<b>3. Boy & Görünüm (İstatistiği Etkilemez):</b>", 13, AuraPalette.SunGold, 22);
            var hRow = MakeRow(_leftPanel, 6, 34);
            MakeBtn(hRow, "Kısa", 0, 32, k.heightScale < 0.96f ? AuraPalette.AuraCyan : AuraPalette.DeepSapphire, () => { k.heightScale = 0.92f; SpawnPreviewModel(); RebuildPanel(); }, 11, true);
            MakeBtn(hRow, "Orta", 0, 32, Mathf.Abs(k.heightScale - 1.0f) < 0.04f ? AuraPalette.AuraCyan : AuraPalette.DeepSapphire, () => { k.heightScale = 1.0f; SpawnPreviewModel(); RebuildPanel(); }, 11, true);
            MakeBtn(hRow, "Uzun", 0, 32, k.heightScale > 1.04f ? AuraPalette.AuraCyan : AuraPalette.DeepSapphire, () => { k.heightScale = 1.09f; SpawnPreviewModel(); RebuildPanel(); }, 11, true);
            MakeBtn(hRow, k.hasScar ? "Yara: Açık" : "Yara: Kapalı", 0, 32, k.hasScar ? AuraPalette.EmberOrange : AuraPalette.SlateBorder, () => { k.hasScar = !k.hasScar; RebuildPanel(); }, 10, true);

            var sp = new GameObject("Sp", typeof(RectTransform), typeof(LayoutElement));
            sp.transform.SetParent(_leftPanel, false); sp.GetComponent<LayoutElement>().preferredHeight = 14;

            MakeBtn(_leftPanel, "YEMİN ET VE KIYIKÖY'E BAŞLA", 0, 48, AuraPalette.Emerald, () =>
            {
                if (!string.IsNullOrWhiteSpace(_nameInput.text))
                    GameState.Instance.PlayerName = _nameInput.text.Trim();
                GameState.Instance.SaveNow();
                SceneManager.LoadScene("03_Kiyikoy");
            }, 14, false);

            MakeBtn(_leftPanel, "← Giriş Ekranına Dön", 0, 34, AuraPalette.SlateBorder, () => SceneManager.LoadScene("01_Login"), 12, false);
        }

        private RectTransform MakeRow(Transform p, float sp, float h)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(p, false);
            var le = go.GetComponent<LayoutElement>(); le.preferredHeight = h; le.minHeight = h;
            var hl = go.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = sp; hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            return go.GetComponent<RectTransform>();
        }

        private Text AddLbl(Transform p, string t, int size, Color col, float prefH)
        {
            var go = new GameObject("Lbl", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(p, false);
            var le = go.GetComponent<LayoutElement>(); le.preferredHeight = prefH; le.minHeight = prefH;
            var txt = go.GetComponent<Text>();
            txt.font = _font; txt.fontSize = size; txt.color = col; txt.text = t;
            txt.supportRichText = true; txt.lineSpacing = 1.15f;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.alignment = TextAnchor.MiddleLeft;
            return txt;
        }

        private void MakeBtn(Transform p, string label, float w, float h, Color bg, System.Action onClick, int fs, bool expand)
        {
            var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(p, false); go.GetComponent<Image>().color = bg;
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = h; le.minHeight = h;
            if (expand) le.flexibleWidth = 1f;
            else if (w > 0) le.preferredWidth = w;
            go.GetComponent<Button>().onClick.AddListener(() => onClick());
            var tg = new GameObject("Txt", typeof(RectTransform), typeof(Text)); tg.transform.SetParent(go.transform, false);
            var trt = tg.GetComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(3, 1); trt.offsetMax = new Vector2(-3, -1);
            var tx = tg.GetComponent<Text>(); tx.font = _font; tx.fontSize = fs; tx.color = AuraPalette.TextPrimary; tx.text = label; tx.alignment = TextAnchor.MiddleCenter;
            tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 8; tx.resizeTextMaxSize = fs;
        }

        private InputField MakeInput(Transform p, string initial, float h)
        {
            var go = new GameObject("Input", typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            go.transform.SetParent(p, false); go.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 0.96f);
            var le = go.GetComponent<LayoutElement>(); le.preferredHeight = h; le.minHeight = h;
            var tg = new GameObject("Txt", typeof(RectTransform), typeof(Text)); tg.transform.SetParent(go.transform, false);
            var trt = tg.GetComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(10, 2); trt.offsetMax = new Vector2(-10, -2);
            var tx = tg.GetComponent<Text>(); tx.font = _font; tx.fontSize = 14; tx.color = AuraPalette.TextPrimary; tx.alignment = TextAnchor.MiddleLeft;
            var inf = go.GetComponent<InputField>(); inf.textComponent = tx; inf.text = initial;
            return inf;
        }
    }
}
