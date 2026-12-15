using System;
using System.Collections.Generic;
using System.Linq;
using LostZone.Core;
using UnityEngine;

namespace LostZone.Game
{
    /// <summary>거점 시설: 제작, 개조, 창고, 연구소, 치료시설. 목록을 보여 주고 자세한 내용은 팝업에 둔다.</summary>
    public partial class GameRoot
    {
        /// <summary>장비 카드를 놓는 스크롤 영역.</summary>
        Transform GearGrid(Transform p, string key, float x, int count, float h = 920) { return Scroll(p, key, x, 130, 1535, h, (count + 3) / 4 * 405 + 5); }
        /// <summary>한 줄에 네 칸인 장비 카드. GearGrid 안에 놓는다.</summary>
        UnityEngine.UI.Button GearTile(Transform p, int i, string kind, string name, string state, Action onClick, bool enabled = true)
        {
            float x = 5 + i % 4 * 385, y = 8 + i / 4 * 405;
            var b = Ui.Button(p, x, y, 365, 385, "", onClick, Glass, enabled);
            if (kind == "") { Ui.Round(p, x + 102, y + 45, 160, 160, Ui.Panel); Ui.Label(p, x + 102, y + 45, 160, 160, "?", 80, Ui.Dim, TextAnchor.MiddleCenter, true); }
            else Item(p, x + 102, y + 45, 160, kind);
            Ui.Label(p, x + 10, y + 225, 345, 60, name, 28, null, TextAnchor.MiddleCenter, true);
            Ui.Label(p, x + 10, y + 290, 345, 60, state, 23, Ui.Dim, TextAnchor.MiddleCenter);
            return b;
        }

        /// <summary>필요한 재료를 아이콘과 보유/필요 개수로 늘어놓는다.</summary>
        void Cost(Transform r, float cx, float y, IEnumerable<(int mat, int need)> cost)
        {
            var l = cost.ToList(); float x = cx - l.Count * 75;
            foreach (var (m, need) in l)
            {
                Item(r, x + 15, y, 120, "m" + m);
                Ui.Label(r, x, y + 124, 150, 36, Ui.Tag(Meta.mats[m] >= need ? Ui.Good : Ui.Bad, Meta.mats[m].ToString()) + " / " + need, 24, null, TextAnchor.MiddleCenter, true);
                Ui.Label(r, x, y + 158, 150, 30, Mats.Name(m), 18, Ui.Dim, TextAnchor.MiddleCenter);
                x += 150;
            }
        }

        // ---------- 제작 ----------
        void CraftPage(Transform p)
        {
            Side(p, "craft", "1성", "2성", "3성", "4성", "5성", "6성");
            int star = View("craft") + 1, i = 0;
            var l = Data.equips.Where(e => e.star == star).OrderBy(e => e.slot).ToList(); var t = GearGrid(p, "craft", 335, l.Count);
            foreach (var e0 in l)
            {
                var e = e0; bool known = Meta.known.Contains(e.id), held = Meta.OwnedBlueprints.Contains(e.id), ready = Meta.CanCraft(Data, e.id);
                string state = known ? ready ? Ui.Tag(Ui.Good, "제작 가능") : "재료 부족" : held ? Ui.Tag(Ui.Accent, "연구 필요") : "설계도 없음";
                GearTile(t, i++, held ? "e" + e.id : "", held ? e.name : "???", state, () => ShowCraft(e), known).name = "Recipe " + e.id;
            }
        }

        void ShowCraft(EquipDef e)
        {
            var cost = MetaState.CraftCost(Data, e.id); var r = Popup("제작", 900, 720);
            Item(r, 60, 110, 170, "e" + e.id);
            Ui.Label(r, 260, 105, 600, 180, Ui.Stars(e.star) + "\n<b><size=36>" + e.name + "</size></b>\n" + e.Describe(), 24);
            Cost(r, 450, 330, Enumerable.Range(0, Mats.Count).Where(m => cost[m] > 0).Select(m => (m, cost[m])));
            bool lab = Meta.LabAllows(Data, e.id);
            Ui.Button(r, 250, 570, 400, 100, lab ? "제작한다" : "연구소 단계 부족", () => { if (Meta.CraftEquip(Data, e.id)) { Save(); ShowHub("제작", e.name + " 제작 완료"); } }, Ui.Primary, Meta.CanCraft(Data, e.id), 32).name = "Craft";
        }

