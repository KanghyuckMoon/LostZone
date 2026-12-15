using System.Collections.Generic;
using System.Linq;
using LostZone.Core;
using UnityEngine;

namespace LostZone.Game
{
    /// <summary>거점 본부(시설 레벨 목록과 업그레이드)와 탐사소.</summary>
    public partial class GameRoot
    {
        static readonly string[] FacilityTabs = { "본부", "연구소", "제작", "개조", "탐사" };

        // ---------- 본부 ----------
        void HQPage(Transform p)
        {
            var bt = Data.tuning.buildings;
            Ui.Label(p, 60, 112, 1800, 50, "거점 레벨이 다른 시설의 최대 레벨이다. 거점은 계정 레벨이 차야 올린다.   계정 레벨 " + Meta.accountLevel, 23, Ui.Dim);
            for (int i = 0; i < FacilityTabs.Length; i++)
            {
                var f = (Facility)i; int lv = Meta.Level(f), max = Meta.MaxLevel(Data, f); float y = 170 + i * 176;
                Ui.Round(p, 60, y, 1800, 162, Glass);
                DockIcon(p, 150, y + 81, 110, FacilityTabs[i]);
                Ui.Label(p, 240, y + 16, 400, 60, Buildings.Names[i], 34, null, TextAnchor.MiddleLeft, true);
                Ui.Label(p, 240, y + 82, 400, 60, "Lv." + lv + Ui.Tag(Ui.Dim, " / " + max), 30, Ui.Gold, TextAnchor.MiddleLeft, true);
                Ui.Label(p, 650, y + 12, 880, 140, string.Join("\n", Buildings.Effects(bt, f, lv)), 23, null, TextAnchor.MiddleLeft);
                bool can = Meta.CanBuild(Data, f);
                Ui.Button(p, 1560, y + 36, 270, 90, lv >= bt.maxLevel ? "최고 레벨" : "업그레이드", () => ShowBuild(f), can ? Ui.Primary : Ui.Panel, true, 27).name = "Facility " + i;
                if (can) Red(p, 1812, y + 42);
            }
        }

        void ShowBuild(Facility f)
        {
            var bt = Data.tuning.buildings; int lv = Meta.Level(f), max = Meta.MaxLevel(Data, f); string name = Buildings.Names[(int)f];
            var r = Popup(name + "  Lv." + lv + Ui.Tag(Ui.Dim, " / " + max), 1100, 830);
            Ui.Label(r, 50, 92, 1000, 44, Data.tuning.facilities[(int)f].text, 22, Ui.Dim);
            var now = Buildings.Effects(bt, f, lv);
            Ui.Round(r, 40, 145, 500, 250, Ui.Panel); Ui.Label(r, 62, 155, 460, 40, "지금 Lv." + lv, 23, Ui.Dim);
            Ui.Label(r, 62, 200, 460, 190, string.Join("\n", now), 24, null, TextAnchor.UpperLeft);
            if (lv >= bt.maxLevel) { Ui.Label(r, 560, 145, 500, 250, "최고 레벨", 34, Ui.Gold, TextAnchor.MiddleCenter, true); return; }
            var next = Buildings.Effects(bt, f, lv + 1);
            Ui.Round(r, 560, 145, 500, 250, Ui.Hex(0x2a4a6a)); Ui.Label(r, 582, 155, 460, 40, "다음 Lv." + (lv + 1), 23, Ui.Accent);
            Ui.Label(r, 582, 200, 460, 190, string.Join("\n", next.Select((x, k) => k < now.Count && now[k] != x ? Ui.Tag(Ui.Good, x) : x)), 24, null, TextAnchor.UpperLeft);
            var cost = Meta.BuildMats(Data, f); int gold = Meta.BuildGold(Data, f);
            Cost(r, 550, 420, Enumerable.Range(0, Mats.Count).Where(m => cost[m] > 0).Select(m => (m, cost[m])));
            Glyph(r, 90, 655, 40, "gold"); Ui.Label(r, 120, 630, 420, 50, Ui.Tag(Meta.gold >= gold ? Ui.Good : Ui.Bad, Meta.gold.ToString("N0")) + " / " + gold.ToString("N0"), 27, null, TextAnchor.MiddleLeft, true);
            string block = Meta.BuildBlock(Data, f);
            if (block != "") Ui.Label(r, 540, 630, 520, 50, block, 25, Ui.Bad, TextAnchor.MiddleRight);
            Ui.Button(r, 350, 705, 400, 100, "업그레이드", () =>
            {
                if (!Meta.Build(Data, f)) return;
                Save(); HubLog("build", name, Meta.Level(f)); ShowHub(Tab, name + " Lv." + Meta.Level(f) + " 달성");
            }, Ui.Primary, block == "", 30).name = "Build";
        }

