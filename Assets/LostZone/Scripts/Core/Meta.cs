using System;
using System.Collections.Generic;

namespace LostZone.Core
{
    public enum MentalInjury { Fear, Hallucination, Distrust, Apathy }

    [Serializable]
    public class Injury
    {
        public bool physical;
        public int kind, severity = 1;

        public string Name
        {
            get
            {
                string[] m = { "공포", "환각", "불신", "무기력" };
                return (physical ? Names.Slots[kind] + " 결손" : m[kind]) + " " + severity + "단계";
            }
        }
        public string Describe(GameTuning t)
        {
            if (physical)
                return Names.Slots[kind] + " 장비 사용 불가" + (severity > 1 ? ", 본체 체력 -" + (severity - 1) * t.physicalHpPenaltyPerExtraSeverity : "");
            switch ((MentalInjury)kind)
            {
                case MentalInjury.Fear: return "아군 카드가 " + severity * t.fearSkipPct + "% 확률로 공격하지 못함";
                case MentalInjury.Hallucination: return "아군 카드가 " + severity * t.hallucinationPct + "% 확률로 아군을 공격";
                case MentalInjury.Distrust: return "집결 효과가 " + severity * t.distrustPct + "% 확률로 실패";
                default: return "모든 카드 위력 -" + severity * t.apathyPower + " (최소 1)";
            }
        }
    }

    [Serializable]
    public class CharacterState
    {
        public string id = "", name = "";
        public int level = 1, exp;
        /// <summary>부위별 장비 id. 빈 문자열이면 없음.</summary>
        public string[] equipped = { "", "", "", "", "", "" };
        public List<Injury> injuries = new List<Injury>();
        /// <summary>치료가 끝나는 때(유닉스 초). 0이면 치료 중이 아니다.</summary>
        public long treatEnd;
        /// <summary>예전 세이브의 남은 날. 읽을 때 시간으로 바꾼다.</summary>
        public int treatDaysLeft;
        /// <summary>사망해도 지키는 장비 칸 + 1. 0이면 없음.</summary>
        public int lockedSlot;
        public bool Locked(int slot) { return lockedSlot == slot + 1; }
        public int Severity { get { int n = 0; foreach (var i in injuries) n += i.severity; return n; } }
        /// <summary>승급 단계와 시작 덱(카드 id). 비어 있으면 기본 시작 카드를 쓴다.</summary>
        public int rank;
        public List<string> startDeck = new List<string>();

        public int ExpToNext(GameTuning t) { return t.expPerLevel * level; }
        /// <summary>오른 레벨 수를 돌려준다.</summary>
        public int AddExp(GameTuning t, int amount)
        {
            int before = level;
            exp += amount;
            while (level < t.maxLevel && exp >= ExpToNext(t)) { exp -= ExpToNext(t); level++; }
            if (level >= t.maxLevel) exp = 0;
            return level - before;
        }

        public bool InTreatment { get { return treatEnd > 0; } }
        public bool SlotBlocked(int slot) { return injuries.Exists(i => i.physical && i.kind == slot); }
        public int Mental(MentalInjury m)
        {
            var i = injuries.Find(x => !x.physical && x.kind == (int)m);
            return i == null ? 0 : i.severity;
        }
        public void AddInjury(bool physical, int kind)
        {
            var i = injuries.Find(x => x.physical == physical && x.kind == kind);
            if (i == null) injuries.Add(new Injury { physical = physical, kind = kind });
            else i.severity = Math.Min(3, i.severity + 1);
        }
    }

    /// <summary>스테이지 밖에 남는 것: 장비 보관함, 캐릭터, 해금.</summary>
    [Serializable]
    public partial class MetaState
    {
        public int version = 1, day = 1, unlockedStage, escapes, bossKills, deaths;
        /// <summary>경험치 구슬. 탈출해야 반출된다.</summary>
        public int orbs;
        public List<string> stash = new List<string>();
        public List<CharacterState> characters = new List<CharacterState>();

        public int[] mats = new int[Mats.Count];
        /// <summary>연구 자료</summary>
        public int notes;
        /// <summary>가져왔지만 연구하지 않은 설계도, 연구를 마쳐 제작할 수 있는 장비</summary>
        public List<string> blueprints = new List<string>(), known = new List<string>();
        /// <summary>시설 단계. 순서는 Facility와 같다.</summary>
        public int[] facilities = new int[4];
        /// <summary>진행 중인 연구. 장비 id 또는 "F" + 시설 번호, 없으면 빈 문자열.</summary>
        public string research = "";
        public long researchEnd;
        public int researchDaysLeft; // 예전 세이브
        /// <summary>지금 시각(유닉스 초). 테스트가 바꿔 끼운다.</summary>
        public static Func<long> Clock = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static long Left(long end) { return Math.Max(0, end - Clock()); }
        static int Halves(long end) { return (int)((Left(end) + 1799) / 1800); }
        /// <summary>이미 설명한 키워드와 안내</summary>
        public List<string> seen = new List<string>();

