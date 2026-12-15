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
        /// <summary>탐사 누적 시간과 횟수. 시간이 쌓이면 탐사 스킬을 익힌다.</summary>
        public int exploreHours, explores;
        public List<string> startDeck = new List<string>();
        /// <summary>이 캐릭터만 쓰는 승급 코인. 중복으로 뽑거나 보스를 잡으면 얻는다.</summary>
        public int coins;
        /// <summary>장비 랭크. 이 랭크의 장비만 낄 수 있고, 6칸을 모두 채우면 다음 랭크로 올린다.</summary>
        public int gearRank = 1;
        /// <summary>숙련도 경험. 레벨이 오르면 고유 카드 수치가 오른다.</summary>
        public int mastery;
        /// <summary>친밀도 경험. 연회에서 선물을 받을 때만 오른다.</summary>
        public int affinity;
        /// <summary>세이브 데이터. 스테이지마다 하나(보스를 잡았을 때 저장). 면제에 쓴다.</summary>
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
        /// <summary>시설 레벨. 순서는 Facility와 같다. 0은 1레벨로 본다.</summary>
        public int[] facilities = { 1, 1, 1, 1, 1 };
        /// <summary>예전 세이브의 연구 하나. 불러오면 labJobs로 옮긴다.</summary>
        public string research = "";
        public long researchEnd;
        public int researchDaysLeft; // 예전 세이브
        /// <summary>지금 시각(유닉스 초). 테스트가 바꿔 끼운다.</summary>
        public static Func<long> Clock = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static long Left(long end) { return Math.Max(0, end - Clock()); }
        /// <summary>이미 설명한 키워드와 안내</summary>
        public List<string> seen = new List<string>();

        public static MetaState New(GameData d)
        {
            var m = new MetaState { version = 7, crystals = d.tuning.growth.startCrystals, stageBoss = new int[d.tuning.stages.Count] };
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

        /// <summary>선물 보관함. Relations.Gifts의 순서대로 개수.</summary>
        public int[] gifts = new int[0];
        /// <summary>연회에 초대한 캐릭터 id(최대 2명)</summary>
        public List<string> guests = new List<string>();
        public int GiftCount(string id) { int i = Relations.GiftIndex(id); return i < 0 || i >= gifts.Length ? 0 : gifts[i]; }
        public void AddGift(string id, int n = 1) { int i = Relations.GiftIndex(id); if (i < 0) return; if (gifts.Length < Relations.Gifts.Count) Array.Resize(ref gifts, Relations.Gifts.Count); gifts[i] += n; }

        public bool CanCook(GiftDef g) { return g.food && gold >= g.gold && Mats.Covers(mats, g.mats); }
        /// <summary>재료와 골드로 음식을 만든다. 음식은 선물이 된다.</summary>
        public bool Cook(GiftDef g)
        {
            if (!CanCook(g)) return false;
            gold -= g.gold; for (int m = 0; m < Mats.Count; m++) mats[m] -= g.mats[m]; AddGift(g.id); return true;
        }
        /// <summary>연회 상점: 물건 선물을 골드로 산다.</summary>
        public bool BuyGift(GiftDef g)
        {
            if (g.food || gold < g.price) return false;
            gold -= g.price; AddGift(g.id); return true;
        }
        /// <summary>초대(최대 2명). 이미 있으면 내보낸다.</summary>
        public void ToggleGuest(string id)
        {
            if (guests.Remove(id)) return;
            var who = Owned(id); if (who == null || Exploring(who)) return;
            if (guests.Count >= 2) guests.RemoveAt(0);
            guests.Add(id);
        }
        /// <summary>초대한 캐릭터 모두에게 선물 하나를 낸다. 각자 친밀도가 오르고, 인연 쌍이 함께 있으면 인연도 오른다.
        /// (캐릭터 id, 오른 친밀도)를 돌려준다.</summary>
        public List<(string who, int gain)> Give(GameData d, string giftId)
        {
            var r = new List<(string, int)>(); var g = Relations.Gift(giftId); int i = Relations.GiftIndex(giftId);
            var who = guests.Select(Owned).Where(c => c != null).ToList();
            if (g == null || who.Count == 0 || i >= gifts.Length || gifts[i] <= 0) return r;
            gifts[i]--;
            foreach (var c in who) { int v = Relations.GiftValue(d, c.id, g); c.affinity += v; r.Add((c.id, v)); }
            if (who.Count == 2 && Relations.IsPair(who[0].id, who[1].id)) GetBond(who[0].id, who[1].id).exp += g.value;
            return r;
        }
        /// <summary>세이브 데이터 저장. 같은 스테이지 것이 있으면 바꾼다.</summary>
        public void StoreSave(CharacterState c, SaveDeck s)
        {
            c.saves.RemoveAll(x => x.stage == s.stage); c.saves.Add(s); c.saves.Sort((a, b) => a.stage.CompareTo(b.stage));
        }
        public SaveDeck SaveOf(CharacterState c, int stage) { return c.saves.Find(x => x.stage == stage); }

        public void Normalize(GameData d)
        {
            if (mats == null || mats.Length != Mats.Count) Array.Resize(ref mats, Mats.Count);
            if (labJobs == null) labJobs = new List<Job>();
            if (craftJobs == null) craftJobs = new List<Job>();
            if (expeditions == null) expeditions = new List<Expedition>();
            if (modules == null) modules = new List<string>(); modules.RemoveAll(m => Gear.Module(m) == null);
            if (version < 7)
            {
                // 예전 시설(연구소, 다시 뽑기, 치료, 야전 정비, 개조 작업대)을 시설 레벨로 옮긴다.
                var old = facilities ?? new int[0];
                int lab = Math.Max(1, old.Length > 0 ? old[0] : 1), bench = old.Length > 4 ? old[4] : 0;
                int labLv = Math.Min(d.tuning.buildings.maxLevel, lab * 2 - 1), mod = bench <= 0 ? 1 : new[] { 1, 3, 5 }[Math.Min(2, bench - 1)];
                facilities = new[] { Math.Max(labLv, mod), labLv, labLv, mod, 1 };
                if (!string.IsNullOrEmpty(research) && research[0] != 'F')
                    labJobs.Add(new Job { id = research, end = researchEnd > 0 ? researchEnd : Clock() + Math.Max(1, researchDaysLeft) * 1800L });
                research = ""; researchEnd = 0; researchDaysLeft = 0;
                if (version >= 6) version = 7;
            }
            if (facilities == null || facilities.Length != d.tuning.facilities.Length) Array.Resize(ref facilities, d.tuning.facilities.Length);
            if (blueprints == null) blueprints = new List<string>();
            if (known == null) known = new List<string>();
            if (bonds == null) bonds = new List<Bond>();
            if (gifts == null) gifts = new int[0]; if (gifts.Length < Relations.Gifts.Count) Array.Resize(ref gifts, Relations.Gifts.Count);
            if (guests == null) guests = new List<string>(); guests.RemoveAll(id => Owned(id) == null);
            foreach (var c in characters)
            {
                if (c.saves == null) c.saves = new List<SaveDeck>();
                c.saves.RemoveAll(x => x == null || x.cards == null || x.cards.Count == 0);
                c.saves = c.saves.GroupBy(x => x.stage).Select(g => g.Last()).OrderBy(x => x.stage).ToList(); // 스테이지마다 하나
            }
            if (research == null) research = "";
            for (int i = 0; i < facilities.Length; i++) facilities[i] = Math.Max(1, facilities[i]);
            Predicate<string> gone = id => !d.equips.Exists(q => q.id == Mods.Base(id));
            stash.RemoveAll(gone); blueprints.RemoveAll(gone); known.RemoveAll(gone);
            labJobs.RemoveAll(j => gone(j.id)); craftJobs.RemoveAll(j => gone(j.id)); expeditions.RemoveAll(e => Owned(e.who) == null);
            foreach (var c in characters) for (int i = 0; i < 6; i++) if (c.equipped[i] != "" && gone(c.equipped[i])) c.equipped[i] = "";
            foreach (var id in d.tuning.startingEquips) if (!OwnedBlueprints.Contains(id)) known.Add(id);
            if (seen == null) seen = new List<string>();
            NormalizeGrowth(d);
        }

        // ---------- 연구와 제작 ----------
        /// <summary>가진 설계도, 연구 중인 설계도, 연구를 마친 설계도. 이 장비의 설계도는 다시 나오지 않는다.</summary>
        public HashSet<string> OwnedBlueprints
        {
            get { var s = new HashSet<string>(blueprints); s.UnionWith(known); s.UnionWith(labJobs.Select(j => j.id)); return s; }
        }
        static CraftTuning Craft(GameData d, string id) { return d.tuning.craft[d.Equip(id).star - 1]; }

        public bool CanResearch(GameData d, string id) { return LabFree(d) && blueprints.Contains(id) && LabAllows(d, id) && notes >= Craft(d, id).notes; }
        public bool StartResearch(GameData d, string id)
        {
            if (!CanResearch(d, id)) return false;
            blueprints.Remove(id); notes -= Craft(d, id).notes;
            labJobs.Add(new Job { id = id, end = Clock() + ResearchSeconds(d, id) });
            return true;
        }

        public static int[] CraftCost(GameData d, string id)
        {
            var t = Craft(d, id); var line = Mats.Line(d.Equip(id).slot); var cost = new int[Mats.Count];
            for (int g = 0; g < Mats.Grades; g++) cost[Mats.Id(line, g)] = t.mats[g];
            cost[Mats.Core] = t.core; cost[Mats.Lord] = t.lord;
            return cost;
        }
        public bool CanCraft(GameData d, string id) { return known.Contains(id) && CraftAllows(d, id) && CraftFree(d) && Mats.Covers(mats, CraftCost(d, id)); }
        /// <summary>재료를 쓰고 제작을 시작한다. 시간이 다 되면 보관함에 들어간다.</summary>
        public bool CraftEquip(GameData d, string id)
        {
            if (!CanCraft(d, id)) return false;
            var cost = CraftCost(d, id); for (int i = 0; i < Mats.Count; i++) mats[i] -= cost[i];
            craftJobs.Add(new Job { id = id, end = Clock() + CraftSeconds(d, id) }); bestCraft = Math.Max(bestCraft, d.Equip(id).star); Count(QuestKind.Craft);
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
            for (int i = 0; i < 6; i++) { modules.AddRange(Gear.Modules(c.equipped[i])); c.equipped[i] = ""; } // 끼운 모듈은 돌려준다
            c.gearRank++; return true;
        }
        public void Unequip(CharacterState c, int slot)
        {
            if (c.equipped[slot] != "") stash.Add(c.equipped[slot]);
            c.equipped[slot] = "";
        }

        /// <summary>같은 칸을 다시 누르면 풀고, 다른 칸을 누르면 옮긴다.</summary>
        public void ToggleLock(CharacterState c, int slot) { c.lockedSlot = c.Locked(slot) ? 0 : slot + 1; }

        /// <summary>시간이 다 된 연구와 제작을 끝낸다. 끝난 일을 문장으로 돌려준다.</summary>
        public List<string> Tick(GameData d)
        {
            var l = new List<string>(); long now = Clock();
            foreach (var j in labJobs.Where(j => j.end <= now).ToList()) { l.Add(d.Equip(j.id).name + " 연구 완료"); FinishResearch(j); }
            foreach (var j in craftJobs.Where(j => j.end <= now).ToList()) { l.Add(d.Equip(j.id).name + " 제작 완료"); FinishCraft(d, j); }
            return l;
        }
        /// <summary>가장 먼저 끝나는 연구, 제작, 탐사 시각. 없으면 0.</summary>
        public long NextDone()
        {
            long now = Clock(); var ends = labJobs.Select(j => j.end).Concat(craftJobs.Select(j => j.end)).Concat(expeditions.Select(e => e.end)).Where(e => e > now).ToList();
            return ends.Count == 0 ? 0 : ends.Min();
        }
        /// <summary>디버그용. 남은 시간을 줄인다.</summary>
        public void Hurry(long sec) { foreach (var j in labJobs) j.end -= sec; foreach (var j in craftJobs) j.end -= sec; foreach (var e in expeditions) e.end -= sec; }
    }
}
