using System;
using System.Collections.Generic;
using System.Linq;
using LostZone.Core;
using UnityEngine;

namespace LostZone.Game
{
    /// <summary>거점 시설: 제작, 개조, 창고, 연구소. 목록을 보여 주고 자세한 내용은 팝업에 둔다.</summary>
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

        // ---------- 시설 공통: 업그레이드 버튼과 진행 중인 일 ----------
        /// <summary>왼쪽 아래 업그레이드 버튼</summary>
        void UpgradeButton(Transform p, Facility f)
        {
            Ui.Button(p, 40, 930, 260, 120, Buildings.Names[(int)f] + "  Lv." + Meta.Level(f) + "\n<size=21>업그레이드</size>", () => ShowBuild(f), Glass, true, 27).name = "Upgrade";
            if (Meta.CanBuild(Data, f)) Red(p, 282, 945);
        }
        /// <summary>아래쪽 띠: 진행 중인 연구나 제작과 빈 자리</summary>
        void JobBar(Transform p, List<Job> jobs, int slots, bool lab)
        {
            float w = 1520f / Mathf.Max(1, slots);
            for (int i = 0; i < slots; i++)
            {
                float x = 340 + i * w;
                if (i >= jobs.Count) { Ui.Round(p, x, 955, w - 10, 100, new Color(1, 1, 1, 0.04f)); Ui.Label(p, x, 955, w - 10, 100, lab ? "연구 자리 비어 있음" : "제작 자리 비어 있음", 21, Ui.Dim, TextAnchor.MiddleCenter); continue; }
                var j = jobs[i]; string name = Data.Equip(j.id).name; int cost = lab ? Meta.ResearchSkipCost(Data, j) : Meta.CraftSkipCost(Data, j);
                Ui.Round(p, x, 955, w - 10, 100, Ui.Hex(lab ? 0x24405a : 0x4a3a24));
                Item(p, x + 10, 967, 76, "e" + j.id);
                Clock(p, x + 96, 958, w - 275, 94, () => name + "\n" + Ui.Tag(Ui.Accent, Names.Time(MetaState.Left(j.end)) + " 남음"), 19, null, TextAnchor.MiddleLeft);
                Ui.Button(p, x + w - 175, 972, 155, 66, "즉시 " + Ui.Tag(Crystal, cost.ToString()), () =>
                {
                    if (!(lab ? Meta.SkipResearch(Data, j) : Meta.SkipCraft(Data, j))) return;
                    Save(); HubLog(lab ? "skip_research" : "skip_craft", name, cost); ShowHub(Tab, name + (lab ? " 연구 완료" : " 제작 완료"));
                }, Ui.Hex(0x2f7f8a), Meta.crystals >= cost, 21).name = (lab ? "Skip research " : "Skip craft ") + i;
            }
        }
        string NeedLevel(Facility f, int star) { return Buildings.Names[(int)f] + " Lv." + Data.tuning.buildings.rankLevel[star - 1] + " 필요"; }

        // ---------- 제작 ----------
        void CraftPage(Transform p)
        {
            Side(p, "craft", "1랭크", "2랭크", "3랭크", "4랭크", "5랭크", "6랭크");
            int star = View("craft") + 1, i = 0;
            var l = Data.equips.Where(e => e.star == star).OrderBy(e => e.slot).ToList(); var t = GearGrid(p, "craft", 335, l.Count, 810);
            foreach (var e0 in l)
            {
                var e = e0; bool known = Meta.known.Contains(e.id), held = Meta.OwnedBlueprints.Contains(e.id), mats = Mats.Covers(Meta.mats, MetaState.CraftCost(Data, e.id));
                string state = !known ? held ? Ui.Tag(Ui.Accent, "연구 필요") : "설계도 없음" : !Meta.CraftAllows(Data, e.id) ? Ui.Tag(Ui.Bad, NeedLevel(Facility.Workshop, e.star)) : mats ? Ui.Tag(Ui.Good, "제작 가능") : "재료 부족";
                GearTile(t, i++, held ? "e" + e.id : "", held ? e.name : "???", state, () => ShowCraft(e), known).name = "Recipe " + e.id;
            }
            JobBar(p, Meta.craftJobs, Meta.CraftSlots(Data), false);
            UpgradeButton(p, Facility.Workshop);
        }