        // ---------- 개조 ----------
        void ModPage(Transform p)
        {
            int bench = Meta.Level(Facility.Bench);
            if (bench == 0) { Ui.Label(p, 360, 300, 1200, 300, "연구소에서 개조 작업대를 먼저 연구한다", 34, Ui.Dim, TextAnchor.MiddleCenter); return; }
            // 보관함(null)과 캐릭터가 장착한 장비. 같은 것은 묶는다.
            var all = Meta.stash.Select(k => (owner: (CharacterState)null, key: k)).Concat(Meta.characters.SelectMany(c => c.equipped.Where(k => k != "").Select(k => (owner: c, key: k)))).GroupBy(x => x).OrderByDescending(g => Data.Equip(g.Key.key).star).ToList();
            int i = 0; var t = GearGrid(p, "mod", 190, all.Count);
            foreach (var g in all)
            {
                var it = g.Key; var e = Data.Equip(it.key);
                GearTile(t, i, "e" + it.key, e.name, it.owner == null ? "보관함" + (g.Count() > 1 ? " " + g.Count() + "개" : "") : ShortName(it.owner) + " 장착 중", () => ShowMod(it.owner, it.key)).name = "Mod item " + i; i++;
            }
            if (i == 0) Ui.Label(p, 360, 300, 1200, 300, "개조할 장비가 없다", 34, Ui.Dim, TextAnchor.MiddleCenter);
        }

        void ShowMod(CharacterState owner, string key)
        {
            var e = Data.Equip(key); int done = Mods.Of(key).Length, bench = Meta.Level(Facility.Bench); var r = Popup("개조  " + done + " / " + bench, 900, 720);
            Item(r, 60, 110, 170, "e" + key);
            Ui.Label(r, 260, 105, 600, 180, Ui.Stars(e.star) + "\n<b><size=36>" + e.name + "</size></b>\n" + e.Describe(), 24);
            MetaState.ModCost(Data, key, out int mat, out int count);
            if (done < bench) Cost(r, 450, 310, new[] { (mat, count) });
            else Ui.Label(r, 60, 330, 780, 120, done >= Mods.All.Length ? "모든 개조를 마쳤다" : "작업대를 더 연구하면 또 개조할 수 있다", 25, Ui.Dim, TextAnchor.MiddleCenter);
            for (int i = 0; i < Mods.All.Length; i++)
            {
                char m = Mods.All[i]; bool has = Mods.Of(key).IndexOf(m) >= 0, star = m == 'P' && e.star < G.modPowerStar;
                Ui.Button(r, 55 + i * 268, 540, 254, 125, Mods.Name(Data.tuning, m) + (has ? "\n<size=20>적용됨</size>" : star ? "\n<size=20>" + G.modPowerStar + "성부터</size>" : ""), () =>
                {
                    if (!Meta.Mod(Data, owner, key, m)) return;
                    Save(); string to = Mods.Add(key, m); ShowHub("개조", Data.Equip(to).name + " 개조 완료"); ShowMod(owner, to);
                }, Ui.Primary, Meta.CanMod(Data, key, m), 26).name = "Mod " + m;
            }
        }

        // ---------- 창고 ----------
        void StorePage(Transform p)
        {
            for (int m = 0; m < Mats.Count; m++)
            {
                int k = m; bool leg = Mats.Legend(m); float x = 200 + (leg ? 4 : m % Mats.Grades) * 310 + (leg ? 40 : 0), y = 150 + (leg ? m - Mats.Core : m / Mats.Grades) * 215;
                if (Meta.mats[m] == 0) { Ui.Round(p, x, y, 180, 180, new Color(1, 1, 1, 0.05f)); Glyph(p, x + 90, y + 90, 80, "m" + m); Ui.Round(p, x, y, 180, 180, new Color(0.07f, 0.08f, 0.11f, 0.8f)); continue; }
                Ui.Button(p, x, y, 180, 180, "", () => ShowMat(k), Glass).name = "Mat " + m;
                Item(p, x, y, 180, "m" + m, Meta.mats[m]);
            }
        }

