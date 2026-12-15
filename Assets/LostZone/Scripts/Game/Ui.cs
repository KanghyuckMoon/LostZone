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
        public static readonly Color Bg = Hex(0x14161c), Panel = Hex(0x232732), PanelHi = Hex(0x343b4c), Text = Hex(0xe8e6df), Dim = Hex(0x9097a6),
            Good = Hex(0x7fd18b), Bad = Hex(0xe8705f), Gold = Hex(0xf0c75e), Accent = Hex(0x6fb3e8),
            Unique = Hex(0x2f5a45), Common = Hex(0x37455f), Enemy = Hex(0x5f3434), Primary = Hex(0x3d6fa8), Orb = Hex(0x8fd8ff);

        static Font font;
        public static Font Font
        {
            get { return font != null ? font : font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 24); }
        }

        /// <summary>카드 바탕색: 고유, 폭력 사상, 신앙 사상, 공용</summary>
        public static readonly Color UniqueEdge = Hex(0x7fe3c4);
        /// <summary>고유 카드는 사상 카드와 같은 바탕색에 고유 무늬(마름모)와 민트색 이중 테두리를 더한다.</summary>
        public static Color KindColor(CardDef d) { return d.creed == Creed.Violence ? Hex(0x6a4a22) : d.creed == Creed.Faith ? Hex(0x2c4566) : Common; }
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
        public static Sprite Circle { get { return circle != null ? circle : circle = Shape(512, 256, Vector4.zero); } }
        static Sprite Rounded { get { return rounded != null ? rounded : rounded = Shape(48, 14, Vector4.one * 16); } }
        static Sprite Shape(int size, float radius, Vector4 border)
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
            return Sprite.Create(t, new UnityEngine.Rect(0, 0, size, size), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, border);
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

        public static Button Button(Transform parent, float x, float y, float w, float h, string s, Action onClick, Color? c = null, bool enabled = true, int size = 24, TextAnchor a = TextAnchor.MiddleCenter)
        {
            var img = Round(parent, x, y, w, h, c ?? PanelHi, true);
            img.name = "Button";
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img; b.interactable = enabled;
            var cb = b.colors;
            cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            cb.colorMultiplier = 1; cb.fadeDuration = 0.05f; b.colors = cb;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) b.onClick.AddListener(() => onClick());
            Label(img.transform, 10, 2, w - 20, h - 4, s, size, enabled ? Text : Dim, a);
            return b;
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

        /// <summary>카드 한 장. 좌표는 왼쪽 위.</summary>
        public static RectTransform Card(Transform parent, float x, float y, CardSnap s, bool enemy = false, bool selected = false)
        {
            var root = Rect(parent, "Card " + s.def.id, x, y, CardW, CardH);
            bool uq = !enemy && s.def.unique;
            var edge = selected ? Bad : s.shield ? Gold : s.taunt ? Hex(0xb9bec9) : uq ? UniqueEdge : Hex(0x0b0c10);
            float bw = selected || s.shield || s.taunt || uq ? 6 : 3;
            Box(root, 0, 0, CardW, CardH, edge, "Edge", true);
            var body = Box(root, bw, bw, CardW - bw * 2, CardH - bw * 2, enemy ? Enemy : KindColor(s.def), "Body");
            float w = CardW - bw * 2, h = CardH - bw * 2;
            if (uq)
            {
                // 고유 무늬: 바탕 전체에 옅은 마름모, 안쪽에 민트색 테두리 한 줄 더
                var pat = new Color(UniqueEdge.r, UniqueEdge.g, UniqueEdge.b, 0.07f);
                string row = "◇     ◇     ◇", row2 = "    ◇     ◇    ";
                var rows = new System.Text.StringBuilder();
                for (int i = 0; i < 7; i++) rows.Append(i % 2 == 0 ? row : row2).Append('\n');
                Label(body.transform, 0, 0, w, h, rows.ToString(), 22, pat, TextAnchor.MiddleCenter).raycastTarget = false;
                var line = new Color(UniqueEdge.r, UniqueEdge.g, UniqueEdge.b, 0.85f);
                Box(body.transform, 4, 4, w - 8, 2, line); Box(body.transform, 4, h - 6, w - 8, 2, line);
                Box(body.transform, 4, 4, 2, h - 8, line); Box(body.transform, w - 6, 4, 2, h - 8, line);
                foreach (var (cx, cy) in new[] { (0f, 0f), (w - 22, 0f), (0f, h - 24), (w - 22, h - 24) }) Label(body.transform, cx, cy, 22, 24, "◆", 16, UniqueEdge, TextAnchor.MiddleCenter).raycastTarget = false;
            }
            Label(body.transform, 8, 4, w - 16, 34, s.def.name + (s.upgrade > 0 ? Tag(Gold, " +" + s.upgrade) : ""), 22, Text, TextAnchor.MiddleCenter, true);
            Label(body.transform, 8, 36, w - 16, 24, Stars(s.def.star) + (enemy ? "" : uq ? Tag(UniqueEdge, "  ◆ 고유") : Tag(Dim, "  " + s.def.Kind)), 16, Dim, TextAnchor.MiddleCenter);

            var tags = Names.Keywords(s.def.keywords);
            if (s.taunt && (s.def.keywords & Keyword.Taunt) == 0) tags += (tags == "" ? "" : " · ") + "도발";
            if (s.tough && (s.def.keywords & Keyword.Tough) == 0) tags += (tags == "" ? "" : " · ") + "튼튼함";
            if (s.shield && (s.def.keywords & Keyword.Shield) == 0) tags += (tags == "" ? "" : " · ") + "보호막";
            if (s.windfury && (s.def.keywords & Keyword.Windfury) == 0) tags += (tags == "" ? "" : " · ") + "질풍";
            if (s.howlBonus > 0) tags += (tags == "" ? "" : " · ") + Tag(Good, "울음 횟수+" + s.howlBonus);
            Label(body.transform, 6, 62, w - 12, 26, tags, 17, Gold, TextAnchor.MiddleCenter, true);
            string t = s.def.effect == CardEffect.None && s.def.keywords != Keyword.None ? KeywordHelp(s.def.keywords) : s.def.Describe(s.upgrade);
            if (s.def.questGoal > 0 && (s.def.keywords & Keyword.Quest) != 0) t += s.questDone ? "\n(완료)" : "\n(" + s.questProgress + "/" + s.def.questGoal + ")";
            if ((s.def.keywords & Keyword.Reborn) != 0) t += s.rebornReady ? "" : "\n(환생 소모됨)";
            Label(body.transform, 10, 90, w - 20, h - 160, t, 18, Text, TextAnchor.MiddleCenter);

            Box(body.transform, 8, h - 64, 78, 56, Hex(0x9a4a32));
            Label(body.transform, 8, h - 64, 78, 56, s.power.ToString(), 36, s.power > s.def.power ? Hex(0xb8ffb8) : Color.white, TextAnchor.MiddleCenter, true);
            Box(body.transform, w - 106, h - 64, 98, 56, Hex(0x2d5a7a));
            string d = s.durability < s.maxDurability ? Tag(Hex(0xffb0a0), s.durability.ToString()) : s.durability.ToString();
            Label(body.transform, w - 106, h - 64, 98, 56, d + "<size=20>/" + s.maxDurability + "</size>", 34, s.maxDurability > s.def.durability ? Hex(0xb8ffb8) : Color.white, TextAnchor.MiddleCenter, true);
            return root;
        }

        /// <summary>키워드만 있는 카드는 같은 말을 반복하는 대신 뜻을 적는다.</summary>
        static string KeywordHelp(Keyword k)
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