        // ---------- 탐사소 ----------
        void ExplorePage(Transform p)
        {
            var bt = Data.tuning.buildings; int slots = Meta.ExploreSlots(Data), most = Buildings.ExploreSlots(bt, bt.maxLevel);
            for (int i = 0; i < most; i++)
            {
                float x = 340 + i * 306, y = 115;
                if (i >= slots) { Ui.Round(p, x, y, 290, 380, new Color(0, 0, 0, 0.3f)); Ui.Label(p, x, y, 290, 380, "잠김\n<size=21>탐사소 Lv." + bt.exploreSlots[i] + "</size>", 28, Ui.Dim, TextAnchor.MiddleCenter); continue; }
                Ui.Round(p, x, y, 290, 380, Glass);
                if (i >= Meta.expeditions.Count) { Ui.Label(p, x, y, 290, 380, "빈 자리\n<size=21>아래에서 영웅을 고른다</size>", 28, Ui.Dim, TextAnchor.MiddleCenter); continue; }
                var e = Meta.expeditions[i]; var c = Meta.Owned(e.who); bool back = MetaState.Back(e);
                Bust(p, x + 10, y + 10, 270, 220, Look(c), GradeOf(c), ShortName(c), e.hours + "시간 탐사", () => { });
                if (back) Ui.Label(p, x, y + 240, 290, 50, "돌아왔다", 26, Ui.Good, TextAnchor.MiddleCenter, true);
                else Clock(p, x, y + 240, 290, 50, () => Names.Time(MetaState.Left(e.end)) + " 남음", 24, Ui.Accent);
                Ui.Button(p, x + 20, y + 300, 250, 66, "보상 받기", () => CollectExplore(e), Ui.Primary, back, 25).name = "Collect " + i;
            }
            // 영웅 목록: 탐사 스킬과 누적 시간
            int n = Meta.characters.Count; const float w = 240; var row = Scroll(p, "explorers", 340, 515, 1530, 540, n * (w + 14) + 20, true);
            for (int i = 0; i < n; i++)
            {
                var c = Meta.characters[i]; bool away = Meta.Exploring(c); float x = 10 + i * (w + 14);
                Bust(row, x, 10, w, 280, Look(c), GradeOf(c), ShortName(c), away ? Ui.Tag(Ui.Accent, "탐사 중") : "누적 " + c.exploreHours + "시간", () => ShowSend(c), false, !away).name = "Explorer " + i;
                var sk = Buildings.SkillsOf(Data, c);
                Ui.Label(row, x, 300, w, 220, sk.Count == 0 ? Ui.Tag(Ui.Dim, "탐사 스킬 없음") : string.Join("\n", sk.Select(id => "<b>" + Buildings.Skill(id).name + "</b>  " + Ui.Tag(Ui.Dim, Buildings.Skill(id).text))), 19, null, TextAnchor.UpperCenter);
            }
            Ui.Label(p, 40, 140, 280, 700, "영웅을 1, 5, 10시간 보내 재료와 골드를 가져온다.\n\n길게 보낼수록 시간당 보상이 많다.\n\n탐사를 거듭하면 탐사 스킬을 익히고, 등급이 낮은 영웅일수록 처음부터 스킬이 있다.\n\n탐사 중인 영웅은 출전할 수 없다.", 21, Ui.Dim, TextAnchor.UpperLeft);
            UpgradeButton(p, Facility.Explore);
        }