        void ShowMat(int m)
        {
            bool can = Meta.CanRecycle(m); var r = Popup(Mats.Name(m), 700, can ? 620 : 420);
            Item(r, 60, 110, 170, "m" + m, Meta.mats[m]);
            string use = Mats.Legend(m) ? "4성 이상 장비 제작" : Enumerable.Range(0, 6).Where(s => Mats.Line((EquipSlot)s) == (MatLine)(m / Mats.Grades)).Select(s => Names.Slots[s]).Aggregate((a, b) => a + ", " + b) + " 장비 제작";
            Ui.Label(r, 260, 110, 400, 170, Ui.Tag(GradeColors[Mats.Grade(m)], Mats.GradeName(m)) + " 재료\n" + use, 26);
            if (!can) return;
            Ui.Label(r, 40, 330, 620, 60, "1개를 분해하면 " + MatName(m - 1) + " " + Data.tuning.recycleCount + "개", 25, null, TextAnchor.MiddleCenter);
            Ui.Button(r, 170, 440, 360, 100, "분해", () => { if (Meta.Recycle(Data, m)) { Save(); ShowHub("창고", Mats.Name(m - 1) + " +" + Data.tuning.recycleCount); if (Meta.mats[m] > 0) ShowMat(m); } }, Ui.Hex(0x8a6238), true, 32).name = "Recycle";
        }

        // ---------- 연구소 ----------
        void LabPage(Transform p)
        {
            Side(p, "lab", "설계도", "시설");
            if (View("lab") == 0)
            {
                var l = Meta.blueprints.OrderBy(b => Data.Equip(b).star).ToList(); int i = 0; var t = GearGrid(p, "bp", 335, l.Count, Meta.Researching ? 810 : 920);
                foreach (var id0 in l)
                {
                    var id = id0; var e = Data.Equip(id);
                    GearTile(t, i++, "e" + id, e.name, Meta.LabAllows(Data, id) ? Ui.Stars(e.star) : Ui.Tag(Ui.Bad, "연구소 " + Data.tuning.craft[e.star - 1].lab + "단계"), () => ShowStudy(id)).name = "Research " + id;
                }
                if (i == 0) Ui.Label(p, 340, 300, 1500, 300, "가져온 설계도가 없다", 34, Ui.Dim, TextAnchor.MiddleCenter);
            }
            else
                for (int f = 0; f < Data.tuning.facilities.Length; f++)
                {
                    var fac = (Facility)f; var t = Data.tuning.facilities[f]; float x = 340 + f * 308; int lv = Meta.Level(fac);
                    Ui.Button(p, x, 200, 292, 600, "", () => ShowFacility(fac), Glass).name = "Facility " + f;
                    Ui.Disc(p, x + 146, 400, 180, new Color(1, 1, 1, 0.02f)); Ui.Label(p, x, 310, 292, 180, lv.ToString(), 90, lv > 0 ? Ui.Gold : Ui.Dim, TextAnchor.MiddleCenter, true);
                    Ui.Label(p, x + 8, 540, 276, 70, t.name, 29, null, TextAnchor.MiddleCenter, true);
                    Ui.Label(p, x, 620, 292, 60, lv >= t.cost.Length ? "최고 단계" : string.Concat(Enumerable.Range(0, t.cost.Length).Select(i => i < lv ? "●" : "○")), 25, Ui.Dim, TextAnchor.MiddleCenter);
                    if (Meta.CanUpgrade(Data, fac)) Red(p, x + 272, 218);
                }
            if (!Meta.Researching) return;
            int cost = Meta.ResearchSkipCost(Data); string name = Meta.ResearchName(Data);
            Ui.Round(p, 340, 955, 1520, 100, Ui.Hex(0x24405a));
            Clock(p, 380, 955, 950, 100, () => "연구 중   <b>" + name + "</b>   " + Ui.Tag(Ui.Accent, Names.Time(MetaState.Left(Meta.researchEnd)) + " 남음"), 28, null, TextAnchor.MiddleLeft);
            Ui.Button(p, 1500, 967, 340, 76, "즉시 완료  " + Ui.Tag(Crystal, cost.ToString()), () => { if (Meta.SkipResearch(Data)) { Save(); HubLog("skip_research", name, cost); ShowHub("연구소", name + " 연구 완료"); } }, Ui.Hex(0x2f7f8a), Meta.crystals >= cost, 26).name = "Skip research";
        }

