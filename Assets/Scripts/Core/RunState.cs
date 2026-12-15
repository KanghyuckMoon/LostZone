using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    public class Reward
    {
        public int gold, exp, orbs;
        public List<EquipDef> equips = new List<EquipDef>();
        public int[] mats = new int[Mats.Count];
        public int notes, crystals;
        /// <summary>설계도의 장비 id. 없으면 null.</summary>
        public string blueprint;
        /// <summary>선물 id. 없으면 null.</summary>
        public string gift;
        /// <summary>모듈 id. 없으면 null.</summary>
        public string module;
    }

    /// <summary>전투 후 카드 상점의 진열 카드. 동결하면 다음 상점에도 남는다.</summary>
    public class ShopOffer { public CardDef card; public bool frozen; }

    public class ShopItem
    {
        public CardDef card;
        /// <summary>card가 없으면 재료 번호와 개수</summary>
        public int mat, count;
        public int price;
        public bool sold;
    }

    /// <summary>스테이지 한 판의 상태. 사망하면 전부 사라진다.</summary>
    public class RunState
    {
        public readonly GameData data;
        public readonly CharacterState character;
        public readonly int stage;
        public readonly Rng rng;
        public MapState map;

        /// <summary>전투에 쓰는 덱(파괴된 카드 포함)과, 덱 상한을 넘어 자리가 나기를 기다리는 카드.</summary>
        public readonly List<CardInstance> deck = new List<CardInstance>(), waiting = new List<CardInstance>();
        public readonly List<EquipDef> loot = new List<EquipDef>();
        public readonly EquipDef[] equipped = new EquipDef[6];
        public int gold, exp, orbs, missingHp, battlesWon, crystals;
        /// <summary>사상 효과의 누적 수치. 폭력은 울음, 신앙은 기도. 필살기를 쓰면 모두 소모한다. 상한은 없다.</summary>
        public int howls, prayers;
        /// <summary>이번 판에 낸 울음과 기도의 총수(기록용, 소모되지 않는다)</summary>
        public int totalStack;
        /// <summary>필살기 게이지. 스테이지는 가득 찬 상태로 시작하고, 전투를 마칠 때마다 1씩 찬다.</summary>
        public int gauge, ultsUsed;
        public readonly Creed creed;
        public readonly CharacterDef who;
        /// <summary>전투 후 카드 상점: 등급(1~6), 등급 올리기 할인, 진열</summary>
        public int shopTier = 1, shopDiscount;
        public readonly List<ShopOffer> offers = new List<ShopOffer>();
        /// <summary>이 스테이지의 보스를 처음 잡는 판인가. 첫 처치 크리스탈은 한 번만 준다.</summary>
        public bool firstBoss;
        /// <summary>탈출해야 거점으로 가져가는 재료, 연구 자료, 설계도</summary>
        public readonly int[] mats = new int[Mats.Count];
        public int notes;
        public readonly List<string> blueprints = new List<string>();
        /// <summary>거점 시설 효과: 카드 상점 무료 다시 뽑기, 전투 승리 후 카드 내구도 회복</summary>
        public int rerolls, mend;
        readonly HashSet<string> owned = new HashSet<string>();
        public bool finished;
        /// <summary>이 캐릭터가 쓰는 카드 전체</summary>
        public readonly List<CardDef> cards;
        /// <summary>퀘스트와 업적에 쓰는 기록. 판이 끝나야 반영된다.</summary>
        public int dangerKills, altarsUsed;
        readonly bool naked;
        /// <summary>이번 판의 끝에 얻은 것: 계정 레벨, 새로 모은 카드</summary>
        public int accountUp;
        public readonly List<string> newCards = new List<string>();

        public GameTuning T { get { return data.tuning; } }
        public StageTuning Stage { get { return T.stages[stage]; } }

        public RunState(GameData d, CharacterState c, int stageIndex, int seed, MetaState meta = null)
        {
            data = d; character = c; stage = stageIndex; rng = new Rng(seed);
            for (int i = 0; i < 6; i++) if (!string.IsNullOrEmpty(c.equipped[i])) equipped[i] = d.Equip(c.equipped[i]);
            naked = equipped.All(e => e == null);
            who = d.CharacterOr(c.id); creed = who.creed; gauge = d.tuning.ultGauge;
            cards = d.CardsFor(c.id, Relations.SharedPartners(d, meta, c));
            foreach (var id in MetaState.DeckOf(d, c)) { var def = cards.Find(x => x.id == id) ?? d.cards.Find(x => x.id == id); if (def != null) deck.Add(new CardInstance(def)); }
            map = MapState.Generate(T, rng);
            foreach (var n in map.nodes) if (MapState.Fights(n)) n.enemy = PickEnemy(n.tier); else if (n.type == NodeType.Boss) n.enemy = BossOf(d, stage);
            owned.UnionWith(meta != null ? meta.OwnedBlueprints : d.tuning.startingEquips);
            if (meta != null) { int hq = meta.Level(Facility.Base); rerolls = Buildings.Rerolls(d.tuning.buildings, hq); mend = Buildings.Mend(d.tuning.buildings, hq); }
            firstBoss = meta == null || !meta.Cleared(stage);
            Recalc();
        }

        public EquipDef Active(int slot) { return equipped[slot]; }
        public int EquipValue(EquipEffect e)
        {
            int v = 0;
            for (int i = 0; i < 6; i++) { var q = Active(i); if (q != null && q.effect == e) v += Math.Max(1, q.value); }
            return v;
        }

        public int MaxHp
        {
            get
            {
                int flat = T.hpPerLevel * (character.level - 1) + T.growth.rankHp * character.rank + T.gearRankHp * Math.Max(0, character.gearRank - 1) + Relations.AffinityHp(data, character), pct = 0;
                for (int i = 0; i < 6; i++) { var q = Active(i); if (q != null) { flat += q.hpFlat; pct += q.hpPct; } }
                return Math.Max(5, CardInstance.Scale(T.baseHp, flat, pct));
            }
        }
        public int Hp { get { return MaxHp - missingHp; } }
        /// <summary>스테이지 안에서 본체는 회복되지 않는다. 이벤트 피해로는 죽지 않는다.</summary>
        public void HurtBodyNonLethal(int n) { missingHp = Math.Min(MaxHp - 1, missingHp + n); }


        /// <summary>전투력: 카드마다 위력 x 2 + 내구도를 더하고 본체 체력을 더한다. 레벨, 장비, 덱이 모두 들어간다.</summary>
        public static int CombatPower(IEnumerable<CardInstance> cards, int hp) { return cards.Where(c => c != null).Sum(c => c.Power * 2 + c.Durability) + Math.Max(0, hp); }
        public int Power { get { return CombatPower(Usable, Hp); } }
        public IEnumerable<CardInstance> Usable { get { return deck.Where(c => c.Alive); } }
        public IEnumerable<CardInstance> AllCards { get { return deck.Concat(waiting); } }

        public void Recalc()
        {
            int pf = 0, pp = 0, df = 0, dp = 0;
            for (int i = 0; i < 6; i++)
            {
                var q = Active(i); if (q == null) continue;
                pf += q.powFlat; pp += q.powPct; df += q.durFlat; dp += q.durPct;
            }
            int taunt = EquipValue(EquipEffect.TauntDurability);
            int gr = Math.Max(0, character.gearRank - 1);
            df += character.level / T.growth.levelsPerDurability + character.rank / T.growth.rankPerDurability + gr * T.gearRankDurability; pf += character.level / T.growth.levelsPerPower + character.rank / T.growth.rankPerPower + gr * T.gearRankPower;
            // 숙련도는 고유 카드에만, 친밀도는 모든 카드에 붙는다.
            int sp = Relations.MasteryPower(data, character), sd = Relations.MasteryDurability(data, character); df += Relations.AffinityDurability(data, character);
            foreach (var c in AllCards)
            {
                bool f = c.def.unique;
                c.eqPowFlat = pf + (f ? sp : 0); c.eqPowPct = pp; c.eqDurPct = dp;
                c.eqDurFlat = df + (f ? sd : 0) + (c.Has(Keyword.Taunt) ? taunt : 0);
                c.powerPenalty = 0;
                c.ClampAlive();
            }
            missingHp = Math.Min(missingHp, MaxHp - 1);
        }

        /// <summary>손상된 카드의 내구도를 n씩 되돌린다. 파괴된 카드는 그대로다.</summary>
        public void MendCards(int n) { foreach (var c in AllCards) if (c.Alive) c.Heal(n); }
        /// <summary>화톳불 휴식. 본체는 그대로 두고, 파괴되거나 손상된 카드를 모두 최대 내구도로 되돌린다. 되살린 장수를 돌려준다.</summary>
        public int Rest()
        {
            var dead = deck.Where(c => c.destroyed).ToList();
            foreach (var c in AllCards) { c.destroyed = false; c.missing = 0; }
            // 파괴된 동안 다른 카드가 자리를 채웠으면 되살아난 카드는 대기한다.
            foreach (var c in dead) if (Usable.Count() > T.deckMax) { deck.Remove(c); waiting.Add(c); }
            Recalc();
            return dead.Count;
        }

        /// <summary>얻은 카드는 바로 덱에 들어가 다음 전투부터 쓴다.</summary>
        public void AddCard(CardDef def)
        {
            waiting.Add(new CardInstance(def));
            FillDeck();
            Recalc();
        }
        /// <summary>덱에 자리가 있으면 대기 중인 카드를 먼저 온 순서로 넣는다.</summary>
        public void FillDeck()
        {
            while (waiting.Count > 0 && Usable.Count() < T.deckMax) { deck.Add(waiting[0]); waiting.RemoveAt(0); }
        }

        public bool EquipFromLoot(EquipDef e)
        {
            int s = (int)e.slot;
            if (e.star != character.gearRank || !loot.Contains(e)) return false; // 지금 장비 랭크만 낀다
            loot.Remove(e);
            int hp = Hp;
            if (equipped[s] != null) loot.Add(equipped[s]);
            equipped[s] = e;
            Recalc();
            missingHp = MaxHp - Math.Min(hp, MaxHp); // 장비를 갈아 끼워도 현재 체력은 늘지 않는다
            return true;
        }

        // ---------- 사상 효과와 필살기 ----------
        public int Stack { get { return creed == Creed.Faith ? prayers : howls; } }
        public string StackName { get { return Names.Stack(creed); } }
        /// <summary>이벤트 등에서 누적 수치를 직접 더한다(카드 강화 없이).</summary>
        public void AddStack(int n) { if (creed == Creed.Faith) prayers += n; else howls += n; totalStack += n; }
        public bool UltReady { get { return gauge >= T.ultGauge && Stack > 0; } }
        /// <summary>필살기 위력: 소모할 누적 수치 / ultPerK (최소 1)</summary>
        public int UltPower { get { return Math.Max(1, Stack / Math.Max(1, T.ultPerK)); } }
        /// <summary>필살기를 쓴다. 게이지와 누적 수치를 모두 소모하고 위력을 돌려준다.</summary>
        /// <summary>마지막으로 쓴 필살기가 소비한 누적 수치</summary>
        public int lastUltSpent;
        public int UseUltimate()
        {
            int k = UltPower; lastUltSpent = Stack; gauge = 0; howls = prayers = 0; ultsUsed++;
            return k;
        }
        /// <summary>전투를 하나 마쳤다: 게이지가 차고 상점 등급 올리기가 싸진다.</summary>
        public void BattleDone()
        {
            gauge = Math.Min(T.ultGauge, gauge + 1);
            shopDiscount += T.shop.discount;
        }

        // ---------- 전투 후 카드 상점 ----------
        public int OfferCount { get { var o = T.shop.offers; return o[Math.Min(o.Length - 1, Math.Max(0, shopTier - 1))]; } }
        public int UpgradeCost { get { var u = T.shop.upgrade; return shopTier > u.Length ? 0 : Math.Max(0, u[shopTier - 1] - shopDiscount); } }
        public bool CanUpgradeShop { get { return shopTier <= T.shop.upgrade.Length && gold >= UpgradeCost; } }
        /// <summary>상점 등급 이하의 카드. 공용, 이 사상의 사상 카드, 쓸 수 있는 고유 카드.</summary>
        public List<CardDef> ShopPool { get { return cards.Where(c => c.star <= shopTier).ToList(); } }
        CardDef RollOffer() { var p = ShopPool; return p.Count > 0 ? rng.Pick(p) : null; }
        /// <summary>상점에 들어온다. 동결한 카드는 남기고(동결을 푼다) 나머지 자리를 새로 채운다.</summary>
        public void OpenShop()
        {
            offers.RemoveAll(o => !o.frozen);
            foreach (var o in offers) o.frozen = false;
            while (offers.Count < OfferCount) { var c = RollOffer(); if (c == null) break; offers.Add(new ShopOffer { card = c }); }
        }
        /// <summary>동결하지 않은 진열을 새로 뽑는다. 거점의 무료 다시 뽑기가 있으면 먼저 쓴다.</summary>
        public bool RerollShop()
        {
            if (rerolls <= 0 && gold < T.shop.reroll) return false;
            if (rerolls > 0) rerolls--; else gold -= T.shop.reroll;
            offers.RemoveAll(o => !o.frozen);
            while (offers.Count < OfferCount) { var c = RollOffer(); if (c == null) break; offers.Add(new ShopOffer { card = c }); }
            return true;
        }
        public bool UpgradeShop()
        {
            if (!CanUpgradeShop) return false;
            gold -= UpgradeCost; shopTier++; shopDiscount = 0;
            while (offers.Count < OfferCount) { var c = RollOffer(); if (c == null) break; offers.Add(new ShopOffer { card = c }); }
            return true;
        }
        public bool BuyOffer(ShopOffer o)
        {
            if (o == null || !offers.Contains(o) || gold < T.shop.buy) return false;
            gold -= T.shop.buy; offers.Remove(o); AddCard(o.card);
            return true;
        }
        /// <summary>덱(대기 포함)의 카드를 판다. 마지막 한 장은 팔 수 없다.</summary>
        public bool SellCard(CardInstance c)
        {
            if (c == null || AllCards.Count() <= 1 || !(deck.Remove(c) || waiting.Remove(c))) return false;
            gold += T.shop.sell; FillDeck(); Recalc();
            return true;
        }
        public void ToggleFreeze(ShopOffer o) { if (o != null) o.frozen = !o.frozen; }

        // ---------- 보상 ----------
        public int RollStar(int[] weights)
        {
            int s = rng.Weighted(weights);
            if (s < 5 && rng.Chance(Stage.rewardStarBonus)) s++;
            return s + 1;
        }
        public CardDef RollCard(int[] weights, ICollection<CardDef> exclude = null)
        {
            int star = RollStar(weights);
            bool own = rng.Chance(T.uniqueCardChance);
            // 해당 성급이 없으면(공용 6성 등) 소속, 성급 순으로 조건을 푼다.
            var pool = cards.Where(c => !c.starter && (exclude == null || !exclude.Contains(c))).ToList();
            var p = pool.Where(c => c.star == star && c.Own == own).ToList();
            if (p.Count == 0) p = pool.Where(c => c.star == star).ToList();
            if (p.Count == 0) p = pool;
            return rng.Pick(p);
        }
        public List<CardDef> RollCards(int[] weights, int n)
        {
            var l = new List<CardDef>();
            for (int i = 0; i < n; i++) l.Add(RollCard(weights, l));
            return l;
        }
        /// <summary>스테이지가 연 가장 높은 랭크와 그 아래 두 랭크 중 하나</summary>
        public int RollGearRank(bool high = false)
        {
            int top = Math.Max(1, Stage.gearRank), k = rng.Weighted(high ? T.gearDropBoss : T.gearDrop);
            return Math.Max(1, top - k);
        }
        public EquipDef RollEquip(int[] weights, bool high = false)
        {
            int star = RollGearRank(high);
            var p = data.equips.Where(e => e.star == star).ToList();
            return rng.Pick(p.Count > 0 ? p : data.equips);
        }
        MatLine PickLine(EnemyDef e) { return e == null || e.lines.Length == 0 ? (MatLine)rng.Next(4) : rng.Pick(e.lines); }
        /// <summary>아직 없는 설계도 중 하나. 굴린 성급에 없으면 가까운 성급에서 고르고, 모두 있으면 null.</summary>
        public string RollBlueprint(int[] weights)
        {
            int star = RollStar(weights);
            var p = data.equips.Where(e => !owned.Contains(e.id) && !blueprints.Contains(e.id)).ToList();
            if (p.Count == 0) return null;
            int near = p.Min(e => Math.Abs(e.star - star));
            return rng.Pick(p.Where(e => Math.Abs(e.star - star) == near).ToList()).id;
        }
        public Reward RollReward(EnemyDef enemy) { return RollReward(enemy.tier, enemy); }
        public Reward RollReward(EnemyTier tier, EnemyDef enemy = null)
        {
            var r = T.Reward(tier);
            if (tier == EnemyTier.Boss) return BossReward(enemy ?? BossOf(data, stage));
            var o = new Reward { gold = rng.Range(r.goldMin, r.goldMax), exp = r.exp, orbs = rng.Range(r.orbMin, r.orbMax) }; // 카드는 보상으로 주지 않는다. 전투 후 카드 상점에서 산다.
            for (int i = 0; i < r.equipCount; i++) if (rng.Chance(r.equipChance)) o.equips.Add(Prefixed(RollEquip(r.equipStar, tier == EnemyTier.Despair)));
            // 재료 랭크도 스테이지를 따른다: 장비 드롭 랭크 2마다 한 랭크씩 올라간다. 6랭크(군주의 파편)는 6랭크 장비가 나오는 곳에서만.
            int gi = tier == EnemyTier.Weak ? 0 : tier == EnemyTier.Danger ? 1 : tier == EnemyTier.Despair ? 2 : -1;
            if (gi >= 0 && rng.Chance(T.social.giftDrop[gi])) o.gift = rng.Pick(Relations.Gifts.Where(g => !g.food).ToList()).id;
            if (gi >= 0 && rng.Chance(Gear.ModuleDrop[gi])) o.module = Gear.RollModule(Stage.gearRank, rng);
            int shift = Math.Max(0, Stage.gearRank - 1) / 2;
            for (int g = 0; g < Mats.Grades; g++)
                for (int n = rng.Range(r.matMin[g], r.matMax[g]) + (rng.Chance(r.matExtra[g]) ? 1 : 0); n > 0; n--) o.mats[Mats.Id(PickLine(enemy), Math.Min(Mats.Grades - 1, g + shift))]++;
            if (rng.Chance(r.matExtra[4])) o.mats[Mats.Core]++;
            if (Stage.gearRank >= 6 && rng.Chance(r.matExtra[5])) o.mats[Mats.Lord]++;
            o.notes = r.notes;
            if (rng.Chance(r.blueprintChance)) { o.blueprint = RollBlueprint(r.equipStar); if (o.blueprint == null) o.notes += T.duplicateNotes; }
            return o;
        }
        /// <summary>이 스테이지의 보스</summary>
        /// <summary>그 스테이지에서 보스가 떨어뜨릴 수 있는 장비: 드롭 테이블 중 스테이지가 연 위의 두 랭크</summary>
        public static List<string> BossTable(GameData d, EnemyDef boss, int stage)
        {
            int top = d.tuning.stages[Math.Min(stage, d.tuning.stages.Count - 1)].gearRank;
            return (boss.drops ?? new string[0]).Where(id => d.equips.Exists(e => e.id == id) && d.Equip(id).star <= top && d.Equip(id).star >= top - 1).ToList();
        }
        public static EnemyDef BossOf(GameData d, int stage) { var id = d.tuning.stages[Math.Min(stage, d.tuning.stages.Count - 1)].boss; return d.enemies.Find(e => e.id == id) ?? d.enemies.Find(e => e.tier == EnemyTier.Boss); }
        /// <summary>보스 보상은 드롭 테이블의 장비와, 첫 처치일 때만 크리스탈이다.</summary>
        Reward BossReward(EnemyDef boss)
        {
            var o = new Reward { exp = T.Reward(EnemyTier.Boss).exp };
            for (int i = 0; i < T.bossDrops; i++)
            {
                int rank = RollGearRank(true); var table = BossTable(data, boss, stage).Where(id => data.Equip(id).star == rank).ToList();
                o.equips.Add(Prefixed(table.Count > 0 ? data.Equip(rng.Pick(table)) : RollEquip(null, true)));
            }
            o.module = Gear.RollModule(Stage.gearRank, rng);
            if (firstBoss) o.crystals = T.bossFirstCrystals;
            return o;
        }
        /// <summary>떨어진 장비에 접두사를 붙인다.</summary>
        EquipDef Prefixed(EquipDef e) { return data.Equip(Gear.Roll(data, e.id, rng)); }
        public void Grant(Reward r) { if (r.module != null) modules.Add(r.module); crystals += r.crystals; gold += r.gold; exp += r.exp; orbs += r.orbs; loot.AddRange(r.equips); Mats.Add(mats, r.mats); notes += r.notes; if (r.blueprint != null) blueprints.Add(r.blueprint); if (r.gift != null) gifts.Add(r.gift); }
        /// <summary>이번 판에 얻은 선물. 탈출하면 가져가고 사망하면 잃는다.</summary>
        public readonly List<string> gifts = new List<string>();
        /// <summary>이번 판에 얻은 모듈</summary>
        public readonly List<string> modules = new List<string>();

        public List<ShopItem> RollShop()
        {
            var l = new List<ShopItem>();
            foreach (var c in RollCards(T.danger.cardStar, T.shopCards)) l.Add(new ShopItem { card = c, price = T.cardPriceBase + T.cardPricePerStar * c.star });
            for (int i = 0; i < T.shopMats; i++)
            {
                int g = rng.Weighted(T.shopMatWeight);
                l.Add(new ShopItem { mat = Mats.Id((MatLine)rng.Next(4), g), count = T.shopMatCount[g], price = T.shopMatPrice[g] });
            }
            return l;
        }
        public bool Buy(ShopItem i)
        {
            if (i.sold || gold < i.price) return false;
            gold -= i.price; i.sold = true;
            if (i.card != null) AddCard(i.card); else mats[i.mat] += i.count;
            return true;
        }

        /// <summary>강화제단에서 카드 한 장을 강화한다.</summary>
        public void UseAltar(CardInstance c) { c.ApplyUpgrade(T); altarsUsed++; }

        public EnemyDef PickEnemy(EnemyTier t) { return rng.Pick(data.enemies.Where(e => e.tier == t).ToList()); }

        // ---------- 종료 ----------
        public int Escape(MetaState m, bool boss, bool emergency = false)
        {
            finished = true;
            for (int i = 0; i < 6; i++) character.equipped[i] = equipped[i] == null ? "" : equipped[i].id;
            foreach (var e in loot) m.stash.Add(e.id);
            int up = character.AddExp(T, exp);
            m.orbs += orbs; m.notes += notes; m.gold += gold; m.crystals += crystals; Mats.Add(m.mats, mats);
            foreach (var b in blueprints) if (!m.OwnedBlueprints.Contains(b)) m.blueprints.Add(b);
            foreach (var g in gifts) m.AddGift(g);
            m.modules.AddRange(modules);
            if (emergency) { Tally(m, T.growth.expDeath); m.day++; return up; } // 긴급 탈출은 다음 스테이지를 열지 않고 탈출로 세지 않는다
            m.unlockedStage = Math.Max(m.unlockedStage, Math.Min(T.stages.Count - 1, stage + 1));
            m.escapes++; if (boss) { m.bossKills++; character.mastery += T.social.masteryPerBoss; character.coins += T.growth.bossSeals; if (stage < m.stageBoss.Length) m.stageBoss[stage]++; }
            if (naked) m.nakedEscapes++;
            foreach (var id in Usable.Select(c => c.def.id).Distinct()) if (!m.Collected(data, id)) { m.collected.Add(id); newCards.Add(id); }
            m.Count(QuestKind.Escape); if (boss) m.Count(QuestKind.Boss);
            Tally(m, T.growth.expEscape + (boss ? T.growth.expBoss : 0));
            m.day++;
            return up;
        }

        void Tally(MetaState m, int accountExp)
        {
            character.mastery += battlesWon * T.social.masteryPerWin;
            m.Count(QuestKind.Deploy); m.Count(QuestKind.Win, battlesWon); m.Count(QuestKind.Danger, dangerKills); m.Count(QuestKind.Altar, altarsUsed);
            accountUp = m.AddAccountExp(data, accountExp);
        }

        /// <summary>사망해도 남는 장비. 출전할 때 잠긴 칸에 끼고 나간 것이며, 도중에 갈아 끼웠어도 그 장비가 남는다.</summary>
        public string Kept { get { return T.equipLock && character.lockedSlot > 0 ? character.equipped[character.lockedSlot - 1] : ""; } }
        public void Die(MetaState m)
        {
            finished = true;
            for (int i = 0; i < 6; i++) if (!T.equipLock || !character.Locked(i)) character.equipped[i] = "";
            m.deaths++;
            Tally(m, T.growth.expDeath);
            m.day++;
        }

        /// <summary>긴급 탈출 직전에 가져갈 것을 줄인다. 장비(잠근 것 제외)와 설계도는 하나씩 확률로 남고, 나머지는 절반(내림)만 남는다. 잃은 것의 이름을 돌려준다.</summary>
        /// <summary>면제: 보스까지 클리어한 스테이지를 들어가지 않고 끝낸다. 전투 몇 번과 보스의 보상을 바로 받는다(첫 처치 크리스탈은 없다).</summary>
        /// <summary>면제: 실패 없이 보상만 받는다. 일반 전투 3번, 위험 전투 2번(카드 제외)과 보스 보상(첫 처치 크리스탈 제외).</summary>
        public void Sweep()
        {
            foreach (var t in new[] { EnemyTier.Weak, EnemyTier.Weak, EnemyTier.Weak, EnemyTier.Danger, EnemyTier.Danger })
            { var w = RollReward(t, PickEnemy(t)); Grant(w); battlesWon++; }
            firstBoss = false; Grant(RollReward(BossOf(data, stage))); battlesWon++;
        }

        /// <summary>지금 덱을 세이브 데이터로 만든다. 가치는 카드 성급과 강화 수의 합.</summary>
        public SaveDeck Snapshot()
        {
            var s = new SaveDeck { stage = stage, name = Stage.name };
            foreach (var c in deck.Concat(waiting)) { s.cards.Add(c.def.id); s.ups.Add(c.upgrade); s.value += c.def.star + c.upgrade; }
            return s;
        }
        /// <summary>세이브 데이터의 덱으로 바꾼다. 덱 최대 장수를 넘는 카드는 대기한다.</summary>
        public void LoadSave(SaveDeck s)
        {
            deck.Clear(); waiting.Clear();
            for (int i = 0; i < s.cards.Count; i++)
            {
                var def = cards.Find(x => x.id == s.cards[i]) ?? data.cards.Find(x => x.id == s.cards[i]); if (def == null) continue;
                var c = new CardInstance(def) { upgrade = i < s.ups.Count ? s.ups[i] : 0 };
                if (deck.Count < T.deckMax) deck.Add(c); else waiting.Add(c);
            }
            Recalc();
        }

        public List<string> Abandon()
        {
            var lost = new List<string>(); int pct = T.emergencyLootPct;
            gold = gold * pct / 100; orbs = orbs * pct / 100; crystals = crystals * pct / 100; notes = notes * pct / 100; exp = exp * pct / 100;
            for (int m = 0; m < Mats.Count; m++) mats[m] = mats[m] * pct / 100;
            for (int i = gifts.Count - 1; i >= 0; i--) if (!rng.Chance(T.emergencyKeepPct)) gifts.RemoveAt(i);
            for (int i = modules.Count - 1; i >= 0; i--) if (!rng.Chance(T.emergencyKeepPct)) modules.RemoveAt(i);
            for (int i = 0; i < 6; i++)
                if (equipped[i] != null && !(T.equipLock && character.Locked(i)) && !rng.Chance(T.emergencyKeepPct)) { lost.Add(equipped[i].name); equipped[i] = null; }
            loot.RemoveAll(e => { if (rng.Chance(T.emergencyKeepPct)) return false; lost.Add(e.name); return true; });
            blueprints.RemoveAll(b => { if (rng.Chance(T.emergencyKeepPct)) return false; lost.Add(data.Equip(b).name + " 설계도"); return true; });
            Recalc();
            return lost;
        }
    }
}
