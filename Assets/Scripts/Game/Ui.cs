using System;
using LostZone.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>공통 UI를 코드로 만드는 도구. 좌표는 1920x1080 기준, 부모의 왼쪽 위가 원점이다.</summary>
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

        // The illustrated lobby keeps its original type and ornament. Popups live on a separate layer.
        public static Transform Lobby;
        public static bool InLobby(Transform t) => Lobby != null && t.IsChildOf(Lobby);
        public static Font Body => S.bodyFont != null ? S.bodyFont : Font;
        public static readonly Color Surface = Hex(0x28211d), Tile = Hex(0x382e27), Selected = Hex(0x60432e);
        public static readonly Color LabelColor = Hex(0xf8e8d3), Secondary = Hex(0xd5c7b8);
        static Font osFont;
        public static Font Font
        {
            get
            {
                if (S.font != null) return S.font;
                return osFont != null ? osFont : osFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 24);
            }
        }

        /// <summary>기존 씬에 저장된 프리팹도 현재 스킨 글꼴로 표시한다.</summary>
        public static void ApplyFont(GameObject g)
        {
            foreach (var t in g.GetComponentsInChildren<UnityEngine.UI.Text>(true)) t.font = Font;
        }

        // ---------- 씬에 배치된 요소 다시 쓰기 ----------
        /// <summary>구울 때: 화면을 다시 그려도 지우지 않고 모아 둔다(탭, 상태별 요소를 모두 씬에 남기기 위해).</summary>
        public static bool Baking;
        static readonly System.Collections.Generic.Dictionary<int, int> epochs = new System.Collections.Generic.Dictionary<int, int>();
        static int Epoch(Transform t) { return epochs.TryGetValue(t.GetInstanceID(), out int e) ? e : 0; }

        /// <summary>
        /// t 아래를 다시 그리기 시작한다. 씬에 배치된 요소는 숨겨 두었다가 코드가 다시 요구하면 켠다.
        /// 실행 중에 새로 만든 요소는 지운다. 프리팹 안쪽(표식이 없는 자식)은 건드리지 않는다.
        /// </summary>
        public static void Begin(Transform t)
        {
            if (t == null) return;
            epochs[t.GetInstanceID()] = Epoch(t) + 1;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i); var n = c.GetComponent<UiNode>();
                if (n == null) continue;
                c.gameObject.SetActive(false);
                if (n.transient || !n.baked && !Baking) { c.SetParent(null, false); UnityEngine.Object.Destroy(c.gameObject); }
            }
        }

        /// <summary>
        /// parent 아래에서 쓸 요소를 고른다: 같은 종류이면서 굽던 때 같은 자리였던 것, 없으면 같은 이름, 없으면 새로 만든다.
        /// </summary>
        static UiNode Claim(Transform parent, string kind, string key, Vector4 code, out bool fresh)
        {
            int e = Epoch(parent);
            UiNode byKey = null, byRect = null;
            for (int i = 0; i < parent.childCount; i++)
            {
                var n = parent.GetChild(i).GetComponent<UiNode>();
                if (n == null || n.claimed == e || n.kind != kind || n.transient) continue;
                bool r = n.SameRect(code), k = n.key == key;
                if (r && k) { byRect = n; byKey = null; break; }
                if (r && byRect == null) byRect = n;
                if (k && byKey == null && !n.baked) byKey = n; // 씬에 배치된 요소는 자리가 같을 때만 쓴다
            }
            var hit = byRect != null ? byRect : byKey;
            fresh = hit == null;
            if (hit == null) return null;
            hit.claimed = e;
            hit.gameObject.SetActive(true);
            hit.transform.SetAsLastSibling(); // 그리는 순서는 코드 순서를 따른다
            Begin(hit.transform);
            return hit;
        }

        static UiNode Fresh(GameObject g, Transform parent, string kind, string key)
        {
            var n = g.AddComponent<UiNode>();
            n.kind = kind; n.key = key; n.claimed = Epoch(parent);
            return n;
        }

        /// <summary>표식이 없는 빈 RectTransform. 화면 층과 화면 틀에 쓴다.</summary>
        public static RectTransform Raw(Transform parent, string name)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
        }

        /// <summary>요소 하나. kind가 같고 굽던 때 같은 자리였던 씬 요소가 있으면 그것을 쓴다.</summary>
        static UiNode Node(Transform parent, string kind, string name, float x, float y, float w, float h, out bool fresh)
        {
            var code = new Vector4(x, y, w, h);
            var n = Claim(parent, kind, name, code, out fresh);
            if (fresh)
            {
                var rt = Raw(parent, name);
                n = Fresh(rt.gameObject, parent, kind, name);
            }
            if (!n.KeepRect(code)) Place(n, x, y, w, h);
            return n;
        }

        static void Place(UiNode n, float x, float y, float w, float h)
        {
            var rt = (RectTransform)n.transform;
            Place(rt, x, y, w, h);
            if (!n.baked) { rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity; }
        }

        /// <summary>캐릭터, 적 모습. 발 중앙이 (x, footY), 키 height. 프리팹은 키 200 기준.</summary>
        public static RectTransform PlaceFigure(GameObject prefab, Transform parent, string name, float x, float footY, float height)
        {
            var code = new Vector4(x, footY, height, -1);
            var n = Claim(parent, "Figure", name, code, out bool fresh);
            if (!fresh && n.source != prefab) n = Swap(n, prefab);
            if (fresh)
            {
                var g = UnityEngine.Object.Instantiate(prefab, parent, false);
                g.SetActive(true);
                n = Fresh(g, parent, "Figure", name); n.source = prefab;
            }
            n.gameObject.name = name;
            var rt = (RectTransform)n.transform;
            if (!n.KeepRect(code))
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.sizeDelta = Vector2.zero;
                rt.anchoredPosition = new Vector2(x, -footY); rt.localRotation = Quaternion.identity;
                float s = height / 200f; var b = prefab.transform.localScale;
                rt.localScale = new Vector3(b.x * s, b.y * s, 1);
            }
            ApplyFont(n.gameObject);
            return rt;
        }

        /// <summary>프리팹을 부모 아래에 놓는다(왼쪽 위 기준). 같은 자리에 다른 프리팹이 있으면 그 자리에 바꿔 끼운다.</summary>
        public static RectTransform Place(GameObject prefab, Transform parent, string name, float x, float y, float w, float h)
        {
            var code = new Vector4(x, y, w, h);
            var n = Claim(parent, "Prefab", name, code, out bool fresh);
            if (!fresh && n.source != prefab) n = Swap(n, prefab);
            if (fresh)
            {
                var g = UnityEngine.Object.Instantiate(prefab, parent, false);
                g.name = name; g.SetActive(true);
                n = Fresh(g, parent, "Prefab", name); n.source = prefab;
            }
            n.gameObject.name = name;
            if (!n.KeepRect(code)) Place(n, x, y, w, h);
            ApplyFont(n.gameObject);
            return (RectTransform)n.transform;
        }

        /// <summary>씬에 놓인 자리는 그대로 두고 안의 프리팹만 바꾼다(다른 캐릭터를 보여 줄 때 등).</summary>
        public static UiNode Swap(UiNode old, GameObject prefab)
        {
            var g = UnityEngine.Object.Instantiate(prefab, old.transform.parent, false);
            g.SetActive(true);
            var ort = (RectTransform)old.transform; var rt = (RectTransform)g.transform;
            rt.anchorMin = ort.anchorMin; rt.anchorMax = ort.anchorMax; rt.pivot = ort.pivot; rt.sizeDelta = ort.sizeDelta; rt.anchoredPosition = ort.anchoredPosition;
            rt.localRotation = ort.localRotation; rt.localScale = ort.localScale;
            rt.SetSiblingIndex(ort.GetSiblingIndex());
            var n = g.AddComponent<UiNode>();
            n.kind = old.kind; n.key = old.key; n.baked = old.baked; n.source = prefab; n.claimed = old.claimed;
            n.codeRect = old.codeRect; n.hasRect = old.hasRect;
            if (old.baked) n.Capture();
            old.transform.SetParent(null, false); UnityEngine.Object.Destroy(old.gameObject);
            return n;
        }

        /// <summary>프리팹 안쪽 요소의 표식을 지운다. 안쪽은 프리팹 모양 그대로 두고 다시 쓰지 않는다.</summary>
        public static void Seal(GameObject g)
        {
            foreach (var n in g.GetComponentsInChildren<UiNode>(true)) if (n.gameObject != g) UnityEngine.Object.DestroyImmediate(n);
        }

        public static T Get<T>(GameObject g) where T : Component { var c = g.GetComponent<T>(); return c != null ? c : g.AddComponent<T>(); }
        public static T Get<T>(Component c) where T : Component { return Get<T>(c.gameObject); }

        /// <summary>잠깐 보였다 사라지는 연출 요소. 씬에 굽지 않는다.</summary>
        public static void Transient(Component c) { var n = c.GetComponent<UiNode>(); if (n != null) n.transient = true; }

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
            return (RectTransform)Node(parent, "Rect", name, x, y, w, h, out _).transform;
        }

        public static Image Art(Transform parent, string key, float x, float y, float w, float h)
        {
            var image = Get<Image>(Node(parent, "Art", key, x, y, w, h, out _));
            image.sprite = S.Find(key);
            image.type = image.sprite != null && image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = image.sprite == null ? Color.clear : Color.white;
            image.raycastTarget = false;
            return image;
        }

        public static Image Box(Transform parent, float x, float y, float w, float h, Color c, string name = "Box", bool raycast = false)
        {
            var n = Node(parent, "Box", name, x, y, w, h, out bool fresh);
            var i = Get<Image>(n);
            n.SetColor(i, c); i.raycastTarget = raycast;
            return i;
        }

        // 보조 도형. 부드러운 가장자리를 위해 작은 텍스처를 한 번만 만든다.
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
            var n = Node(parent, "Round", "Round", x, y, w, h, out bool fresh);
            var i = Get<Image>(n);
            bool panel = w >= 148 && h >= 80 && c.a > .6f && c.maxColorComponent < .4f;
            i.sprite = panel ? S.Find(raycast ? "Panel" : "Dock") : Rounded;
            i.type = Image.Type.Sliced;
            i.pixelsPerUnitMultiplier = panel && raycast ? 1.6f : 1f;
            if (panel) i.color = i.sprite == null ? Surface : Color.white;
            else n.SetColor(i, c);
            i.raycastTarget = raycast;
            return i;
        }
        public static Image Disc(Transform parent, float cx, float cy, float size, Color c)
        {
            var n = Node(parent, "Disc", "Disc", cx - size / 2, cy - size / 2, size, size, out bool fresh);
            var i = Get<Image>(n);
            if (fresh) i.sprite = Circle;
            n.SetColor(i, c); i.raycastTarget = false;
            return i;
        }

        public static Text Label(Transform parent, float x, float y, float w, float h, string s, int size = 24, Color? c = null, TextAnchor a = TextAnchor.MiddleLeft, bool bold = false)
        {
            var n = Node(parent, "Label", "Text", x, y, w, h, out bool fresh);
            var t = Get<UnityEngine.UI.Text>(n);
            if (fresh) { t.font = Font; t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; }
            t.text = s; t.raycastTarget = false;
            n.SetText(t, size, c ?? Text, a, bold);
            return t;
        }

        /// <summary>버튼. 모양은 스킨의 button 프리팹(Image + Button + 자식 Text)을 따르고, 색과 글자는 코드가 넣는다.</summary>
        public static Button Button(Transform parent, float x, float y, float w, float h, string s, Action onClick, Color? c = null, bool enabled = true, int size = 24, TextAnchor a = TextAnchor.MiddleCenter)
        {
            UiNode n;
            if (S.button != null) n = Place(S.button, parent, "Button", x, y, w, h).GetComponent<UiNode>();
            else
            {
                n = Node(parent, "Button", "Button", x, y, w, h, out bool fresh);
                if (fresh) { BuildButton(n.gameObject); Seal(n.gameObject); }
            }
            n.gameObject.name = "Button";
            var b = n.GetComponent<Button>();
            var image = b.GetComponent<Image>();
            b.targetGraphic = image;
            var tint = c ?? PanelHi;
            // Preserve transparent input layers, modal dimmers and the map nodes' semantic colors.
            bool plain = tint.a < .05f || w > 2000 || (w == h && w <= 110 && string.IsNullOrEmpty(s));
            bool bright = tint == Hex(0xd0562f);
            bool danger = tint == Enemy || tint == Hex(0x9a4a32);
            bool selected = tint == Primary || tint == Good || tint == Accent || tint == Hex(0x3a5a8a) || tint == Hex(0x9a7a2a);
            image.overrideSprite = null;
            // Keep repeated rows quiet. Only standalone actions use the lobby's cut corners.
            bool action = a == TextAnchor.MiddleCenter && !string.IsNullOrEmpty(s) && h <= 152 && w >= 96;
            string frame = !enabled ? "Dock" : bright ? "ButtonPaper" : danger ? "ButtonDanger"
                : selected && h <= 152 ? "ButtonSelected" : action ? "Currency" : "Dock";
            image.sprite = plain ? null : S.Find(frame);
            image.pixelsPerUnitMultiplier = h < 65 || w < 160 ? 1.55f : 1f;
            image.type = image.sprite == null ? Image.Type.Simple : Image.Type.Sliced;
            b.transition = Selectable.Transition.ColorTint;
            image.color = plain ? tint : image.sprite != null
                ? (!enabled ? Hex(0xaaa49d) : frame == "Dock" && !selected ? Hex(0xe3d9cc) : Color.white)
                : !enabled ? Surface : bright ? Hex(0xecd2ab)
                : danger ? Hex(0x743931) : selected ? Selected : Tile;
            var colors = ColorBlock.defaultColorBlock;
            colors.colorMultiplier = 1.16f;
            colors.normalColor = colors.selectedColor = Color.white * (1f / colors.colorMultiplier);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(.65f, .65f, .65f, 1);
            colors.disabledColor = colors.normalColor;
            colors.fadeDuration = .08f;
            b.colors = colors;
            image.canvasRenderer.SetColor(Color.white);
            b.interactable = enabled;
            b.onClick.RemoveAllListeners();
            if (onClick != null) b.onClick.AddListener(() => onClick());
            var t = n.Txt;
            if (t != null)
            {
                t.text = s;
                var color = !enabled ? Hex(0xb6b3ac) : bright ? Hex(0x241913) : selected ? Hex(0xffe3b7) : LabelColor;
                n.SetText(t, size, color, a, bright);
                if (!plain && (action || bright) && size >= 24 && !string.IsNullOrEmpty(s) && !s.Contains("\n"))
                    t.font = bright && S.heading != null ? S.heading : Font;
            }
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
            var i = Box(parent, a.x, a.y, (b - a).magnitude, width, c, "Line"); // 자리 비교용으로 시작점을 넣고, 아래에서 다시 놓는다
            var mid = (a + b) / 2;
            i.rectTransform.anchoredPosition = new Vector2(mid.x, -mid.y);
            i.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }

        public static void Bar(Transform parent, float x, float y, float w, float h, int value, int max, Color c, string label)
        {
            Art(parent, "Meter", x, y, w, h);
            float f = max <= 0 ? 0 : Mathf.Clamp01((float)value / max);
            if (f > 0) Box(parent, x + 3, y + 3, (w - 6) * f, h - 6, c);
            Label(parent, x, y, w, h, label + "  " + value + " / " + max, 24, Color.white, TextAnchor.MiddleCenter, true);
        }

        public const float CardW = 220, CardH = 280;

        /// <summary>카드 한 장. 좌표는 왼쪽 위. 모양은 스킨의 card 프리팹(CardView), 내용 채우기는 CardView.Set.</summary>
        public static RectTransform Card(Transform parent, float x, float y, CardSnap s, bool enemy = false, bool selected = false)
        {
            CardView v;
            if (S.card != null) v = Place(S.card, parent, "Card", x, y, CardW, CardH).GetComponent<CardView>();
            else
            {
                var n = Node(parent, "Card", "Card", x, y, CardW, CardH, out bool fresh);
                v = fresh ? CardView.Build(n.gameObject) : n.GetComponent<CardView>();
                if (fresh) Seal(n.gameObject);
            }
            v.gameObject.name = "Card " + s.def.id;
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
