using AuraWorld.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AuraWorld.UI
{
    /// <summary>
    /// KABUK YEMİNİ — Giriş Ekranı (PDF Sayfa 7 — Sıfır yazı çakışması):
    /// Tüm metinlere ContentSizeFitter + explicit LayoutElement ile temiz dikey yerleşim.
    /// </summary>
    public class LoginScreenUI : MonoBehaviour
    {
        private Font _font;
        private const string ServerName = "Aervan-TR1 (Yerel / PostgreSQL Hazır)";

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            BuildUi();
        }

        private void BuildUi()
        {
            var cGo = new GameObject("LoginCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = cGo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cGo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280, 720);
            sc.matchWidthOrHeight = 0.5f;

            var panel = MakePanel(c.transform, new Vector2(0, 0.5f), new Vector2(72, 0), new Vector2(460, 480));
            var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(28, 28, 28, 24);
            vl.spacing = 12;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            AddLbl(panel, "<b>KABUK YEMİNİ</b>", 34, AuraPalette.SunGold, 44);
            AddLbl(panel, "Aervan Dünyası — Ysera-Nun'un Son Yumurtası", 14, AuraPalette.AuraCyan, 26);

            AddLbl(panel, $"<color=#93A7C7>Sunucu:</color>\n<b>{ServerName}</b>", 13, AuraPalette.TextPrimary, 42);
            AddLbl(panel,
                $"<color=#93A7C7>Mevcut Karakter:</color>\n" +
                $"<b>{GameState.Instance.PlayerName}</b>  (Sv.{GameState.Instance.PlayerLevel} · {GameState.Instance.Kabuk.GetRaceDef().displayName} {GameState.Instance.Kabuk.GetClassDef().displayName})",
                13, AuraPalette.TextPrimary, 46);

            AddSpacer(panel, 10);

            MakeBtn(panel, "OYUNA GİR (KIYIKÖY)", 48, AuraPalette.Emerald, () =>
            {
                SceneManager.LoadScene("03_Kiyikoy");
            }, 15);
            MakeBtn(panel, "KARAKTER YARAT / ÖZELLEŞTİR", 44, new Color(0.16f, 0.44f, 0.68f), () =>
            {
                SceneManager.LoadScene("02_CharacterCreate");
            }, 14);
            MakeBtn(panel, "ÇIKIŞ", 38, AuraPalette.SlateBorder, () =>
            {
                Application.Quit();
            }, 13);

            AddSpacer(panel, 4);
            AddLbl(panel, "<i>Adil oyun: Yumurta şansı ve güç satılmaz.</i>", 11, AuraPalette.TextMuted, 22);
        }

        private RectTransform MakePanel(Transform p, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
            go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var col = AuraPalette.ObsidianNight; col.a = 0.90f;
            go.GetComponent<Image>().color = col;
            go.GetComponent<Outline>().effectColor = AuraPalette.SunGold * 0.65f;
            return rt;
        }

        private void AddSpacer(Transform p, float h)
        {
            var go = new GameObject("Sp", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(p, false);
            go.GetComponent<LayoutElement>().preferredHeight = h;
        }

        private Text AddLbl(Transform p, string t, int size, Color col, float prefH)
        {
            var go = new GameObject("Lbl", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(p, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = prefH;
            le.minHeight = prefH;
            var txt = go.GetComponent<Text>();
            txt.font = _font; txt.fontSize = size; txt.color = col; txt.text = t;
            txt.supportRichText = true;
            txt.lineSpacing = 1.15f;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.alignment = TextAnchor.MiddleLeft;
            return txt;
        }

        private void MakeBtn(Transform p, string label, float h, Color bg, System.Action onClick, int fs)
        {
            var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(p, false);
            go.GetComponent<Image>().color = bg;
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            go.GetComponent<Button>().onClick.AddListener(() => onClick());
            var tg = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            tg.transform.SetParent(go.transform, false);
            var trt = tg.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var tx = tg.GetComponent<Text>();
            tx.font = _font; tx.fontSize = fs; tx.color = AuraPalette.TextPrimary; tx.text = label; tx.alignment = TextAnchor.MiddleCenter;
        }
    }
}
