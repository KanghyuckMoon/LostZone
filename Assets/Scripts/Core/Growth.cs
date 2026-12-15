using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    /// <summary>거점 상점, 가챠, 크리스탈, 승급, 계정 레벨, 퀘스트의 수치.</summary>
    [Serializable]
    public class GrowthTuning
    {
        // 거점 상점 (골드). 매일 refreshHour에 바뀐다.
        public int refreshHour = 5, shopSlots = 8;
        /// <summary>재료 번호 순서의 1개 가격. 0이면 팔지 않는다.</summary>
        public int[] matPrice = { 4, 11, 38, 120, 5, 13, 44, 140, 3, 10, 36, 115, 3, 10, 40, 130, 0, 0 };
        /// <summary>일반, 고급, 희귀, 영웅의 진열 가중치와 하루 수량</summary>
        public int[] shopWeight = { 42, 35, 18, 5 }, shopStock = { 10, 5, 2, 1 };

        // 크리스탈
        public int startCrystals = 1500, pullCost = 150, researchSkip = 20; // 즉시 완료는 남은 30분마다
        /// <summary>일반, 고급, 희귀 재료 묶음의 개수와 가격</summary>
        public int[] crystalMatCount = { 10, 5, 2 }, crystalMatPrice = { 30, 60, 120 };
        /// <summary>시험용 결제 묶음. 실제 결제는 없다.</summary>
        public int[] packs = { 300, 1600, 5000 };

        // 가챠: R, SR, SSR 확률(%)과 이미 가진 캐릭터일 때의 승급 인장
        public int[] gachaRate = { 80, 17, 3 }, duplicateSeals = { 1, 3, 10 };
        public int pity = 60;

        // 레벨과 승급
        public int levelsPerDurability = 2, levelsPerPower = 4, startDeckSize = 6, startDeckCopies = 2;
        /// <summary>승급(성). 성마다 본체 체력 +rankHp, rankPerDurability성마다 카드 내구도 +1, rankPerPower성마다 카드 위력 +1.</summary>
        public int rankMax = 20, rankHp = 3, rankPerDurability = 2, rankPerPower = 5;
        public int[] rankCost = { 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10 };
        /// <summary>시작 덱의 별. deckStarFrom성부터 성마다 deckStarPerRank씩 늘어난다. awakenRank성에 각성이 열린다.</summary>
        public int deckStars = 6, deckStarFrom = 10, deckStarPerRank = 2, awakenRank = 20;
        public int bossSeals = 1;
        /// <summary>노력: 캐릭터마다 effortMax, 공용 commonEffortMax. 회복은 분 단위, 크리스탈로 가득 채운다.</summary>
        public int effortMax = 3, commonEffortMax = 10, effortMinutes = 60, commonEffortMinutes = 30, effortRefill = 30, commonEffortRefill = 60;

        // 계정
        public int accountExpBase = 50, accountExpPerLevel = 25, accountMaxLevel = 50, accountLevelCrystals = 100;
        public int expEscape = 60, expDeath = 30, expBoss = 40;
        public int unlockCraft = 2, unlockDaily = 3, unlockRank = 4, unlockWeekly = 5, unlockMod = 6;

        // 퀘스트
        public int dailyCount = 3, dailyCrystals = 20, dailyExp = 20, dailyOrbs = 3, dailyMats = 10, dailyNotes = 1;
        public int weeklyCrystals = 100, weeklyExp = 60, weeklySeals = 1, weeklyMats = 3, weeklyCores = 1;

        // 장비 개조: 첫 번째, 두 번째, 세 번째에 드는 재료 등급과 개수
        public int[] modGrade = { 1, 2, 3 }, modCount = { 5, 3, 2 };
        public int modHp = 8, modDurability = 2, modPower = 2, modPowerStar = 4;
    }

    public enum QuestKind { Deploy, Win, Danger, Altar, Craft, Escape, Boss, Daily }
    public enum QuestPrize { Orbs, Mats, Notes, Seal, RareMats, Core }

    [Serializable]
    public class Quest
    {
        public QuestKind kind; public int goal = 1, progress; public QuestPrize prize; public bool claimed;
        public bool Done { get { return progress >= goal; } }
        static readonly string[] texts = { "출전 {0}회", "전투 {0}회 승리", "위험한 적 이상 {0}회 처치", "강화제단 {0}회 이용", "장비 {0}개 제작", "탈출 {0}회", "보스 {0}회 처치", "일간 퀘스트 {0}개 완료" };
        public string Text { get { return string.Format(texts[(int)kind], goal); } }
    }

    [Serializable]
    public class ShopSlot { public int mat, left, price; }

    public class PullResult { public CharacterDef who; public bool isNew; public int seals; }

    public class Achievement
    {
        public string id, text; public int crystals; public Func<MetaState, bool> done;
        public static readonly List<Achievement> All = new List<Achievement>
        {
            A("escape", "처음으로 탈출한다", 50, m => m.escapes > 0),
            A("boss", "처음으로 보스를 쓰러뜨린다", 100, m => m.bossKills > 0),
            A("stage1", "1챕터 폐허 외곽을 모두 클리어한다", 100, m => m.Cleared(9)),
            A("stage2", "2챕터 무너진 시가지를 모두 클리어한다", 200, m => m.Cleared(19)),
            A("stage3", "3챕터 심층 격리구역을 모두 클리어한다", 300, m => m.Cleared(29)),
            A("study5", "설계도 5종을 연구한다", 100, m => m.studied >= 5),
            A("study15", "설계도 15종을 연구한다", 300, m => m.studied >= 15),
            A("six", "6랭크 장비를 제작한다", 300, m => m.bestCraft >= 6),
            A("level10", "캐릭터 한 명이 10레벨이 된다", 100, m => m.characters.Exists(c => c.level >= 10)),
            A("naked", "장비 없이 출전해 탈출한다", 150, m => m.nakedEscapes > 0),
        };
        static Achievement A(string id, string text, int crystals, Func<MetaState, bool> done) { return new Achievement { id = id, text = text, crystals = crystals, done = done }; }
    }

    /// <summary>장비 개조. 장비 id 뒤에 "+HDP"처럼 붙여 저장하므로 보관함과 장착 칸이 그대로 문자열 하나다.</summary>
    public static class Mods
    {
        public const string All = "HDP";
        public static string Base(string key) { return Gear.Base(key); }
        public static string Of(string key) { return Gear.Mods(key); }
        public static string Add(string key, char mod) { return Gear.WithMods(key, Of(key) + mod); }
        public static string Name(GameTuning t, char m) { return m == 'H' ? "본체 체력 +" + t.growth.modHp : m == 'D' ? "카드 내구도 +" + t.growth.modDurability : "카드 위력 +" + t.growth.modPower; }
        public static bool Fits(GameTuning t, EquipDef e, char m) { return Of(e.id).IndexOf(m) < 0 && (m != 'P' || e.star >= t.growth.modPowerStar); }
    }

    public partial class MetaState
    {
        public int gold, crystals;
        /// <summary>예전 세이브의 공용 승급 인장. 읽을 때 캐릭터에게 나눠 준다.</summary>
        public int seals; int seals0 { get { int s = seals; seals = 0; return s; } }
        public int accountLevel = 1, accountExp;
        public int[] stageBoss = new int[3];
        public int studied, bestCraft, nakedEscapes;
        public List<string> achievements = new List<string>();
        /// <summary>덱에 넣고 탈출한 적이 있는 카드. 시작 덱에 쓸 수 있다.</summary>
        public List<string> collected = new List<string>();
        public int pulls, sinceSSR;

        /// <summary>마지막으로 바뀐 날(상점, 일간)과 주의 월요일. 다르면 새로 채운다.</summary>
        public string shopKey = "", dailyKey = "", weeklyKey = "";
        public List<ShopSlot> shop = new List<ShopSlot>();
        public List<Quest> daily = new List<Quest>(), weekly = new List<Quest>();

        void NormalizeGrowth(GameData d)
        {
            int stages = d.tuning.stages.Count;
            if (stageBoss == null) stageBoss = new int[stages];
            if (version < 3)
            {
                // 스테이지 3개가 챕터 3개(챕터마다 10스테이지)로 바뀌었다. 예전 스테이지는 그 챕터의 첫 스테이지로 친다.
                var old = stageBoss; stageBoss = new int[stages];
                for (int i = 0; i < old.Length && i * d.tuning.stagesPerChapter < stages; i++) stageBoss[i * d.tuning.stagesPerChapter] = old[i];
                unlockedStage = Math.Min(stages - 1, unlockedStage * d.tuning.stagesPerChapter);
                int oldSeals = seals0; foreach (var c in characters) c.coins += oldSeals / Math.Max(1, characters.Count);
            }
            if (version < 4)
            {
                // 장비 랭크가 생겼다. 지금 랭크(1)와 다른 장비는 보관함으로 돌린다.
                foreach (var c in characters) { if (c.gearRank < 1) c.gearRank = 1; for (int i = 0; i < 6; i++) if (c.equipped[i] != "" && d.equips.Exists(q => q.id == Mods.Base(c.equipped[i])) && d.Equip(c.equipped[i]).star != c.gearRank) { stash.Add(c.equipped[i]); c.equipped[i] = ""; } }
            }
            if (stageBoss.Length != stages) Array.Resize(ref stageBoss, stages);
            unlockedStage = Math.Min(unlockedStage, stages - 1);
            var gt = d.tuning.growth; long now = Clock();
            if (effort < 0) { effort = gt.commonEffortMax; effortAt = now; }
            foreach (var c in characters) if (c.effort < 0) { c.effort = gt.effortMax; c.effortAt = now; }
            if (achievements == null) achievements = new List<string>();
            if (collected == null) collected = new List<string>();
            if (shop == null) shop = new List<ShopSlot>();
            if (daily == null) daily = new List<Quest>();
            if (weekly == null) weekly = new List<Quest>();
            foreach (var c in characters)
            {
                if (string.IsNullOrEmpty(c.id))
                {
                    var free = d.characters.Find(x => x.grade == Grade.Base && !characters.Exists(y => y.id == x.id));
                    if (free != null) { c.id = free.id; if (string.IsNullOrEmpty(c.name)) c.name = free.name; }
                }
                if (c.startDeck == null) c.startDeck = new List<string>();
                if (c.startDeck.Count > 0 && !DeckValid(d, c, c.startDeck)) c.startDeck.Clear();
            }
            if (version < 2)
            {
                // 성장 시스템이 없던 세이브: 시작 크리스탈과, 지금까지의 판수만큼 계정 경험치를 준다.
                version = 2;
                crystals += d.tuning.growth.startCrystals;
                if (bossKills > 0 && stageBoss.Length > 0) stageBoss[0] = 1;
                studied = Math.Max(0, known.Count - d.tuning.startingEquips.Length);
                AddAccountExp(d, escapes * d.tuning.growth.expEscape + deaths * d.tuning.growth.expDeath + bossKills * d.tuning.growth.expBoss);
            }
            if (version < 7) version = 7;
        }

        // ---------- 계정 레벨 ----------
        public int AccountNeed(GameData d) { return d.tuning.growth.accountExpBase + d.tuning.growth.accountExpPerLevel * (accountLevel - 1); }
        /// <summary>오른 레벨 수. 레벨마다 크리스탈을 준다.</summary>
        public int AddAccountExp(GameData d, int n)
        {
            var g = d.tuning.growth; int up = 0;
            accountExp += n;
            while (accountLevel < g.accountMaxLevel && accountExp >= AccountNeed(d)) { accountExp -= AccountNeed(d); accountLevel++; crystals += g.accountLevelCrystals; up++; }
            if (accountLevel >= g.accountMaxLevel) accountExp = 0;
            return up;
        }

        // ---------- 현실 시간 ----------
        public static string DayKey(GameData d, DateTime now) { return now.AddHours(-d.tuning.growth.refreshHour).ToString("yyyyMMdd"); }
        public static string WeekKey(GameData d, DateTime now) { var t = now.AddHours(-d.tuning.growth.refreshHour).Date; return t.AddDays(-(((int)t.DayOfWeek + 6) % 7)).ToString("yyyyMMdd"); }
        /// <summary>날이 바뀌었으면 상점과 퀘스트를 새로 채운다. 바뀐 것이 있으면 true.</summary>
        public bool Refresh(GameData d, DateTime now, Rng rng)
        {
            var g = d.tuning.growth; bool changed = false; string day = DayKey(d, now), week = WeekKey(d, now);
            if (shopKey != day) { shopKey = day; RollShop(d, rng); changed = true; }
            if (accountLevel >= g.unlockDaily && dailyKey != day) { dailyKey = day; RollDaily(d, rng); changed = true; }
            if (accountLevel >= g.unlockWeekly && weeklyKey != week)
            {
                weeklyKey = week; changed = true;
                weekly = new List<Quest> { new Quest { kind = QuestKind.Escape, goal = 5, prize = QuestPrize.Orbs }, new Quest { kind = QuestKind.Boss, goal = 2, prize = QuestPrize.Core }, new Quest { kind = QuestKind.Daily, goal = 10, prize = QuestPrize.RareMats } };
            }
            return changed;
        }

        // ---------- 거점 상점 ----------
        void RollShop(GameData d, Rng rng)
        {
            var g = d.tuning.growth; var picked = new HashSet<int>();
            for (int tries = 0; picked.Count < g.shopSlots && tries < 500; tries++)
            {
                int m = Mats.Id((MatLine)rng.Next(4), rng.Weighted(g.shopWeight));
                if (g.matPrice[m] > 0) picked.Add(m);
            }
            shop = picked.OrderBy(Mats.Grade).ThenBy(m => m).Select(m => new ShopSlot { mat = m, left = g.shopStock[Mats.Grade(m)], price = g.matPrice[m] }).ToList();
        }
        /// <summary>골드와 남은 수량이 되는 만큼만 산다. 산 개수를 돌려준다.</summary>
        public int BuyGold(ShopSlot s, int count)
        {
            int n = Math.Min(Math.Min(count, s.left), gold / Math.Max(1, s.price));
            if (n <= 0) return 0;
            gold -= n * s.price; s.left -= n; mats[s.mat] += n;
            return n;
        }

        // ---------- 크리스탈 ----------
        public bool Spend(int n) { if (n <= 0 || crystals < n) return false; crystals -= n; return true; }
        public bool BuyCrystalMats(GameData d, MatLine line, int grade)
        {
            var g = d.tuning.growth;
            if (grade >= g.crystalMatPrice.Length || !Spend(g.crystalMatPrice[grade])) return false;
            mats[Mats.Id(line, grade)] += g.crystalMatCount[grade];
            return true;
        }

        // ---------- 가챠 ----------
        /// <summary>1회 또는 10회. 10회는 SR 이상 하나를 보장하고, pity회 동안 SSR이 없으면 다음은 SSR이다. 크리스탈이 모자라면 null.</summary>
        public List<PullResult> Pull(GameData d, int count, Rng rng)
        {
            var g = d.tuning.growth;
            if (!Spend(g.pullCost * count)) return null;
            var l = new List<PullResult>(); bool high = false;
            for (int i = 0; i < count; i++)
            {
                int grade = rng.Weighted(g.gachaRate) + 1;
                if (sinceSSR >= g.pity) grade = 3;
                else if (count >= 10 && i == count - 1 && !high && grade < 2) grade = 2;
                high |= grade >= 2; sinceSSR = grade == 3 ? 0 : sinceSSR + 1; pulls++;
                var who = rng.Pick(d.characters.Where(c => (int)c.grade == grade).ToList());
                var r = new PullResult { who = who, isNew = !characters.Exists(c => c.id == who.id) };
                if (r.isNew) characters.Add(new CharacterState { id = who.id, name = who.name });
                else { r.seals = g.duplicateSeals[grade - 1]; characters.Find(c => c.id == who.id).coins += r.seals; }
                l.Add(r);
            }
            return l;
        }

        // ---------- 승급과 시작 덱 ----------
        public int RankCost(GameData d, CharacterState c) { var g = d.tuning.growth; return c.rank < g.rankMax && c.rank < g.rankCost.Length ? g.rankCost[c.rank] : 0; }
        /// <summary>그 캐릭터의 승급 코인으로 한 성 올린다.</summary>
        public bool RankUp(GameData d, CharacterState c)
        {
            int n = RankCost(d, c); if (accountLevel < d.tuning.growth.unlockRank || n == 0 || c.coins < n) return false;
            c.coins -= n; c.rank++; return true;
        }
        public static int BudgetAt(GameData d, int rank) { var g = d.tuning.growth; return g.deckStars + Math.Max(0, rank - g.deckStarFrom + 1) * g.deckStarPerRank; }
        public static int Budget(GameData d, CharacterState c) { return BudgetAt(d, c.rank); }
        public static bool Awakened(GameData d, CharacterState c) { return c.rank >= d.tuning.growth.awakenRank; }
        public static List<string> DeckOf(GameData d, CharacterState c) { return c.startDeck.Count > 0 ? c.startDeck : DefaultDeck(d, c.id); }
        /// <summary>기본 시작 덱: 자기 1성 고유 카드와 같은 사상의 1성 사상 카드로 startDeckSize장.</summary>
        public static List<string> DefaultDeck(GameData d, string character)
        {
            var who = d.CharacterOr(character); int n = d.tuning.growth.startDeckSize;
            var l = d.cards.Where(x => x.starter && x.owner == who.id).Select(x => x.id).Take(n).ToList();
            l.AddRange(d.cards.Where(x => x.starter && x.owner == "" && x.creed == who.creed).Select(x => x.id).Take(n - l.Count));
            return l;
        }
        public static int Stars(GameData d, IEnumerable<string> deck) { return deck.Sum(id => d.Card(id).star); }
        public bool Collected(GameData d, string id) { return d.Card(id).starter || collected.Contains(id); }
        public bool DeckValid(GameData d, CharacterState c, List<string> deck)
        {
            var g = d.tuning.growth;
            var can = new HashSet<string>(d.CardsFor(c.id, Relations.SharedPartners(d, this, c)).Select(x => x.id));
            return deck.Count == g.startDeckSize && deck.All(id => can.Contains(id) && Collected(d, id)) && deck.GroupBy(x => x).All(x => x.Count() <= g.startDeckCopies) && Stars(d, deck) <= Budget(d, c);
        }
        /// <summary>시작 덱의 한 자리를 바꾼다. 별 예산이나 장수 제한을 넘으면 바꾸지 않는다.</summary>
        public bool SwapDeck(GameData d, CharacterState c, int slot, string id)
        {
            if (accountLevel < d.tuning.growth.unlockRank) return false;
            var l = new List<string>(DeckOf(d, c)); l[slot] = id;
            var card = d.Card(id); if (card != null && !Relations.DeckUnlocked(d, this, c, card)) return false; // 고등급 카드는 인연으로 연다
            if (!DeckValid(d, c, l)) return false;
            c.startDeck = l; return true;
        }

        // ---------- 노력 ----------
        /// <summary>지난 시간만큼 하나씩 채운다. 가득 차 있으면 시계를 지금으로 맞춘다.</summary>
        static void Regen(ref int v, ref long at, int max, int minutes, long now)
        {
            long step = Math.Max(1, minutes) * 60L;
            if (v >= max) { at = now; return; }
            long n = (now - at) / step; if (n <= 0) return;
            v = (int)Math.Min(max, v + n); at = v >= max ? now : at + n * step;
        }
        public void RegenEffort(GameData d)
        {
            var g = d.tuning.growth; long now = Clock();
            Regen(ref effort, ref effortAt, g.commonEffortMax, g.commonEffortMinutes, now);
            foreach (var c in characters) Regen(ref c.effort, ref c.effortAt, g.effortMax, g.effortMinutes, now);
        }
        /// <summary>다음 하나가 찰 때까지 남은 초. 가득이면 0.</summary>
        public long EffortLeft(GameData d, CharacterState c)
        {
            var g = d.tuning.growth; RegenEffort(d);
            if (c == null) return effort >= g.commonEffortMax ? 0 : Math.Max(0, effortAt + g.commonEffortMinutes * 60L - Clock());
            return c.effort >= g.effortMax ? 0 : Math.Max(0, c.effortAt + g.effortMinutes * 60L - Clock());
        }
        public bool CanDeploy(GameData d, CharacterState c) { RegenEffort(d); return effort > 0 && c.effort > 0 && !Exploring(c); }
        /// <summary>출전과 면제는 공용 노력과 그 캐릭터의 노력을 하나씩 쓴다.</summary>
        public bool SpendEffort(GameData d, CharacterState c)
        {
            if (!CanDeploy(d, c)) return false;
            var g = d.tuning.growth; long now = Clock();
            if (effort >= g.commonEffortMax) effortAt = now;
            if (c.effort >= g.effortMax) c.effortAt = now;
            effort--; c.effort--; return true;
        }
        /// <summary>c가 null이면 공용 노력을 크리스탈로 가득 채운다.</summary>
        public bool RefillEffort(GameData d, CharacterState c)
        {
            var g = d.tuning.growth; RegenEffort(d);
            if (c == null) { if (effort >= g.commonEffortMax || !Spend(g.commonEffortRefill)) return false; effort = g.commonEffortMax; effortAt = Clock(); return true; }
            if (c.effort >= g.effortMax || !Spend(g.effortRefill)) return false;
            c.effort = g.effortMax; c.effortAt = Clock(); return true;
        }
        /// <summary>보스까지 쓰러뜨린 스테이지</summary>
        public bool Cleared(int stage) { return stage >= 0 && stage < stageBoss.Length && stageBoss[stage] > 0; }

        // ---------- 퀘스트와 업적 ----------
        void RollDaily(GameData d, Rng rng)
        {
            var pool = new List<Quest> { new Quest { kind = QuestKind.Deploy, goal = 1 }, new Quest { kind = QuestKind.Win, goal = 5 }, new Quest { kind = QuestKind.Danger, goal = 2 }, new Quest { kind = QuestKind.Altar, goal = 1 }, new Quest { kind = QuestKind.Craft, goal = 1 } };
            var prizes = new List<QuestPrize> { QuestPrize.Orbs, QuestPrize.Mats, QuestPrize.Notes };
            rng.Shuffle(pool); rng.Shuffle(prizes);
            daily = pool.Take(d.tuning.growth.dailyCount).ToList();
            for (int i = 0; i < daily.Count; i++) daily[i].prize = prizes[i % prizes.Count];
        }
        public void Count(QuestKind k, int n = 1)
        {
            foreach (var q in daily.Concat(weekly)) if (q.kind == k) q.progress = Math.Min(q.goal, q.progress + n);
        }
        public static string PrizeText(GameData d, Quest q)
        {
            var g = d.tuning.growth;
            string[] t = { "경험치 구슬 " + g.dailyOrbs, "일반 재료 " + g.dailyMats, "연구 자료 " + g.dailyNotes, "경험치 구슬 " + g.dailyOrbs, "희귀 재료 " + g.weeklyMats, "심층 핵 " + g.weeklyCores };
            return t[(int)q.prize];
        }
        public bool Claim(GameData d, Quest q, Rng rng)
        {
            if (!q.Done || q.claimed) return false;
            var g = d.tuning.growth; bool week = weekly.Contains(q);
            q.claimed = true; crystals += week ? g.weeklyCrystals : g.dailyCrystals;
            switch (q.prize)
            {
                case QuestPrize.Orbs: orbs += g.dailyOrbs; break;
                case QuestPrize.Mats: for (int i = 0; i < g.dailyMats; i++) mats[Mats.Id((MatLine)rng.Next(4), 0)]++; break;
                case QuestPrize.Notes: notes += g.dailyNotes; break;
                case QuestPrize.Seal: orbs += g.dailyOrbs; break; // 예전 세이브의 공용 승급 인장 보상
                case QuestPrize.RareMats: for (int i = 0; i < g.weeklyMats; i++) mats[Mats.Id((MatLine)rng.Next(4), 2)]++; break;
                default: mats[Mats.Core] += g.weeklyCores; break;
            }
            if (!week) Count(QuestKind.Daily);
            AddAccountExp(d, week ? g.weeklyExp : g.dailyExp);
            return true;
        }
        public bool CanClaim(Achievement a) { return !achievements.Contains(a.id) && a.done(this); }
        public bool Claim(Achievement a) { if (!CanClaim(a)) return false; achievements.Add(a.id); crystals += a.crystals; return true; }
        public bool AnyClaim { get { return daily.Concat(weekly).Any(q => q.Done && !q.claimed) || Achievement.All.Any(CanClaim); } }

        // ---------- 장비 개조 ----------
        /// <summary>다음 개조에 드는 재료 번호와 개수.</summary>
        public static void ModCost(GameData d, string key, out int mat, out int count)
        {
            var g = d.tuning.growth; int n = Math.Min(Mods.Of(key).Length, g.modGrade.Length - 1);
            mat = Mats.Id(Mats.Line(d.Equip(key).slot), g.modGrade[n]); count = g.modCount[n];
        }
        /// <summary>개조소 레벨로 줄인 실제 개조 재료.</summary>
        public void ModPrice(GameData d, string key, out int mat, out int count)
        {
            ModCost(d, key, out mat, out count); count = Math.Max(1, count - Buildings.ModCut(d.tuning.buildings, Level(Facility.ModShop)));
        }
        public int ModSlots(GameData d) { return Buildings.ModSlots(d.tuning.buildings, Level(Facility.ModShop)); }
        public bool CanMod(GameData d, string key, char mod)
        {
            ModPrice(d, key, out int mat, out int count);
            return accountLevel >= d.tuning.growth.unlockMod && Mods.Of(key).Length < ModSlots(d) && Mods.Fits(d.tuning, d.Equip(key), mod) && mats[mat] >= count;
        }
        /// <summary>보관함(c가 null)이나 캐릭터가 장착한 장비를 개조한다.</summary>
        public bool Mod(GameData d, CharacterState c, string key, char mod)
        {
            if (!CanMod(d, key, mod)) return false;
            int i = c == null ? stash.IndexOf(key) : Array.IndexOf(c.equipped, key); if (i < 0) return false;
            ModPrice(d, key, out int mat, out int count); mats[mat] -= count;
            string to = Mods.Add(key, mod);
            if (c == null) stash[i] = to; else c.equipped[i] = to;
            return true;
        }
    }
}
