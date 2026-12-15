using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    /// <summary>거점 시설. 거점(본부) 레벨이 다른 시설의 최대 레벨이다.</summary>
    public enum Facility { Base, Lab, Workshop, ModShop, Explore }

    /// <summary>시설 하나의 이름과 업그레이드 재료 계열.</summary>
    [Serializable]
    public class FacilityTuning
    {
        public string name = "", text = "";
        /// <summary>업그레이드 골드: gold x (다음 레벨 - 1)^2 + gold</summary>
        public int gold = 100;
        /// <summary>업그레이드에 드는 두 재료 계열</summary>
        public MatLine lineA, lineB;
    }

    /// <summary>시설 레벨에 따른 효과와 업그레이드 조건. 배열은 "이 레벨부터"를 뜻한다.</summary>
    [Serializable]
    public class BaseTuning
    {
        public int maxLevel = 10;
        /// <summary>거점을 이 레벨로 올리는 데 필요한 계정 레벨(1레벨부터)</summary>
        public int[] baseAccount = { 1, 3, 6, 10, 14, 18, 23, 28, 34, 40 };
        /// <summary>랭크마다 연구(연구소)와 제작(제작소)에 필요한 시설 레벨</summary>
        public int[] rankLevel = { 1, 2, 3, 5, 7, 9 };
        /// <summary>1레벨 위로 한 레벨마다 줄어드는 연구, 제작 시간(%)</summary>
        public int timeCutPct = 5;
        public int[] labSlots = { 1, 4, 8 }, craftSlots = { 1, 3, 6, 9 }, modSlots = { 1, 3, 5 }, modCut = { 2, 4, 6, 8, 10 }, exploreSlots = { 1, 3, 5, 7, 9 };
        public int[] rerolls = { 2, 5, 8 }, mend = { 3, 6, 9 };
        /// <summary>1레벨 위로 한 레벨마다 늘어나는 탐사 보상(%)</summary>
        public int exploreBonusPct = 5;
        /// <summary>장비 랭크마다 제작 시간(초)</summary>
        public int[] craftSeconds = { 30, 180, 600, 1800, 3600, 7200 };
        /// <summary>제작 즉시 완료: 남은 10분마다 크리스탈</summary>
        public int craftSkip = 5;
    }

    /// <summary>진행 중인 연구나 제작 하나.</summary>
    [Serializable]
    public class Job { public string id = ""; public long end; }

    /// <summary>탐사에 나간 영웅 하나.</summary>
    [Serializable]
    public class Expedition { public string who = ""; public int hours; public long end; }

    /// <summary>탐사 스킬. 보상 종류 하나를 늘린다.</summary>
    public class ExploreSkill { public string id, name, text; }

    /// <summary>탐사에서 가져온 것.</summary>
    public class ExploreLoot
    {
        public int gold, orbs, notes;
        public int[] mats = new int[Mats.Count];
        public List<string> gifts = new List<string>();
        public string blueprint, learned, module;
    }

    /// <summary>시설 효과 계산과 탐사 규칙.</summary>
    public static class Buildings
    {
        public static readonly string[] Names = { "거점", "연구소", "제작소", "개조소", "탐사소" };
        static int Count(int[] from, int lv) { return from.Count(x => lv >= x); }

        public static int RankFor(BaseTuning t, int lv) { return Count(t.rankLevel, lv); }
        public static int LabSlots(BaseTuning t, int lv) { return Count(t.labSlots, lv); }
        public static int CraftSlots(BaseTuning t, int lv) { return Count(t.craftSlots, lv); }
        public static int ModSlots(BaseTuning t, int lv) { return Count(t.modSlots, lv); }
        public static int ModCut(BaseTuning t, int lv) { return Count(t.modCut, lv); }
        public static int ExploreSlots(BaseTuning t, int lv) { return Count(t.exploreSlots, lv); }
        public static int Rerolls(BaseTuning t, int lv) { return Count(t.rerolls, lv); }
        public static int Mend(BaseTuning t, int lv) { return Count(t.mend, lv); }
        public static int TimeCut(BaseTuning t, int lv) { return Math.Max(0, lv - 1) * t.timeCutPct; }
        public static int ExploreBonus(BaseTuning t, int lv) { return Math.Max(0, lv - 1) * t.exploreBonusPct; }

        /// <summary>그 레벨의 효과를 줄마다 쓴다.</summary>
        public static List<string> Effects(BaseTuning t, Facility f, int lv)
        {
            switch (f)
            {
                case Facility.Base: return new List<string> { "다른 시설 최대 레벨 " + lv, "출전마다 보상 다시 뽑기 " + Rerolls(t, lv) + "번", "전투 승리마다 카드 내구도 회복 " + Mend(t, lv) };
                case Facility.Lab: return new List<string> { RankFor(t, lv) + "랭크 설계도까지 연구", "동시 연구 " + LabSlots(t, lv) + "개", "연구 시간 -" + TimeCut(t, lv) + "%" };
                case Facility.Workshop: return new List<string> { RankFor(t, lv) + "랭크 장비까지 제작", "동시 제작 " + CraftSlots(t, lv) + "개", "제작 시간 -" + TimeCut(t, lv) + "%" };
                case Facility.ModShop: return new List<string> { "장비마다 강화 " + ModSlots(t, lv) + "번", "강화 재료 -" + ModCut(t, lv) + "개" };
                default: return new List<string> { "동시 탐사 " + ExploreSlots(t, lv) + "명", "탐사 보상 +" + ExploreBonus(t, lv) + "%" };
            }
        }

        // ---------- 탐사 ----------
        public static readonly int[] Hours = { 1, 5, 10 };
        /// <summary>시간이 길수록 시간당 효율이 좋다(%).</summary>
        public static int Efficiency(int hours) { return hours >= 10 ? 120 : hours >= 5 ? 110 : 100; }
        public const int GoldPerHour = 30, MatsPerHour = 2;
        /// <summary>탐사 누적 시간이 이만큼 되면 스킬을 하나씩 익힌다.</summary>
        public static readonly int[] LearnHours = { 10, 30, 60 };
        public const int MaxSkills = 3;

        public static readonly List<ExploreSkill> Skills = new List<ExploreSkill>
        {
            new ExploreSkill { id = "X1", name = "채집", text = "재료 +50%" },
            new ExploreSkill { id = "X2", name = "수색", text = "골드 +50%" },
            new ExploreSkill { id = "X3", name = "사냥", text = "경험치 구슬 +50%" },
            new ExploreSkill { id = "X4", name = "고고학", text = "연구 자료를 두 배로" },
            new ExploreSkill { id = "X5", name = "요리 솜씨", text = "5시간마다 음식 선물 하나" },
            new ExploreSkill { id = "X6", name = "보물 감각", text = "설계도 확률 두 배, 5시간부터" },
        };
        public static ExploreSkill Skill(string id) { return Skills.Find(s => s.id == id); }
        /// <summary>캐릭터마다 스킬을 익히는 순서. 앞의 것부터 타고난다.</summary>
        static readonly Dictionary<string, string[]> order = new Dictionary<string, string[]>
        {
            { "H1", new[] { "X2", "X1", "X3" } }, { "H2", new[] { "X1", "X4", "X2" } }, { "H3", new[] { "X3", "X6", "X1" } },
            { "H4", new[] { "X5", "X2", "X4" } }, { "H5", new[] { "X4", "X3", "X6" } }, { "H6", new[] { "X6", "X5", "X1" } },
            { "H7", new[] { "X3", "X1", "X5" } }, { "H8", new[] { "X2", "X6", "X4" } }, { "H9", new[] { "X5", "X4", "X3" } },
        };
        /// <summary>등급이 낮을수록 타고난 탐사 스킬이 많다.</summary>
        public static int Innate(Grade g) { return g == Grade.Base ? 2 : g == Grade.R ? 1 : 0; }
        public static string[] Order(string id) { return order.TryGetValue(id, out var o) ? o : new[] { "X1", "X2", "X3" }; }
        public static int Learned(int hours) { return LearnHours.Count(h => hours >= h); }
        public static List<string> SkillsOf(GameData d, CharacterState c)
        {
            var def = d.characters.Find(x => x.id == c.id); int n = Math.Min(MaxSkills, Innate(def?.grade ?? Grade.SSR) + Learned(c.exploreHours));
            return Order(c.id).Take(n).ToList();
        }
        /// <summary>다음 스킬을 익히는 누적 시간. 다 익혔으면 0.</summary>
        public static int NextLearn(GameData d, CharacterState c)
        {
            if (SkillsOf(d, c).Count >= MaxSkills) return 0;
            return LearnHours.FirstOrDefault(h => c.exploreHours < h);
        }

        /// <summary>탐사 재료 등급: 열린 가장 깊은 스테이지의 드롭 랭크를 따른다.</summary>
        public static int MatGrade(GameData d, MetaState m)
        {
            var st = d.tuning.stages[Math.Min(m.unlockedStage, d.tuning.stages.Count - 1)];
            return Math.Min(Mats.Grades - 1, Math.Max(0, st.gearRank - 1) / 2);
        }
        /// <summary>정해진 양(골드, 재료 개수, 구슬, 연구 자료). 확률로 나오는 선물과 설계도는 빼고.</summary>
        public static (int gold, int mats, int orbs, int notes) Expect(GameData d, MetaState m, CharacterState c, int hours)
        {
            var sk = SkillsOf(d, c); int pct = Efficiency(hours) + ExploreBonus(d.tuning.buildings, m.Level(Facility.Explore));
            int gold = GoldPerHour * hours * pct / 100, mats = MatsPerHour * hours * pct / 100, orbs = Math.Max(1, hours / 2) * pct / 100, notes = hours / 5;
            if (sk.Contains("X1")) mats = mats * 3 / 2;
            if (sk.Contains("X2")) gold = gold * 3 / 2;
            if (sk.Contains("X3")) orbs = orbs * 3 / 2;
            if (sk.Contains("X4")) notes = Math.Max(1, notes * 2);
            return (gold, mats, orbs, notes);
        }
        /// <summary>설계도 확률(%)</summary>
        public static int BlueprintChance(GameData d, CharacterState c, int hours)
        {
            bool eye = SkillsOf(d, c).Contains("X6");
            return hours >= 10 ? (eye ? 60 : 30) : hours >= 5 && eye ? 20 : 0;
        }
    }

    public partial class MetaState
    {
        // ---------- 시설 레벨과 업그레이드 ----------
        public int Level(Facility f) { return Math.Max(1, facilities[(int)f]); }
        public int MaxLevel(GameData d, Facility f) { return f == Facility.Base ? d.tuning.buildings.maxLevel : Level(Facility.Base); }
        BaseTuning B(GameData d) { return d.tuning.buildings; }
        public int BuildGold(GameData d, Facility f) { int to = Level(f) + 1; return d.tuning.facilities[(int)f].gold * ((to - 1) * (to - 1) + 1); }
        /// <summary>다음 레벨에 드는 재료. 두 계열의 같은 등급, 9레벨부터 심층 핵.</summary>
        public int[] BuildMats(GameData d, Facility f)
        {
            int to = Level(f) + 1, grade = Math.Min(Mats.Grades - 1, Math.Max(0, (to - 2) / 2)), n = 3 + to; var t = d.tuning.facilities[(int)f]; var cost = new int[Mats.Count];
            cost[Mats.Id(t.lineA, grade)] += n; cost[Mats.Id(t.lineB, grade)] += n;
            if (to >= 9) cost[Mats.Core] += to - 8;
            return cost;
        }
        /// <summary>올릴 수 없는 까닭. 올릴 수 있으면 빈 문자열.</summary>
        public string BuildBlock(GameData d, Facility f)
        {
            int lv = Level(f);
            if (lv >= MaxLevel(d, f)) return f == Facility.Base ? "최고 레벨" : "거점 레벨 " + (lv + 1) + " 필요";
            if (f == Facility.Base && accountLevel < B(d).baseAccount[lv]) return "계정 레벨 " + B(d).baseAccount[lv] + " 필요";
            if (gold < BuildGold(d, f)) return "골드 부족";
            if (!Mats.Covers(mats, BuildMats(d, f))) return "재료 부족";
            return "";
        }
        public bool CanBuild(GameData d, Facility f) { return BuildBlock(d, f) == ""; }
        public bool Build(GameData d, Facility f)
        {
            if (!CanBuild(d, f)) return false;
            gold -= BuildGold(d, f); var cost = BuildMats(d, f); for (int i = 0; i < Mats.Count; i++) mats[i] -= cost[i];
            facilities[(int)f] = Level(f) + 1; return true;
        }

        // ---------- 연구와 제작 대기열 ----------
        public List<Job> labJobs = new List<Job>(), craftJobs = new List<Job>();
        public bool Researching { get { return labJobs.Count > 0; } }
        public int LabSlots(GameData d) { return Buildings.LabSlots(B(d), Level(Facility.Lab)); }
        public int CraftSlots(GameData d) { return Buildings.CraftSlots(B(d), Level(Facility.Workshop)); }
        public bool LabFree(GameData d) { return labJobs.Count < LabSlots(d); }
        public bool CraftFree(GameData d) { return craftJobs.Count < CraftSlots(d); }
        public bool LabAllows(GameData d, string id) { return d.Equip(id).star <= Buildings.RankFor(B(d), Level(Facility.Lab)); }
        public bool CraftAllows(GameData d, string id) { return d.Equip(id).star <= Buildings.RankFor(B(d), Level(Facility.Workshop)); }
        public long ResearchSeconds(GameData d, string id) { return Cut(d.tuning.craft[d.Equip(id).star - 1].minutes * 60L, Buildings.TimeCut(B(d), Level(Facility.Lab))); }
        public long CraftSeconds(GameData d, string id) { var s = B(d).craftSeconds; return Cut(s[Math.Min(s.Length, d.Equip(id).star) - 1], Buildings.TimeCut(B(d), Level(Facility.Workshop))); }
        static long Cut(long sec, int pct) { return Math.Max(1, sec * (100 - pct) / 100); }
        public static int SkipCost(long end, int per, long unit) { return (int)((Left(end) + unit - 1) / unit) * per; }
        public int ResearchSkipCost(GameData d, Job j) { return SkipCost(j.end, d.tuning.growth.researchSkip, 1800); }
        public int CraftSkipCost(GameData d, Job j) { return SkipCost(j.end, B(d).craftSkip, 600); }
        public bool SkipResearch(GameData d, Job j) { if (!labJobs.Contains(j) || !Spend(ResearchSkipCost(d, j))) return false; FinishResearch(j); return true; }
        public bool SkipCraft(GameData d, Job j) { if (!craftJobs.Contains(j) || !Spend(CraftSkipCost(d, j))) return false; FinishCraft(d, j); return true; }
        public void FinishResearch(Job j) { if (labJobs.Remove(j)) { known.Add(j.id); studied++; } }
        /// <summary>다 만든 장비는 접두사가 붙어 보관함에 들어간다.</summary>
        public void FinishCraft(GameData d, Job j) { if (craftJobs.Remove(j)) stash.Add(Gear.Roll(d, j.id, GearRng)); }
        /// <summary>디버그용. 진행 중인 연구와 제작을 모두 끝낸다.</summary>
        public void FinishAll(GameData d) { foreach (var j in labJobs.ToList()) FinishResearch(j); foreach (var j in craftJobs.ToList()) FinishCraft(d, j); foreach (var e in expeditions) e.end = Math.Min(e.end, Clock()); }

        // ---------- 탐사 ----------
        public List<Expedition> expeditions = new List<Expedition>();
        public Expedition ExpeditionOf(CharacterState c) { return expeditions.Find(e => e.who == c.id); }
        public bool Exploring(CharacterState c) { return ExpeditionOf(c) != null; }
        public int ExploreSlots(GameData d) { return Buildings.ExploreSlots(B(d), Level(Facility.Explore)); }
        public bool CanExplore(GameData d, CharacterState c, int hours) { return expeditions.Count < ExploreSlots(d) && !Exploring(c) && Array.IndexOf(Buildings.Hours, hours) >= 0 && characters.Contains(c); }
        public bool Send(GameData d, CharacterState c, int hours)
        {
            if (!CanExplore(d, c, hours)) return false;
            expeditions.Add(new Expedition { who = c.id, hours = hours, end = Clock() + hours * 3600L });
            guests.Remove(c.id);
            return true;
        }
        public static bool Back(Expedition e) { return Clock() >= e.end; }
        /// <summary>돌아온 영웅의 보상을 받는다. 아직이면 null.</summary>
        public ExploreLoot Collect(GameData d, Expedition e, Rng rng)
        {
            if (!expeditions.Contains(e) || !Back(e)) return null;
            var c = Owned(e.who); expeditions.Remove(e); if (c == null) return null;
            var o = new ExploreLoot(); var (g, n, orb, note) = Buildings.Expect(d, this, c, e.hours); var sk = Buildings.SkillsOf(d, c);
            int grade = Buildings.MatGrade(d, this);
            o.gold = g; o.orbs = orb; o.notes = note;
            for (int i = 0; i < n; i++) o.mats[Mats.Id((MatLine)rng.Next(4), i % 3 == 2 && grade < Mats.Grades - 1 ? grade + 1 : grade)]++;
            var items = Relations.Gifts.Where(x => !x.food).ToList(); var foods = Relations.Gifts.Where(x => x.food).OrderBy(x => x.star).ToList();
            for (int i = 0; i < e.hours / 5; i++)
            {
                if (rng.Chance(50)) o.gifts.Add(rng.Pick(items).id);
                if (sk.Contains("X5")) o.gifts.Add(foods[Math.Min(foods.Count - 1, rng.Next(Math.Min(foods.Count, 2 + grade)))].id);
            }
            if (rng.Chance(Buildings.BlueprintChance(d, c, e.hours)))
            {
                var owned = OwnedBlueprints; int rank = d.tuning.stages[Math.Min(unlockedStage, d.tuning.stages.Count - 1)].gearRank;
                var pool = d.equips.Where(q => !owned.Contains(q.id) && q.star <= rank).ToList();
                if (pool.Count > 0) o.blueprint = rng.Pick(pool).id; else o.notes += 2;
            }
            if (e.hours >= 5 && rng.Chance(e.hours * 4)) o.module = Gear.RollModule(d.tuning.stages[Math.Min(unlockedStage, d.tuning.stages.Count - 1)].gearRank, rng);
            if (o.module != null) modules.Add(o.module);
            gold += o.gold; orbs += o.orbs; notes += o.notes; Mats.Add(mats, o.mats);
            foreach (var id in o.gifts) AddGift(id);
            if (o.blueprint != null) blueprints.Add(o.blueprint);
            int before = Buildings.SkillsOf(d, c).Count; c.exploreHours += e.hours; c.explores++;
            var after = Buildings.SkillsOf(d, c); if (after.Count > before) o.learned = after[after.Count - 1];
            return o;
        }
    }
}
