using System;
using System.Collections.Generic;
using System.Linq;
using LostZone.Core;
using UnityEngine;

namespace LostZone.Game
{
    /// <summary>캐릭터 목록과 상세. 상세는 왼쪽에 캐릭터, 오른쪽에 고른 항목 하나만 보인다.</summary>
    public partial class GameRoot
    {
        static readonly string[] CharViews = { "정보", "레벨", "장비", "시작 덱", "카드" };

        /// <summary>플레이스홀더 그림의 번호. 캐릭터 목록에서의 순서다.</summary>
        int Look(CharacterState c) { return Mathf.Max(0, Data.characters.FindIndex(x => x.id == c.id)); }
        Grade GradeOf(CharacterState c) { var w = Data.Character(c.id); return w == null ? Grade.Base : w.grade; }

        // ---------- 목록 ----------
        void RosterPage(Transform p)
        {
            var t = Scroll(p, "roster", 40, 115, 1850, 945, (Meta.characters.Count + 5) / 6 * 460 + 10);
            for (int i = 0; i < Meta.characters.Count; i++)
            {
                int k = i; var c = Meta.characters[i]; float x = 20 + i % 6 * 304, y = 12 + i / 6 * 460;
                string state = c.InTreatment ? Ui.Tag(Ui.Accent, "치료 중") : c.injuries.Count > 0 ? Ui.Tag(Ui.Bad, "결손") : "Lv." + c.level;
                Bust(t, x, y, 284, 430, Look(c), GradeOf(c), ShortName(c), state, () => { selChar = k; views["char"] = 0; ShowHub("상세"); }).name = "Portrait " + i;
            }
        }

        // ---------- 상세 ----------
        void CharacterPage(Transform p)
        {
            var c = Sel; var who = Data.Character(c.id); int n = Meta.characters.Count;
            Figure.Trainer(p, 590, 1240, 1120, Look(c), false);
            Ui.Button(p, 40, 470, 80, 120, "<", () => { selChar = (selChar + n - 1) % n; ShowHub("상세"); }, Glass, true, 40).name = "Char prev";
            Ui.Button(p, 1000, 470, 80, 120, ">", () => { selChar = (selChar + 1) % n; ShowHub("상세"); }, Glass, true, 40).name = "Char next";
            Ui.Round(p, 60, 860, 560, 160, Glass);
            Ui.Label(p, 95, 868, 500, 90, GradeText(GradeOf(c)) + "  <b>" + ShortName(c) + "</b>", 50);
            Ui.Label(p, 95, 955, 500, 50, "Lv." + c.level + "     " + (who == null ? "" : who.style), 26, Ui.Dim);

            for (int i = 0; i < CharViews.Length; i++)
            {
                int k = i; bool on = View("char") == i;
                Ui.Button(p, 1120 + i * 154, 125, 144, 68, CharViews[i], () => { views["char"] = k; ShowHub("상세"); }, on ? Ui.Primary : Glass, true, 25).name = "View " + i;
            }
            Ui.Round(p, 1120, 210, 760, 830, Glass);
            switch (View("char"))
            {
                case 1: LevelView(p, c); break;
                case 2: GearView(p, c); break;
                case 3: DeckView(p, c); break;
                case 4: CardView(p, c); break;
                default: InfoView(p, c, who); break;
            }
        }

