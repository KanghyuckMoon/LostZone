using System;
using System.Collections;
using System.Collections.Generic;
using LostZone.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>거점 화면들이 함께 쓰는 부품: 아이콘, 캐릭터 카드, 팝업, 스크롤.</summary>
    public partial class GameRoot
    {
        static readonly Color Glass = new Color(0.13f, 0.10f, 0.08f, 0.86f), Clear = new Color(1, 1, 1, 0.004f);
        static readonly Color Crystal = Ui.Hex(0xc6dbea), Seal = Ui.Hex(0xf0a0c0), NoteColor = Ui.Hex(0xd8d2b0), Deployed = Ui.Hex(0xd0562f);
        static readonly Color[] LineColors = { Ui.Hex(0x6f86a8), Ui.Hex(0xb0892c), Ui.Hex(0x9560a8), Ui.Hex(0x4f9350), Ui.Hex(0xb04a3a) };
        static readonly Color[] GradeColors = { Ui.Hex(0xc9ccd4), Ui.Hex(0xa7bf97), Ui.Hex(0x9fbace), Ui.Hex(0xd3abc6), Ui.Hex(0xf0a860) };
        static readonly Color[] GradeTint = { Ui.Hex(0xc9ccd4), Ui.Hex(0x9fbace), Ui.Hex(0xd3abc6), Ui.Hex(0xf2c14e) };

        static Color LineColor(int mat) { return LineColors[Mats.Legend(mat) ? 4 : mat / Mats.Grades]; }
        static string MatName(int m) { return Ui.Tag(GradeColors[Mats.Grade(m)], Mats.Name(m)); }
        static string MatText(int[] m)
        {
            var l = new List<string>();
            for (int i = Mats.Count - 1; i >= 0; i--) if (m[i] > 0) l.Add(MatName(i) + " " + m[i]);
            return string.Join("   ", l);
        }
        static string GradeText(Grade g) { return Ui.Tag(GradeTint[(int)g], g == Grade.Base ? "기본" : g.ToString()); }
        static Color StarColor(int star) { return star <= 1 ? GradeColors[0] : star == 2 ? GradeColors[1] : star == 3 ? GradeColors[2] : star == 4 ? GradeColors[3] : GradeColors[4]; }

        // ---------- 화면 상태: 하위 탭과 스크롤 ----------
        readonly Dictionary<string, int> views = new Dictionary<string, int>();
        int View(string key) { return views.TryGetValue(key, out int v) ? v : 0; }
        // 스크롤 위치. 같은 목록을 다시 그려도 보던 자리에 남는다.
        readonly Dictionary<string, float> scrolls = new Dictionary<string, float>();
        /// <summary>스크롤 영역. 돌려준 곳에 왼쪽 위 기준으로 size까지 내용을 놓는다. across면 가로로 움직인다. 내용이 다 들어가면 막대가 없다.</summary>
        RectTransform Scroll(Transform p, string key, float x, float y, float w, float h, float size, bool across = false)
        {
            var view = Ui.Box(p, x, y, w, h, new Color(0, 0, 0, 0), "Scroll " + key, true).rectTransform; Ui.Get<RectMask2D>(view);
            float max = Mathf.Max(0, size - (across ? w : h));
            var c = Ui.Rect(view, "Content", 0, 0, across ? w + max : w, across ? h : h + max); c.pivot = new Vector2(0, 1);
            scrolls.TryGetValue(key, out float at); ScrollTo(c, key, Mathf.Clamp(at, 0, max), across);
            if (max < 2) return c;
            var track = across ? Ui.Round(p, x, y + h + 4, w, 12, Ui.Hex(0x0c0e14), true) : Ui.Round(p, x + w + 4, y, 12, h, Ui.Hex(0x0c0e14), true);
            var handle = Ui.Round(track.transform, 0, 0, 12, 12, Ui.Hex(0xad9171), true);
            handle.rectTransform.anchorMin = Vector2.zero; handle.rectTransform.anchorMax = Vector2.one; handle.rectTransform.sizeDelta = handle.rectTransform.anchoredPosition = Vector2.zero;
            var bar = Ui.Get<Scrollbar>(track); bar.targetGraphic = handle; bar.handleRect = handle.rectTransform; bar.navigation = new Navigation { mode = Navigation.Mode.None };
            bar.direction = across ? Scrollbar.Direction.LeftToRight : Scrollbar.Direction.BottomToTop;
            var s = Ui.Get<ScrollRect>(view); s.onValueChanged.RemoveAllListeners();
            s.viewport = view; s.content = c; s.horizontal = across; s.vertical = !across; s.movementType = ScrollRect.MovementType.Clamped; s.scrollSensitivity = across ? -70 : 70; // 가로는 휠을 내리면 앞으로 간다
            if (across) s.horizontalScrollbar = bar; else s.verticalScrollbar = bar;
            s.onValueChanged.AddListener(_ => scrolls[key] = across ? -c.anchoredPosition.x : c.anchoredPosition.y);
            return c;
        }
        void ScrollTo(RectTransform content, string key, float at, bool across) { scrolls[key] = at; content.anchoredPosition = across ? new Vector2(-at, 0) : new Vector2(0, at); }
        /// <summary>왼쪽 세로 분류. 한 번에 한 분류만 보인다.</summary>
        void Side(Transform p, string key, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                int k = i; bool on = View(key) == i;
                Ui.Button(p, 40, 140 + i * 112, 260, 96, names[i], () => { views[key] = k; scrolls.Clear(); ShowHub(Tab); }, on ? Ui.Primary : new Color(0, 0, 0, 0), true, 27).name = "Side " + i;
                if (on) Ui.Box(p, 40, 140 + i * 112, 4, 96, Ui.Gold);
            }
        }

        // ---------- 팝업 ----------
        /// <summary>가운데 뜨는 창. 바깥을 누르면 닫힌다. 좌표는 창의 왼쪽 위 기준.</summary>
        Transform Popup(string title, float w, float h, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            OverlayPanel("Popup " + caller);
            Ui.Button(overlay, -400, -400, 2720, 1880, "", CloseOverlay, new Color(0, 0, 0, 0.72f)).name = "Shade";
            var r = Ui.Round(overlay, (1920 - w) / 2, (1080 - h) / 2, w, h, Ui.Panel, true).transform;
            Ui.Label(r, 40, 18, w - 160, 64, title, 32, null, TextAnchor.MiddleLeft, true);
            Ui.Box(r, 40, 86, w - 80, 1, Ui.Hairline);
            Ui.Button(r, w - 88, 20, 64, 60, "×", CloseOverlay, Ui.PanelHi, true, 26).name = "Close";
            return r;
        }

        // ---------- 아이콘 ----------
        void Glyph(Transform p, float cx, float cy, float s, string kind)
        {
            var icon = kind switch
            {
                "gold" => "Gold", "crystal" => "Crystal", "orb" => "Orb", "seal" => "Seal",
                "notes" => "Quest", "bp" => "Blueprint", _ => null
            };
            bool mirror = false;
            if (icon == null)
            {
                switch (kind[0])
                {
                    case 'x': icon = "Crystal"; break;
                    case 'g': icon = Relations.Gift(kind.Substring(1))?.food == true ? "Meal" : "Gift"; break;
                    case 'm':
                        int m = int.Parse(kind.Substring(1));
                        icon = Mats.Legend(m) ? "Recruit" : ((MatLine)(m / Mats.Grades)).ToString();
                        break;
                    default:
                        int slot = (int)Data.Equip(kind.Substring(1)).slot;
                        icon = slot == 0 ? "Head" : slot == 1 ? "Body" : slot < 4 ? "Arm" : "Boot";
                        mirror = slot == 3 || slot == 5;
                        break;
                }
            }
            var glyph = Ui.Art(p, icon, cx - s / 2, cy - s / 2, s, s);
            glyph.transform.localScale = new Vector3(mirror ? -1 : 1, 1, 1);
            if (kind[0] == 'x') glyph.color = ModuleColor(Gear.Module(kind.Substring(1)));
        }
        Color KindColor(string kind)
        {
            if (kind[0] == 'm') return GradeColors[Mats.Grade(int.Parse(kind.Substring(1)))];
            if (kind[0] == 'e') return StarColor(Data.Equip(kind.Substring(1)).star);
            if (kind[0] == 'g') { var g = Relations.Gift(kind.Substring(1)); return StarColor(g == null ? 1 : g.star); }
            if (kind[0] == 'x') { var md = Gear.Module(kind.Substring(1)); return StarColor(md == null ? 1 : md.rank); }
            return kind == "gold" ? Ui.Gold : kind == "crystal" ? Crystal : kind == "orb" ? Ui.Orb : kind == "seal" ? Seal : kind == "bp" ? Ui.Accent : NoteColor;
        }
        /// <summary>등급을 밑줄 색으로 표시하는 정사각형 아이템 칸. count가 0 이하면 개수를 쓰지 않는다.</summary>
        void Item(Transform p, float x, float y, float s, string kind, int count = 0)
        {
            var c = KindColor(kind);
            Ui.Box(p, x, y, s, s, Ui.Hex(0x1b1b1c));
            Ui.Box(p, x, y + s - 3, s, 3, c);
            Glyph(p, x + s / 2, y + s * (count > 0 ? 0.43f : 0.5f), s * 0.60f, kind);
            if (count > 0) Ui.Label(p, x + 4, y + s * 0.7f, s - 14, s * 0.28f, count.ToString("N0"), Mathf.RoundToInt(Mathf.Clamp(s * 0.19f, 16, 28)), Color.white, TextAnchor.MiddleRight, true);
        }
        void Red(Transform p, float x, float y) { Ui.Art(p, "Alert", x - 12, y - 12, 24, 24); }
        static Color ModuleColor(ModuleDef m) { return m == null ? Ui.Dim : m.kind == 'H' ? Ui.Hex(0xe05a5a) : m.kind == 'D' ? Ui.Hex(0x4a9ae0) : Ui.Hex(0xe0a040); }
        /// <summary>장비의 모듈 칸: 끼운 것은 종류 색, 빈 칸은 어둡게.</summary>
        void SocketDots(Transform p, float x, float y, float d, string key)
        {
            var e = Data.Equip(key); var l = Gear.Modules(key);
            for (int i = 0; i < Gear.Sockets(e); i++)
            {
                Ui.Disc(p, x + i * (d + 6) + d / 2, y + d / 2, d, Ui.Hex(0x0c0e14));
                if (i < l.Count) Ui.Disc(p, x + i * (d + 6) + d / 2, y + d / 2, d * 0.7f, ModuleColor(Gear.Module(l[i])));
                else Ui.Disc(p, x + i * (d + 6) + d / 2, y + d / 2, d * 0.5f, Ui.Hex(0x2a3040));
            }
        }

        // ---------- 캐릭터 카드 ----------
        // The atlas is indexed by character ID, independently of roster order.
        static readonly string[] PortraitIds = { "H1", "H3", "H5", "H7", "H8", "H2", "H4", "H6", "H9" };
        void Portrait(Transform parent, int look, float cx, float top, float height)
        {
            var atlas = Ui.S.Find("Trainers");
            int cell = look < 0 || look >= Data.characters.Count ? -1 : Array.IndexOf(PortraitIds, Data.characters[look].id);
            if (cell < 0 || atlas == null)
            {
                Figure.Trainer(parent, cx, top + height, height, look, false);
                return;
            }
            if (cell == 0 && Ui.S.Find("Arin") != null)
            {
                Ui.Art(parent, "Arin", cx - height / 2, top, height, height);
                return;
            }
            var r = Ui.Rect(parent, "PortraitArt", cx - height / 2, top, height, height);
            var image = Ui.Get<RawImage>(r);
            image.raycastTarget = false;
            image.texture = atlas.texture;
            // Exclude the adjoining cells at bilinear sample boundaries.
            const float inset = .0035f;
            image.uvRect = new Rect(cell % 3 / 3f + inset, (2 - cell / 3) / 3f + inset, 1f / 3 - 2 * inset, 1f / 3 - 2 * inset);
        }

        /// <summary>상반신만 보이는 캐릭터 카드. 이름과 짧은 한 줄만 쓴다.</summary>
        Button Bust(Transform p, float x, float y, float w, float h, int look, Grade g, string name, string sub, Action onClick, bool selected = false, bool ready = true)
        {
            if (selected) Ui.Round(p, x - 7, y - 7, w + 14, h + 14, Ui.Gold);
            var b = Ui.Button(p, x, y, w, h, "", onClick, GradeTint[(int)g]);
            var m = Ui.Rect(b.transform, "Mask", 4, 4, w - 8, h - 8); Ui.Get<RectMask2D>(m);
            float iw = w - 8, ih = h - 8, bar = Mathf.Clamp(h * 0.2f, 68, 84);
            var a = Figure.Accent(look);
            Ui.Box(m, 0, 0, iw, ih, Color.Lerp(Ui.Panel, a, 0.06f));
            Portrait(m, look, iw / 2, 0, Mathf.Max(ih, iw * .84f));
            Ui.Box(m, 0, ih - bar, iw, bar, new Color(0.095f, 0.072f, 0.061f, 0.82f));
            int size = Mathf.RoundToInt(Mathf.Clamp(bar * 0.4f, 19, 30));
            Ui.Label(m, 8, ih - bar, iw - 16, sub == "" ? bar : bar * 0.56f, name, size, null, TextAnchor.MiddleCenter, true);
            if (sub != "") Ui.Label(m, 8, ih - bar * 0.48f, iw - 16, bar * 0.44f, sub, Mathf.Max(16, size - 8), null, TextAnchor.MiddleCenter);
            if (g != Grade.Base && w > 130) { float gs = Mathf.Clamp(w * 0.11f, 19, 30), gw = gs * (g == Grade.SSR ? 2.5f : g == Grade.SR ? 1.9f : 1.4f); Ui.Round(m, 6, 6, gw, gs * 1.5f, new Color(0.04f, 0.05f, 0.08f, 0.88f)); Ui.Label(m, 6, 6, gw, gs * 1.5f, GradeText(g), Mathf.RoundToInt(gs), null, TextAnchor.MiddleCenter, true); }
            if (!ready) Ui.Box(m, 0, 0, iw, ih, new Color(0, 0, 0, 0.5f));
            return b;
        }

        static IEnumerator PopIn(Transform t)
        {
            for (float s = 0; s < 1; s += Time.unscaledDeltaTime / 0.22f) { if (t == null) yield break; float k = 1 - (1 - s) * (1 - s); t.localScale = Vector3.one * Mathf.Lerp(0.86f, 1, k); yield return null; }
            if (t != null) t.localScale = Vector3.one;
        }
        IEnumerator FadeToast(CanvasGroup g)
        {
            for (float t = 0; t < 2.2f; t += Time.unscaledDeltaTime) { if (g == null) yield break; g.alpha = Mathf.Clamp01((2.2f - t) / 0.5f); yield return null; }
            if (g != null) Destroy(g.gameObject);
        }
    }
}