        public static MetaState New(GameData d)
        {
            var m = new MetaState { version = 2, crystals = d.tuning.growth.startCrystals };
            foreach (var c in d.characters) if (c.grade == Grade.Base) m.characters.Add(new CharacterState { id = c.id, name = c.name });
            m.stash.AddRange(d.tuning.startingEquips);
            m.Normalize(d);
            return m;
        }

        /// <summary>예전 세이브에 없던 항목을 채우고, 설정에서 사라진 장비를 정리한다.</summary>
        public void Normalize(GameData d)
        {
            if (mats == null || mats.Length != Mats.Count) Array.Resize(ref mats, Mats.Count);
            if (facilities == null || facilities.Length != d.tuning.facilities.Length) Array.Resize(ref facilities, d.tuning.facilities.Length);
            if (blueprints == null) blueprints = new List<string>();
            if (known == null) known = new List<string>();
            if (research == null) research = "";
            for (int i = 0; i < facilities.Length; i++)
            {
                var cost = d.tuning.facilities[i].cost;
                while (facilities[i] < cost.Length && cost[facilities[i]] == 0) facilities[i]++;
            }
            Predicate<string> gone = id => !d.equips.Exists(q => q.id == Mods.Base(id));
            stash.RemoveAll(gone); blueprints.RemoveAll(gone); known.RemoveAll(gone);
            if (research != "" && research[0] != 'F' && gone(research)) { research = ""; researchEnd = 0; }
            foreach (var c in characters) for (int i = 0; i < 6; i++) if (c.equipped[i] != "" && gone(c.equipped[i])) c.equipped[i] = "";
            foreach (var id in d.tuning.startingEquips) if (!OwnedBlueprints.Contains(id)) known.Add(id);
            if (seen == null) seen = new List<string>();
            // 예전의 하루는 30분으로 친다.
            if (Researching && researchEnd == 0) researchEnd = Clock() + Math.Max(1, researchDaysLeft) * 1800;
            researchDaysLeft = 0;
            foreach (var c in characters) { if (c.treatDaysLeft > 0) c.treatEnd = Clock() + c.treatDaysLeft * 1800; c.treatDaysLeft = 0; }
            NormalizeGrowth(d);
        }

        // ---------- 연구와 제작 ----------
        public bool Researching { get { return research != ""; } }
        /// <summary>가진 설계도, 연구 중인 설계도, 연구를 마친 설계도. 이 장비의 설계도는 다시 나오지 않는다.</summary>
        public HashSet<string> OwnedBlueprints
        {
            get { var s = new HashSet<string>(blueprints); s.UnionWith(known); if (Researching) s.Add(research); return s; }
        }
        public int Level(Facility f) { return facilities[(int)f]; }
        public int Effect(GameData d, Facility f) { return Level(f) * d.tuning.facilities[(int)f].perLevel; }
        static CraftTuning Craft(GameData d, string id) { return d.tuning.craft[d.Equip(id).star - 1]; }
        public bool LabAllows(GameData d, string id) { return Level(Facility.Lab) >= Craft(d, id).lab; }

        public bool CanResearch(GameData d, string id) { return !Researching && blueprints.Contains(id) && LabAllows(d, id) && notes >= Craft(d, id).notes; }
        public bool StartResearch(GameData d, string id)
        {
            if (!CanResearch(d, id)) return false;
            blueprints.Remove(id); notes -= Craft(d, id).notes;
            research = id; researchEnd = Clock() + Craft(d, id).minutes * 60;
            return true;
        }
        /// <summary>다음 단계에 드는 연구 자료. 최고 단계면 0.</summary>
        public int UpgradeCost(GameData d, Facility f) { var c = d.tuning.facilities[(int)f].cost; return Level(f) < c.Length ? c[Level(f)] : 0; }
        public bool CanUpgrade(GameData d, Facility f) { int c = UpgradeCost(d, f); return !Researching && c > 0 && notes >= c && Level(Facility.Lab) >= d.tuning.facilities[(int)f].lab; }
        public bool StartUpgrade(GameData d, Facility f)
        {
            if (!CanUpgrade(d, f)) return false;
            notes -= UpgradeCost(d, f); research = "F" + (int)f; researchEnd = Clock() + UpgradeSeconds(d, f);
            return true;
        }
        public long UpgradeSeconds(GameData d, Facility f) { return (Level(f) + 1) * d.tuning.facilityMinutes * 60; }
        public string ResearchName(GameData d)
        {
            if (!Researching) return "";
            if (research[0] != 'F') return d.Equip(research).name + " 설계도";
            int f = int.Parse(research.Substring(1)); return d.tuning.facilities[f].name + " " + (facilities[f] + 1) + "단계";
        }
        public void FinishResearch()
        {
            if (!Researching) return;
            if (research[0] == 'F') facilities[int.Parse(research.Substring(1))]++; else { known.Add(research); studied++; }
            research = ""; researchEnd = 0;
        }