        void ShowSend(CharacterState c)
        {
            var sk = Buildings.SkillsOf(Data, c); int next = Buildings.NextLearn(Data, c);
            var r = Popup("탐사  " + ShortName(c), 1200, 800);
            Ui.Label(r, 50, 92, 1100, 44, "탐사 스킬 " + sk.Count + " / " + Buildings.MaxSkills + Ui.Tag(Ui.Dim, "   누적 " + c.exploreHours + "시간" + (next > 0 ? ", 다음 스킬은 " + next + "시간" : "")), 24, null);
            for (int k = 0; k < Buildings.MaxSkills; k++)
            {
                float x = 50 + k * 370;
                Ui.Round(r, x, 145, 350, 100, k < sk.Count ? Ui.Hex(0x2a4a3a) : Ui.Panel);
                Ui.Label(r, x, 145, 350, 100, k < sk.Count ? "<b>" + Buildings.Skill(sk[k]).name + "</b>\n<size=20>" + Buildings.Skill(sk[k]).text + "</size>" : "아직 없음", 25, k < sk.Count ? null : (Color?)Ui.Dim, TextAnchor.MiddleCenter);
            }
            for (int k = 0; k < Buildings.Hours.Length; k++)
            {
                int h = Buildings.Hours[k]; float x = 50 + k * 370; var (gold, mats, orbs, notes) = Buildings.Expect(Data, Meta, c, h);
                int bp = Buildings.BlueprintChance(Data, c, h); bool food = sk.Contains("X5");
                Ui.Round(r, x, 270, 350, 500, Ui.Panel);
                Ui.Label(r, x, 280, 350, 60, h + "시간", 34, null, TextAnchor.MiddleCenter, true);
                Ui.Label(r, x + 30, 345, 300, 290, "골드 " + gold + "\n재료 " + mats + "개\n경험치 구슬 " + orbs + "\n연구 자료 " + notes
                    + (h >= 5 ? "\n선물 " + h / 5 + "번 50%" + (food ? ", 음식 " + h / 5 : "") : "") + (bp > 0 ? "\n설계도 " + bp + "%" : ""), 23, null, TextAnchor.UpperLeft);
                string label = Meta.Exploring(c) ? "탐사 중" : Meta.expeditions.Count >= Meta.ExploreSlots(Data) ? "자리가 없다" : "보낸다";
                Ui.Button(r, x + 25, 660, 300, 90, label, () => { if (Meta.Send(Data, c, h)) { Save(); ShowHub("탐사", ShortName(c) + "을(를) " + h + "시간 탐사에 보냈다"); } }, Ui.Primary, Meta.CanExplore(Data, c, h), 28).name = "Send " + h;
            }
        }

        void CollectExplore(Expedition e)
        {
            var c = Meta.Owned(e.who); var o = Meta.Collect(Data, e, hubRng); if (o == null) return;
            Save(); ShowHub("탐사");
            var items = new List<(string kind, int count)> { ("gold", o.gold), ("orb", o.orbs), ("notes", o.notes) };
            for (int m = 0; m < Mats.Count; m++) if (o.mats[m] > 0) items.Add(("m" + m, o.mats[m]));
            foreach (var g in o.gifts.GroupBy(x => x)) items.Add(("g" + g.Key, g.Count()));
            if (o.blueprint != null) items.Add(("e" + o.blueprint, 0));
            if (o.module != null) items.Add(("x" + o.module, 0));
            items.RemoveAll(x => x.count == 0 && x.kind[0] != 'e' && x.kind[0] != 'x');
            var r = Popup(ShortName(c) + " 귀환", 1100, 560);
            for (int i = 0; i < items.Count; i++) Item(r, 50 + i % 8 * 128, 110 + i / 8 * 128, 116, items[i].kind, items[i].count);
            if (o.blueprint != null) Ui.Label(r, 50, 370, 1000, 40, "설계도: " + Data.Equip(o.blueprint).name, 23, Ui.Accent);
            if (o.learned != null) Ui.Label(r, 50, 410, 1000, 44, "탐사 스킬을 익혔다: " + Buildings.Skill(o.learned).name + "  " + Ui.Tag(Ui.Dim, Buildings.Skill(o.learned).text), 25, Ui.Good);
            Ui.Button(r, 400, 465, 300, 76, "확인", CloseOverlay, Ui.Primary, true, 27).name = "OK";
        }
    }
}
