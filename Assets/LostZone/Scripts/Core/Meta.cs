using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    [Serializable]
    public class CharacterState
    {
        public string id = "", name = "";
        public int level = 1, exp;
        /// <summary>부위별 장비 id. 빈 문자열이면 없음.</summary>
        public string[] equipped = { "", "", "", "", "", "" };
        /// <summary>사망해도 지키는 장비 칸 + 1. 0이면 없음.</summary>
        public int lockedSlot;
        public bool Locked(int slot) { return lockedSlot == slot + 1; }
        /// <summary>승급 단계와 시작 덱(카드 id). 비어 있으면 기본 시작 카드를 쓴다.</summary>
        public int rank;
        public List<string> startDeck = new List<string>();
        /// <summary>이 캐릭터만 쓰는 승급 코인. 중복으로 뽑거나 보스를 잡으면 얻는다.</summary>
        public int coins;
        /// <summary>장비 랭크. 이 랭크의 장비만 낄 수 있고, 6칸을 모두 채우면 다음 랭크로 올린다.</summary>
        public int gearRank = 1;
        /// <summary>숙련도 경험과 전문화 선택(단계마다 0 없음, 1 위력, 2 내구도)</summary>
        public int mastery; public int[] specs = { 0, 0, 0 };
        /// <summary>친밀도 경험과 마지막 교류 시각(유닉스 초)</summary>
        public int affinity; public long talkAt;
        /// <summary>세이브 데이터(최대 3개). 면제에 쓴다.</summary>
        public List<SaveDeck> saves = new List<SaveDeck>();
        /// <summary>출전에 쓰는 이 캐릭터의 노력. -1이면 가득 채운다. effortAt은 다음 회복을 세기 시작한 때.</summary>
        public int effort = -1; public long effortAt;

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

    }

    /// <summary>스테이지 밖에 남는 것: 장비 보관함, 캐릭터, 해금.</summary>
    [Serializable]
    public partial class MetaState
    {
        public int version = 1, day = 1, unlockedStage, escapes, bossKills, deaths;
        /// <summary>모든 캐릭터가 함께 쓰는 노력. -1이면 가득 채운다.</summary>
        public int effort = -1; public long effortAt;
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
            var m = new MetaState { version = 5, crystals = d.tuning.growth.startCrystals, stageBoss = new int[d.tuning.stages.Count] };
            foreach (var c in d.characters) if (c.grade == Grade.Base) m.characters.Add(new CharacterState { id = c.id, name = c.name });
            m.stash.AddRange(d.tuning.startingEquips);
            m.Normalize(d);
            return m;
        }

        /// <summary>예전 세이브에 없던 항목을 채우고, 설정에서 사라진 장비를 정리한다.</summary>
        /// <summary>두 캐릭터의 인연. 없으면 만든다.</summary>
        public List<Bond> bonds = new List<Bond>();
        public Bond FindBond(string a, string b) { return bonds.Find(x => (x.a == a && x.b == b) || (x.a == b && x.b == a)); }
        public Bond GetBond(string a, string b) { var x = FindBond(a, b); if (x == null) { x = new Bond { a = a, b = b }; bonds.Add(x); } return x; }
        public CharacterState Owned(string id) { return characters.Find(c => c.id == id); }

        /// <summary>혼자 교류: 친밀도를 올리고 쿨다운을 건다.</summary>
        public bool Talk(GameData d, CharacterState c, long now)
        {
            if (!Relations.CanTalk(d, c, now)) return false;
            c.affinity += d.tuning.social.talkAffinity; c.talkAt = now; return true;
        }
        /// <summary>함께 교류: 두 캐릭터 모두 교류할 수 있어야 한다. 둘의 친밀도와 인연이 오른다.</summary>
        public bool TalkTogether(GameData d, CharacterState c, string partner, long now)
        {
            var o = Owned(partner); if (o == null || !Relations.Partners(c.id).Contains(partner)) return false;
            if (!Relations.CanTalk(d, c, now) || !Relations.CanTalk(d, o, now)) return false;
            Talk(d, c, now); Talk(d, o, now); GetBond(c.id, partner).exp += d.tuning.social.duoBond; return true;
        }
        /// <summary>전문화 선택. 숙련도 레벨이 모자라면 못 한다. 언제든 바꿀 수 있다.</summary>
        public bool Specialize(GameData d, CharacterState c, int tier, int pick)
        {
            var t = d.tuning.social; if (tier < 0 || tier >= t.specLevels.Length || Relations.MasteryLevel(d, c) < t.specLevels[tier]) return false;
            c.specs[tier] = pick; return true;
        }
        /// <summary>세이브 데이터 저장. 칸이 차 있으면 덮어쓴다.</summary>
        public void StoreSave(GameData d, CharacterState c, SaveDeck s, int slot)
        {
            int max = d.tuning.social.saveSlots; slot = Math.Max(0, Math.Min(max - 1, slot));
            while (c.saves.Count <= slot && c.saves.Count < max) c.saves.Add(null);
            c.saves[slot] = s;
        }

        public void Normalize(GameData d)
        {
            if (mats == null || mats.Length != Mats.Count) Array.Resize(ref mats, Mats.Count);
            if (facilities == null || facilities.Length != d.tuning.facilities.Length) Array.Resize(ref facilities, d.tuning.facilities.Length);
            if (blueprints == null) blueprints = new List<string>();
            if (known == null) known = new List<string>();
            if (bonds == null) bonds = new List<Bond>();
            foreach (var c in characters) { if (c.specs == null || c.specs.Length != 3) c.specs = new[] { 0, 0, 0 }; if (c.saves == null) c.saves = new List<SaveDeck>(); c.saves.RemoveAll(x => x == null || x.cards == null || x.cards.Count == 0); }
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

        public bool Equip(GameData d, CharacterState c, string id)
        {
            var e = d.Equip(id); int s = (int)e.slot;
            if (e.star != c.gearRank || !stash.Contains(id)) return false;
            stash.Remove(id);
            Unequip(c, s);
            c.equipped[s] = id;
            return true;
        }
        /// <summary>6칸 모두 지금 랭크의 장비를 꼈으면 랭크업할 수 있다.</summary>
        public static bool CanGearUp(GameData d, CharacterState c)
        {
            return c.gearRank < d.tuning.gearRankMax && c.equipped.All(id => id != "" && d.Equip(id).star == c.gearRank);
        }
        /// <summary>트릭컬처럼 낀 장비 6개는 랭크업에 들어가 사라지고, 칸이 비며 다음 랭크 장비를 낄 수 있다.</summary>
        public bool GearUp(GameData d, CharacterState c)
        {
            if (!CanGearUp(d, c)) return false;
            for (int i = 0; i < 6; i++) c.equipped[i] = "";
            c.gearRank++; return true;
        }
        public void Unequip(CharacterState c, int slot)
        {
            if (c.equipped[slot] != "") stash.Add(c.equipped[slot]);
            c.equipped[slot] = "";
        }

        /// <summary>같은 칸을 다시 누르면 풀고, 다른 칸을 누르면 옮긴다.</summary>
        public void ToggleLock(CharacterState c, int slot) { c.lockedSlot = c.Locked(slot) ? 0 : slot + 1; }

        /// <summary>시간이 다 된 연구를 끝낸다. 끝난 일을 문장으로 돌려준다.</summary>
        public List<string> Tick(GameData d)
        {
            var l = new List<string>(); long now = Clock();
            if (Researching && researchEnd <= now) { l.Add(ResearchName(d) + " 연구 완료"); FinishResearch(); }
            return l;
        }
        /// <summary>디버그용. 남은 시간을 줄인다.</summary>
        public void Hurry(long sec) { if (Researching) researchEnd -= sec; }
    }
}