        public static int[] CraftCost(GameData d, string id)
        {
            var t = Craft(d, id); var line = Mats.Line(d.Equip(id).slot); var cost = new int[Mats.Count];
            for (int g = 0; g < Mats.Grades; g++) cost[Mats.Id(line, g)] = t.mats[g];
            cost[Mats.Core] = t.core; cost[Mats.Lord] = t.lord;
            return cost;
        }
        public bool CanCraft(GameData d, string id) { return known.Contains(id) && LabAllows(d, id) && Mats.Covers(mats, CraftCost(d, id)); }
        public bool CraftEquip(GameData d, string id)
        {
            if (!CanCraft(d, id)) return false;
            var cost = CraftCost(d, id); for (int i = 0; i < Mats.Count; i++) mats[i] -= cost[i];
            stash.Add(id); bestCraft = Math.Max(bestCraft, d.Equip(id).star); Count(QuestKind.Craft);
            return true;
        }
        /// <summary>재료 하나를 같은 계열의 한 단계 낮은 재료로 바꾼다. 일반과 전설 재료는 분해할 수 없다.</summary>
        public bool CanRecycle(int m) { return !Mats.Legend(m) && Mats.Grade(m) > 0 && mats[m] > 0; }
        public bool Recycle(GameData d, int m)
        {
            if (!CanRecycle(m)) return false;
            mats[m]--; mats[m - 1] += d.tuning.recycleCount;
            return true;
        }

        /// <summary>다음 레벨까지 필요한 구슬 수. 최대 레벨이면 0.</summary>
        public int OrbsToNext(GameData d, CharacterState c)
        {
            if (c.level >= d.tuning.maxLevel) return 0;
            int per = Math.Max(1, d.tuning.orbExp);
            return Math.Max(1, (c.ExpToNext(d.tuning) - c.exp + per - 1) / per);
        }
        /// <summary>구슬을 써서 경험치를 올린다. 오른 레벨 수를 돌려준다.</summary>
        public int UseOrbs(GameData d, CharacterState c, int count)
        {
            int up = 0;
            for (int i = 0; i < count && orbs > 0 && c.level < d.tuning.maxLevel; i++) { orbs--; up += c.AddExp(d.tuning, d.tuning.orbExp); }
            return up;
        }

        public bool AnyDeployable { get { return characters.Exists(c => !c.InTreatment); } }

        public bool Equip(GameData d, CharacterState c, string id)
        {
            int s = (int)d.Equip(id).slot;
            if (c.InTreatment || c.SlotBlocked(s) || !stash.Remove(id)) return false;
            Unequip(c, s);
            c.equipped[s] = id;
            return true;
        }
        public void Unequip(CharacterState c, int slot)
        {
            if (c.equipped[slot] != "") stash.Add(c.equipped[slot]);
            c.equipped[slot] = "";
        }

        public long TreatSeconds(GameData d, CharacterState c) { return c.Severity * d.tuning.treatMinutes * 60L * (100 - Effect(d, Facility.Clinic)) / 100; }
        public int TreatCost(GameData d, CharacterState c) { return d.tuning.TreatGold(c.Severity); }
        public bool CanTreat(GameData d, CharacterState c) { return c.injuries.Count > 0 && !c.InTreatment && gold >= TreatCost(d, c); }
        public bool StartTreatment(GameData d, CharacterState c)
        {
            if (!CanTreat(d, c)) return false;
            gold -= TreatCost(d, c);
            for (int s = 0; s < 6; s++) Unequip(c, s);
            c.treatEnd = Clock() + Math.Max(1, TreatSeconds(d, c));
            return true;
        }
        /// <summary>같은 칸을 다시 누르면 풀고, 다른 칸을 누르면 옮긴다.</summary>
        public void ToggleLock(CharacterState c, int slot) { c.lockedSlot = c.Locked(slot) ? 0 : slot + 1; }

        /// <summary>디버그용. 남은 시간과 상관없이 결손을 모두 없앤다.</summary>
        public void FinishTreatment(CharacterState c) { c.treatEnd = 0; c.injuries.Clear(); }

        /// <summary>시간이 다 된 치료와 연구를 끝낸다. 끝난 일을 문장으로 돌려준다.</summary>
        public List<string> Tick(GameData d)
        {
            var l = new List<string>(); long now = Clock();
            if (Researching && researchEnd <= now) { l.Add(ResearchName(d) + " 연구 완료"); FinishResearch(); }
            foreach (var c in characters) if (c.InTreatment && c.treatEnd <= now) { FinishTreatment(c); l.Add(c.name + " 치료 완료"); }
            return l;
        }
        /// <summary>디버그용. 남은 시간을 줄인다.</summary>
        public void Hurry(long sec) { if (Researching) researchEnd -= sec; foreach (var c in characters) if (c.InTreatment) c.treatEnd = Math.Max(1, c.treatEnd - sec); }
    }
}
