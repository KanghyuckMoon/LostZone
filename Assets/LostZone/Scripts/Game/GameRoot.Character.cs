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
        static readonly string[] CharViews = { "정보", "레벨", "장비", "덱", "카드", "승급", "각성", "숙련", "친밀도", "인연", "세이브" };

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
                string state = "Lv." + c.level + "  " + Ui.Tag(Ui.Gold, "전투력 " + CpOf(c));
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
                Ui.Button(p, 1120 + i * 69.5f, 125, 65, 68, CharViews[i], () => { views["char"] = k; ShowHub("상세"); }, on ? Ui.Primary : Glass, true, CharViews[i].Length > 2 ? 15 : 20).name = "View " + i;
                if (i == 5 && c.coins >= Meta.RankCost(Data, c) && Meta.RankCost(Data, c) > 0 && Meta.accountLevel >= G.unlockRank) Red(p, 1120 + i * 69.5f + 57, 130);
                if (i == 8 && Relations.CanTalk(Data, c, MetaState.Clock())) Red(p, 1120 + i * 69.5f + 57, 130);
            }
            Ui.Round(p, 1120, 210, 760, 830, Glass);
            switch (View("char"))
            {
                case 1: LevelView(p, c); break;
                case 2: GearView(p, c); break;
                case 3: DeckView(p, c); break;
                case 4: CardView(p, c); break;
                case 5: RankView(p, c); break;
                case 6: AwakenView(p, c); break;
                case 7: MasteryView(p, c); break;
                case 8: AffinityView(p, c); break;
                case 9: BondView(p, c); break;
                case 10: SaveView(p, c); break;
                default: InfoView(p, c, who); break;
            }
        }

        void InfoView(Transform p, CharacterState c, CharacterDef who)
        {
            void Stat(float y, string name, string value) { Ui.Label(p, 1170, y, 300, 64, name, 27, Ui.Dim); Ui.Label(p, 1430, y, 400, 64, value, 34, null, TextAnchor.MiddleRight, true); Ui.Box(p, 1170, y + 68, 660, 2, new Color(1, 1, 1, 0.1f)); }
            Ui.Label(p, 1170, 235, 300, 110, "전투력", 30, Ui.Dim);
            Ui.Label(p, 1430, 235, 400, 110, Ui.Tag(Ui.Gold, CpOf(c).ToString("N0")), 64, null, TextAnchor.MiddleRight, true);
            Ui.Label(p, 1170, 345, 660, 60, "레벨, 장비, 시작 덱을 모두 합친 값", 22, Ui.Dim);
            Ui.Box(p, 1170, 410, 660, 2, new Color(1, 1, 1, 0.1f));
            Stat(495, "승급", c.rank + "성");
            Stat(580, "장비 랭크", c.gearRank + "랭크");
            Ui.Label(p, 1170, 680, 660, 90, who == null ? "" : who.text, 26, null, TextAnchor.MiddleLeft);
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
            // 장비 랭크: 지금 랭크의 장비만 낀다. 6칸을 채우면 랭크업, 낀 장비는 랭크업에 들어간다.
            int filled = c.equipped.Count(id => id != "" && Data.Equip(id).star == c.gearRank); bool can = MetaState.CanGearUp(Data, c), top = c.gearRank >= Data.tuning.gearRankMax;
            Ui.Label(p, 1165, 222, 420, 66, Ui.Rank(c.gearRank) + "  " + Ui.Tag(Ui.Dim, "<size=22>" + filled + " / 6</size>"), 36, null, TextAnchor.MiddleLeft, true);
            Ui.Button(p, 1590, 226, 245, 60, top ? "최고 랭크" : "랭크업", () => ShowGearUp(c), can ? Ui.Hex(0x9a7a2a) : Glass, can, 26).name = "Gear up";
            if (can) Red(p, 1828, 228);
            for (int i = 0; i < 6; i++)
            {
                int k = i; float x = 1165 + i % 2 * 345, y = 300 + i / 2 * 215; bool blocked = false; string id = c.equipped[i];
                Ui.Button(p, x, y, 325, 200, "", () => ShowGearPick(c, k), Ui.Panel, true).name = "Slot " + i;
                if (id != "") Item(p, x + 18, y + 22, 100, "e" + id); else Ui.Label(p, x + 18, y + 22, 100, 100, "+", 60, Ui.Dim, TextAnchor.MiddleCenter);
                Ui.Label(p, x + 135, y + 22, 180, 100, Ui.Tag(Ui.Dim, Names.Slots[i]), 25);
                Ui.Label(p, x + 18, y + 135, 290, 60, blocked ? Ui.Tag(Ui.Bad, "결손, 쓸 수 없음") : id == "" ? Ui.Tag(Ui.Dim, "비어 있음") : "<b>" + Data.Equip(id).name + "</b>", 24);
                if (Data.tuning.equipLock && !blocked && id != "")
                {
                    bool on = c.Locked(i);
                    Ui.Button(p, x + 215, y + 14, 96, 56, on ? "잠김" : "잠금", () => { Meta.ToggleLock(c, k); Save(); ShowHub("상세", c.Locked(k) ? "사망해도 이 장비는 남는다" : "잠금을 풀었다"); }, on ? Ui.Hex(0x9a7a2a) : Glass, true, 22).name = "Lock " + i;
                }
            }
            Ui.Label(p, 1165, 965, 670, 50, Data.tuning.equipLock ? "사망하면 잠근 장비 1개 말고 모두 잃는다" : "사망하면 장착한 장비를 모두 잃는다", 22, Ui.Dim, TextAnchor.MiddleCenter);
        }

        void ShowGearUp(CharacterState c)
        {
            var T = Data.tuning; var r = Popup("장비 랭크업", 900, 600);
            Ui.Label(r, 40, 110, 820, 80, Ui.Rank(c.gearRank) + "  →  " + Ui.Rank(c.gearRank + 1), 44, null, TextAnchor.MiddleCenter, true);
            Ui.Label(r, 60, 210, 780, 200, "본체 체력 +" + T.gearRankHp + "   카드 내구도 +" + T.gearRankDurability + "   카드 위력 +" + T.gearRankPower + "\n\n" +
                Ui.Tag(Ui.Bad, "낀 장비 6개는 랭크업에 쓰여 사라진다.") + "\n이후 " + Ui.Rank(c.gearRank + 1) + " 장비를 낄 수 있다.", 27, null, TextAnchor.UpperCenter);
            Ui.Button(r, 130, 450, 300, 100, "취소", CloseOverlay, null, true, 30);
            Ui.Button(r, 470, 450, 300, 100, "랭크업한다", () => { if (Meta.GearUp(Data, c)) { Save(); ShowHub("상세", ShortName(c) + " 장비 " + c.gearRank + "랭크"); } }, Ui.Hex(0x9a7a2a), true, 30).name = "Gear up go";
        }

        void ShowGearPick(CharacterState c, int slot)
        {
            var r = Popup(Names.Slots[slot] + " 장비", 1100, 800);
            var list = Meta.stash.Where(k => (int)Data.Equip(k).slot == slot).GroupBy(k => k).OrderByDescending(g => Data.Equip(g.Key).star == c.gearRank).ThenByDescending(g => Data.Equip(g.Key).star).ToList(); int n = 0; var t = Scroll(r, "gear" + slot, 35, 95, 1030, 560, list.Count * 136);
            foreach (var g in list)
            {
                string key = g.Key; var e = Data.Equip(key); float y = 4 + n * 136;
                Ui.Round(t, 5, y, 1015, 124, Ui.Panel); Item(t, 19, y + 12, 100, "e" + key);
                Ui.Label(t, 140, y + 6, 650, 112, "<b>" + e.name + "</b>" + (g.Count() > 1 ? Ui.Tag(Ui.Dim, "  x" + g.Count()) : "") + "\n<size=20>" + e.Describe() + "</size>", 27);
                bool fits = e.star == c.gearRank;
                Ui.Button(t, 810, y + 24, 190, 76, fits ? "장착" : e.star + "랭크 장비", () => { if (Meta.Equip(Data, c, key)) { Save(); ShowHub("상세", e.name + " 장착"); } }, Ui.Primary, fits, fits ? 27 : 21).name = "Wear " + n;
                n++;
            }
            if (n == 0) Ui.Label(r, 40, 200, 1020, 200, "가진 장비가 없다", 28, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Label(r, 360, 670, 700, 80, "지금 " + Ui.Rank(c.gearRank) + " 장비만 낄 수 있다", 23, Ui.Dim, TextAnchor.MiddleRight);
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
            var cards = Data.CardsFor(c.id); var deck = MetaState.DeckOf(Data, c); var stats = new RunState(Data, c, 0, 1);
            Ui.Label(p, 1160, 225, 380, 80, "별  " + Ui.Tag(Ui.Gold, "<b>" + MetaState.Stars(Data, deck) + "</b>") + " / " + MetaState.Budget(Data, c), 34);
            Ui.Label(p, 1540, 225, 310, 80, c.rank < G.deckStarFrom ? G.deckStarFrom + "성부터 별이 늘어난다" : "승급할 때마다 별 +" + G.deckStarPerRank, 21, Ui.Dim, TextAnchor.MiddleRight);
            for (int i = 0; i < deck.Count; i++)
            {
                int k = i; CardButton(p, 1155 + i % 3 * 235, 325 + i / 3 * 295, cards.Find(d => d.id == deck[k]), stats, "Deck " + i, () => { scrolls.Remove("pool"); ShowDeckPick(c, k); });
            }
            Ui.Label(p, 1120, 925, 760, 80, "카드를 눌러 바꾼다", 23, Ui.Dim, TextAnchor.MiddleCenter);
        }

        /// <summary>승급: 그 캐릭터의 승급 코인으로 성을 올린다. 성마다 체력, 몇 성마다 카드 내구도와 위력이 오른다.</summary>
        void RankView(Transform p, CharacterState c)
        {
            if (Meta.accountLevel < G.unlockRank) { Ui.Label(p, 1120, 210, 760, 830, "계정 레벨 " + G.unlockRank + "에 열린다", 32, Ui.Dim, TextAnchor.MiddleCenter); return; }
            int r = c.rank, cost = Meta.RankCost(Data, c); bool max = cost == 0;
            Ui.Label(p, 1120, 230, 760, 50, "승급", 26, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Label(p, 1120, 275, 760, 110, Ui.Tag(Ui.Gold, r + "성") + Ui.Tag(Ui.Dim, "<size=40> / " + G.rankMax + "</size>"), 90, null, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < G.rankMax; i++) Ui.Label(p, 1190 + i % 10 * 62, 395 + i / 10 * 46, 60, 46, i < r ? Ui.Tag(Ui.Gold, "★") : Ui.Tag(Ui.Hex(0x3a4050), "★"), 34, null, TextAnchor.MiddleCenter);
            string Bonus(int k) { return "체력 +" + G.rankHp * k + "   내구도 +" + k / G.rankPerDurability + "   위력 +" + k / G.rankPerPower + "   시작 덱 별 " + MetaState.BudgetAt(Data, k); }
            Ui.Label(p, 1170, 500, 660, 40, "지금   " + Bonus(r), 22, null);
            if (!max)
            {
                Ui.Label(p, 1170, 545, 660, 40, "다음   " + Ui.Tag(Ui.Good, Bonus(r + 1)), 22, null);
                Ui.Label(p, 1170, 600, 660, 70, (r + 1 >= G.awakenRank ? Ui.Tag(Ui.Accent, G.awakenRank + "성: 각성이 열린다") : r + 1 >= G.deckStarFrom ? Ui.Tag(Ui.Accent, "시작 덱 별이 늘어난다") : Ui.Tag(Ui.Dim, G.deckStarFrom + "성부터 시작 덱 별이 늘고, " + G.awakenRank + "성에 각성이 열린다")), 21, null, TextAnchor.UpperLeft);
            }
            else Ui.Label(p, 1170, 545, 660, 60, Ui.Tag(Ui.Gold, "최고 단계다"), 28, null);
            Glyph(p, 1330, 760, 50, "seal");
            Ui.Label(p, 1370, 730, 460, 60, "승급 코인  " + Ui.Tag(max || c.coins >= cost ? Ui.Good : Ui.Bad, c.coins.ToString()) + (max ? "" : " / " + cost), 30);
            Ui.Label(p, 1170, 790, 660, 40, "같은 캐릭터를 다시 뽑거나 보스를 쓰러뜨리면 얻는다", 20, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Button(p, 1200, 850, 600, 130, max ? "최고 단계" : "승급한다", () => { if (Meta.RankUp(Data, c)) { Save(); ShowHub("상세", ShortName(c) + " 승급 " + c.rank + "성"); } }, Ui.Hex(0x9a4a72), !max && c.coins >= cost, 40).name = "Rank up";
        }

        /// <summary>받침에 맞춘 "와/과"</summary>
        static string Wa(string n) { if (string.IsNullOrEmpty(n)) return "와"; char ch = n[n.Length - 1]; return ch >= 0xAC00 && ch <= 0xD7A3 && (ch - 0xAC00) % 28 != 0 ? "과" : "와"; }

        void Bar(Transform p, float x, float y, float w, float h, int have, int need, Color c)
        {
            Ui.Round(p, x, y, w, h, Ui.Hex(0x2a3040));
            if (need > 0 && have > 0) Ui.Round(p, x, y, Mathf.Max(h, w * have / need), h, c);
            else if (need == 0) Ui.Round(p, x, y, w, h, c);
        }

        // ---------- 숙련도 ----------
        void MasteryView(Transform p, CharacterState c)
        {
            var t = Data.tuning.social; int lv = Relations.MasteryLevel(Data, c); var (have, need) = Relations.Progress(t.masteryExp, c.mastery); string f = Relations.FocusName(c.id);
            Ui.Label(p, 1170, 230, 660, 50, "숙련도", 26, Ui.Dim);
            Ui.Label(p, 1170, 270, 660, 90, Ui.Tag(Ui.Gold, "Lv." + lv) + Ui.Tag(Ui.Dim, "<size=34> / " + t.masteryExp.Length + "</size>"), 70, null, TextAnchor.MiddleLeft, true);
            Bar(p, 1170, 370, 660, 18, have, need, Ui.Gold);
            Ui.Label(p, 1170, 392, 660, 40, need > 0 ? have + " / " + need + "   전투에서 이기면 +" + t.masteryPerWin + ", 보스를 쓰러뜨리면 +" + t.masteryPerBoss : "최고 레벨", 20, Ui.Dim);
            Ui.Label(p, 1170, 450, 660, 60, "전문화 대상: " + Ui.Tag(Ui.Accent, f + " 카드") + Ui.Tag(Ui.Dim, "<size=20>  (" + ShortName(c) + "의 시너지 고유 카드)</size>"), 25);
            for (int i = 0; i < t.specLevels.Length; i++)
            {
                int k = i; float y = 530 + i * 150; bool open = lv >= t.specLevels[i];
                Ui.Round(p, 1165, y, 670, 135, Ui.Panel);
                Ui.Label(p, 1185, y + 8, 300, 40, "전문화 " + (i + 1) + "   " + Ui.Tag(open ? Ui.Good : Ui.Dim, "Lv." + t.specLevels[i] + (open ? "" : "에 열림")), 22, null);
                for (int pick = 1; pick <= 2; pick++)
                {
                    int q = pick; bool on = c.specs[i] == pick;
                    string label = pick == 1 ? f + " 카드 위력 +" + t.specPower[i] : f + " 카드 내구도 +" + t.specDurability[i];
                    Ui.Button(p, 1185 + (pick - 1) * 325, y + 55, 310, 66, (on ? "✓ " : "") + label, () => { if (Meta.Specialize(Data, c, k, q)) { Save(); ShowHub("상세", "전문화: " + label); } }, on ? Ui.Primary : Glass, open, 21).name = "Spec " + i + "-" + pick;
                }
            }
            Ui.Label(p, 1170, 985, 660, 40, "전문화는 언제든 바꿀 수 있다", 19, Ui.Dim, TextAnchor.MiddleCenter);
        }

        // ---------- 친밀도 ----------
        void AffinityView(Transform p, CharacterState c)
        {
            var t = Data.tuning.social; int lv = Relations.AffinityLevel(Data, c); var (have, need) = Relations.Progress(t.affinityExp, c.affinity);
            Ui.Label(p, 1170, 230, 660, 50, "친밀도", 26, Ui.Dim);
            Ui.Label(p, 1170, 270, 660, 90, Ui.Tag(Ui.Hex(0xe07a9a), "Lv." + lv) + Ui.Tag(Ui.Dim, "<size=34> / " + t.affinityExp.Length + "</size>"), 70, null, TextAnchor.MiddleLeft, true);
            Bar(p, 1170, 370, 660, 18, have, need, Ui.Hex(0xe07a9a));
            Ui.Label(p, 1170, 392, 660, 40, need > 0 ? have + " / " + need + "   교류 +" + t.talkAffinity + ", 출전할 때마다 +" + t.deployAffinity : "최고 레벨", 20, Ui.Dim);
            Ui.Label(p, 1170, 440, 660, 50, "보너스   본체 체력 +" + Relations.AffinityHp(Data, c) + "   카드 내구도 +" + Relations.AffinityDurability(Data, c), 24, null);
            Ui.Label(p, 1170, 480, 660, 40, Ui.Tag(Ui.Dim, "레벨마다 체력 +" + t.affinityHp + ", " + t.affinityDurEvery + "레벨마다 내구도 +1"), 19, null);
            bool can = Relations.CanTalk(Data, c, MetaState.Clock());
            Ui.Button(p, 1170, 530, 330, 90, can ? "교류한다" : "교류 대기", () => { if (Meta.Talk(Data, c, MetaState.Clock())) { Save(); ShowHub("상세", ShortName(c) + Wa(ShortName(c)) + " 시간을 보냈다. 친밀도 +" + t.talkAffinity); } }, Ui.Hex(0xb05a7a), can, 30).name = "Talk";
            Clock(p, 1515, 530, 320, 90, () => { long l = Relations.TalkReadyAt(Data, c) - MetaState.Clock(); return l > 0 ? Names.Time(l) + " 뒤 다시 교류" : "지금 교류할 수 있다"; }, 21, Ui.Dim, TextAnchor.MiddleLeft);
            Ui.Label(p, 1170, 645, 660, 44, "개인 스토리", 24, null, TextAnchor.MiddleLeft, true);
            var st = Relations.Personal.TryGetValue(c.id, out var l2) ? l2 : new string[0];
            for (int i = 0; i < st.Length && i < t.storyLevels.Length; i++)
            {
                bool open = lv >= t.storyLevels[i]; string[] parts = st[i].Split('|'); float y = 695 + i * 105;
                Ui.Button(p, 1165, y, 670, 92, open ? (i + 1) + ". " + parts[0] : Ui.Tag(Ui.Dim, (i + 1) + ". 친밀도 Lv." + t.storyLevels[i] + "에 열린다"), () => ShowStory(parts[0], parts[1]), Ui.Panel, open, 23, TextAnchor.MiddleLeft).name = "Story " + i;
            }
        }

        void ShowStory(string title, string body)
        {
            var r = Popup(title, 1000, 520);
            Ui.Label(r, 60, 110, 880, 300, body, 30, null, TextAnchor.UpperLeft);
            Ui.Button(r, 350, 410, 300, 80, "닫기", CloseOverlay, Ui.Primary, true, 28);
        }

        // ---------- 인연 ----------
        void BondView(Transform p, CharacterState c)
        {
            var t = Data.tuning.social; int mental = Relations.Mental(Data, Meta, c);
            Ui.Label(p, 1170, 230, 660, 50, "인연", 26, Ui.Dim);
            Ui.Label(p, 1170, 275, 660, 70, "정신 저항력  " + Ui.Tag(Ui.Accent, mental + "%"), 40, null, TextAnchor.MiddleLeft, true);
            Ui.Label(p, 1170, 345, 660, 70, "정신 피해(속삭이는 어둠, 절망 조우)를 줄인다. 인연 레벨 1마다 +" + t.mentalPerBond + "%, 최대 " + t.mentalMax + "%", 19, Ui.Dim, TextAnchor.UpperLeft);
            int i = 0; long now = MetaState.Clock();
            foreach (var o in Relations.Partners(c.id))
            {
                var oc = Meta.Owned(o); var who = Data.Character(o); var b = Meta.FindBond(c.id, o); int lv = Relations.BondLevel(Data, b); var (have, need) = Relations.Progress(t.bondExp, b == null ? 0 : b.exp);
                float y = 420 + i * 305; string oname = who == null ? o : who.name.Replace("조련사 ", "");
                Ui.Round(p, 1165, y, 670, 290, Ui.Panel);
                Ui.Label(p, 1190, y + 10, 400, 50, "<b>" + oname + "</b>   " + Ui.Tag(Ui.Accent, "인연 Lv." + lv) + Ui.Tag(Ui.Dim, " / " + t.bondExp.Length), 26, null);
                Bar(p, 1190, y + 66, 620, 12, have, need, Ui.Accent);
                bool can = oc != null && Relations.CanTalk(Data, c, now) && Relations.CanTalk(Data, oc, now);
                string why = oc == null ? "아직 없는 캐릭터" : !Relations.CanTalk(Data, c, now) || !Relations.CanTalk(Data, oc, now) ? "둘 다 교류할 수 있을 때" : "인연 +" + t.duoBond + ", 둘 다 친밀도 +" + t.talkAffinity;
                string on = o;
                Ui.Button(p, 1190, y + 92, 260, 70, "함께 교류", () => { if (Meta.TalkTogether(Data, c, on, MetaState.Clock())) { Save(); ShowHub("상세", oname + Wa(oname) + "의 인연이 깊어졌다"); } }, Ui.Hex(0x4a6a9a), can, 24).name = "Duo " + i;
                Ui.Label(p, 1465, y + 92, 350, 70, why, 19, Ui.Dim, TextAnchor.MiddleLeft);
                var st = Relations.PairStory(c.id, o);
                for (int k = 0; k < st.Length && k < t.bondStoryLevels.Length; k++)
                {
                    bool open = lv >= t.bondStoryLevels[k]; string body = st[k], title = ShortName(c) + Wa(ShortName(c)) + " " + oname + " " + (k + 1);
                    Ui.Button(p, 1190 + k * 210, y + 180, 200, 90, open ? "이야기 " + (k + 1) : Ui.Tag(Ui.Dim, "Lv." + t.bondStoryLevels[k] + "에 열림"), () => ShowStory(title, body), Glass, open, 20).name = "Bond story " + i + "-" + k;
                }
                i++;
            }
        }

        // ---------- 세이브 데이터 ----------
        void SaveView(Transform p, CharacterState c)
        {
            var t = Data.tuning.social;
            Ui.Label(p, 1170, 230, 660, 50, "세이브 데이터  " + Ui.Tag(Ui.Dim, c.saves.Count + " / " + t.saveSlots), 26, null, TextAnchor.MiddleLeft, true);
            Ui.Label(p, 1170, 280, 660, 70, "판이 끝나면 결과 화면에서 덱을 저장한다. 면제는 고른 세이브 데이터의 덱으로 자동 전투한다.", 20, Ui.Dim, TextAnchor.UpperLeft);
            for (int i = 0; i < t.saveSlots; i++)
            {
                float y = 365 + i * 215; Ui.Round(p, 1165, y, 670, 200, Ui.Panel);
                var s = i < c.saves.Count ? c.saves[i] : null;
                if (s == null) { Ui.Label(p, 1165, y, 670, 200, "빈 칸", 26, Ui.Dim, TextAnchor.MiddleCenter); continue; }
                int k = i;
                Ui.Label(p, 1190, y + 10, 460, 44, "<b>" + (i + 1) + ". " + StageName(s.stage) + "</b>", 24, null);
                Ui.Label(p, 1190, y + 52, 460, 40, "카드 " + s.cards.Count + "장   가치 " + Ui.Tag(Ui.Gold, s.value.ToString()), 22, null);
                var names = s.cards.Select(id => { var d = Data.Card(id); return d == null ? id : d.name; }).ToList();
                Ui.Label(p, 1190, y + 95, 630, 100, string.Join(", ", names.Take(10)) + (names.Count > 10 ? " 외 " + (names.Count - 10) : ""), 18, Ui.Dim, TextAnchor.UpperLeft);
                Ui.Button(p, 1690, y + 12, 130, 50, "삭제", () => { c.saves.RemoveAt(k); Save(); ShowHub("상세", "세이브 데이터를 지웠다"); }, Glass, true, 20).name = "Delete save " + i;
            }
        }

        /// <summary>각성: 탭만 있다. 20성에 열린다.</summary>
        void AwakenView(Transform p, CharacterState c)
        {
            bool open = MetaState.Awakened(Data, c);
            Ui.Label(p, 1120, 300, 760, 120, "각성", 70, open ? Ui.Gold : Ui.Dim, TextAnchor.MiddleCenter, true);
            Ui.Label(p, 1120, 440, 760, 200, open ? "각성은 준비 중이다." : G.awakenRank + "성에 열린다\n지금 " + c.rank + "성", 32, Ui.Dim, TextAnchor.MiddleCenter);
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
