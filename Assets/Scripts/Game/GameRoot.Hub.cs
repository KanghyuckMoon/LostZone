using System;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using LostZone.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>거점. 모바일 수집형 게임처럼 로비에서 들어가고, 한 화면에는 한 가지만 보인다.</summary>
    public partial class GameRoot
    {
        static readonly string[] Dock = { "캐릭터", "거점", "연회", "상점", "모집", "퀘스트" };
        public string Tab { get; private set; } = "로비";
        int selChar, selStage;
        bool confirmReset;

        CharacterState Sel { get { return Meta.characters[selChar]; } }
        static string Parent(string tab)
        {
            switch (tab)
            {
                case "상세": return "캐릭터";
                case "편성": return "출전";
                case "제작": case "개조": case "연구소": case "창고": case "본부": case "탐사": return "거점";
                default: return "로비";
            }
        }
        /// <summary>그 화면에서 쓰는 재화만 위에 보여 준다.</summary>
        string[] Money(string tab)
        {
            switch (tab)
            {
                case "로비": return new[] { "gold", "crystal" };
                case "상점": return View("shop") == 0 ? new[] { "gold" } : new[] { "crystal" };
                case "모집": return new[] { "crystal" };
                case "연구소": return new[] { "notes", "gold", "crystal" };
                case "제작": case "개조": case "탐사": return new[] { "gold", "crystal" };
                case "본부": return new[] { "gold" };
                case "상세": return View("char") == 1 ? new[] { "orb" } : View("char") == 5 ? new[] { "seal" } : new string[0];
                case "출전": case "편성": return new[] { "crystal" };
                case "연회": return new[] { "gold" };
                default: return new string[0];
            }
        }
        int Have(string kind) { return kind == "gold" ? Meta.gold : kind == "crystal" ? Meta.crystals : kind == "notes" ? Meta.notes : kind == "orb" ? Meta.orbs : Sel.coins; } // seal: 고른 캐릭터의 승급 코인

        static string Title(string tab)
        {
            switch (tab) { case "상세": return "캐릭터"; case "본부": return "거점 본부"; case "제작": return "제작소"; case "개조": return "개조소"; case "탐사": return "탐사소"; default: return tab; }
        }
        public void ShowHub() { ShowHub("로비"); }
        /// <summary>로비 화면 틀 이름: 탭과, 탭 안의 하위 분류</summary>
        string HubVariant(string tab)
        {
            switch (tab)
            {
                case "상세": return tab + " " + CharViews[View("char")];
                case "연회": return tab + " " + View("banquet");
                case "상점": return tab + " " + View("shop");
                case "퀘스트": return tab + " " + View("quest");
                case "디버그": return tab + " " + View("debug");
                default: return tab;
            }
        }
        public void ShowHub(string tab, string message = "")
        {
            Run = null; Fight = null;
            if (!TabOpen(tab)) tab = "거점";
            Tab = tab; confirmReset = false;
            selChar = Mathf.Clamp(selChar, 0, Meta.characters.Count - 1);
            selStage = Mathf.Min(selStage, Meta.unlockedStage);
            var done = Meta.Tick(Data);
            if (done.Count > 0) { Save(); if (message == "") message = string.Join(", ", done); }
            if (Meta.Refresh(Data, DateTime.Now, hubRng)) Save();
            var p = NewScreen("Hub", HubVariant(tab)); clocks.Clear();
            Backdrop(p, tab == "모집" ? Ui.Hex(0x6a4a9a) : Figure.Accent(Look(Sel)));
            switch (tab)
            {
                case "캐릭터": RosterPage(p); break;
                case "상세": CharacterPage(p); break;
                case "거점": BasePage(p); break;
                case "제작": CraftPage(p); break;
                case "개조": ModPage(p); break;
                case "창고": StorePage(p); break;
                case "연구소": LabPage(p); break;
                case "본부": HQPage(p); break;
                case "탐사": ExplorePage(p); break;
                case "상점": ShopPage(p); break;
                case "모집": GachaPage(p); break;
                case "퀘스트": QuestPage(p); break;
                case "연회": BanquetPage(p); break;
                case "출전": StagePage(p); break;
                case "편성": SquadPage(p); break;
                case "디버그": DebugPage(p); break;
                default: LobbyPage(p); break;
            }
            // 위쪽: 뒤로, 제목, 재화, 홈
            if (tab != "로비")
            {
                Ui.Button(p, 30, 22, 100, 66, "<", () => ShowHub(Parent(tab)), Glass, true, 34).name = "Back";
                Ui.Label(p, 155, 22, 500, 66, Title(tab), 34, null, TextAnchor.MiddleLeft, true);
                Ui.Button(p, 1780, 22, 110, 66, "홈", () => ShowHub(), Glass, true, 25).name = "Home";
            }
            else Ui.Button(p, 1780, 22, 110, 66, "메뉴", ShowMenu, Glass, true, 25).name = "Menu";
            var money = Money(tab);
            for (int i = 0; i < money.Length; i++)
            {
                string kind = money[i]; float x = 1760 - (money.Length - i) * 250;
                Ui.Button(p, x, 25, 235, 60, "", kind == "crystal" ? () => { views["shop"] = 2; ShowHub("상점"); } : (Action)null, Glass).name = "Money " + kind;
                Glyph(p, x + 36, 55, 38, kind);
                Ui.Label(p, x + 60, 25, kind == "crystal" ? 120 : 155, 60, Have(kind).ToString("N0"), 26, null, TextAnchor.MiddleRight, true);
                if (kind == "crystal") Ui.Label(p, x + 185, 25, 44, 58, "+", 34, Crystal, TextAnchor.MiddleCenter, true);
            }
            if (message != "")
            {
                var toast = Ui.Rect(p, "Toast", 620, 24, 620, 62); Ui.Transient(toast); Ui.Get<CanvasGroup>(toast).blocksRaycasts = false;
                Ui.Round(toast, 0, 0, 620, 62, new Color(0.05f, 0.07f, 0.1f, 0.94f)); Ui.Label(toast, 15, 0, 590, 62, message, 24, Ui.Good, TextAnchor.MiddleCenter);
                StartCoroutine(FadeToast(toast.GetComponent<CanvasGroup>()));
            }
            StartCoroutine(HubClock());
        }

        // 남은 시간 글자는 1초마다 다시 쓰고, 끝난 일이 생기면 화면을 새로 그린다.
        readonly List<(Text t, Func<string> f)> clocks = new List<(Text, Func<string>)>();
        Text Clock(Transform p, float x, float y, float w, float h, Func<string> f, int size, Color? c = null, TextAnchor a = TextAnchor.MiddleCenter, bool bold = false)
        {
            var t = Ui.Label(p, x, y, w, h, f(), size, c, a, bold); clocks.Add((t, f)); return t;
        }
        IEnumerator HubClock()
        {
            long due = Meta.NextDone();
            while (true)
            {
                yield return new WaitForSecondsRealtime(1);
                long now = MetaState.Clock();
                if (due > 0 && due <= now) { if (!OverlayOpen) ShowHub(Tab); yield break; }
                foreach (var (t, f) in clocks) if (t != null) t.text = f();
            }
        }

        static void Backdrop(Transform p, Color accent)
        {
            var tint = Color.Lerp(Ui.Bg, accent, 0.2f);
            Ui.Box(p, -400, 0, 2720, 1080, Color.Lerp(Ui.Bg, accent, 0.07f), "Back");
            Ui.Box(p, 380, -300, 520, 1700, new Color(tint.r, tint.g, tint.b, 0.7f), "Band").rectTransform.localRotation = Quaternion.Euler(0, 0, -18);
            Ui.Box(p, 1000, -300, 120, 1700, new Color(tint.r, tint.g, tint.b, 0.45f), "Band").rectTransform.localRotation = Quaternion.Euler(0, 0, -18);
        }

        // ---------- 로비 ----------
        bool Alert(string tab)
        {
            switch (tab)
            {
                case "캐릭터": return Meta.characters.Exists(c => Meta.OrbsToNext(Data, c) > 0 && Meta.orbs >= Meta.OrbsToNext(Data, c));
                case "제작": return TabOpen(tab) && Meta.known.Any(id => Data.Equip(id).star > 1 && Meta.CanCraft(Data, id));
                case "연구소": return TabOpen(tab) && Meta.blueprints.Any(id => Meta.CanResearch(Data, id));
                case "탐사": return TabOpen(tab) && Meta.expeditions.Any(MetaState.Back);
                case "본부": return Enumerable.Range(0, 5).Any(i => Meta.CanBuild(Data, (Facility)i));
                case "거점": return Alert("제작") || Alert("연구소") || Alert("탐사") || Alert("본부");
                case "모집": return Meta.crystals >= G.pullCost * 10;
                case "퀘스트": return Meta.AnyClaim;
                default: return false;
            }
        }

        void LobbyPage(Transform p)
        {
            var c = Sel;
            Figure.Trainer(p, 800, 1270, 1160, Look(c), false);
            string line = Meta.escapes == 0 ? "나가는 길을 찾자." : "이번엔 더 깊이 가 볼까?";
            Ui.Round(p, 1190, 290, 480, 92, Glass); Ui.Label(p, 1210, 290, 440, 92, line, 26, null, TextAnchor.MiddleCenter);

            // 계정
            Ui.Round(p, 40, 28, 360, 92, Glass);
            Ui.Disc(p, 88, 74, 76, Ui.Hex(0x8a6a2a)); Ui.Label(p, 50, 36, 76, 76, Meta.accountLevel.ToString(), 34, Color.white, TextAnchor.MiddleCenter, true);
            Ui.Label(p, 145, 34, 240, 44, "계정 레벨", 23);
            Ui.Box(p, 145, 86, 230, 12, Ui.Hex(0x0c0e14)); Ui.Box(p, 145, 86, 230 * Mathf.Clamp01(Meta.accountExp / (float)Meta.AccountNeed(Data)), 12, Ui.Gold);

            // 출전
            Ui.Button(p, 1390, 660, 490, 200, "", () => ShowHub("출전"), Deployed).name = "Dock 출전";
            Ui.Label(p, 1430, 680, 410, 100, "출전", 62, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Label(p, 1430, 780, 410, 50, StageName(selStage), 24, new Color(1, 0.9f, 0.82f));

            for (int i = 0; i < Dock.Length; i++)
            {
                var t = Dock[i]; float x = 40 + i * 309;
                Ui.Button(p, x, 925, 296, 125, "", () => ShowHub(t), Glass).name = "Dock " + t;
                DockIcon(p, x + 76, 987, 60, t);
                Ui.Label(p, x + 128, 925, 165, 125, t, 33, null, TextAnchor.MiddleLeft, true);
                if (Alert(t)) Red(p, x + 278, 940);
            }
        }

        void DockIcon(Transform p, float cx, float cy, float s, string kind)
        {
            switch (kind)
            {
                case "캐릭터": Ui.Round(p, cx - s * 0.42f, cy + s * 0.04f, s * 0.84f, s * 0.46f, Ui.Accent); Ui.Disc(p, cx, cy - s * 0.2f, s * 0.5f, Ui.Hex(0xe8c9a8)); break;
                case "거점": Gem(p, cx, cy - s * 0.12f, s * 0.6f, Ui.Hex(0xc8744a)); Ui.Box(p, cx - s * 0.36f, cy - s * 0.1f, s * 0.72f, s * 0.58f, Ui.Hex(0xd8c8a8)); Ui.Box(p, cx - s * 0.1f, cy + s * 0.16f, s * 0.2f, s * 0.32f, Ui.Hex(0x5a4030)); break;
                case "상점": Ui.Disc(p, cx, cy - s * 0.2f, s * 0.5f, Ui.Gold); Ui.Disc(p, cx, cy - s * 0.2f, s * 0.32f, Ui.Hex(0x1a1f2b)); Ui.Round(p, cx - s * 0.42f, cy - s * 0.18f, s * 0.84f, s * 0.66f, Ui.Gold); break;
                case "모집": Gem(p, cx, cy, s * 0.66f, Ui.Hex(0x8a5ac0)); Gem(p, cx, cy, s * 0.66f, new Color(0.79f, 0.6f, 0.94f, 0.8f), 0); Ui.Disc(p, cx, cy, s * 0.3f, Color.white); break;
                case "퀘스트": Glyph(p, cx, cy, s, "notes"); break;
                case "연회": Ui.Round(p, cx - s * 0.46f, cy, s * 0.92f, s * 0.3f, Ui.Hex(0xd8c8a8)); Ui.Disc(p, cx, cy - s * 0.02f, s * 0.8f, Ui.Hex(0xe07a9a)); Ui.Disc(p, cx, cy - s * 0.02f, s * 0.5f, Ui.Hex(0xf0b0c0)); break;
                case "제작": Ui.Round(p, cx - s * 0.44f, cy - s * 0.44f, s * 0.88f, s * 0.36f, Ui.Hex(0xa9afbb)); Ui.Round(p, cx - s * 0.1f, cy - s * 0.2f, s * 0.2f, s * 0.72f, Ui.Hex(0x9a6a40)); break;
                case "개조": Ui.Disc(p, cx, cy, s * 0.9f, Ui.Hex(0xb07ae0)); for (int i = 0; i < 4; i++) Gem(p, cx, cy, s * 0.72f, Ui.Hex(0xb07ae0), i * 22.5f); Ui.Disc(p, cx, cy, s * 0.4f, Ui.Hex(0x1a1f2b)); break;
                case "연구소": Ui.Box(p, cx - s * 0.12f, cy - s * 0.48f, s * 0.24f, s * 0.4f, Ui.Hex(0xbfe6ee)); Ui.Disc(p, cx, cy + s * 0.14f, s * 0.74f, Ui.Hex(0xbfe6ee)); Ui.Disc(p, cx, cy + s * 0.2f, s * 0.56f, Ui.Hex(0x3fa8b8)); break;
                case "본부": DockIcon(p, cx, cy, s, "거점"); break;
                case "탐사": Ui.Disc(p, cx, cy, s * 0.9f, Ui.Hex(0x5a9a6a)); Ui.Disc(p, cx, cy, s * 0.72f, Ui.Hex(0x1a2b22)); Gem(p, cx, cy - s * 0.12f, s * 0.36f, Ui.Bad); Gem(p, cx, cy + s * 0.12f, s * 0.36f, Ui.Hex(0xe8eef0)); break;
                case "치료시설": Ui.Round(p, cx - s * 0.46f, cy - s * 0.46f, s * 0.92f, s * 0.92f, Ui.Hex(0xe8eef0)); Ui.Box(p, cx - s * 0.1f, cy - s * 0.32f, s * 0.2f, s * 0.64f, Ui.Bad); Ui.Box(p, cx - s * 0.32f, cy - s * 0.1f, s * 0.64f, s * 0.2f, Ui.Bad); break;
                default: Ui.Round(p, cx - s * 0.46f, cy - s * 0.36f, s * 0.92f, s * 0.76f, Ui.Hex(0x9a7a5a)); Ui.Box(p, cx - s * 0.46f, cy - s * 0.1f, s * 0.92f, s * 0.08f, Ui.Hex(0x4a3828)); Ui.Box(p, cx - s * 0.08f, cy - s * 0.16f, s * 0.16f, s * 0.22f, Ui.Gold); break;
            }
        }

        void ShowMenu()
        {
            var r = Popup("메뉴", 620, 560);
            Ui.Label(r, 40, 95, 540, 60, "탈출 " + Meta.escapes + "     보스 " + Meta.bossKills + "     사망 " + Meta.deaths + "     " + Meta.day + "일째", 23, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Button(r, 60, 170, 500, 90, "규칙", ShowRules, null, true, 28).name = "Rules";
            Ui.Button(r, 60, 280, 500, 90, "디버그", () => ShowHub("디버그"), null, true, 28).name = "Debug";
            Ui.Button(r, 60, 430, 500, 80, confirmReset ? "정말 초기화?" : "세이브 초기화", () =>
            {
                if (!confirmReset) { confirmReset = true; ShowMenu(); return; }
                selChar = selStage = 0; views.Clear(); scrolls.Clear(); Meta = MetaState.New(Data); Save(); ShowHub();
            }, confirmReset ? Ui.Enemy : Ui.Panel, true, 24).name = "Reset";
        }

        // ---------- 거점 ----------
        void BasePage(Transform p)
        {
            string[] keys = { "본부", "연구소", "제작", "개조", "탐사", "창고" };
            for (int i = 0; i < keys.Length; i++)
            {
                var t = keys[i]; float x = 60 + i * 305; bool open = TabOpen(t); int f = System.Array.IndexOf(FacilityTabs, t);
                Ui.Button(p, x, 190, 285, 700, "", () => ShowHub(t), Glass, open).name = "Base " + t;
                Ui.Disc(p, x + 142, 430, 220, new Color(1, 1, 1, 0.02f));
                DockIcon(p, x + 142, 430, 130, t);
                if (!open) Ui.Round(p, x, 190, 285, 700, new Color(0, 0, 0, 0.55f));
                Ui.Label(p, x, 610, 285, 70, f >= 0 ? Buildings.Names[f] : t, 38, open ? Ui.Text : Ui.Dim, TextAnchor.MiddleCenter, true);
                if (f >= 0) Ui.Label(p, x, 675, 285, 50, "Lv." + Meta.Level((Facility)f), 28, Ui.Gold, TextAnchor.MiddleCenter, true);
                string state = !open ? "계정 레벨 " + UnlockLevel(t) : t == "연구소" ? "연구 " + Meta.labJobs.Count + " / " + Meta.LabSlots(Data) : t == "제작" ? "제작 " + Meta.craftJobs.Count + " / " + Meta.CraftSlots(Data)
                    : t == "탐사" ? "탐사 " + Meta.expeditions.Count + " / " + Meta.ExploreSlots(Data) : t == "개조" ? "장비마다 " + Meta.ModSlots(Data) + "번" : t == "본부" ? "시설 업그레이드" : "모은 재료";
                Ui.Label(p, x, 735, 285, 60, state, 22, Ui.Dim, TextAnchor.MiddleCenter);
                if (open && Alert(t)) Red(p, x + 263, 210);
            }
        }

        // ---------- 출전: 스테이지를 고르고, 캐릭터를 고른다 ----------
        /// <summary>"1-3 폐허 외곽"</summary>
        string StageName(int k) { var st = Data.tuning.stages[k]; var ch = Data.tuning.chapters; return st.name + " " + (st.chapter < ch.Length ? ch[st.chapter] : ""); }

        /// <summary>공용 노력: 남은 개수, 다음 회복까지 남은 시간, 크리스탈 충전.</summary>
        void CommonEffort(Transform p, float x, float y)
        {
            Ui.Round(p, x, y, 600, 120, Glass);
            Ui.Label(p, x + 25, y + 8, 300, 50, "공용 노력", 24, Ui.Dim);
            Ui.Label(p, x + 25, y + 52, 300, 60, Ui.Tag(Meta.effort > 0 ? Ui.Gold : Ui.Bad, Meta.effort.ToString()) + " / " + G.commonEffortMax, 36, null, TextAnchor.MiddleLeft, true);
            Clock(p, x + 180, y + 52, 200, 60, () => { long l = Meta.EffortLeft(Data, null); return l > 0 ? Names.Time(l) + " 후 +1" : "가득"; }, 21, Ui.Dim, TextAnchor.MiddleLeft);
            Ui.Button(p, x + 380, y + 22, 200, 76, "충전  " + Ui.Tag(Crystal, G.commonEffortRefill.ToString()), () => { if (Meta.RefillEffort(Data, null)) { Save(); ShowHub(Tab, "공용 노력을 채웠다"); } }, Glass, Meta.effort < G.commonEffortMax && Meta.crystals >= G.commonEffortRefill, 22).name = "Refill common";
        }

        // ---------- 출전: 챕터, 스테이지, 적정 전투력 ----------
        void StagePage(Transform p)
        {
            Meta.RegenEffort(Data);
            int per = Data.tuning.stagesPerChapter, chapters = (Data.tuning.stages.Count + per - 1) / per;
            int ch = Mathf.Clamp(views.TryGetValue("chapter", out int v) ? v : selStage / per, 0, chapters - 1);
            for (int i = 0; i < chapters; i++)
            {
                int k = i; bool on = ch == i, open = i * per <= Meta.unlockedStage;
                Ui.Button(p, 40, 140 + i * 112, 260, 96, (i + 1) + ". " + Data.tuning.chapters[i] + (open ? "" : "\n<size=18>잠김</size>"), () => { views["chapter"] = k; ShowHub("출전"); }, on ? Ui.Primary : Glass, true, 23).name = "Chapter " + i;
                if (on) Ui.Box(p, 34, 156 + i * 112, 8, 64, Ui.Gold);
            }
            int cp = CpOf(Sel);
            for (int i = 0; i < per; i++)
            {
                int k = ch * per + i; if (k >= Data.tuning.stages.Count) break;
                var st = Data.tuning.stages[k]; bool open = k <= Meta.unlockedStage, clear = Meta.Cleared(k), sel = k == selStage;
                float x = 340 + i % 5 * 182, y = 130 + i / 5 * 222;
                Ui.Button(p, x, y, 170, 210, "", () => { selStage = k; views["chapter"] = k / per; ShowHub("출전"); }, sel ? Ui.Hex(0x3a5a8a) : open ? Glass : Ui.Panel, open).name = "Stage " + k;
                if (sel) Ui.Box(p, x, y + 202, 170, 8, Ui.Gold);
                Ui.Label(p, x, y + 15, 170, 70, st.name, 40, open ? Color.white : Ui.Dim, TextAnchor.MiddleCenter, true);
                // 아직 들어갈 수 없는 스테이지의 적정 전투력은 보여 주지 않는다.
                if (open)
                {
                    Ui.Label(p, x, y + 90, 170, 30, "적정 전투력", 17, Ui.Dim, TextAnchor.MiddleCenter);
                    Ui.Label(p, x, y + 118, 170, 40, st.recommendCp.ToString("N0"), 28, cp >= st.recommendCp ? Ui.Good : Ui.Bad, TextAnchor.MiddleCenter, true);
                }
                Ui.Label(p, x, y + 160, 170, 36, clear ? Ui.Tag(Ui.Gold, "★ 클리어") : open ? "도전 가능" : "잠김", 19, Ui.Dim, TextAnchor.MiddleCenter);
            }
            CommonEffort(p, 340, 590);
            Ui.Label(p, 340, 730, 900, 120, "출전과 면제는 공용 노력 1과 캐릭터 노력 1을 쓴다. 공용 노력이 없으면 출전할 수 없다.\n보스까지 쓰러뜨린 스테이지는 들어가지 않고 면제할 수 있다.", 21, Ui.Dim);

            // 오른쪽: 고른 스테이지
            int s0 = Mathf.Min(selStage, Data.tuning.stages.Count - 1); var cur = Data.tuning.stages[s0];
            Ui.Round(p, 1270, 120, 620, 930, Glass);
            Ui.Label(p, 1300, 135, 560, 70, StageName(s0), 40, null, TextAnchor.MiddleLeft, true);
            Ui.Label(p, 1300, 210, 260, 50, "적정 전투력", 24, Ui.Dim);
            Ui.Label(p, 1560, 200, 300, 70, s0 <= Meta.unlockedStage ? Ui.Tag(Ui.Gold, cur.recommendCp.ToString("N0")) : Ui.Tag(Ui.Dim, "잠김"), 46, null, TextAnchor.MiddleRight, true);
            Ui.Label(p, 1300, 270, 260, 50, "장비 드롭 " + Ui.Rank(cur.gearRank) + "까지", 22, Ui.Dim);
            Ui.Label(p, 1560, 270, 300, 50, ShortName(Sel) + " 전투력 " + Ui.Tag(s0 > Meta.unlockedStage ? Ui.Dim : cp >= cur.recommendCp ? Ui.Good : Ui.Bad, cp.ToString("N0")), 22, null, TextAnchor.MiddleRight);
            BossPrize(p, 1270, 340, s0);
            bool canSweep = Meta.Cleared(s0) && s0 <= Meta.unlockedStage;
            if (canSweep)
            {
                int savers = Meta.characters.Count(x => Meta.SaveOf(x, s0) != null);
                Ui.Button(p, 1300, 760, 560, 110, "면제  " + Ui.Tag(Ui.Dim, "<size=20>" + (savers > 0 ? "세이브 데이터 " + savers + "명" : "세이브 데이터 없음") + "</size>"), () => ShowSweepPick(s0), Ui.Hex(0x4a6a9a), savers > 0, 34).name = "Sweep";
            }
            else if (Meta.Cleared(s0) == false && s0 <= Meta.unlockedStage) Ui.Label(p, 1300, 770, 560, 90, "보스까지 쓰러뜨리면 면제할 수 있다", 21, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Button(p, 1300, 900, 560, 120, "출전 준비", () => ShowHub("편성"), Deployed, s0 <= Meta.unlockedStage, 38).name = "Prepare";
        }

        /// <summary>보스 보상: 드롭 테이블의 장비와 첫 처치 크리스탈</summary>
        void BossPrize(Transform p, float x, float y, int stage)
        {
            var boss = RunState.BossOf(Data, stage);
            Ui.Round(p, x + 30, y, 560, 360, new Color(0, 0, 0, 0.45f));
            var ids = RunState.BossTable(Data, boss, stage).OrderByDescending(id => Data.Equip(id).star).ToList(); int top = Data.tuning.stages[stage].gearRank;
            Ui.Label(p, x + 55, y + 12, 520, 44, "보스 보상  " + Ui.Tag(Ui.Dim, "<size=20>" + boss.name + ", " + (top > 1 ? (top - 1) + "~" : "") + top + "랭크 장비 " + Data.tuning.bossDrops + "개</size>"), 25, Ui.Gold, TextAnchor.MiddleLeft, true);
            for (int k = 0; k < ids.Count && k < 6; k++)
            {
                var e = Data.Equip(ids[k]); if (e == null) continue;
                Ui.Label(p, x + 55 + k % 2 * 265, y + 66 + k / 2 * 76, 260, 70, "<size=17>" + Ui.Rank(e.star) + "</size>\n" + e.name, 22, null, TextAnchor.MiddleLeft);
            }
            bool first = !Meta.Cleared(stage);
            Glyph(p, x + 75, y + 318, 28, "crystal");
            Ui.Label(p, x + 100, y + 296, 460, 44, first ? "첫 처치 크리스탈 " + Data.tuning.bossFirstCrystals : Ui.Tag(Ui.Dim, "첫 처치 크리스탈 받음"), 23, first ? Crystal : null);
        }

        void SquadPage(Transform p)
        {
            var c = Sel; int gear = c.equipped.Count(e => e != "");
            Figure.Trainer(p, 640, 1060, 960, Look(c), false);
            Ui.Label(p, 1180, 150, 700, 50, StageName(selStage) + "   적정 전투력 " + Data.tuning.stages[selStage].recommendCp, 27, Ui.Dim, TextAnchor.MiddleRight);
            Ui.Label(p, 1180, 200, 700, 100, ShortName(c), 66, null, TextAnchor.MiddleRight, true);
            Ui.Label(p, 1180, 300, 700, 50, "Lv." + c.level + "     " + Ui.Tag(Ui.Gold, "전투력 " + CpOf(c)), 28, null, TextAnchor.MiddleRight);
            bool lockOn = Data.tuning.equipLock && c.lockedSlot > 0 && c.equipped[c.lockedSlot - 1] != "";
            if (gear > 0) Ui.Label(p, 1180, 350, 700, 46, "장비 " + gear + "개. 사망하면 " + (lockOn ? "잠근 1개 말고 " : "") + "모두 잃는다", 22, Ui.Bad, TextAnchor.MiddleRight);
            Meta.RegenEffort(Data); bool can = Meta.CanDeploy(Data, c), cleared = Meta.Cleared(selStage);
            Ui.Label(p, 1180, 398, 700, 46, "노력  " + Ui.Tag(c.effort > 0 ? Ui.Gold : Ui.Bad, c.effort + " / " + G.effortMax) + "     공용  " + Ui.Tag(Meta.effort > 0 ? Ui.Gold : Ui.Bad, Meta.effort + " / " + G.commonEffortMax), 25, null, TextAnchor.MiddleRight);
            Clock(p, 1180, 440, 520, 40, () => { long l = Meta.EffortLeft(Data, Sel); return l > 0 ? ShortName(Sel) + " 노력 +1까지 " + Names.Time(l) : ""; }, 20, Ui.Dim, TextAnchor.MiddleRight);
            if (c.effort < G.effortMax) Ui.Button(p, 1710, 436, 170, 48, "충전 " + Ui.Tag(Crystal, G.effortRefill.ToString()), () => { if (Meta.RefillEffort(Data, Sel)) { Save(); ShowHub("편성", ShortName(Sel) + "의 노력을 채웠다"); } }, Glass, Meta.crystals >= G.effortRefill, 20).name = "Refill effort";
            if (Meta.effort == 0)
            {
                Ui.Label(p, 1180, 488, 500, 40, "공용 노력이 없어 출전할 수 없다", 21, Ui.Bad, TextAnchor.MiddleRight);
                Ui.Button(p, 1690, 484, 190, 44, "공용 충전 " + Ui.Tag(Crystal, G.commonEffortRefill.ToString()), () => { if (Meta.RefillEffort(Data, null)) { Save(); ShowHub("편성", "공용 노력을 채웠다"); } }, Glass, Meta.crystals >= G.commonEffortRefill, 19).name = "Refill common";
            }
            Ui.Button(p, 1430, 605, 450, 155, can ? "출전 개시" : Meta.Exploring(c) ? "탐사 중" : "노력 부족", Deploy, Deployed, can, 46).name = "Deploy";
            int n = Meta.characters.Count; const float w = 210; var row = Scroll(p, "squad", 30, 795, 1860, 250, n * (w + 14) + 20, true);
            for (int i = 0; i < n; i++)
            {
                int k = i; var m = Meta.characters[i];
                Bust(row, 12 + i * (w + 14), 12, w, 226, Look(m), GradeOf(m), ShortName(m), (Meta.Exploring(m) ? Ui.Tag(Ui.Accent, "탐사 중") : Ui.Tag(Ui.Gold, "전투력 " + CpOf(m)) + "  노력 " + m.effort), () => { selChar = k; ShowHub("편성"); }, i == selChar, m.effort > 0 && !Meta.Exploring(m)).name = "Portrait " + i;
            }
        }

        static string ShortName(CharacterState c) { return c.name.Substring(c.name.LastIndexOf(' ') + 1); }
        /// <summary>출전 시점의 본체 체력. 전투와 같은 식을 쓴다.</summary>
        int HpOf(CharacterState c) { return new RunState(Data, c, 0, 1).MaxHp; }
        /// <summary>레벨, 장비, 시작 덱을 합친 전투력</summary>
        int CpOf(CharacterState c) { return new RunState(Data, c, 0, 1).Power; }

        // ---------- 디버그 ----------
        void DebugPage(Transform p)
        {
            Side(p, "debug", "재화", "시간");
            int row = 0;
            void Cheat(string label, Action act, bool enabled = true) { Ui.Button(p, 360 + row % 2 * 770, 140 + row / 2 * 130, 750, 112, label, () => { act(); Save(); ShowHub("디버그", label); }, Glass, enabled, 30); row++; }
            if (View("debug") == 0)
            {
                Cheat("골드 +300", () => Meta.gold += 300);
                Cheat("모듈 종류별 +1", () => { foreach (char k in Gear.Kinds) for (int r = 1; r <= 3; r++) Meta.modules.Add(Gear.ModuleId(k, r)); });
                Cheat("크리스탈 +1,500", () => Meta.crystals += 1500);
                Cheat("모든 재료 +10", () => { for (int m = 0; m < Mats.Count; m++) Meta.mats[m] += 10; });
                Cheat("선물 모두 +2", () => { foreach (var g in Relations.Gifts) Meta.AddGift(g.id, 2); });
                Cheat("연구 자료 +30", () => Meta.notes += 30);
                Cheat("경험치 구슬 +20", () => Meta.orbs += 20);
                Cheat("승급 코인 +5 (모두)", () => Meta.characters.ForEach(c => c.coins += 5));
                Cheat("지금 랭크 장비 한 벌 (" + ShortName(Sel) + ")", () => { for (int s = 0; s < 6; s++) { var e = Data.equips.FirstOrDefault(q => (int)q.slot == s && q.star == Sel.gearRank && !q.unique); if (e != null) Meta.stash.Add(e.id); } });
                Cheat("노력 가득", () => { Meta.effort = G.commonEffortMax; Meta.characters.ForEach(c => c.effort = G.effortMax); });
                var none = Data.equips.Where(e => !Meta.OwnedBlueprints.Contains(e.id)).OrderBy(e => e.star).ToList();
                Cheat("낮은 랭크 설계도 +3", () => Meta.blueprints.AddRange(none.Take(3).Select(e => e.id)), none.Count > 0);
                Cheat("모든 카드 수집", () => Meta.collected = Data.cards.Where(x => !x.starter).Select(x => x.id).ToList());
                Cheat("계정 레벨 +1", () => Meta.AddAccountExp(Data, Meta.AccountNeed(Data) - Meta.accountExp), Meta.accountLevel < G.accountMaxLevel);
            }
            else if (View("debug") == 1)
            {
                Cheat("30분 보내기", () => Meta.Hurry(1800));
                Cheat("3시간 보내기", () => Meta.Hurry(3 * 3600));
                Cheat("연구 바로 끝내기 (제작, 탐사 포함)", () => Meta.FinishAll(Data), Meta.Researching || Meta.craftJobs.Count > 0 || Meta.expeditions.Count > 0);
                Cheat("상점 물건 바꾸기", () => Meta.shopKey = "");
                Cheat("일간 퀘스트 초기화", () => Meta.dailyKey = "", Meta.accountLevel >= G.unlockDaily);
                Cheat("주간 퀘스트 초기화", () => Meta.weeklyKey = "", Meta.accountLevel >= G.unlockWeekly);
            }
        }

        // ---------- 판의 시작과 끝 ----------
        public void Deploy()
        {
            if (!Meta.SpendEffort(Data, Sel)) { ShowHub("편성", "노력이 부족하다"); return; }
            Save();
            runStart = Time.realtimeSinceStartup;
            Run = new RunState(Data, Sel, selStage, ForcedSeed ?? Environment.TickCount, Meta);
            ShowMap("스테이지에 진입했다. 개구멍을 찾거나 보스를 쓰러뜨려야 나갈 수 있다.");
        }

        /// <summary>면제: 보스까지 클리어한 스테이지를 들어가지 않고 끝낸다. 노력은 출전과 같이 쓴다.</summary>
        /// <summary>면제: 그 스테이지 세이브 데이터가 있는 캐릭터를 골라 실패 없이 보상만 받는다. 노력은 출전과 같이 쓴다.</summary>
        void ShowSweepPick(int stage)
        {
            var who = Meta.characters.Where(x => Meta.SaveOf(x, stage) != null).ToList(); Meta.RegenEffort(Data);
            var r = Popup("면제  " + StageName(stage), 1100, 300 + Mathf.Max(1, who.Count) * 150);
            Ui.Label(r, 40, 90, 1020, 60, "들어가지 않고 일반 전투 3번, 위험 전투 2번, 보스 장비를 받는다. 노력은 출전과 같이 쓴다.", 21, Ui.Dim, TextAnchor.UpperLeft);
            for (int i = 0; i < who.Count; i++)
            {
                var c = who[i]; var s = Meta.SaveOf(c, stage); float y = 160 + i * 150; bool can = Meta.CanDeploy(Data, c);
                Ui.Round(r, 35, y, 1030, 135, Ui.Panel);
                Ui.Label(r, 60, y + 12, 700, 44, "<b>" + ShortName(c) + "</b>   세이브 가치 " + Ui.Tag(Ui.Gold, s.value.ToString()) + "   카드 " + s.cards.Count + "장", 25, null);
                Ui.Label(r, 60, y + 62, 700, 44, "노력 " + Ui.Tag(c.effort > 0 ? Ui.Gold : Ui.Bad, c.effort + " / " + G.effortMax) + "   공용 " + Ui.Tag(Meta.effort > 0 ? Ui.Gold : Ui.Bad, Meta.effort + " / " + G.commonEffortMax), 22, null);
                int k = Meta.characters.IndexOf(c);
                Ui.Button(r, 800, y + 25, 240, 85, can ? "면제한다" : Meta.Exploring(c) ? "탐사 중" : "노력 부족", () => { CloseOverlay(); Sweep(k, stage); }, Ui.Hex(0x4a6a9a), can, 26).name = "Sweep " + i;
            }
        }

        void Sweep(int who, int stage)
        {
            var c = Meta.characters[who];
            if (!Meta.Cleared(stage) || Meta.SaveOf(c, stage) == null) return;
            if (!Meta.SpendEffort(Data, c)) { ShowHub("출전", "노력이 부족하다"); return; }
            selChar = who; selStage = stage;
            Run = new RunState(Data, c, stage, ForcedSeed ?? Environment.TickCount, Meta);
            Run.Sweep();
            FinishRun(true, true, "면제 완료", sweep: true);
        }

        Text savedNote;

        /// <summary>스테이지 어디서나 쓸 수 있다. 확인을 받은 뒤 가진 것의 일부만 챙겨 나간다.</summary>
        void ShowEmergency()
        {
            if (Fight != null) return; // 적과 마주친 동안에는 못 한다
            var t = Run.T; var r = Popup("긴급 탈출", 900, 620);
            Ui.Label(r, 60, 110, 780, 330, "지금 바로 스테이지를 빠져나간다.\n\n" +
                "골드, 재료, 경험치 구슬, 연구 자료, 경험치는 " + Ui.Tag(Ui.Bad, t.emergencyLootPct + "%") + "만 챙긴다(내림).\n" +
                "장비와 설계도는 하나씩 " + Ui.Tag(Ui.Bad, t.emergencyKeepPct + "%") + " 확률로 챙긴다. 잠근 장비는 남는다.\n" +
                "다음 스테이지는 열리지 않고, 카드도 수집되지 않는다.", 26, null, TextAnchor.UpperLeft);
            Ui.Button(r, 120, 470, 300, 100, "취소", CloseOverlay, null, true, 30).name = "Emergency cancel";
            Ui.Button(r, 480, 470, 300, 100, "탈출한다", () => FinishRun(true, false, "긴급 탈출했다", true), Ui.Enemy, true, 30).name = "Emergency go";
        }

        void FinishRun(bool escaped, bool boss, string headline, bool emergency = false, bool sweep = false)
        {
            var snapshot = sweep || !boss ? null : Run.Snapshot(); var runner = Run.character; int stageNo = Run.stage; // 세이브 데이터는 보스를 잡았을 때만
            var dropped = emergency ? Run.Abandon() : new List<string>();
            PlayLog("run", boss ? "boss" : emergency ? "emergency" : escaped ? "burrow" : "death", escaped ? "escape" : "death");
            int coinsBefore = Run.character.coins; auto = false;
            var loot = new List<(string kind, int count)>(); string kept = escaped ? "" : Run.Kept; bool saved = false;
            foreach (var e in escaped ? Run.loot : Run.equipped.Where(e => e != null).Concat(Run.loot)) { if (!saved && kept != "" && e.id == kept) { saved = true; continue; } loot.Add(("e" + e.id, 0)); }
            if (Run.blueprints.Count > 0) loot.Add(("bp", Run.blueprints.Count));
            if (escaped) foreach (var gid in Run.gifts) loot.Add(("g" + gid, 0));
            if (escaped) foreach (var mid in Run.modules) loot.Add(("x" + mid, 0));
            if (Run.gold > 0) loot.Add(("gold", Run.gold));
            if (Run.orbs > 0) loot.Add(("orb", Run.orbs));
            if (Run.notes > 0) loot.Add(("notes", Run.notes));
            for (int m = Mats.Count - 1; m >= 0; m--) if (Run.mats[m] > 0) loot.Add(("m" + m, Run.mats[m]));
            var news = new List<string>();
            if (escaped)
            {
                int up = Run.Escape(Meta, boss, emergency);
                if (Run.character.coins > coinsBefore) loot.Insert(0, ("seal", Run.character.coins - coinsBefore));
                if (up > 0) news.Add(Ui.Tag(Ui.Good, ShortName(Run.character) + " 레벨 업! Lv." + Run.character.level));
                if (Run.newCards.Count > 0) news.Add("시작 덱에 쓸 수 있는 카드 +" + Run.newCards.Count);
                if (emergency) news.Add(dropped.Count > 0 ? Ui.Tag(Ui.Bad, "두고 온 것: " + string.Join(", ", dropped.Take(4)) + (dropped.Count > 4 ? " 외 " + (dropped.Count - 4) : "")) : Ui.Tag(Ui.Good, "장비와 설계도는 모두 챙겼다"));
            }
            else { Run.Die(Meta); if (kept != "") news.Add(Ui.Tag(Ui.Gold, "잠근 장비는 지켰다: " + Data.Equip(kept).name)); }
            if (Run.accountUp > 0) news.Add(Ui.Tag(Crystal, "계정 레벨 " + Meta.accountLevel + " 달성   크리스탈 +" + Run.accountUp * G.accountLevelCrystals));
            if (sweep) news.Insert(0, Ui.Tag(Ui.Good, ShortName(Run.character) + "의 세이브 데이터로 면제했다"));
            Save();

            var p = NewScreen("Result");
            Backdrop(p, emergency ? Ui.Hex(0xb08a3a) : escaped ? Ui.Hex(0x4fa06a) : Ui.Hex(0xa04040));
            Figure.Trainer(p, 420, 1150, 980, Look(Run.character));
            Ui.Label(p, 800, 90, 1060, 120, headline, 70, emergency ? Ui.Gold : escaped ? Ui.Good : Ui.Bad, TextAnchor.MiddleLeft, true);
            Ui.Label(p, 805, 235, 1000, 50, escaped ? "얻은 것" : "잃은 것", 28, Ui.Dim, TextAnchor.MiddleLeft, true);
            const int cols = 8; const float s = 120; scrolls.Remove("result");
            var grid = Scroll(p, "result", 800, 295, 1060, 280, (loot.Count + cols - 1) / cols * (s + 11) + 5, false);
            for (int i = 0; i < loot.Count; i++) Item(grid, 5 + i % cols * (s + 11), 5 + i / cols * (s + 11), s, loot[i].kind, loot[i].count);
            if (loot.Count == 0) Ui.Label(p, 805, 300, 1000, 80, "없음", 28, Ui.Dim);
            for (int i = 0; i < news.Count; i++) Ui.Label(p, 805, 600 + i * 58, 1050, 54, news[i], 29);
            savedNote = Ui.Label(p, 805, 860, 600, 44, "", 22, null);
            if (snapshot != null && snapshot.cards.Count > 0)
            {
                bool had = Meta.SaveOf(runner, stageNo) != null;
                Button sb = null;
                sb = Ui.Button(p, 805, 910, 560, 110, had ? "세이브 데이터 덮어쓰기" : "세이브 데이터 저장", () => { Meta.StoreSave(runner, snapshot); Save(); savedNote.text = Ui.Tag(Ui.Good, StageName(stageNo) + " 세이브 데이터를 저장했다"); sb.interactable = false; }, Ui.Hex(0x4a6a9a), true, 30);
                sb.name = "Store save";
            }
            Ui.Button(p, 1430, 910, 430, 110, "거점으로", ShowHub, Ui.Primary, true, 36);
        }
    }
}
