using System;
using LostZone.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>플레이스홀더 UI를 코드로 만드는 도구. 좌표는 1920x1080 기준, 부모의 왼쪽 위가 원점이다.</summary>
    public static class Ui
    {
        /// <summary>그래픽 설정(Resources/LostZoneSkin). 없으면 기본값.</summary>
        public static UiSkin Skin;
        static UiSkin fallback;
        public static UiSkin S { get { return Skin != null ? Skin : fallback != null ? fallback : fallback = ScriptableObject.CreateInstance<UiSkin>(); } }

        public static Color Bg { get { return S.background; } }
        public static Color Panel { get { return S.panel; } }
        public static Color PanelHi { get { return S.panelHi; } }
        public static Color Text { get { return S.text; } }
        public static Color Dim { get { return S.dim; } }
        public static Color Good { get { return S.good; } }
        public static Color Bad { get { return S.bad; } }
        public static Color Gold { get { return S.gold; } }
        public static Color Accent { get { return S.accent; } }
        public static Color Unique { get { return S.uniqueCard; } }
        public static Color Common { get { return S.commonCard; } }
        public static Color Enemy { get { return S.enemyCard; } }
        public static Color Primary { get { return S.primary; } }
        public static Color Orb { get { return S.orb; } }

        static Font osFont;
        public static Font Font
        {
            get
            {
                if (S.font != null) return S.font;
                return osFont != null ? osFont : osFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 24);
            }
        }

        /// <summary>프리팹의 Text 중 글꼴이 비어 있는 것에 기본 글꼴을 넣는다.</summary>
        public static void ApplyFont(GameObject g)
        {
            foreach (var t in g.GetComponentsInChildren<UnityEngine.UI.Text>(true)) if (t.font == null) t.font = Font;
        }

        /// <summary>프리팹을 부모 아래에 찍고 Rect와 같은 방식(왼쪽 위 기준)으로 놓는다.</summary>
        public static RectTransform Place(GameObject prefab, Transform parent, string name, float x, float y, float w, float h)
        {
            var g = UnityEngine.Object.Instantiate(prefab, parent, false);
            g.name = name; g.SetActive(true);
            var rt = (RectTransform)g.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            ApplyFont(g);
            return rt;
        }

        /// <summary>카드 바탕색: 고유, 폭력 사상, 신앙 사상, 공용</summary>
        public static Color UniqueEdge { get { return S.uniqueEdge; } }
        /// <summary>고유 카드는 사상 카드와 같은 바탕색에 고유 무늬(마름모)와 민트색 이중 테두리를 더한다.</summary>
        public static Color KindColor(CardDef d) { return d.creed == Creed.Violence ? S.violenceCard : d.creed == Creed.Faith ? S.faithCard : Common; }
        public static Color Hex(int v) { return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f); }
        public static string Tag(Color c, string s) { return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + s + "</color>"; }
        public static string Stars(int n) { return Tag(Gold, new string('★', n)); }
        /// <summary>장비 등급. 카드는 별(★), 장비는 랭크다.</summary>
        public static string Rank(int n) { return Tag(Hex(0x8fc4ff), n + "랭크"); }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            return rt;
        }

        public static Image Box(Transform parent, float x, float y, float w, float h, Color c, string name = "Box", bool raycast = false)
        {
            var i = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            i.color = c; i.raycastTarget = raycast;
            return i;
        }

        // 플레이스홀더용 도형. 부드러운 가장자리를 위해 작은 텍스처를 한 번만 만든다.
        static Sprite circle, rounded;
        public static Sprite Circle { get { return S.circle != null ? S.circle : circle != null ? circle : circle = Shape(512, 256, Vector4.zero); } }
        public static Sprite Rounded { get { return S.rounded != null ? S.rounded : rounded != null ? rounded : rounded = Shape(48, 14, Vector4.one * 16); } }
        static Sprite Shape(int size, float radius, Vector4 border)
        {
            var t = ShapeTexture(size, radius);
            return Sprite.Create(t, new UnityEngine.Rect(0, 0, size, size), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, border);
        }
        /// <summary>둥근 사각형(또는 원) 텍스처. 에디터가 스프라이트 파일로 굽는 데도 쓴다.</summary>
        public static Texture2D ShapeTexture(int size, float radius)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size]; float h = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x + 0.5f - h) - (h - radius)), dy = Mathf.Max(0, Mathf.Abs(y + 0.5f - h) - (h - radius));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }
        public static Image Round(Transform parent, float x, float y, float w, float h, Color c, bool raycast = false)
        {
            var i = Box(parent, x, y, w, h, c, "Round", raycast);
            i.sprite = Rounded; i.type = Image.Type.Sliced;
            return i;
        }
        public static Image Disc(Transform parent, float cx, float cy, float size, Color c)
        {
            var i = Box(parent, cx - size / 2, cy - size / 2, size, size, c, "Disc");
            i.sprite = Circle;
            return i;
        }

        public static Text Label(Transform parent, float x, float y, float w, float h, string s, int size = 24, Color? c = null, TextAnchor a = TextAnchor.MiddleLeft, bool bold = false)
        {
            var t = Rect(parent, "Text", x, y, w, h).gameObject.AddComponent<Text>();
            t.font = Font; t.text = s; t.fontSize = size; t.color = c ?? Text; t.alignment = a;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        /// <summary>버튼. 모양은 스킨의 button 프리팹(Image + Button + 자식 Text)을 따르고, 색과 글자는 코드가 넣는다.</summary>
        public static Button Button(Transform parent, float x, float y, float w, float h, string s, Action onClick, Color? c = null, bool enabled = true, int size = 24, TextAnchor a = TextAnchor.MiddleCenter)
        {
            Button b;
            if (S.button != null) b = Place(S.button, parent, "Button", x, y, w, h).GetComponent<Button>();
            else
            {
                var r = Rect(parent, "Button", x, y, w, h);
                BuildButton(r.gameObject);
                b = r.GetComponent<Button>();
            }
            var img = (Image)b.targetGraphic;
            img.color = c ?? PanelHi;
            b.interactable = enabled;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            var t = b.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (t != null) { t.text = s; t.fontSize = size; t.color = enabled ? Text : Dim; t.alignment = a; }
            return b;
        }

        /// <summary>버튼의 기본 모양을 g 위에 만든다. 에디터가 이것으로 버튼 프리팹을 굽는다.</summary>
        public static void BuildButton(GameObject g)
        {
            var img = g.AddComponent<Image>();
            img.sprite = Rounded; img.type = Image.Type.Sliced; img.color = PanelHi; img.raycastTarget = true;
            var b = g.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            cb.colorMultiplier = 1; cb.fadeDuration = 0.05f; b.colors = cb;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var t = Label(g.transform, 0, 0, 0, 0, "", 24, Text, TextAnchor.MiddleCenter);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(10, 2); t.rectTransform.offsetMax = new Vector2(-10, -2);
        }

        public static void Line(Transform parent, Vector2 a, Vector2 b, float width, Color c)
        {
            var i = Box(parent, 0, 0, (b - a).magnitude, width, c, "Line");
            var mid = (a + b) / 2;
            i.rectTransform.anchoredPosition = new Vector2(mid.x, -mid.y);
            i.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }

        public static void Bar(Transform parent, float x, float y, float w, float h, int value, int max, Color c, string label)
        {
            Box(parent, x, y, w, h, Panel);
            float f = max <= 0 ? 0 : Mathf.Clamp01((float)value / max);
            if (f > 0) Box(parent, x, y, w * f, h, c);
            Label(parent, x, y, w, h, label + "  " + value + " / " + max, 24, Color.white, TextAnchor.MiddleCenter, true);
        }

        public const float CardW = 220, CardH = 280;

        /// <summary>카드 한 장. 좌표는 왼쪽 위. 모양은 스킨의 card 프리팹(CardView), 내용 채우기는 CardView.Set.</summary>
        public static RectTransform Card(Transform parent, float x, float y, CardSnap s, bool enemy = false, bool selected = false)
        {
            CardView v;
            if (S.card != null) v = Place(S.card, parent, "Card " + s.def.id, x, y, CardW, CardH).GetComponent<CardView>();
            else v = CardView.Build(Rect(parent, "Card " + s.def.id, x, y, CardW, CardH).gameObject);
            v.Set(s, enemy, selected);
            return (RectTransform)v.transform;
        }

        /// <summary>키워드만 있는 카드는 같은 말을 반복하는 대신 뜻을 적는다.</summary>
        public static string KeywordHelp(Keyword k)
        {
            var l = new System.Collections.Generic.List<string>();
            if ((k & Keyword.Taunt) != 0) l.Add("적의 공격을 끌어온다");
            if ((k & Keyword.Shield) != 0) l.Add("피해를 한 번 막는다");
            if ((k & Keyword.Tough) != 0) l.Add("공격 피해를 절반만 받는다");
            if ((k & Keyword.Windfury) != 0) l.Add("두 번 연속 공격한다");
            if ((k & Keyword.Reborn) != 0) l.Add("파괴되면 내구도 1로 한 번 부활한다");
            return string.Join("\n", l);
        }

        public static CardSnap Preview(CardDef d, RunState r)
        {
            // 획득 전에도 장비 보정이 들어간 실제 수치를 보여 준다.
            var c = new CardInstance(d);
            if (r != null) { r.deck.Add(c); r.Recalc(); r.deck.Remove(c); }
            c.shield = c.Has(Keyword.Shield) || c.stageShield;
            return Battle.Snap(c);
        }
    }

    /// <summary>준비 단계에서 카드를 끌어 슬롯을 바꾸고, 눌러서 멀리건을 고른다.</summary>
    public class SlotCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public Action onClick;
        public Action<Vector2> onDrop;
        Vector2 home;
        RectTransform Rt { get { return (RectTransform)transform; } }

        public void OnBeginDrag(PointerEventData e) { home = Rt.anchoredPosition; transform.SetAsLastSibling(); }
        public void OnDrag(PointerEventData e)
        {
            if (onDrop == null) return;
            Vector2 a, b; var p = (RectTransform)transform.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(p, e.position, e.pressEventCamera, out a)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(p, e.position - e.delta, e.pressEventCamera, out b)) Rt.anchoredPosition += a - b;
        }
        public void OnEndDrag(PointerEventData e) { var at = Rt.anchoredPosition; Rt.anchoredPosition = home; if (onDrop != null) onDrop(at); }
        public void OnPointerClick(PointerEventData e) { if (!e.dragging && onClick != null) onClick(); }
    }
}
