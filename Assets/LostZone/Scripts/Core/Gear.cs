using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    /// <summary>장비 접두사. 테라리아처럼 얻을 때 랜덤으로 붙고, 좋은 것과 나쁜 것이 섞여 있다. 수치는 장비 랭크에 따라 커진다.</summary>
    public class PrefixDef
    {
        public string id, name;
        /// <summary>0: 머리와 몸(방어), 1: 팔(공격), 2: 다리(기동)</summary>
        public int group;
        public int hp, dur, pow, weight;
    }

    /// <summary>모듈. 장비의 빈 칸에 끼운다(디아블로의 홈과 보석). id는 "M" + 종류(H, D, P) + 랭크.</summary>
    public class ModuleDef
    {
        public string id, name;
        public char kind;
        public int rank, hp, dur, pow;
    }

    /// <summary>
    /// 장비 키: 기본 id 뒤에 강화("+HDP"), 접두사("~P01"), 모듈("#MH1.MD2")을 붙인다. 예: "E05+H~P11#MP3".
    /// 보관함과 장착 칸이 그대로 문자열 하나다.
    /// </summary>
    public static class Gear
    {
        public static string Base(string key) { int i = key.IndexOfAny(new[] { '+', '~', '#' }); return i < 0 ? key : key.Substring(0, i); }
        static string Part(string key, char mark)
        {
            int i = key.IndexOf(mark); if (i < 0) return "";
            int j = key.IndexOfAny(new[] { '+', '~', '#' }, i + 1); return j < 0 ? key.Substring(i + 1) : key.Substring(i + 1, j - i - 1);
        }
        public static string Mods(string key) { return Part(key, '+'); }
        public static string Prefix(string key) { return Part(key, '~'); }
        public static List<string> Modules(string key) { var p = Part(key, '#'); return p == "" ? new List<string>() : p.Split('.').ToList(); }
        public static string Make(string b, string mods, string prefix, IEnumerable<string> modules)
        {
            var m = modules == null ? new List<string>() : modules.Where(x => !string.IsNullOrEmpty(x)).ToList();
            return b + (mods != "" ? "+" + mods : "") + (prefix != "" ? "~" + prefix : "") + (m.Count > 0 ? "#" + string.Join(".", m) : "");
        }
        public static string WithMods(string key, string mods) { return Make(Base(key), mods, Prefix(key), Modules(key)); }
        public static string WithPrefix(string key, string prefix) { return Make(Base(key), Mods(key), prefix, Modules(key)); }
        public static string WithModules(string key, IEnumerable<string> modules) { return Make(Base(key), Mods(key), Prefix(key), modules); }

        // ---------- 모듈 칸 ----------
        /// <summary>장비마다 모듈 칸 수(0~3). 랭크가 높을수록 많고, 같은 랭크라도 장비마다 다르다.</summary>
        public static int Sockets(EquipDef e)
        {
            int n = 0; foreach (char ch in Base(e.id)) if (char.IsDigit(ch)) n = n * 10 + (ch - '0');
            if (Base(e.id).StartsWith("X")) n++; // 고유 장비
            return Math.Max(0, Math.Min(3, (e.star + n % 2) / 2));
        }

        // ---------- 접두사 ----------
        public static readonly List<PrefixDef> Prefixes = new List<PrefixDef>
        {
            new PrefixDef { id = "P01", name = "단단한", group = 0, hp = 4, weight = 20 },
            new PrefixDef { id = "P02", name = "견고한", group = 0, dur = 1, weight = 20 },
            new PrefixDef { id = "P03", name = "수호의", group = 0, hp = 6, dur = 1, weight = 6 },
            new PrefixDef { id = "P04", name = "무른", group = 0, hp = -3, weight = 14 },
            new PrefixDef { id = "P05", name = "깨진", group = 0, hp = -2, dur = -1, weight = 10 },
            new PrefixDef { id = "P11", name = "날카로운", group = 1, pow = 1, weight = 20 },
            new PrefixDef { id = "P12", name = "맹렬한", group = 1, pow = 2, dur = -1, weight = 12 },
            new PrefixDef { id = "P13", name = "균형 잡힌", group = 1, pow = 1, dur = 1, weight = 10 },
            new PrefixDef { id = "P14", name = "전설적인", group = 1, pow = 2, dur = 1, hp = 3, weight = 4 },
            new PrefixDef { id = "P15", name = "무딘", group = 1, pow = -1, weight = 14 },
            new PrefixDef { id = "P21", name = "가벼운", group = 2, dur = 1, weight = 20 },
            new PrefixDef { id = "P22", name = "재빠른", group = 2, pow = 1, hp = -2, weight = 14 },
            new PrefixDef { id = "P23", name = "무거운", group = 2, hp = 6, pow = -1, weight = 12 },
            new PrefixDef { id = "P24", name = "신속한", group = 2, dur = 1, hp = 3, weight = 6 },
            new PrefixDef { id = "P25", name = "삐걱대는", group = 2, dur = -1, weight = 14 },
        };
        /// <summary>접두사가 붙지 않을 비중(접두사 하나의 비중과 같은 단위)</summary>
        public const int NoPrefixWeight = 15;
        public static PrefixDef PrefixOf(string id) { return Prefixes.Find(p => p.id == id); }
        public static int Group(EquipSlot s) { return s == EquipSlot.Head || s == EquipSlot.Body ? 0 : s == EquipSlot.LeftArm || s == EquipSlot.RightArm ? 1 : 2; }
        public static List<PrefixDef> PoolFor(EquipSlot s) { int g = Group(s); return Prefixes.Where(p => p.group == g).ToList(); }
        /// <summary>장비 랭크에 따른 접두사 배율: 1~2랭크 1배, 3~4랭크 2배, 5~6랭크 3배</summary>
        public static int Scale(int star) { return 1 + (star - 1) / 2; }
        public static string RollPrefix(EquipSlot s, Rng rng)
        {
            var pool = PoolFor(s); var w = pool.Select(p => p.weight).Concat(new[] { NoPrefixWeight }).ToArray();
            int i = rng.Weighted(w); return i < pool.Count ? pool[i].id : "";
        }
        /// <summary>새로 얻은 장비에 접두사를 붙인다. 이미 붙어 있으면 그대로 둔다.</summary>
        public static string Roll(GameData d, string key, Rng rng) { return key.IndexOf('~') >= 0 ? key : WithPrefix(key, RollPrefix(d.Equip(Base(key)).slot, rng)); }
        public static string Describe(PrefixDef p, int star)
        {
            int k = Scale(star); var l = new List<string>();
            if (p.hp != 0) l.Add("본체 체력 " + Sign(p.hp * k)); if (p.pow != 0) l.Add("카드 위력 " + Sign(p.pow * k)); if (p.dur != 0) l.Add("카드 내구도 " + Sign(p.dur * k));
            return string.Join(", ", l);
        }
        static string Sign(int v) { return v >= 0 ? "+" + v : v.ToString(); }

        // ---------- 모듈 ----------
        public const string Kinds = "HDP";
        public static string ModuleId(char kind, int rank) { return "M" + kind + Math.Max(1, Math.Min(6, rank)); }
        public static ModuleDef Module(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length < 3 || id[0] != 'M' || Kinds.IndexOf(id[1]) < 0) return null;
            int r = id[2] - '0'; if (r < 1 || r > 6) return null; char k = id[1];
            return new ModuleDef
            {
                id = id, kind = k, rank = r,
                name = (k == 'H' ? "생명 모듈" : k == 'D' ? "강화 섬유 모듈" : "출력 모듈") + " " + r + "랭크",
                hp = k == 'H' ? 3 * r : 0, dur = k == 'D' ? (r + 1) / 2 : 0, pow = k == 'P' ? (r + 2) / 3 : 0
            };
        }
        public static string Describe(ModuleDef m) { return m.hp > 0 ? "본체 체력 +" + m.hp : m.dur > 0 ? "카드 내구도 +" + m.dur : "카드 위력 +" + m.pow; }
        /// <summary>모듈 드롭 확률(%): 일반, 위험, 절망, 보스</summary>
        public static readonly int[] ModuleDrop = { 0, 12, 30, 100 };
        public static string RollModule(int rank, Rng rng) { return ModuleId(Kinds[rng.Next(3)], rank - rng.Next(2)); }

        /// <summary>접두사와 모듈 수치를 장비에 더하고 이름 앞에 접두사를 붙인다.</summary>
        public static void Apply(EquipDef e, string key)
        {
            var p = PrefixOf(Prefix(key));
            if (p != null) { int k = Scale(e.star); e.hpFlat += p.hp * k; e.durFlat += p.dur * k; e.powFlat += p.pow * k; e.name = p.name + " " + e.name; }
            foreach (var m in Modules(key).Select(Module).Where(m => m != null)) { e.hpFlat += m.hp; e.durFlat += m.dur; e.powFlat += m.pow; }
        }
    }

    public partial class MetaState
    {
        /// <summary>가진 모듈(id 목록)</summary>
        public List<string> modules = new List<string>();
        /// <summary>새로 얻은 장비의 접두사를 뽑는다. 테스트가 바꿔 끼운다.</summary>
        public static Rng GearRng = new Rng(Environment.TickCount);
        public int ModuleCount(string id) { return modules.Count(x => x == id); }

        /// <summary>보관함(owner가 null)이나 캐릭터 장착 칸의 장비 키를 바꾼다.</summary>
        bool Replace(CharacterState owner, string key, string to)
        {
            int i = owner == null ? stash.IndexOf(key) : Array.IndexOf(owner.equipped, key); if (i < 0) return false;
            if (owner == null) stash[i] = to; else owner.equipped[i] = to;
            return true;
        }
        public bool CanSocket(GameData d, string key, string module)
        {
            return modules.Contains(module) && Gear.Module(module) != null && Gear.Modules(key).Count < Gear.Sockets(d.Equip(key));
        }
        /// <summary>모듈을 끼운다. 바뀐 장비 키를 돌려주고, 못 끼우면 null.</summary>
        public string Socket(GameData d, CharacterState owner, string key, string module)
        {
            if (!CanSocket(d, key, module)) return null;
            var l = Gear.Modules(key); l.Add(module); string to = Gear.WithModules(key, l);
            if (!Replace(owner, key, to)) return null;
            modules.Remove(module); return to;
        }
        public int UnsocketCost(GameData d, string key) { return d.tuning.gearMods.unsocketGold * d.Equip(key).star; }
        /// <summary>모듈을 뺀다. 골드를 내고 모듈은 돌아온다.</summary>
        public string Unsocket(GameData d, CharacterState owner, string key, int index)
        {
            var l = Gear.Modules(key); int cost = UnsocketCost(d, key);
            if (index < 0 || index >= l.Count || gold < cost) return null;
            string m = l[index]; l.RemoveAt(index); string to = Gear.WithModules(key, l);
            if (!Replace(owner, key, to)) return null;
            gold -= cost; modules.Add(m); return to;
        }
        public int ReforgeCost(GameData d, string key) { return d.tuning.gearMods.reforgeGold * d.Equip(key).star; }
        /// <summary>접두사를 다시 뽑는다(테라리아의 재련). 같은 것이 나오거나 접두사가 없어질 수도 있다.</summary>
        public string Reforge(GameData d, CharacterState owner, string key, Rng rng)
        {
            int cost = ReforgeCost(d, key); if (gold < cost) return null;
            string to = Gear.WithPrefix(key, Gear.RollPrefix(d.Equip(key).slot, rng));
            if (!Replace(owner, key, to)) return null;
            gold -= cost; return to;
        }
    }

    /// <summary>모듈과 재련 비용.</summary>
    [Serializable]
    public class GearModTuning
    {
        public int unsocketGold = 50, reforgeGold = 100;
    }
}