        void InfoView(Transform p, CharacterState c, CharacterDef who)
        {
            void Stat(float y, string name, string value) { Ui.Label(p, 1170, y, 300, 64, name, 27, Ui.Dim); Ui.Label(p, 1430, y, 400, 64, value, 34, null, TextAnchor.MiddleRight, true); Ui.Box(p, 1170, y + 68, 660, 2, new Color(1, 1, 1, 0.1f)); }
            Stat(240, "본체 체력", HpOf(c).ToString());
            Stat(325, "카드 내구도", "+" + c.level / G.levelsPerDurability);
            Stat(410, "카드 위력", "+" + c.level / G.levelsPerPower);
            Stat(495, "승급", c.rank + "단계");
            Ui.Label(p, 1170, 590, 660, 90, who == null ? "" : who.text, 26, null, TextAnchor.MiddleLeft);
            if (c.injuries.Count == 0) { Ui.Label(p, 1170, 720, 660, 60, "결손 없음", 27, Ui.Good); return; }
            Ui.Label(p, 1170, 700, 660, 180, string.Join("\n", c.injuries.Take(3).Select(j => Ui.Tag(Ui.Bad, j.Name) + (c.injuries.Count > 3 && j == c.injuries[2] ? "  외 " + (c.injuries.Count - 3) + "개" : ""))), 26, null, TextAnchor.UpperLeft);
            Ui.Button(p, 1170, 910, 660, 100, c.InTreatment ? "치료 중, " + Names.Time(MetaState.Left(c.treatEnd)) + " 남음" : "치료시설로", () => ShowHub("치료시설"), Ui.Primary, true, 29).name = "To clinic";
        }