        void ShowCraft(EquipDef e)
        {
            var cost = MetaState.CraftCost(Data, e.id); var r = Popup("제작", 900, 760);
            Item(r, 60, 110, 170, "e" + e.id);
            Ui.Label(r, 260, 105, 600, 180, Ui.Rank(e.star) + "\n<b><size=36>" + e.name + "</size></b>\n" + e.Describe(), 24);
            Cost(r, 450, 320, Enumerable.Range(0, Mats.Count).Where(m => cost[m] > 0).Select(m => (m, cost[m])));
            Ui.Label(r, 60, 520, 780, 50, "제작 시간 " + Ui.Tag(Ui.Accent, Names.Time(Meta.CraftSeconds(Data, e.id))), 26, null, TextAnchor.MiddleCenter);
            string label = !Meta.CraftAllows(Data, e.id) ? NeedLevel(Facility.Workshop, e.star) : !Meta.CraftFree(Data) ? "제작 자리가 없다" : "제작한다";
            Ui.Button(r, 250, 610, 400, 100, label, () => { if (Meta.CraftEquip(Data, e.id)) { Save(); ShowHub("제작", e.name + " 제작 시작"); } }, Ui.Primary, Meta.CanCraft(Data, e.id), 30).name = "Craft";
        }

        // ---------- 개조 ----------
        void ModPage(Transform p)
        {
            Side(p, "mod", "장비");
            // 보관함(null)과 캐릭터가 장착한 장비. 같은 것은 묶는다.
            var all = Meta.stash.Select(k => (owner: (CharacterState)null, key: k)).Concat(Meta.characters.SelectMany(c => c.equipped.Where(k => k != "").Select(k => (owner: c, key: k)))).GroupBy(x => x).OrderByDescending(g => Data.Equip(g.Key.key).star).ToList();
            int i = 0; var t = GearGrid(p, "mod", 335, all.Count);
            foreach (var g in all)
            {
                var it = g.Key; var e = Data.Equip(it.key);
                GearTile(t, i, "e" + it.key, e.name, (Gear.Sockets(e) > 0 ? "모듈 " + Gear.Modules(it.key).Count + "/" + Gear.Sockets(e) + "   " : "") + (it.owner == null ? "보관함" + (g.Count() > 1 ? " " + g.Count() + "개" : "") : ShortName(it.owner) + " 장착 중"), () => { views["modtab"] = 0; ShowMod(it.owner, it.key); }).name = "Mod item " + i; i++;
            }
            if (i == 0) Ui.Label(p, 360, 300, 1500, 300, "개조할 장비가 없다", 34, Ui.Dim, TextAnchor.MiddleCenter);
            UpgradeButton(p, Facility.ModShop);
        }

