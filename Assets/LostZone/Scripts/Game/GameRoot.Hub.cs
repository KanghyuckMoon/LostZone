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
        static readonly string[] Dock = { "캐릭터", "거점", "상점", "모집", "퀘스트" };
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
                case "제작": case "개조": case "연구소": case "창고": return "거점";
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
                case "연구소": return new[] { "notes", "crystal" };
                case "상세": return View("char") == 1 ? new[] { "orb" } : View("char") == 3 ? new[] { "seal" } : new string[0];
                default: return new string[0];
            }
        }
        int Have(string kind) { return kind == "gold" ? Meta.gold : kind == "crystal" ? Meta.crystals : kind == "notes" ? Meta.notes : kind == "orb" ? Meta.orbs : Meta.seals; }

        public void ShowHub() { ShowHub("로비"); }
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
            var p = NewScreen("Hub"); clocks.Clear();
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
                case "상점": ShopPage(p); break;
                case "모집": GachaPage(p); break;
                case "퀘스트": QuestPage(p); break;
                case "출전": StagePage(p); break;
                case "편성": SquadPage(p); break;
                case "디버그": DebugPage(p); break;
                default: LobbyPage(p); break;
            }
            // 위쪽: 뒤로, 제목, 재화, 홈
            if (tab != "로비")
            {
                Ui.Button(p, 30, 22, 100, 66, "<", () => ShowHub(Parent(tab)), Glass, true, 34).name = "Back";
                Ui.Label(p, 155, 22, 500, 66, tab == "상세" ? "캐릭터" : tab, 34, null, TextAnchor.MiddleLeft, true);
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
                var toast = Ui.Rect(p, "Toast", 620, 24, 620, 62); toast.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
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
            while (true)
            {
                yield return new WaitForSecondsRealtime(1);
                long now = MetaState.Clock();
                if (Meta.Researching && Meta.researchEnd <= now) { ShowHub(Tab); yield break; }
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
                case "연구소": return TabOpen(tab) && !Meta.Researching && (Meta.blueprints.Any(id => Meta.CanResearch(Data, id)) || Meta.CanUpgrade(Data, Facility.Lab));
                case "거점": return Alert("제작") || Alert("연구소");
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
            Ui.Label(p, 1430, 780, 410, 50, Data.tuning.stages[selStage].name, 24, new Color(1, 0.9f, 0.82f));

            for (int i = 0; i < Dock.Length; i++)
            {
                var t = Dock[i]; float x = 40 + i * 371;
                Ui.Button(p, x, 925, 356, 125, "", () => ShowHub(t), Glass).name = "Dock " + t;
                DockIcon(p, x + 92, 987, 64, t);
                Ui.Label(p, x + 150, 925, 190, 125, t, 33, null, TextAnchor.MiddleLeft, true);
                if (Alert(t)) Red(p, x + 338, 940);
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
                case "제작": Ui.Round(p, cx - s * 0.44f, cy - s * 0.44f, s * 0.88f, s * 0.36f, Ui.Hex(0xa9afbb)); Ui.Round(p, cx - s * 0.1f, cy - s * 0.2f, s * 0.2f, s * 0.72f, Ui.Hex(0x9a6a40)); break;
                case "개조": Ui.Disc(p, cx, cy, s * 0.9f, Ui.Hex(0xb07ae0)); for (int i = 0; i < 4; i++) Gem(p, cx, cy, s * 0.72f, Ui.Hex(0xb07ae0), i * 22.5f); Ui.Disc(p, cx, cy, s * 0.4f, Ui.Hex(0x1a1f2b)); break;
                case "연구소": Ui.Box(p, cx - s * 0.12f, cy - s * 0.48f, s * 0.24f, s * 0.4f, Ui.Hex(0xbfe6ee)); Ui.Disc(p, cx, cy + s * 0.14f, s * 0.74f, Ui.Hex(0xbfe6ee)); Ui.Disc(p, cx, cy + s * 0.2f, s * 0.56f, Ui.Hex(0x3fa8b8)); break;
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
            string[] names = { "제작", "개조", "연구소", "창고" };
            string[] state = { "장비를 만든다", "장비를 강하게", "", "모은 재료" };
            for (int i = 0; i < names.Length; i++)
            {
                var t = names[i]; float x = 150 + i * 410; bool open = TabOpen(t);
                Ui.Button(p, x, 190, 344, 700, "", () => ShowHub(t), Glass, open).name = "Base " + t;
                Ui.Disc(p, x + 172, 430, 250, new Color(1, 1, 1, 0.02f));
                DockIcon(p, x + 172, 430, 150, t);
                if (!open) Ui.Round(p, x, 190, 344, 700, new Color(0, 0, 0, 0.55f));
                Ui.Label(p, x, 640, 344, 80, t, 40, open ? Ui.Text : Ui.Dim, TextAnchor.MiddleCenter, true);
                if (open && i == 2) Clock(p, x, 720, 344, 60, () => Meta.Researching ? "연구 중, " + Names.Time(MetaState.Left(Meta.researchEnd)) + " 남음" : "비어 있음", 23, Ui.Dim);
                else Ui.Label(p, x, 720, 344, 60, open ? state[i] : "계정 레벨 " + UnlockLevel(t), 23, Ui.Dim, TextAnchor.MiddleCenter);
                if (open && Alert(t)) Red(p, x + 322, 210);
            }
        }

        // ---------- 출전: 스테이지를 고르고, 캐릭터를 고른다 ----------
        void StagePage(Transform p)
        {
            for (int i = 0; i < Data.tuning.stages.Count; i++)
            {
                int k = i; bool open = i <= Meta.unlockedStage; float x = 110 + i * 580;
                var tint = new[] { Ui.Hex(0x4f6a5a), Ui.Hex(0x7a5a3a), Ui.Hex(0x6a3048) }[i % 3];
                Ui.Button(p, x, 170, 540, 780, "", () => { selStage = k; ShowHub("편성"); }, open ? tint : Ui.Panel, open).name = "Stage " + i;
                // 폐허 실루엣
                for (int b = 0; b < 6; b++) { float h = 130 + (b * 73 + i * 51) % 190; Ui.Box(p, x + 24 + b * 83, 640 - h, 74, h, new Color(0, 0, 0, 0.25f + 0.05f * (b % 3))); }
                Ui.Box(p, x + 14, 640, 512, 8, new Color(0, 0, 0, 0.4f));
                string full = Data.tuning.stages[i].name; int dot = full.IndexOf(". ");
                Ui.Label(p, x + 40, 190, 200, 130, (i + 1).ToString(), 100, new Color(1, 1, 1, 0.35f), TextAnchor.UpperLeft, true);
                Ui.Label(p, x + 40, 690, 460, 70, open ? dot >= 0 ? full.Substring(dot + 2) : full : "잠김", 40, open ? Color.white : Ui.Dim, TextAnchor.MiddleLeft, true);
                if (open) Ui.Label(p, x + 40, 770, 460, 50, "위험도  " + Ui.Tag(Ui.Bad, new string('◆', i + 1)), 26);
                if (open) BossPrize(p, x, i);
                else Ui.Label(p, x + 40, 770, 460, 50, "이전 스테이지를 탈출하면 열린다", 23, Ui.Dim);
            }
        }

        /// <summary>스테이지 카드 안의 보스 보상: 드롭 테이블의 장비와 첫 처치 크리스탈</summary>
        void BossPrize(Transform p, float x, int stage)
        {
            var boss = RunState.BossOf(Data, stage); var G = Data.tuning;
            Ui.Round(p, x + 30, 330, 480, 300, new Color(0, 0, 0, 0.55f));
            Ui.Label(p, x + 50, 340, 440, 44, "보스 보상  " + Ui.Tag(Ui.Dim, "<size=19>" + boss.name + ", 장비 " + G.bossDrops + "개</size>"), 24, Ui.Gold, TextAnchor.MiddleLeft, true);
            var ids = boss.drops ?? new string[0];
            for (int k = 0; k < ids.Length && k < 6; k++)
            {
                var e = Data.Equip(ids[k]); if (e == null) continue;
                Ui.Label(p, x + 50 + k % 2 * 225, 390 + k / 2 * 56, 225, 54, "<size=15>" + Ui.Stars(e.star) + "</size>\n" + e.name, 19, null, TextAnchor.MiddleLeft);
            }
            bool first = Meta.stageBoss[Math.Min(stage, Meta.stageBoss.Length - 1)] == 0;
            Glyph(p, x + 70, 598, 26, "crystal");
            Ui.Label(p, x + 95, 578, 400, 40, first ? "첫 처치 크리스탈 " + G.bossFirstCrystals : Ui.Tag(Ui.Dim, "첫 처치 크리스탈 받음"), 21, first ? Crystal : null);
        }

        void SquadPage(Transform p)
        {
            var c = Sel; int gear = c.equipped.Count(e => e != "");
            Figure.Trainer(p, 640, 1060, 960, Look(c), false);
            Ui.Label(p, 1180, 150, 700, 50, Data.tuning.stages[selStage].name, 27, Ui.Dim, TextAnchor.MiddleRight);
            Ui.Label(p, 1180, 200, 700, 100, ShortName(c), 66, null, TextAnchor.MiddleRight, true);
            Ui.Label(p, 1180, 300, 700, 50, "Lv." + c.level + "     " + Ui.Tag(Ui.Gold, "전투력 " + CpOf(c)), 28, null, TextAnchor.MiddleRight);
            bool lockOn = Data.tuning.equipLock && c.lockedSlot > 0 && c.equipped[c.lockedSlot - 1] != "";
            if (gear > 0) Ui.Label(p, 1180, 360, 700, 50, "장비 " + gear + "개. 사망하면 " + (lockOn ? "잠근 1개 말고 " : "") + "모두 잃는다", 23, Ui.Bad, TextAnchor.MiddleRight);
            Ui.Button(p, 1430, 600, 450, 160, "출전 개시", Deploy, Deployed, true, 46).name = "Deploy";
            int n = Meta.characters.Count; const float w = 210; var row = Scroll(p, "squad", 30, 795, 1860, 250, n * (w + 14) + 20, true);
            for (int i = 0; i < n; i++)
            {
                int k = i; var m = Meta.characters[i];
                Bust(row, 12 + i * (w + 14), 12, w, 226, Look(m), GradeOf(m), ShortName(m), Ui.Tag(Ui.Gold, "전투력 " + CpOf(m)), () => { selChar = k; ShowHub("편성"); }, i == selChar, true).name = "Portrait " + i;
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
                Cheat("크리스탈 +1,500", () => Meta.crystals += 1500);
                Cheat("모든 재료 +10", () => { for (int m = 0; m < Mats.Count; m++) Meta.mats[m] += 10; });
                Cheat("연구 자료 +30", () => Meta.notes += 30);
                Cheat("경험치 구슬 +20", () => Meta.orbs += 20);
                Cheat("승급 인장 +5", () => Meta.seals += 5);
                var none = Data.equips.Where(e => !Meta.OwnedBlueprints.Contains(e.id)).OrderBy(e => e.star).ToList();
                Cheat("낮은 성급 설계도 +3", () => Meta.blueprints.AddRange(none.Take(3).Select(e => e.id)), none.Count > 0);
                Cheat("모든 카드 수집", () => Meta.collected = Data.cards.Where(x => !x.starter).Select(x => x.id).ToList());
                Cheat("계정 레벨 +1", () => Meta.AddAccountExp(Data, Meta.AccountNeed(Data) - Meta.accountExp), Meta.accountLevel < G.accountMaxLevel);
            }
            else if (View("debug") == 1)
            {
                Cheat("30분 보내기", () => Meta.Hurry(1800));
                Cheat("3시간 보내기", () => Meta.Hurry(3 * 3600));
                Cheat("연구 바로 끝내기", Meta.FinishResearch, Meta.Researching);
                Cheat("상점 물건 바꾸기", () => Meta.shopKey = "");
                Cheat("일간 퀘스트 초기화", () => Meta.dailyKey = "", Meta.accountLevel >= G.unlockDaily);
                Cheat("주간 퀘스트 초기화", () => Meta.weeklyKey = "", Meta.accountLevel >= G.unlockWeekly);
            }
        }

        // ---------- 판의 시작과 끝 ----------
        public void Deploy()
        {
            runStart = Time.realtimeSinceStartup;
            Run = new RunState(Data, Sel, selStage, ForcedSeed ?? Environment.TickCount, Meta);
            ShowMap("스테이지에 진입했다. 개구멍을 찾거나 보스를 쓰러뜨려야 나갈 수 있다.");
        }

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

        void FinishRun(bool escaped, bool boss, string headline, bool emergency = false)
        {
            var dropped = emergency ? Run.Abandon() : new List<string>();
            PlayLog("run", boss ? "boss" : emergency ? "emergency" : escaped ? "burrow" : "death", escaped ? "escape" : "death");
            string studying = Meta.ResearchName(Data); int sealsBefore = Meta.seals;
            var loot = new List<(string kind, int count)>(); string kept = escaped ? "" : Run.Kept; bool saved = false;
            foreach (var e in escaped ? Run.loot : Run.equipped.Where(e => e != null).Concat(Run.loot)) { if (!saved && kept != "" && e.id == kept) { saved = true; continue; } loot.Add(("e" + e.id, 0)); }
            if (Run.blueprints.Count > 0) loot.Add(("bp", Run.blueprints.Count));
            if (Run.gold > 0) loot.Add(("gold", Run.gold));
            if (Run.orbs > 0) loot.Add(("orb", Run.orbs));
            if (Run.notes > 0) loot.Add(("notes", Run.notes));
            for (int m = Mats.Count - 1; m >= 0; m--) if (Run.mats[m] > 0) loot.Add(("m" + m, Run.mats[m]));
            var news = new List<string>();
            if (escaped)
            {
                int up = Run.Escape(Meta, boss, emergency);
                if (Meta.seals > sealsBefore) loot.Insert(0, ("seal", Meta.seals - sealsBefore));
                if (up > 0) news.Add(Ui.Tag(Ui.Good, ShortName(Run.character) + " 레벨 업! Lv." + Run.character.level));
                if (Run.newCards.Count > 0) news.Add("시작 덱에 쓸 수 있는 카드 +" + Run.newCards.Count);
                if (emergency) news.Add(dropped.Count > 0 ? Ui.Tag(Ui.Bad, "두고 온 것: " + string.Join(", ", dropped.Take(4)) + (dropped.Count > 4 ? " 외 " + (dropped.Count - 4) : "")) : Ui.Tag(Ui.Good, "장비와 설계도는 모두 챙겼다"));
            }
            else { Run.Die(Meta); if (kept != "") news.Add(Ui.Tag(Ui.Gold, "잠근 장비는 지켰다: " + Data.Equip(kept).name)); }
            if (Run.accountUp > 0) news.Add(Ui.Tag(Crystal, "계정 레벨 " + Meta.accountLevel + " 달성   크리스탈 +" + Run.accountUp * G.accountLevelCrystals));
            if (studying != "" && !Meta.Researching) news.Add(Ui.Tag(Ui.Accent, "연구 완료: " + studying));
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
            Ui.Button(p, 1430, 910, 430, 110, "거점으로", ShowHub, Ui.Primary, true, 36);
        }
    }
}