        void LevelView(Transform p, CharacterState c)
        {
            var t = Data.tuning; bool max = c.level >= t.maxLevel; int need = Meta.OrbsToNext(Data, c);
            Ui.Label(p, 1120, 260, 760, 60, "레벨", 28, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Label(p, 1120, 310, 760, 170, c.level.ToString(), 130, null, TextAnchor.MiddleCenter, true);
            float f = max ? 1 : Mathf.Clamp01(c.exp / (float)c.ExpToNext(t));
            Ui.Round(p, 1200, 510, 600, 26, Ui.Hex(0x0c0e14)); if (f > 0.04f) Ui.Round(p, 1200, 510, 600 * f, 26, Ui.Accent);
            Ui.Label(p, 1200, 545, 600, 50, max ? "최대 레벨" : "다음 레벨까지 구슬 " + need + "개", 25, Ui.Dim, TextAnchor.MiddleCenter);
            Action<int> use = n => { int up = Meta.UseOrbs(Data, c, n); Save(); ShowHub("상세", up > 0 ? "레벨 업! Lv." + c.level : "경험치가 올랐다"); };
            bool can = !max && Meta.orbs > 0;
            Ui.Button(p, 1200, 690, 600, 130, "레벨 업", () => use(need), Ui.Primary, can && Meta.orbs >= need, 42).name = "Level up";
            Ui.Button(p, 1200, 840, 290, 90, "1개 쓰기", () => use(1), null, can, 27).name = "Orb one";
            Ui.Button(p, 1510, 840, 290, 90, "모두 쓰기", () => use(Meta.orbs), null, can, 27).name = "Orb all";
        }

        void GearView(Transform p, CharacterState c)
        {
            for (int i = 0; i < 6; i++)
            {
                int k = i; float x = 1165 + i % 2 * 345, y = 250 + i / 2 * 235; bool blocked = c.SlotBlocked(i); string id = c.equipped[i];
                Ui.Button(p, x, y, 325, 215, "", () => ShowGearPick(c, k), blocked ? Ui.Enemy : Ui.Panel, !blocked && !c.InTreatment).name = "Slot " + i;
                if (id != "") Item(p, x + 18, y + 22, 100, "e" + id); else Ui.Label(p, x + 18, y + 22, 100, 100, "+", 60, Ui.Dim, TextAnchor.MiddleCenter);
                Ui.Label(p, x + 135, y + 22, 180, 100, Ui.Tag(Ui.Dim, Names.Slots[i]), 25);
                Ui.Label(p, x + 18, y + 135, 290, 60, blocked ? Ui.Tag(Ui.Bad, "결손, 쓸 수 없음") : id == "" ? Ui.Tag(Ui.Dim, "비어 있음") : "<b>" + Data.Equip(id).name + "</b>", 24);
                if (Data.tuning.equipLock && !blocked && id != "")
                {
                    bool on = c.Locked(i);
                    Ui.Button(p, x + 215, y + 14, 96, 56, on ? "잠김" : "잠금", () => { Meta.ToggleLock(c, k); Save(); ShowHub("상세", c.Locked(k) ? "사망해도 이 장비는 남는다" : "잠금을 풀었다"); }, on ? Ui.Hex(0x9a7a2a) : Glass, !c.InTreatment, 22).name = "Lock " + i;
                }
            }
            Ui.Label(p, 1165, 965, 670, 50, c.InTreatment ? "치료 중에는 바꿀 수 없다" : Data.tuning.equipLock ? "사망하면 잠근 장비 1개 말고 모두 잃는다" : "사망하면 장착한 장비를 모두 잃는다", 22, Ui.Dim, TextAnchor.MiddleCenter);
        }

        void ShowGearPick(CharacterState c, int slot)
        {
            var r = Popup(Names.Slots[slot] + " 장비", 1100, 800);
            var list = Meta.stash.Where(k => (int)Data.Equip(k).slot == slot).GroupBy(k => k).OrderByDescending(g => Data.Equip(g.Key).star).ToList(); int n = 0; var t = Scroll(r, "gear" + slot, 35, 95, 1030, 560, list.Count * 136);
            foreach (var g in list)
            {
                string key = g.Key; var e = Data.Equip(key); float y = 4 + n * 136;
                Ui.Round(t, 5, y, 1015, 124, Ui.Panel); Item(t, 19, y + 12, 100, "e" + key);
                Ui.Label(t, 140, y + 6, 650, 112, "<b>" + e.name + "</b>" + (g.Count() > 1 ? Ui.Tag(Ui.Dim, "  x" + g.Count()) : "") + "\n<size=20>" + e.Describe() + "</size>", 27);
                Ui.Button(t, 810, y + 24, 190, 76, "장착", () => { if (Meta.Equip(Data, c, key)) { Save(); ShowHub("상세", e.name + " 장착"); } }, Ui.Primary, true, 27).name = "Wear " + n;
                n++;
            }
            if (n == 0) Ui.Label(r, 40, 200, 1020, 200, "가진 장비가 없다", 28, Ui.Dim, TextAnchor.MiddleCenter);
            if (c.equipped[slot] != "") Ui.Button(r, 40, 670, 300, 80, "해제", () => { Meta.Unequip(c, slot); Save(); ShowHub("상세", "장비를 해제했다"); }, null, true, 27).name = "Take off";
        }

        // ---------- 시작 덱 ----------
        /// <summary>실제 수치가 적힌 카드. 전체가 버튼이다.</summary>
        void CardButton(Transform p, float x, float y, CardDef d, RunState stats, string name, Action onClick, string blocked = null)
        {
            Ui.Card(p, x, y, Ui.Preview(d, stats));
            if (blocked != null) { Ui.Box(p, x, y, Ui.CardW, Ui.CardH, new Color(0, 0, 0, 0.62f)); Ui.Label(p, x, y, Ui.CardW, Ui.CardH, blocked, 25, null, TextAnchor.MiddleCenter, true); }
            if (onClick != null) Ui.Button(p, x, y, Ui.CardW, Ui.CardH, "", onClick, Clear, blocked == null).name = name;
        }

        void DeckView(Transform p, CharacterState c)
        {
            bool open = Meta.accountLevel >= G.unlockRank;
            if (!open) { Ui.Label(p, 1120, 210, 760, 830, "계정 레벨 " + G.unlockRank + "에 열린다", 32, Ui.Dim, TextAnchor.MiddleCenter); return; }
            var cards = Data.CardsFor(c.id); var deck = MetaState.DeckOf(Data, c); var stats = new RunState(Data, c, 0, 1); int cost = Meta.RankCost(Data, c);
            Ui.Label(p, 1160, 225, 380, 80, "별  " + Ui.Tag(Ui.Gold, "<b>" + MetaState.Stars(Data, deck) + "</b>") + " / " + MetaState.Budget(Data, c), 34);
            Ui.Button(p, 1540, 228, 300, 76, "승급", () => ShowRank(c), Ui.Hex(0x9a4a72), true, 28).name = "Rank";
            if (cost > 0 && Meta.seals >= cost) Red(p, 1832, 236);
            for (int i = 0; i < deck.Count; i++)
            {
                int k = i; CardButton(p, 1155 + i % 3 * 235, 325 + i / 3 * 295, cards.Find(d => d.id == deck[k]), stats, "Deck " + i, () => { scrolls.Remove("pool"); ShowDeckPick(c, k); });
            }
            Ui.Label(p, 1120, 925, 760, 80, "카드를 눌러 바꾼다", 23, Ui.Dim, TextAnchor.MiddleCenter);
        }

        void ShowRank(CharacterState c)
        {
            int cost = Meta.RankCost(Data, c); var b = G.rankBudget;
            var r = Popup("승급", 760, 560);
            Ui.Label(r, 40, 110, 680, 60, c.rank + "단계" + (cost > 0 ? "  →  " + (c.rank + 1) + "단계" : ""), 34, null, TextAnchor.MiddleCenter, true);
            Ui.Label(r, 40, 190, 680, 60, cost > 0 ? "시작 덱의 별  " + b[c.rank] + "  →  " + Ui.Tag(Ui.Good, b[c.rank + 1].ToString()) : "최고 단계다", 29, null, TextAnchor.MiddleCenter);
            if (cost == 0) return;
            Glyph(r, 310, 320, 64, "seal"); Ui.Label(r, 355, 285, 260, 70, Ui.Tag(Meta.seals >= cost ? Ui.Good : Ui.Bad, Meta.seals.ToString()) + " / " + cost, 34);
            Ui.Button(r, 180, 410, 400, 100, "승급한다", () => { if (Meta.RankUp(Data, c)) { Save(); ShowHub("상세", "승급 " + c.rank + "단계"); } }, Ui.Hex(0x9a4a72), Meta.seals >= cost, 34).name = "Rank up";
        }

        void ShowDeckPick(CharacterState c, int slot)
        {
            var r = Popup("넣을 카드", 1520, 900);
            var deck = MetaState.DeckOf(Data, c); var stats = new RunState(Data, c, 0, 1); int others = MetaState.Stars(Data, deck) - Data.Card(deck[slot]).star, n = 0;
            var own = Data.CardsFor(c.id).Where(d => Meta.Collected(Data, d.id)).OrderBy(d => others + d.star > MetaState.Budget(Data, c)).ThenByDescending(d => d.star).ThenByDescending(d => d.unique).ToList();
            var t = Scroll(r, "pool", 45, 95, 1430, 720, (own.Count + 5) / 6 * 298 + 5);
            foreach (var d0 in own)
            {
                var d = d0; var l = new List<string>(deck); l[slot] = d.id;
                string why = d.id == deck[slot] ? "지금 카드" : others + d.star > MetaState.Budget(Data, c) ? "별 초과" : l.Count(x => x == d.id) > G.startDeckCopies ? G.startDeckCopies + "장까지" : null;
                CardButton(t, 8 + n % 6 * 238, 8 + n / 6 * 298, d, stats, "Pool " + d.id, () => { if (Meta.SwapDeck(Data, c, slot, d.id)) { Save(); ShowHub("상세", d.name + " 교체 완료"); } }, why);
                n++;
            }
            Ui.Label(r, 55, 825, 900, 60, "덱에 넣고 탈출한 카드가 여기에 모인다", 23, Ui.Dim);
        }

        // ---------- 고유 카드 ----------
        void CardView(Transform p, CharacterState c)
        {
            var list = Data.CardsFor(c.id).Where(d => d.unique).ToList(); var stats = new RunState(Data, c, 0, 1); int n = 0;
            var t = Scroll(p, "cards", 1140, 225, 715, 800, (list.Count + 2) / 3 * 300 + 10);
            foreach (var d in list) { CardButton(t, 15 + n % 3 * 235, 10 + n / 3 * 300, d, stats, "", null); n++; }
        }
    }
}