        static readonly string[] ModTabs = { "강화", "모듈", "접두사" };
        void ShowMod(CharacterState owner, string key)
        {
            var e = Data.Equip(key); var r = Popup("개조소", 1000, 820); int tab = View("modtab");
            Item(r, 50, 100, 150, "e" + key);
            Ui.Label(r, 225, 95, 560, 160, Ui.Rank(e.star) + "  " + Ui.Tag(Ui.Dim, Names.Slots[(int)e.slot]) + "\n<b><size=32>" + e.name + "</size></b>\n<size=21>" + e.Describe() + "</size>", 23);
            SocketDots(r, 225, 258, 30, key);
            for (int i = 0; i < ModTabs.Length; i++)
            {
                int k = i; Ui.Button(r, 50 + i * 305, 305, 290, 66, ModTabs[i], () => { views["modtab"] = k; ShowMod(owner, key); }, tab == i ? Ui.Primary : Glass, true, 26).name = "Mod tab " + i;
            }
            Action<string, string> done = (to, msg) => { Save(); ShowHub("개조", msg); ShowMod(owner, to); };
            if (tab == 1)
            {
                // 모듈: 칸마다 끼운 것과 빼기, 아래에 가진 모듈
                var l = Gear.Modules(key); int n = Gear.Sockets(e), cost = Meta.UnsocketCost(Data, key);
                if (n == 0) { Ui.Label(r, 50, 400, 900, 120, "이 장비에는 모듈 칸이 없다", 27, Ui.Dim, TextAnchor.MiddleCenter); return; }
                for (int i = 0; i < n; i++)
                {
                    int k = i; float x = 50 + i * 305;
                    Ui.Round(r, x, 390, 290, 150, Ui.Panel);
                    if (i >= l.Count) { Ui.Label(r, x, 390, 290, 150, "빈 칸", 26, Ui.Dim, TextAnchor.MiddleCenter); continue; }
                    var md = Gear.Module(l[i]); Item(r, x + 10, 400, 80, "x" + l[i]);
                    Ui.Label(r, x + 98, 395, 185, 80, md.name + "\n" + Ui.Tag(Ui.Dim, Gear.Describe(md)), 18);
                    Ui.Button(r, x + 98, 478, 180, 52, "빼기 " + Ui.Tag(Ui.Gold, cost.ToString()), () => { var to = Meta.Unsocket(Data, owner, key, k); if (to != null) done(to, md.name + "을(를) 뺐다"); }, Glass, Meta.gold >= cost, 20).name = "Unsocket " + i;
                }
                var bag = Meta.modules.GroupBy(x => x).OrderBy(g => g.Key[1]).ThenByDescending(g => g.Key[2]).ToList();
                Ui.Label(r, 50, 555, 900, 40, "가진 모듈 " + Meta.modules.Count + "개" + (l.Count >= n ? Ui.Tag(Ui.Bad, "   빈 칸이 없다") : ""), 22, Ui.Dim);
                for (int i = 0; i < bag.Count && i < 14; i++)
                {
                    var id = bag[i].Key; float x = 50 + i % 7 * 130, y = 600 + i / 7 * 105;
                    Ui.Button(r, x, y, 120, 98, "", () => { var to = Meta.Socket(Data, owner, key, id); if (to != null) done(to, Gear.Module(id).name + " 장착"); }, Glass, Meta.CanSocket(Data, key, id)).name = "Socket " + id;
                    Item(r, x + 22, y + 6, 76, "x" + id, bag[i].Count());
                    Ui.Label(r, x, y + 76, 120, 22, Gear.Describe(Gear.Module(id)), 14, Ui.Dim, TextAnchor.MiddleCenter);
                }
                if (bag.Count == 0) Ui.Label(r, 50, 610, 900, 120, "모듈은 위험, 절망, 보스 전투와 5시간 이상 탐사에서 얻는다", 23, Ui.Dim, TextAnchor.MiddleCenter);
                return;
            }
            if (tab == 2)
            {
                // 접두사: 지금 접두사와 이 부위에서 나올 수 있는 것, 재련
                var now = Gear.PrefixOf(Gear.Prefix(key)); int cost = Meta.ReforgeCost(Data, key); var pool = Gear.PoolFor(e.slot); int total = pool.Sum(x => x.weight) + Gear.NoPrefixWeight;
                Ui.Label(r, 50, 390, 900, 44, "지금 " + (now == null ? Ui.Tag(Ui.Dim, "접두사 없음") : "<b>" + now.name + "</b>  " + Gear.Describe(now, e.star)), 25, null);
                for (int i = 0; i < pool.Count; i++)
                {
                    var q = pool[i]; bool bad = q.hp + q.dur + q.pow * 2 < 0;
                    Ui.Label(r, 70, 440 + i * 44, 860, 44, (bad ? Ui.Tag(Ui.Bad, q.name) : Ui.Tag(Ui.Good, q.name)) + "  " + Gear.Describe(q, e.star) + Ui.Tag(Ui.Dim, "   " + q.weight * 100 / total + "%"), 21, null);
                }
                Ui.Label(r, 70, 440 + pool.Count * 44, 860, 44, Ui.Tag(Ui.Dim, "접두사 없음   " + Gear.NoPrefixWeight * 100 / total + "%"), 21, null);
                Ui.Button(r, 300, 715, 400, 85, "재련  " + Ui.Tag(Ui.Gold, cost.ToString()), () =>
                {
                    var to = Meta.Reforge(Data, owner, key, hubRng); if (to == null) return;
                    var np = Gear.PrefixOf(Gear.Prefix(to)); done(to, np == null ? "접두사가 사라졌다" : "접두사: " + np.name);
                }, Ui.Hex(0x8a6238), Meta.gold >= cost, 28).name = "Reforge";
                return;
            }
            int doneN = Mods.Of(key).Length, bench = Meta.ModSlots(Data);
            Ui.Label(r, 50, 385, 900, 44, "강화 " + doneN + " / " + bench + Ui.Tag(Ui.Dim, "   개조소 레벨이 오르면 더 강화할 수 있다"), 24, null);
            Meta.ModPrice(Data, key, out int mat, out int count);
            if (doneN < bench) Cost(r, 500, 440, new[] { (mat, count) });
            else Ui.Label(r, 50, 450, 900, 120, doneN >= Mods.All.Length ? "모든 강화를 마쳤다" : "개조소를 올리면 또 강화할 수 있다", 25, Ui.Dim, TextAnchor.MiddleCenter);
            for (int i = 0; i < Mods.All.Length; i++)
            {
                char m = Mods.All[i]; bool has = Mods.Of(key).IndexOf(m) >= 0, star = m == 'P' && e.star < G.modPowerStar;
                Ui.Button(r, 50 + i * 305, 665, 290, 125, Mods.Name(Data.tuning, m) + (has ? "\n<size=20>적용됨</size>" : star ? "\n<size=20>" + G.modPowerStar + "랭크부터</size>" : ""), () =>
                {
                    if (!Meta.Mod(Data, owner, key, m)) return;
                    string to = Mods.Add(key, m); done(to, Data.Equip(to).name + " 강화 완료");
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
            string use = Mats.Legend(m) ? "4랭크 이상 장비 제작" : Enumerable.Range(0, 6).Where(s => Mats.Line((EquipSlot)s) == (MatLine)(m / Mats.Grades)).Select(s => Names.Slots[s]).Aggregate((a, b) => a + ", " + b) + " 장비 제작";
            Ui.Label(r, 260, 110, 400, 170, Ui.Tag(GradeColors[Mats.Grade(m)], Mats.GradeName(m)) + " 재료\n" + use, 26);
            if (!can) return;
            Ui.Label(r, 40, 330, 620, 60, "1개를 분해하면 " + MatName(m - 1) + " " + Data.tuning.recycleCount + "개", 25, null, TextAnchor.MiddleCenter);
            Ui.Button(r, 170, 440, 360, 100, "분해", () => { if (Meta.Recycle(Data, m)) { Save(); ShowHub("창고", Mats.Name(m - 1) + " +" + Data.tuning.recycleCount); if (Meta.mats[m] > 0) ShowMat(m); } }, Ui.Hex(0x8a6238), true, 32).name = "Recycle";
        }

        // ---------- 연구소 ----------
        void LabPage(Transform p)
        {
            Side(p, "lab", "설계도");
            var l = Meta.blueprints.OrderBy(b => Data.Equip(b).star).ToList(); int i = 0; var t = GearGrid(p, "bp", 335, l.Count, 810);
            foreach (var id0 in l)
            {
                var id = id0; var e = Data.Equip(id);
                GearTile(t, i++, "e" + id, e.name, Meta.LabAllows(Data, id) ? Ui.Rank(e.star) : Ui.Tag(Ui.Bad, NeedLevel(Facility.Lab, e.star)), () => ShowStudy(id)).name = "Research " + id;
            }
            if (i == 0) Ui.Label(p, 340, 300, 1500, 300, "가져온 설계도가 없다", 34, Ui.Dim, TextAnchor.MiddleCenter);
            JobBar(p, Meta.labJobs, Meta.LabSlots(Data), true);
            UpgradeButton(p, Facility.Lab);
        }

        void ShowStudy(string id)
        {
            var e = Data.Equip(id); var t = Data.tuning.craft[e.star - 1]; var r = Popup("설계도 연구", 800, 600);
            Item(r, 50, 110, 170, "e" + id); Ui.Label(r, 250, 105, 520, 180, Ui.Rank(e.star) + "\n<b><size=36>" + e.name + "</size></b>\n" + e.Describe(), 23);
            Glyph(r, 250, 385, 56, "notes"); Ui.Label(r, 290, 350, 200, 70, Ui.Tag(Meta.notes >= t.notes ? Ui.Good : Ui.Bad, Meta.notes.ToString()) + " / " + t.notes, 30);
            Ui.Label(r, 500, 350, 260, 70, Names.Time(Meta.ResearchSeconds(Data, id)), 30);
            string label = !Meta.LabAllows(Data, id) ? NeedLevel(Facility.Lab, e.star) : !Meta.LabFree(Data) ? "연구 자리가 없다" : "연구한다";
            Ui.Button(r, 200, 460, 400, 100, label, () => { if (Meta.StartResearch(Data, id)) { Save(); ShowHub("연구소", e.name + " 연구 시작"); } }, Ui.Primary, Meta.CanResearch(Data, id), 30).name = "Study";
        }
    }
}