        void StudyFooter(Transform r, int notes, long seconds, bool can, Action start)
        {
            Glyph(r, 250, 385, 56, "notes"); Ui.Label(r, 290, 350, 200, 70, Ui.Tag(Meta.notes >= notes ? Ui.Good : Ui.Bad, Meta.notes.ToString()) + " / " + notes, 30);
            Ui.Label(r, 500, 350, 260, 70, Names.Time(seconds), 30);
            Ui.Button(r, 200, 460, 400, 100, Meta.Researching ? "다른 연구 중" : "연구한다", start, Ui.Primary, can, 32).name = "Study";
        }
        void ShowStudy(string id)
        {
            var e = Data.Equip(id); var t = Data.tuning.craft[e.star - 1]; var r = Popup("설계도 연구", 800, 600);
            Item(r, 50, 110, 170, "e" + id); Ui.Label(r, 250, 105, 520, 180, Ui.Stars(e.star) + "\n<b><size=36>" + e.name + "</size></b>\n" + e.Describe(), 23);
            StudyFooter(r, t.notes, t.minutes * 60L, Meta.CanResearch(Data, id), () => { if (Meta.StartResearch(Data, id)) { Save(); ShowHub("연구소", e.name + " 연구 시작"); } });
        }
        void ShowFacility(Facility f)
        {
            var t = Data.tuning.facilities[(int)f]; int lv = Meta.Level(f), cost = Meta.UpgradeCost(Data, f); var r = Popup(t.name + "  " + lv + " / " + t.cost.Length, 800, 600);
            string text = t.text.Replace("{v}", (Math.Min(t.cost.Length, lv + 1) * t.perLevel).ToString());
            if (f == Facility.Lab) text += "\n지금 " + Data.tuning.craft.Count(c => c.lab <= lv) + "성까지";
            Ui.Label(r, 60, 110, 680, 60, cost > 0 ? "다음 단계" : "최고 단계", 24, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Label(r, 60, 170, 680, 150, text + (Meta.Level(Facility.Lab) < t.lab ? "\n" + Ui.Tag(Ui.Bad, "연구소 " + t.lab + "단계 필요") : ""), 29, null, TextAnchor.MiddleCenter);
            if (cost > 0) StudyFooter(r, cost, Meta.UpgradeSeconds(Data, f), Meta.CanUpgrade(Data, f), () => { if (Meta.StartUpgrade(Data, f)) { Save(); ShowHub("연구소", t.name + " 연구 시작"); } });
        }

        // ---------- 치료시설 ----------
        void ClinicPage(Transform p)
        {
            var l = Meta.characters.Where(c => c.injuries.Count > 0).ToList(); int n = 0;
            if (l.Count == 0) { Ui.Label(p, 360, 350, 1200, 200, "모두 건강하다", 40, Ui.Good, TextAnchor.MiddleCenter, true); return; }
            var t = Scroll(p, "clinic", 40, 130, 1840, 825, l.Count * 455 + 20, true);
            foreach (var c0 in l)
            {
                var c = c0; int i = Meta.characters.IndexOf(c), cost = Meta.TreatSkipCost(Data, c); float x = 20 + n++ * 455;
                Ui.Round(t, x, 10, 435, 800, Glass);
                Bust(t, x + 30, 35, 375, 400, Look(c), GradeOf(c), ShortName(c), "", null);
                Ui.Label(t, x + 30, 455, 375, 170, string.Join("\n", c.injuries.Take(3).Select(j => Ui.Tag(Ui.Bad, j.Name))) + (c.injuries.Count > 3 ? "  외 " + (c.injuries.Count - 3) : ""), 27, null, TextAnchor.MiddleCenter);
                if (c.InTreatment)
                {
                    Clock(t, x + 30, 630, 375, 50, () => Names.Time(MetaState.Left(c.treatEnd)) + " 남음", 26, Ui.Accent, TextAnchor.MiddleCenter, true);
                    Ui.Button(t, x + 30, 690, 375, 92, "즉시 완료  " + Ui.Tag(Crystal, cost.ToString()), () => { if (Meta.SkipTreatment(Data, c)) { Save(); HubLog("skip_treatment", c.id, cost); ShowHub("치료시설", ShortName(c) + " 치료 완료"); } }, Ui.Hex(0x2f7f8a), Meta.crystals >= cost, 27).name = "Skip treat " + i;
                }
                else
                {
                    int gold = Meta.TreatCost(Data, c);
                    Ui.Label(t, x + 30, 630, 375, 50, "결손 " + c.Severity + "단계, " + Names.Time(Meta.TreatSeconds(Data, c)), 23, Ui.Dim, TextAnchor.MiddleCenter);
                    Ui.Button(t, x + 30, 690, 375, 92, "치료 맡기기  " + (gold == 0 ? Ui.Tag(Ui.Good, "무료") : Ui.Tag(Meta.gold >= gold ? Ui.Gold : Ui.Bad, "골드 " + gold)), () => { if (Meta.StartTreatment(Data, c)) { Save(); HubLog("treat", c.id, gold); ShowHub("치료시설", "장비는 보관함으로 돌아갔다"); } }, Ui.Primary, Meta.CanTreat(Data, c), 27).name = "Treat " + i;
                }
            }
        }
    }
}
