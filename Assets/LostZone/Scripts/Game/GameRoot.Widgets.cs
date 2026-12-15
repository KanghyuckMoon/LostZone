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
        static readonly Color Glass = new Color(0.09f, 0.11f, 0.16f, 0.86f), Clear = new Color(1, 1, 1, 0.004f);
        static readonly Color Crystal = Ui.Hex(0x7fe0e8), Seal = Ui.Hex(0xf0a0c0), NoteColor = Ui.Hex(0xd8d2b0), Deployed = Ui.Hex(0xd0562f);
        static readonly Color[] LineColors = { Ui.Hex(0x6f86a8), Ui.Hex(0xb0892c), Ui.Hex(0x9560a8), Ui.Hex(0x4f9350), Ui.Hex(0xb04a3a) };
        static readonly Color[] GradeColors = { Ui.Hex(0xc9ccd4), Ui.Hex(0x8fd18b), Ui.Hex(0x7fb8f0), Ui.Hex(0xc99af0), Ui.Hex(0xf0a860) };
        static readonly Color[] GradeTint = { Ui.Hex(0xc9ccd4), Ui.Hex(0x7fb8f0), Ui.Hex(0xc99af0), Ui.Hex(0xf2c14e) };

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
            var handle = Ui.Round(track.transform, 0, 0, 12, 12, Ui.Hex(0x7a849c), true);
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
                Ui.Button(p, 40, 140 + i * 112, 260, 96, names[i], () => { views[key] = k; scrolls.Clear(); ShowHub(Tab); }, on ? Ui.Primary : Glass, true, 27).name = "Side " + i;
                if (on) Ui.Box(p, 34, 156 + i * 112, 8, 64, Ui.Gold);
            }
        }

        // ---------- 팝업 ----------
        /// <summary>가운데 뜨는 창. 바깥을 누르면 닫힌다. 좌표는 창의 왼쪽 위 기준.</summary>
        Transform Popup(string title, float w, float h, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            OverlayPanel("Popup " + caller);
            Ui.Button(overlay, -400, -400, 2720, 1880, "", CloseOverlay, new Color(0, 0, 0, 0.72f)).name = "Shade";
            var r = Ui.Round(overlay, (1920 - w) / 2, (1080 - h) / 2, w, h, Ui.Hex(0x222836), true).transform;
            Ui.Label(r, 40, 18, w - 160, 64, title, 32, null, TextAnchor.MiddleLeft, true);
            Ui.Button(r, w - 88, 20, 64, 60, "X", CloseOverlay, Ui.PanelHi, true, 26).name = "Close";
            return r;
        }

        // ---------- 아이콘 ----------
        static void Gem(Transform p, float cx, float cy, float s, Color c, float rot = 45)
        {
            Ui.Box(p, cx - s / 2, cy - s / 2, s, s, c, "Gem").rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
        }
        /// <summary>재화 기호. kind는 gold, crystal, notes, orb, seal, bp(설계도), m+재료 번호, e+장비 id.</summary>
        void Glyph(Transform p, float cx, float cy, float s, string kind)
        {
            switch (kind)
            {
                case "gold": Ui.Disc(p, cx, cy, s, Ui.Hex(0xb88a2a)); Ui.Disc(p, cx, cy, s * 0.76f, Ui.Gold); return;
                case "crystal": Gem(p, cx, cy, s * 0.66f, Ui.Hex(0x3fa8b8)); Gem(p, cx, cy, s * 0.42f, Crystal); return;
                case "orb": Ui.Disc(p, cx, cy, s, Ui.Hex(0x3f7fb0)); Ui.Disc(p, cx - s * 0.06f, cy - s * 0.06f, s * 0.7f, Ui.Orb); return;
                case "seal": Ui.Disc(p, cx, cy, s, Ui.Hex(0x9a4a72)); Gem(p, cx, cy, s * 0.42f, Seal); return;
                case "notes": case "bp":
                    var c = kind == "bp" ? Ui.Hex(0x4a7fd0) : NoteColor;
                    Ui.Round(p, cx - s * 0.36f, cy - s * 0.46f, s * 0.72f, s * 0.92f, c);
                    for (int i = 0; i < 3; i++) Ui.Box(p, cx - s * 0.22f, cy - s * 0.24f + i * s * 0.2f, s * (i == 2 ? 0.28f : 0.44f), s * 0.06f, new Color(0, 0, 0, 0.45f));
                    return;
            }
            if (kind[0] == 'x')
            {
                // 모듈: 육각 보석. 종류마다 색이 다르다.
                var md = Gear.Module(kind.Substring(1)); var mc = ModuleColor(md);
                Gem(p, cx, cy, s * 0.8f, Color.Lerp(mc, Color.black, 0.35f), 0); Gem(p, cx, cy, s * 0.8f, Color.Lerp(mc, Color.black, 0.35f), 30);
                Gem(p, cx, cy, s * 0.58f, mc, 0); Gem(p, cx, cy, s * 0.58f, mc, 30); Ui.Disc(p, cx - s * 0.1f, cy - s * 0.1f, s * 0.18f, Color.Lerp(mc, Color.white, 0.6f));
                return;
            }
            if (kind[0] == 'g')
            {
                var g = Relations.Gift(kind.Substring(1)); var gc = StarColor(g == null ? 1 : g.star);
                if (g != null && g.food) { Ui.Round(p, cx - s * 0.5f, cy, s, s * 0.36f, Ui.Hex(0xd8c8a8)); Ui.Disc(p, cx, cy, s * 0.8f, gc); Ui.Disc(p, cx - s * 0.12f, cy - s * 0.12f, s * 0.3f, Color.Lerp(gc, Color.white, 0.5f)); }
                else { Ui.Round(p, cx - s * 0.4f, cy - s * 0.3f, s * 0.8f, s * 0.7f, gc); Ui.Box(p, cx - s * 0.06f, cy - s * 0.3f, s * 0.12f, s * 0.7f, Ui.Hex(0xf0d080)); Ui.Box(p, cx - s * 0.4f, cy - s * 0.02f, s * 0.8f, s * 0.1f, Ui.Hex(0xf0d080)); }
                return;
            }
            if (kind[0] == 'm')
            {
                int m = int.Parse(kind.Substring(1)); var col = LineColor(m); var hi = Color.Lerp(col, Color.white, 0.45f);
                if (Mats.Legend(m)) { Ui.Disc(p, cx, cy, s * 0.95f, col); Gem(p, cx, cy, s * 0.5f, GradeColors[4]); return; }
                switch ((MatLine)(m / Mats.Grades))
                {
                    case MatLine.Metal: Gem(p, cx, cy, s * 0.62f, col, 20); Gem(p, cx + s * 0.1f, cy - s * 0.08f, s * 0.34f, hi, 20); break;
                    case MatLine.Electronic:
                        Ui.Box(p, cx - s * 0.36f, cy - s * 0.36f, s * 0.72f, s * 0.72f, col);
                        for (int i = -1; i <= 1; i++) { Ui.Box(p, cx - s * 0.48f, cy + i * s * 0.22f - s * 0.03f, s * 0.96f, s * 0.06f, hi); }
                        Ui.Box(p, cx - s * 0.2f, cy - s * 0.2f, s * 0.4f, s * 0.4f, Ui.Hex(0x2a2620)); break;
                    case MatLine.Fabric: for (int i = 0; i < 3; i++) Ui.Round(p, cx - s * 0.42f + i * s * 0.06f, cy - s * 0.36f + i * s * 0.24f, s * 0.72f, s * 0.24f, i % 2 == 0 ? col : hi); break;
                    default: Ui.Disc(p, cx, cy + s * 0.12f, s * 0.56f, col); for (int i = -1; i <= 1; i++) Ui.Disc(p, cx + i * s * 0.27f, cy - s * (i == 0 ? 0.34f : 0.2f), s * 0.24f, hi); break;
                }
                return;
            }
            // 장비: 사람 모양에서 해당 부위만 칠한다.
            var e = Data.Equip(kind.Substring(1)); int slot = (int)e.slot; var on = StarColor(e.star); var off = new Color(1, 1, 1, 0.14f);
            Ui.Disc(p, cx, cy - s * 0.36f, s * 0.26f, slot == 0 ? on : off);
            Ui.Round(p, cx - s * 0.15f, cy - s * 0.2f, s * 0.3f, s * 0.38f, slot == 1 ? on : off);
            Ui.Round(p, cx - s * 0.32f, cy - s * 0.2f, s * 0.14f, s * 0.36f, slot == 2 ? on : off); Ui.Round(p, cx + s * 0.18f, cy - s * 0.2f, s * 0.14f, s * 0.36f, slot == 3 ? on : off);
            Ui.Round(p, cx - s * 0.15f, cy + s * 0.2f, s * 0.14f, s * 0.32f, slot == 4 ? on : off); Ui.Round(p, cx + s * 0.01f, cy + s * 0.2f, s * 0.14f, s * 0.32f, slot == 5 ? on : off);
        }
        Color KindColor(string kind)
        {
            if (kind[0] == 'm') return GradeColors[Mats.Grade(int.Parse(kind.Substring(1)))];
            if (kind[0] == 'e') return StarColor(Data.Equip(kind.Substring(1)).star);
            if (kind[0] == 'g') { var g = Relations.Gift(kind.Substring(1)); return StarColor(g == null ? 1 : g.star); }
            if (kind[0] == 'x') { var md = Gear.Module(kind.Substring(1)); return StarColor(md == null ? 1 : md.rank); }
            return kind == "gold" ? Ui.Gold : kind == "crystal" ? Crystal : kind == "orb" ? Ui.Orb : kind == "seal" ? Seal : kind == "bp" ? Ui.Accent : NoteColor;
        }
        /// <summary>등급 색 테두리가 있는 정사각형 아이템 칸. count가 0 이하면 개수를 쓰지 않는다.</summary>
        void Item(Transform p, float x, float y, float s, string kind, int count = 0)
        {
            var c = KindColor(kind);
            Ui.Round(p, x, y, s, s, c); Ui.Round(p, x + 4, y + 4, s - 8, s - 8, Color.Lerp(Ui.Hex(0x1a1f2b), c, 0.22f));
            Glyph(p, x + s / 2, y + s * (count > 0 ? 0.43f : 0.5f), s * 0.5f, kind);
            if (count > 0) Ui.Label(p, x + 4, y + s * 0.7f, s - 14, s * 0.28f, count.ToString("N0"), Mathf.RoundToInt(Mathf.Clamp(s * 0.19f, 16, 28)), Color.white, TextAnchor.MiddleRight, true);
        }
        void Red(Transform p, float x, float y) { Ui.Disc(p, x, y, 26, Ui.Hex(0xff5348)); }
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
        /// <summary>상반신만 보이는 캐릭터 카드. 이름과 짧은 한 줄만 쓴다.</summary>
        Button Bust(Transform p, float x, float y, float w, float h, int look, Grade g, string name, string sub, Action onClick, bool selected = false, bool ready = true)
        {
            if (selected) Ui.Round(p, x - 7, y - 7, w + 14, h + 14, Ui.Gold);
            var b = Ui.Button(p, x, y, w, h, "", onClick, GradeTint[(int)g]);
            var m = Ui.Rect(b.transform, "Mask", 4, 4, w - 8, h - 8); Ui.Get<RectMask2D>(m);
            float iw = w - 8, ih = h - 8, bar = Mathf.Clamp(h * 0.2f, 44, 84);
            var a = Figure.Accent(look);
            Ui.Box(m, 0, 0, iw, ih, Color.Lerp(Ui.Hex(0x1a1f2b), a, 0.28f));
            Ui.Disc(m, iw / 2, ih * 0.4f, Mathf.Min(iw, ih) * 0.95f, new Color(a.r, a.g, a.b, 0.22f));
            Figure.Trainer(m, iw / 2 - ih * 0.04f, ih * 1.45f, ih * 1.4f, look, false);
            Ui.Box(m, 0, ih - bar, iw, bar, new Color(0.04f, 0.05f, 0.08f, 0.82f));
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
