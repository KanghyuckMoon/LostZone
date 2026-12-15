using System.Collections.Generic;
using System.Linq;
using LostZone.Core;
using NUnit.Framework;

/// <summary>기획서 4장과 도감 6장의 검증 항목.</summary>
public class RuleTests
{
    GameData d;
    CharacterState ch;

    static long now;
    [SetUp] public void Setup() { d = DefaultContent.Create(); var s0 = d.tuning.stages[0]; s0.enemyPowerPct = s0.enemyDurabilityPct = s0.enemyHpPct = 100; ch = new CharacterState(); // 규칙 시험은 첫 스테이지를 기본 세기로 둔다
        now = 1_900_000_000; MetaState.Clock = () => now; }
    [TearDown] public void Down() { MetaState.Clock = () => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }
    /// <summary>현실 시간이 sec초 흐른다.</summary>
    void Later(MetaState m, long sec) { now += sec; m.Tick(d); }

    RunState Run(int seed, params string[] deck)
    {
        var r = new RunState(d, ch, 0, seed);
        if (deck.Length > 0) { r.deck.Clear(); foreach (var id in deck) r.deck.Add(new CardInstance(d.Card(id))); r.Recalc(); }
        return r;
    }
    EnemyDef Enemy(int hp, params string[] cards)
    {
        var c = new string[6]; for (int i = 0; i < 6; i++) c[i] = i < cards.Length ? cards[i] : "";
        return new EnemyDef { id = "T", name = "T", hp = hp, cards = c };
    }
    void EnemyCard(string id, int p, int hp, Keyword k = Keyword.None) { d.enemyCards.Add(new CardDef { id = id, name = id, power = p, durability = hp, keywords = k }); }
    static void Arrange(Battle b, params string[] ids)
    {
        var all = b.Mine.Where(c => c != null).ToList();
        for (int i = 0; i < 6; i++)
        {
            var c = i < ids.Length ? all.FirstOrDefault(x => x.def.id == ids[i]) : all.FirstOrDefault();
            b.Mine[i] = c; all.Remove(c);
        }
    }

    [Test] public void 콘텐츠_수량은_도감과_같다()
    {
        Assert.AreEqual(20, d.cards.Count(c => !c.Own)); Assert.AreEqual(24, d.cards.Count(c => c.Own && !c.unique)); Assert.AreEqual(22, d.cards.Count(c => c.unique));
        Assert.AreEqual(12, d.cards.Count(c => c.starter && !c.unique)); Assert.AreEqual(9, d.cards.Count(c => c.starter && c.unique)); // 사상마다 ★1 6장, 캐릭터마다 ★1 고유 1장
        Assert.AreEqual(36, d.equips.Count(e => !e.unique)); Assert.AreEqual(6, d.equips.Count(e => e.unique));
    }

    [Test] public void 퍼센트_보정은_고정값을_더한_뒤_올림한다()
    {
        Assert.AreEqual(3, CardInstance.Scale(2, 0, 5));
        Assert.AreEqual(21, CardInstance.Scale(20, 0, 5));
        Assert.AreEqual(5, CardInstance.Scale(3, 1, 8));
    }

    [Test] public void 장비를_벗어도_피해_기록은_남고_파괴되지_않는다()
    {
        ch.equipped[1] = "E06";
        var r = Run(1, "C01"); var c = r.deck[0];
        Assert.AreEqual(8, c.MaxDurability);
        c.missing = 3; r.equipped[1] = null; r.Recalc();
        Assert.AreEqual(5, c.MaxDurability); Assert.AreEqual(2, c.Durability); Assert.IsTrue(c.Alive);
    }

    [Test] public void 도발이_있으면_도발만_없으면_빈칸까지_6칸이_표적이다()
    {
        var r = Run(1, "C01", "C02", "C03");
        var b = new Battle(r, Enemy(10, "N01"), 5);
        Arrange(b, "C01", "C02", "C03");
        for (int i = 0; i < 300; i++) Assert.AreEqual(1, b.PickTarget(0));
        b.Mine[1] = null;
        var hit = new int[6];
        for (int i = 0; i < 6000; i++) hit[b.PickTarget(0)]++;
        foreach (var n in hit) Assert.That(n, Is.InRange(850, 1150));
    }

    [Test] public void 빈칸_공격은_본체에_가고_초과_피해는_전달되지_않는다()
    {
        for (int s = 0; s < 30; s++)
        {
            var b = new Battle(Run(s, "C01"), Enemy(9, "N01"), s);
            b.Fight();
            foreach (var e in b.events.Where(x => x.type == EventType.Destroyed && x.targetSide == 1)) Assert.AreEqual(9 - d.Card("C01").power * b.events.TakeWhile(x => x != e).Count(x => x.type == EventType.BodyHit && x.targetSide == 1), e.enemyHp);
            foreach (var e in b.events.Where(x => x.type == EventType.BodyHit && x.targetSide == 1)) Assert.AreEqual(d.Card("C01").power, e.amount);
        }
    }

    [Test] public void 튼튼함은_공격_피해를_절반_올림한다()
    {
        EnemyCard("T5", 5, 99);
        d.Card("C05").durability = 50; d.Card("C05").keywords |= Keyword.Taunt;
        var b = new Battle(Run(1, "C05"), Enemy(4, "T5"), 1);
        b.Fight();
        foreach (var e in b.events.Where(x => x.type == EventType.CardHit && x.targetSide == 0)) Assert.AreEqual(3, e.amount);
        Assert.IsTrue(b.events.Any(x => x.type == EventType.CardHit && x.targetSide == 0));
    }

    [Test] public void 보호막은_새_조우에서만_충전된다()
    {
        var r = Run(1, "C17"); var c = r.deck[0];
        new Battle(r, Enemy(1, "N02"), 1); Assert.IsTrue(c.shield);
        c.shield = false;
        new Battle(r, Enemy(1, "N02"), 2); Assert.IsTrue(c.shield);
    }

    [Test] public void 교착에서는_보충하고_보호막과_함성이_다시_발동하지_않는다()
    {
        // 양쪽 모두 위력 0: 첫 턴이 곧바로 교착된다.
        EnemyCard("Z", 0, 5);
        d.Card("C17").power = 0; d.Card("U07").power = 0; d.Card("C01").power = 0;
        var r = Run(1, "C17", "U07", "C01", "C01", "C01", "C01", "C01");
        var b = new Battle(r, Enemy(5, "Z"), 1);
        var rest = r.deck.Where(c => c.def.id == "C01").ToList();
        b.Mine[0] = r.deck[0]; b.Mine[1] = r.deck[1];
        for (int i = 2; i < 5; i++) b.Mine[i] = rest[i];
        b.Mine[5] = null; // 한 칸이 비어 보충이 일어나게 한다
        Assert.AreEqual(BattleResult.None, b.Fight());
        Assert.AreEqual(2, b.turn);
        Assert.AreEqual(1, b.events.Count(e => e.text.StartsWith("함성")));
        b.Mine[0].shield = false; b.Swap(0, 1); b.Swap(0, 1);
        b.Fight();
        Assert.AreEqual(0, b.events.Count(e => e.text.StartsWith("함성")));
    }

    [Test] public void 완전_교착은_패배다()
    {
        EnemyCard("Z", 0, 5);
        d.Card("C01").power = 0;
        var b = new Battle(Run(1, "C01"), Enemy(5, "Z"), 1);
        Assert.AreEqual(BattleResult.Lose, b.Fight());
    }

    [Test] public void 환생은_메아리_다음에_한_번만_일어나고_스테이지_동안_충전되지_않는다()
    {
        EnemyCard("K", 50, 999);
        var r = Run(1, "U11", "U01");
        r.missingHp = 0; d.tuning.baseHp = 100000; r.Recalc();
        d.tuning.maxAttacksPerTurn = 300;
        r.deck[0].def.keywords |= Keyword.Taunt;
        var b = new Battle(r, Enemy(100000, "K"), 3);
        b.Fight();
        var types = b.events.Where(e => e.type == EventType.Destroyed && e.cards[e.targetSide * 6 + e.targetSlot].Value.def.id == "U11" || e.type == EventType.Howl || e.type == EventType.Reborn).Select(e => e.type).ToList();
        int first = types.IndexOf(EventType.Destroyed);
        CollectionAssert.AreEqual(new[] { EventType.Destroyed, EventType.Howl, EventType.Reborn }, types.Skip(first).Take(3).ToArray()); // 메아리 다음에 환생
        Assert.AreEqual(1, types.Count(t => t == EventType.Reborn)); Assert.AreEqual(2, types.Count(t => t == EventType.Destroyed));
        Assert.AreEqual(1, r.deck[0].howlBonus, "환생하면 이번 스테이지 동안 울음 +1");
        Assert.IsTrue(r.deck[0].destroyed);
    }

    [Test] public void 울음은_울음을_낸_카드의_위력만_스테이지_내내_올리고_내구도는_그대로다()
    {
        EnemyCard("W", 0, 9999, Keyword.Taunt);
        d.tuning.maxAttacksPerTurn = 1;
        var r = Run(1, "U05", "C01"); var b = new Battle(r, Enemy(10, "W"), 1); b.Fight();
        int n = r.howls; Assert.Greater(n, 0); Assert.AreEqual(n, r.Stack); Assert.AreEqual("울음", r.StackName);
        var u = r.deck.First(c => c.def.id == "U05"); var c1 = r.deck.First(c => c.def.id == "C01");
        Assert.AreEqual(d.Card("U05").power + n, u.Power); Assert.AreEqual(d.Card("U05").durability, u.MaxDurability);
        Assert.AreEqual(0, c1.permPower); // 울음을 내지 않은 카드는 그대로
        Assert.AreEqual(d.Card("U05").power + n, new Battle(r, Enemy(10, "W"), 2).Mine.First(c => c != null && c.def.id == "U05").Power);
        Assert.IsFalse(b.events.Any(e => e.type == EventType.Pray)); // 폭력 캐릭터는 기도하지 않는다
    }

    [Test] public void 쌍울음은_오른쪽_카드의_집결을_두_번_발동시킨다()
    {
        EnemyCard("W", 0, 9999, Keyword.Taunt);
        d.tuning.maxAttacksPerTurn = 2;
        var one = new Battle(Run(1, "C01", "U05"), Enemy(10, "W"), 1); Arrange(one, "C01", "U05"); one.Fight();
        var two = new Battle(Run(1, "U10", "U05"), Enemy(10, "W"), 1); Arrange(two, "U10", "U05"); two.Fight();
        Assert.Greater(one.run.howls, 0); Assert.AreEqual(one.run.howls * 2, two.run.howls);
    }

    [Test] public void 울음_늘리기는_스테이지_동안_남는다()
    {
        EnemyCard("W", 0, 9999, Keyword.Taunt);
        d.tuning.maxAttacksPerTurn = 1;
        var r = Run(1, "U06"); var b = new Battle(r, Enemy(1), 1); b.Fight();
        Assert.AreEqual(BattleResult.Win, b.result); Assert.AreEqual(1, r.deck[0].howlBonus);
        int before = r.howls; new Battle(r, Enemy(10, "W"), 2).Fight();
        Assert.AreEqual(before + 2, r.howls, "길잡이 야수는 다음 전투부터 집결마다 울음 2회");
    }

    [Test] public void 기도는_적_6자리_중_무작위에_떨어지고_빈_자리면_본체가_맞는다()
    {
        ch.id = "H2"; EnemyCard("W", 0, 9999, Keyword.Taunt);
        d.tuning.maxAttacksPerTurn = 1;
        var r = Run(1, "R09"); Assert.AreEqual(Creed.Faith, r.creed); Assert.AreEqual("기도", r.StackName);
        var b = new Battle(r, Enemy(100, "W"), 1); var ev = new List<BattleEvent>(); for (int i = 0; i < 4; i++) { b.Fight(); ev.AddRange(b.events); }
        var pr = ev.Where(e => e.type == EventType.Pray).ToList();
        Assert.IsEmpty(pr, "적이 공격하지 않으면 기도도 없다");
        EnemyCard("A", 1, 9999, Keyword.Taunt);
        r = Run(2, "R09"); b = new Battle(r, Enemy(10000, "A"), 1); ev.Clear(); for (int i = 0; i < 12 && b.result == BattleResult.None; i++) { b.Fight(); ev.AddRange(b.events); }
        pr = ev.Where(e => e.type == EventType.Pray).ToList();
        Assert.Greater(pr.Count, 4); Assert.AreEqual(pr.Count, r.prayers); Assert.IsTrue(pr.All(e => e.amount == 1));
        Assert.IsTrue(pr.Any(e => e.targetSlot != 0), "빈 자리에도 떨어진다"); Assert.IsTrue(ev.Any(e => e.type == EventType.BodyHit && e.side == -1));
        Assert.AreEqual(0, r.deck[0].permPower); // 기도는 카드를 키우지 않는다
    }

    [Test] public void 필살기_게이지는_전투마다_차고_3에서_멈추며_쓰면_게이지와_누적을_모두_소모한다()
    {
        EnemyCard("W", 0, 9999, Keyword.Taunt);
        d.tuning.maxAttacksPerTurn = 1;
        var r = Run(1, "U05"); Assert.AreEqual(3, r.gauge); Assert.IsFalse(r.UltReady); // 누적이 없으면 못 쓴다
        Assert.IsFalse(new Battle(r, Enemy(1), 1).CanUltimate);
        var b = new Battle(r, Enemy(1), 1); b.Fight(); Assert.AreEqual(3, r.gauge); Assert.Greater(r.Stack, 0);
        r.howls = 12; var u = new Battle(r, Enemy(1), 2); Assert.IsTrue(u.CanUltimate); Assert.IsTrue(u.UseUltimate());
        Assert.AreEqual(12 / d.tuning.ultPerK, u.ultK); Assert.AreEqual(0, r.Stack); Assert.AreEqual(0, r.gauge); Assert.IsFalse(u.UseUltimate());
        int p = r.deck[0].permPower; u.Fight(); Assert.IsTrue(u.events.Any(e => e.type == EventType.Ultimate)); Assert.AreEqual(1, r.gauge);
        Assert.Greater(r.deck[0].permPower, p); Assert.AreEqual(0, r.deck[0].battlePower, "필살기 효과는 그 전투에만");
        r.howls = 1; Assert.IsFalse(r.UltReady); new Battle(r, Enemy(1), 3).Fight(); new Battle(r, Enemy(1), 4).Fight(); new Battle(r, Enemy(1), 5).Fight();
        Assert.AreEqual(3, r.gauge); Assert.IsTrue(r.UltReady);
        r.howls = 1; r.gauge = 3; var lo = new Battle(r, Enemy(1), 6); lo.UseUltimate(); Assert.AreEqual(1, lo.ultK); // 최소 1
    }

    [Test] public void 아린_필살기는_소비한_울음만큼_폭력_사상_카드에_위력과_내구도를_준다()
    {
        EnemyCard("W", 0, 9999, Keyword.Taunt);
        var uq = d.cards.First(c => c.owner == "H1"); var r = Run(1, "U05", "U02", "C01", uq.id); r.howls = 12;
        var b = new Battle(r, Enemy(1), 1); Assert.IsTrue(b.UseUltimate()); Assert.AreEqual(12, b.ultSpent); Assert.AreEqual(0, r.Stack);
        var u5 = r.deck.First(c => c.def.id == "U05"); var u2 = r.deck.First(c => c.def.id == "U02"); var c1 = r.deck.First(c => c.def.id == "C01"); var q = r.deck.First(c => c.def == uq);
        Assert.AreEqual(d.Card("U05").power + 12, u5.Power); Assert.AreEqual(d.Card("U05").durability + 12, u5.MaxDurability);
        Assert.AreEqual(d.Card("U02").power + 12, u2.Power); Assert.AreEqual(d.Card("C01").power, c1.Power); Assert.AreEqual(uq.power, q.Power); // 공용, 고유는 아니다
        b.Fight(); Assert.AreEqual(BattleResult.Win, b.result);
        Assert.AreEqual(d.Card("U05").durability, u5.MaxDurability, "전투가 끝나면 사라진다"); Assert.AreEqual(0, u5.battlePower);
    }

    [Test] public void 필살기는_모두_소비한_수만큼_바로_효과를_낸다()
    {
        EnemyCard("S", 0, 5);
        // 진우: 전투가 시작될 때 적 카드 전부에 피해 n
        ch.id = "H5"; var r = Run(1, "U05"); r.howls = 3; var b = new Battle(r, Enemy(100, "S", "S", "S"), 1);
        Assert.IsTrue(b.UseUltimate()); Assert.AreEqual(3, b.ultSpent); Assert.IsTrue(b.Theirs.Where(c => c != null).All(c => c.Durability == 5));
        b.Fight(); Assert.IsTrue(b.Theirs.Where(c => c != null).All(c => c.Durability <= 2));
        // 이레: 내 카드 전부(공용 포함) 위력 +n
        ch.id = "H8"; r = Run(1, "U05", "C01"); r.howls = 4; b = new Battle(r, Enemy(100, "S"), 1); b.UseUltimate();
        Assert.AreEqual(d.Card("C01").power + 4, r.deck[1].Power); Assert.AreEqual(d.Card("U05").power + 4, r.deck[0].Power);
        // 세라: 전장의 폭력 사상 카드 중 가장 센 한 장에 위력 +2n, 질풍
        ch.id = "H3"; r = Run(1, "U02", "U03"); r.howls = 5; b = new Battle(r, Enemy(100, "S"), 1); b.UseUltimate();
        var top = r.deck.OrderByDescending(c => c.battlePower).First(); Assert.AreEqual(10, top.battlePower); Assert.IsTrue(top.Windfury); Assert.AreEqual(1, r.deck.Count(c => c.battlePower > 0));
        // 하율: 본체 n 회복, 신앙 사상 카드 내구도 +n
        ch.id = "H4"; r = Run(1, "R03"); r.missingHp = 5; r.prayers = 3; b = new Battle(r, Enemy(100, "S"), 1); b.UseUltimate();
        Assert.AreEqual(2, r.missingHp); Assert.AreEqual(d.Card("R03").durability + 3, r.deck[0].MaxDurability);
        // 라온: 신앙 사상 카드 내구도 +n과 이번 전투 환생 1회
        ch.id = "H9"; r = Run(1, "R03"); r.prayers = 2; b = new Battle(r, Enemy(100, "S"), 1); b.UseUltimate();
        Assert.IsTrue(r.deck[0].battleReborn); Assert.IsTrue(Battle.Snap(r.deck[0]).rebornReady);
        b.Fight(); r.deck[0].ClearBattleState(); Assert.IsFalse(r.deck[0].battleReborn);
        foreach (var w in d.characters) Assert.IsFalse(w.UltDescribe(0, 7).Contains("{"), w.name);
    }

    [Test] public void 카드_상점은_판_골드로_사고_팔고_다시_뽑고_등급을_올린다()
    {
        var r = Run(1); var t = d.tuning.shop; r.rerolls = 0; r.gold = 100;
        r.OpenShop(); Assert.AreEqual(t.offers[0], r.offers.Count); Assert.IsTrue(r.offers.All(o => o.card.star <= 1));
        Assert.IsTrue(r.offers.All(o => r.cards.Contains(o.card)));
        int had = r.AllCards.Count(); var o0 = r.offers[0]; Assert.IsTrue(r.BuyOffer(o0)); Assert.AreEqual(100 - t.buy, r.gold); Assert.AreEqual(had + 1, r.AllCards.Count()); Assert.IsFalse(r.offers.Contains(o0));
        Assert.IsTrue(r.RerollShop()); Assert.AreEqual(100 - t.buy - t.reroll, r.gold); Assert.AreEqual(t.offers[0], r.offers.Count);
        int cost = r.UpgradeCost; Assert.AreEqual(t.upgrade[0], cost); Assert.IsTrue(r.UpgradeShop()); Assert.AreEqual(2, r.shopTier); Assert.AreEqual(100 - t.buy - t.reroll - cost, r.gold);
        r.BattleDone(); Assert.AreEqual(t.upgrade[1] - t.discount, r.UpgradeCost); // 전투마다 싸진다
        var keep = r.offers[0]; r.ToggleFreeze(keep); r.OpenShop(); Assert.Contains(keep, r.offers); Assert.IsFalse(keep.frozen);
        int g = r.gold; var c = r.deck[0]; Assert.IsTrue(r.SellCard(c)); Assert.AreEqual(g + t.sell, r.gold); Assert.IsFalse(r.AllCards.Contains(c));
        while (r.AllCards.Count() > 1) r.SellCard(r.AllCards.First()); Assert.IsFalse(r.SellCard(r.AllCards.First()), "마지막 카드는 팔 수 없다");
        r.gold = 0; r.OpenShop(); Assert.IsFalse(r.BuyOffer(r.offers[0])); Assert.IsFalse(r.RerollShop());
        for (int i = 0; i < 9; i++) { r.gold = 999; r.UpgradeShop(); } Assert.AreEqual(t.upgrade.Length + 1, r.shopTier); Assert.IsFalse(r.CanUpgradeShop);
        var all = new List<CardDef>(); for (int i = 0; i < 100; i++) { r.gold = 99; r.RerollShop(); all.AddRange(r.offers.Select(x => x.card)); }
        Assert.IsTrue(all.Any(x => x.star >= 5));
    }

    [Test] public void 전투_보상에는_카드가_없다()
    {
        var r = Run(5); for (int i = 0; i < 50; i++) { var w = r.RollReward(EnemyTier.Weak); Assert.IsNotNull(w); }
        Assert.IsFalse(typeof(Reward).GetField("cardChoices") != null);
    }

    [Test] public void 야수_신발은_공용_카드_공격에도_울음을_낸다()
    {
        EnemyCard("W", 0, 9999, Keyword.Taunt);
        d.tuning.maxAttacksPerTurn = 1; ch.equipped[5] = "X06";
        var b = new Battle(Run(1, "C06"), Enemy(10, "W"), 1);
        b.Fight(); Assert.AreEqual(2, b.run.howls);
    }

    [Test] public void 임무는_한_번만_보상한다()
    {
        EnemyCard("W", 0, 9999, Keyword.Taunt);
        d.tuning.maxAttacksPerTurn = 10;
        var r = Run(1, "C15"); new Battle(r, Enemy(10, "W"), 1).Fight();
        Assert.AreEqual(d.Card("C15").power + 1, r.deck[0].Power); Assert.IsTrue(r.deck[0].questDone);
    }

    [Test] public void 첫_울음은_첫_손패에_있고_파괴되면_보장되지_않는다()
    {
        for (int s = 0; s < 100; s++)
        {
            var r = Run(s, "C01", "C01", "C01", "C01", "C01", "C01", "C01", "C01", "U01");
            Assert.IsTrue(new Battle(r, Enemy(5, "N01")).Mine.Any(c => c.def.id == "U01"));
            r.deck[8].destroyed = true;
            Assert.IsFalse(new Battle(r, Enemy(5, "N01")).Mine.Any(c => c.def.id == "U01"));
        }
    }

    [Test] public void 멀리건은_4장까지_한_번이고_카드_상태를_보존한다()
    {
        var r = Run(1, "C01", "C02", "C03", "C04", "C05", "C06", "C07", "C08");
        foreach (var c in r.deck) c.missing = 1;
        var b = new Battle(r, Enemy(5, "N01"));
        Assert.IsFalse(b.Mulligan(new List<int> { 0, 1, 2, 3, 4 }));
        var old = new[] { b.Mine[0], b.Mine[1] };
        Assert.IsTrue(b.Mulligan(new List<int> { 0, 1 }));
        Assert.IsFalse(old.Contains(b.Mine[0]) || old.Contains(b.Mine[1]));
        Assert.IsTrue(r.deck.All(c => c.missing == 1)); Assert.AreEqual(6, b.Mine.Distinct().Count());
        Assert.IsFalse(b.Mulligan(new List<int> { 2 }));
    }

    [Test] public void 카드_손상과_파괴는_다음_전투로_이어진다()
    {
        var r = Run(1, "C01", "C02"); r.deck[0].missing = 2; r.deck[1].destroyed = true;
        var b = new Battle(r, Enemy(5, "N01"));
        Assert.AreEqual(1, b.Mine.Count(c => c != null)); Assert.AreEqual(d.Card("C01").durability - 2, b.Mine.First(c => c != null).Durability);
    }

    [Test] public void 사망하면_장비를_잃고_결손이_남으며_보관함은_안전하다()
    {
        var m = MetaState.New(d); ch = m.characters[0];
        m.Equip(d, ch, "E05");
        var r = Run(1); r.loot.Add(d.Equip("E20"));
        r.Die(m);
        Assert.IsTrue(ch.equipped.All(e => e == ""));
        CollectionAssert.AreEqual(new[] { "E12" }, m.stash);
    }

    [Test] public void 탈출하면_장비와_경험치를_반출하고_다음_스테이지가_열린다()
    {
        var m = MetaState.New(d); ch = m.characters[0];
        var r = Run(1); r.loot.Add(d.Equip("E20")); r.exp = 70;
        Assert.AreEqual(1, r.Escape(m, false));
        Assert.Contains("E20", m.stash); Assert.AreEqual(1, m.unlockedStage); Assert.AreEqual(2, ch.level); Assert.AreEqual(10, ch.exp);
    }


    [Test] public void 휴식하면_파괴된_카드가_모두_돌아오고_본체는_그대로다()
    {
        var r = Run(1); r.missingHp = 20; r.howls = 0;
        r.deck[0].missing = 99; r.deck[0].destroyed = true; r.deck[1].destroyed = true; r.deck[2].missing = 1;
        Assert.AreEqual(2, r.Rest());
        Assert.AreEqual(6, r.Usable.Count()); Assert.AreEqual(r.deck[0].MaxDurability, r.deck[0].Durability);
        Assert.AreEqual(0, r.deck[2].missing); Assert.AreEqual(20, r.missingHp);
    }

    [Test] public void 얻은_카드는_바로_덱에_들어가고_상한을_넘으면_자리가_날_때까지_기다린다()
    {
        d.tuning.deckMax = 7;
        var r = Run(1); r.AddCard(d.Card("C01")); Assert.AreEqual(7, r.Usable.Count());
        r.AddCard(d.Card("C02")); Assert.AreEqual(7, r.Usable.Count()); Assert.AreEqual(1, r.waiting.Count);
        r.deck[0].destroyed = true;
        new Battle(r, d.enemies[0]); Assert.AreEqual(7, r.Usable.Count()); Assert.AreEqual(0, r.waiting.Count);
        r.Rest(); Assert.AreEqual(7, r.Usable.Count()); Assert.AreEqual(1, r.waiting.Count);
        Assert.AreEqual(8, r.AllCards.Count(c => c.Alive));
    }


    [Test] public void 구슬은_탈출해야_반출되고_레벨을_올린다()
    {
        var m = MetaState.New(d); ch = m.characters[0];
        var dead = Run(1); dead.orbs = 5; dead.Die(m); Assert.AreEqual(0, m.orbs);
        var r = Run(1); r.orbs = 5; r.Escape(m, false); Assert.AreEqual(5, m.orbs);
        Assert.AreEqual(3, m.OrbsToNext(d, ch));
        Assert.AreEqual(1, m.UseOrbs(d, ch, 3)); Assert.AreEqual(2, m.orbs); Assert.AreEqual(2, ch.level);
        ch.level = d.tuning.maxLevel; Assert.AreEqual(0, m.UseOrbs(d, ch, 2)); Assert.AreEqual(2, m.orbs);
    }

    [Test] public void 예전_수치_에셋은_고친_값을_지키며_새_항목만_채운다()
    {
        var old = DefaultContent.Create(); old.version = 0; old.tuning.weak.goldMin = 77; old.tuning.weak.orbMin = old.tuning.weak.orbMax = 0;
        Assert.IsTrue(old.Migrate()); Assert.AreEqual(77, old.tuning.weak.goldMin); Assert.AreEqual(1, old.tuning.weak.orbMax); Assert.IsFalse(old.Migrate());
    }

    [Test] public void 중반에는_항상_세_갈래_이상이고_전투와_비전투가_섞이며_화톳불을_고를_수_있다()
    {
        var t = d.tuning;
        for (int s = 0; s < 500; s++)
        {
            var m = MapState.Generate(t, new Rng(s));
            foreach (var n in m.nodes.Where(n => n.row >= t.midRowFrom && n.row <= t.midRowTo && n.next.Count > 0))
            {
                var ways = n.next.Select(i => m.nodes[i]).Where(x => x.next.Count > 0).ToList();
                Assert.GreaterOrEqual(ways.Count, 3);
                int fights = ways.Count(x => x.type == NodeType.Battle || x.type == NodeType.Elite);
                Assert.Greater(fights, 0); Assert.Less(fights, ways.Count);
                if (n.row == t.campRow - 1) Assert.IsTrue(ways.Any(x => x.type == NodeType.Camp));
                if (n.row == t.altarRow - 1) Assert.IsTrue(ways.Any(x => x.type == NodeType.Altar));
            }
        }
    }

    [Test] public void 적은_깊이_들어갈수록_강해지고_첫_스테이지는_완만하다()
    {
        var r = Run(1); var e = d.enemies.Find(x => x.id == "D1");
        r.map.current = r.map.nodes.Find(n => n.row == 1).id; var a = new Battle(r, e).Theirs[0];
        r.map.current = r.map.nodes.Find(n => n.row == 9).id;
        d.tuning.stages[0].depthPct = 60; Assert.AreEqual(a.Power + 2, new Battle(r, e).Theirs[0].Power); // 60%면 8 x 0.6 x 0.5 = 2.4
        d.tuning.stages[0].depthPct = 100; var b = new Battle(r, e).Theirs[0];
        Assert.AreEqual(a.Power + 4, b.Power); Assert.AreEqual((a.MaxDurability * 244 + 99) / 100, b.MaxDurability, 1);
    }

    [Test] public void 사망하면_재료와_설계도를_잃고_탈출하면_가져온다()
    {
        var m = MetaState.New(d); ch = m.characters[0];
        RunState Loot() { var r = new RunState(d, ch, 0, 1, m); r.mats[5] = 3; r.notes = 4; r.blueprints.Add("E02"); return r; }
        Loot().Die(m); Assert.AreEqual(0, Mats.Total(m.mats)); Assert.AreEqual(0, m.notes); Assert.IsEmpty(m.blueprints);
        Loot().Escape(m, false); Assert.AreEqual(3, m.mats[5]); Assert.AreEqual(4, m.notes); CollectionAssert.AreEqual(new[] { "E02" }, m.blueprints);
    }

    [Test] public void 설계도는_연구를_마쳐야_제작할_수_있고_제작에는_시간이_든다()
    {
        var m = MetaState.New(d); m.blueprints.Add("E06"); m.notes = 5;
        m.mats[Mats.Id(MatLine.Metal, 0)] = 12; m.mats[Mats.Id(MatLine.Metal, 1)] = 4;
        Assert.IsFalse(m.StartResearch(d, "E06"), "2랭크는 연구소 Lv.2"); m.facilities = new[] { 2, 2, 2, 1, 1 };
        Assert.IsFalse(m.CraftEquip(d, "E06")); Assert.IsTrue(m.StartResearch(d, "E06")); Assert.AreEqual(1, m.notes);
        Assert.IsFalse(m.CraftEquip(d, "E06"));
        Later(m, 3419); Assert.IsTrue(m.Researching, "연구소 Lv.2는 5% 빠르다"); Later(m, 1); Assert.IsFalse(m.Researching);
        Assert.AreEqual(171, m.CraftSeconds(d, "E06")); Assert.AreEqual(28, m.CraftSeconds(d, "E01"));
        Assert.IsTrue(m.CraftEquip(d, "E06")); Assert.AreEqual(1, Mats.Total(m.mats)); Assert.IsFalse(m.stash.Contains("E06"));
        Later(m, 170); Assert.IsFalse(m.stash.Any(k => Mods.Base(k) == "E06")); Later(m, 1); Assert.IsTrue(m.stash.Any(k => Mods.Base(k) == "E06"), "다 만든 장비는 접두사가 붙어 들어간다"); Assert.IsEmpty(m.craftJobs);
    }

    [Test] public void 시설은_골드와_재료로_올리고_거점_레벨을_넘지_못한다()
    {
        var m = MetaState.New(d); m.blueprints.Add("E07"); m.notes = 100; m.gold = 100000; for (int i = 0; i < Mats.Count; i++) m.mats[i] = 999;
        Assert.AreEqual(3, d.Equip("E07").star); Assert.IsFalse(m.StartResearch(d, "E07"));
        Assert.IsFalse(m.CanBuild(d, Facility.Lab)); Assert.AreEqual("거점 레벨 2 필요", m.BuildBlock(d, Facility.Lab));
        Assert.AreEqual("계정 레벨 3 필요", m.BuildBlock(d, Facility.Base)); m.accountLevel = 6;
        int gold = m.gold, metal = m.mats[Mats.Id(MatLine.Metal, 0)];
        Assert.IsTrue(m.Build(d, Facility.Base)); Assert.AreEqual(2, m.Level(Facility.Base)); Assert.AreEqual(gold - 300, m.gold); Assert.AreEqual(metal - 5, m.mats[Mats.Id(MatLine.Metal, 0)]);
        Assert.IsTrue(m.Build(d, Facility.Lab)); Assert.IsFalse(m.Build(d, Facility.Lab)); Assert.IsFalse(m.StartResearch(d, "E07"));
        Assert.IsTrue(m.Build(d, Facility.Base)); Assert.IsTrue(m.Build(d, Facility.Lab)); Assert.AreEqual(3, m.Level(Facility.Lab)); Assert.IsTrue(m.StartResearch(d, "E07"));
        Assert.IsFalse(m.Build(d, Facility.Base), "거점 Lv.4는 계정 레벨 10");
        // 9레벨부터 심층 핵이 든다
        m.facilities = new[] { 10, 8, 1, 1, 1 }; var cost = m.BuildMats(d, Facility.Lab); Assert.AreEqual(1, cost[Mats.Core]); Assert.AreEqual(12, cost[Mats.Id(MatLine.Electronic, 3)]);
        Assert.AreEqual(100 * (8 * 8 + 1), m.BuildGold(d, Facility.Lab));
    }

    [Test] public void 시설_레벨은_대기열_시간_개조를_바꾼다()
    {
        var m = MetaState.New(d); m.notes = 100; m.gold = 1000000; for (int i = 0; i < Mats.Count; i++) m.mats[i] = 9999;
        Assert.AreEqual(1, m.LabSlots(d)); Assert.AreEqual(1, m.CraftSlots(d)); Assert.AreEqual(1, m.ModSlots(d)); Assert.AreEqual(1, m.ExploreSlots(d));
        m.known.Add("E01"); m.known.Add("E05");
        Assert.IsTrue(m.CraftEquip(d, "E01")); Assert.IsFalse(m.CraftEquip(d, "E05"), "제작 자리 1개");
        m.facilities = new[] { 10, 10, 10, 10, 10 };
        Assert.AreEqual(3, m.LabSlots(d)); Assert.AreEqual(4, m.CraftSlots(d)); Assert.AreEqual(3, m.ModSlots(d)); Assert.AreEqual(5, m.ExploreSlots(d));
        Assert.IsTrue(m.CraftEquip(d, "E05")); Assert.AreEqual(2, m.craftJobs.Count);
        Assert.AreEqual(30 * 55 / 100, m.CraftSeconds(d, "E01")); Assert.AreEqual(d.tuning.craft[2].minutes * 60L * 55 / 100, m.ResearchSeconds(d, "E07"));
        m.blueprints.AddRange(new[] { "E07", "E13", "E19" }); m.blueprints.Add(d.equips.First(e => e.star == 6).id);
        Assert.IsTrue(m.StartResearch(d, "E07")); Assert.IsTrue(m.StartResearch(d, "E13")); Assert.IsTrue(m.StartResearch(d, "E19")); Assert.IsFalse(m.LabFree(d));
        MetaState.ModCost(d, "E05", out _, out int full); m.ModPrice(d, "E05", out _, out int cut); Assert.AreEqual(System.Math.Max(1, full - 5), cut);
        var r = new RunState(d, m.characters[0], 0, 1, m); Assert.AreEqual(3, r.rerolls); Assert.AreEqual(3, r.mend);
        m.crystals = 100; var j = m.craftJobs[0]; Assert.AreEqual(5, m.CraftSkipCost(d, j)); Assert.IsTrue(m.SkipCraft(d, j)); Assert.AreEqual(95, m.crystals); Assert.IsTrue(m.stash.Any(k => Mods.Base(k) == "E01"));
    }

    [Test] public void 시설은_카드_정비와_다시_뽑기에_적용된다()
    {
        var m = MetaState.New(d); ch = m.characters[0]; m.facilities = new[] { 5, 1, 1, 1, 1 };
        var r = new RunState(d, ch, 0, 1, m); Assert.AreEqual(1, r.mend);
        Assert.AreEqual(2, r.rerolls); r.gold = 0; r.OpenShop(); Assert.IsTrue(r.RerollShop()); Assert.IsTrue(r.RerollShop()); Assert.IsFalse(r.RerollShop()); // 거점 레벨만큼 카드 상점 무료 다시 뽑기
    }

    [Test] public void 분해는_한_단계_낮은_재료_셋을_주고_일반과_전설은_안_된다()
    {
        var m = MetaState.New(d); m.mats[2] = 1; m.mats[0] = 1; m.mats[Mats.Core] = 1;
        Assert.IsTrue(m.Recycle(d, 2)); Assert.AreEqual(3, m.mats[1]); Assert.AreEqual(0, m.mats[2]);
        Assert.IsFalse(m.Recycle(d, 2)); Assert.IsFalse(m.Recycle(d, 0)); Assert.IsFalse(m.Recycle(d, Mats.Core));
    }

    [Test] public void 약한_적은_표시한_계열의_일반_재료만_주고_장비는_희소하다()
    {
        var r = Run(3); var dog = d.enemies.Find(e => e.id == "W2"); int gear = 0;
        for (int i = 0; i < 300; i++)
        {
            var w = r.RollReward(dog);
            Assert.AreEqual(Mats.Total(w.mats), w.mats[Mats.Id(MatLine.Beast, 0)]); Assert.AreEqual(0, w.notes + w.equips.Count); Assert.IsNull(w.blueprint);
            gear += r.RollReward(EnemyTier.Danger).equips.Count;
        }
        Assert.Less(gear, 15);
        foreach (var n in r.map.nodes.Where(n => MapState.Fights(n))) { Assert.AreEqual(n.tier, n.enemy.tier); Assert.IsNotEmpty(n.enemy.lines); }
    }

    [Test] public void 가진_설계도는_다시_나오지_않고_모두_모으면_연구_자료를_준다()
    {
        var m = MetaState.New(d); var r = new RunState(d, m.characters[0], 0, 1, m); d.tuning.despair.blueprintChance = 100;
        int pool = d.equips.Count - d.tuning.startingEquips.Length;
        for (int i = 0; i < pool; i++) { var w = r.RollReward(EnemyTier.Despair); Assert.IsFalse(m.known.Contains(w.blueprint) || r.blueprints.Contains(w.blueprint)); r.Grant(w); }
        Assert.AreEqual(pool, r.blueprints.Distinct().Count());
        var last = r.RollReward(EnemyTier.Despair); Assert.IsNull(last.blueprint); Assert.AreEqual(d.tuning.despair.notes + d.tuning.duplicateNotes, last.notes);
    }

    [Test] public void 예전_세이브는_가진_것을_지키며_새_항목을_채운다()
    {
        var m = new MetaState { mats = null, facilities = null, blueprints = null, known = null, research = null, orbs = 7 }; m.stash.Add("E20"); m.characters.Add(new CharacterState());
        m.Normalize(d); m.Normalize(d);
        Assert.AreEqual(7, m.orbs); Assert.Contains("E20", m.stash); Assert.AreEqual(Mats.Count, m.mats.Length); Assert.AreEqual(1, m.Level(Facility.Lab)); Assert.AreEqual(5, m.facilities.Length); CollectionAssert.AreEquivalent(d.tuning.startingEquips, m.known);
    }

    [Test] public void 맵에는_항상_도달_가능한_개구멍과_보스가_있다()
    {
        for (int s = 0; s < 500; s++)
        {
            var m = MapState.Generate(d.tuning, new Rng(s));
            Assert.IsTrue(m.Valid());
            Assert.AreEqual(0, m.nodes.Find(n => n.type == NodeType.Burrow).next.Count);
            Assert.IsFalse(m.nodes.Find(n => n.type == NodeType.Boss).seen);
        }
    }

    [Test] public void 봇이_세_스테이지를_예외_없이_끝까지_진행한다()
    {
        for (int s = 0; s < 150; s++)
        {
            var c = new CharacterState();
            Assert.That(Autoplayer.PlayRun(d, c, s % 3, s, s % 2 == 0).outcome, Is.Not.EqualTo("막힘"));
        }
    }

    // ---------- 거점 성장 2차, 3차 ----------
    static readonly System.DateTime Noon = new System.DateTime(2026, 12, 16, 12, 0, 0); // 수요일

    [Test] public void 거점_상점은_새벽_5시에_바뀌고_수량과_골드만큼만_판다()
    {
        var m = MetaState.New(d); Assert.IsTrue(m.Refresh(d, Noon, new Rng(1)));
        Assert.AreEqual(d.tuning.growth.shopSlots, m.shop.Count); Assert.AreEqual(m.shop.Count, m.shop.Select(x => x.mat).Distinct().Count());
        Assert.IsTrue(m.shop.All(x => x.price == d.tuning.growth.matPrice[x.mat] && x.left > 0 && !Mats.Legend(x.mat)));
        var s = m.shop[0]; int stock = s.left;
        Assert.AreEqual(0, m.BuyGold(s, 1)); m.gold = s.price * 3 + 1;
        Assert.AreEqual(3, m.BuyGold(s, 99)); Assert.AreEqual(1, m.gold); Assert.AreEqual(3, m.mats[s.mat]); Assert.AreEqual(stock - 3, s.left);
        m.gold = 100000; Assert.AreEqual(stock - 3, m.BuyGold(s, 99)); Assert.AreEqual(0, m.BuyGold(s, 1));
        Assert.IsFalse(m.Refresh(d, Noon.AddHours(16), new Rng(2))); Assert.AreEqual(0, m.shop[0].left); // 다음 날 04:00
        Assert.IsTrue(m.Refresh(d, Noon.AddHours(17), new Rng(2))); Assert.IsTrue(m.shop.All(x => x.left > 0));
    }

    [Test] public void 골드는_탈출하면_거점으로_오고_사망하면_잃는다()
    {
        var m = MetaState.New(d); var r = new RunState(d, m.characters[0], 0, 1, m) { gold = 70 }; r.Escape(m, false); Assert.AreEqual(70, m.gold);
        r = new RunState(d, m.characters[0], 0, 2, m) { gold = 70 }; r.Die(m); Assert.AreEqual(70, m.gold);
    }

    [Test] public void 가챠는_10회마다_SR을_보장하고_천장에서_SSR이_나온다()
    {
        int sr = 0, ssr = 0, n = 0;
        for (int s = 0; s < 400; s++)
        {
            var m = MetaState.New(d); var l = m.Pull(d, 10, new Rng(s)); Assert.AreEqual(0, m.crystals); Assert.IsNull(m.Pull(d, 1, new Rng(1)));
            Assert.IsTrue(l.Any(x => x.who.grade >= Grade.SR)); Assert.AreEqual(3 + l.Count(x => x.isNew), m.characters.Count);
            Assert.AreEqual(l.Where(x => !x.isNew).Sum(x => d.tuning.growth.duplicateSeals[(int)x.who.grade - 1]), m.characters.Sum(c => c.coins)); // 중복은 그 캐릭터의 승급 코인
            Assert.AreEqual(m.characters.Count, m.characters.Select(c => c.id).Distinct().Count());
            foreach (var x in l.Take(9)) { n++; if (x.who.grade == Grade.SR) sr++; if (x.who.grade == Grade.SSR) ssr++; }
        }
        Assert.That(100f * sr / n, Is.InRange(14f, 20f)); Assert.That(100f * ssr / n, Is.InRange(2f, 4.2f));
        d.tuning.growth.gachaRate = new[] { 100, 0, 0 }; var p = MetaState.New(d); p.crystals = 150 * 61; var rng = new Rng(1);
        for (int i = 0; i < 60; i++) Assert.AreEqual(Grade.R, p.Pull(d, 1, rng)[0].who.grade);
        Assert.AreEqual(Grade.SSR, p.Pull(d, 1, rng)[0].who.grade); Assert.AreEqual(0, p.sinceSSR);
    }

    [Test] public void 캐릭터는_공용_카드와_같은_사상_카드와_자기_고유_카드만_쓴다()
    {
        Assert.AreEqual(9, d.characters.Count); Assert.AreEqual(3, d.characters.Count(c => c.grade == Grade.Base));
        Assert.AreEqual(5, d.characters.Count(c => c.creed == Creed.Violence)); Assert.AreEqual(4, d.characters.Count(c => c.creed == Creed.Faith));
        foreach (var w in d.characters)
        {
            var mine = d.cards.Where(c => c.owner == w.id).ToList();
            Assert.That(mine.Count, Is.InRange(2, 3), w.name); Assert.IsTrue(mine.All(c => c.creed == w.creed && c.unique)); Assert.IsTrue(mine.Any(c => c.starter));
            var l = d.CardsFor(w.id);
            Assert.AreEqual(20 + 12 + mine.Count, l.Count, w.name);
            Assert.IsTrue(l.All(c => !c.Own || c.creed == w.creed)); Assert.IsTrue(l.Where(c => c.unique).All(c => c.owner == w.id));
            Assert.IsTrue(l.All(c => !c.Describe(0).Contains("{")));
            Assert.IsFalse(w.ultText.Replace("{2n}", "").Replace("{n}", "").Replace("{k}", "").Replace("{2k}", "").Replace("{3k}", "").Contains("{")); Assert.AreNotEqual(UltKind.None, w.ult);
            var r = new RunState(d, new CharacterState { id = w.id }, 0, 5); Assert.IsTrue(r.deck.All(c => l.Contains(c.def))); Assert.AreEqual(6, r.deck.Count);
            Assert.AreEqual(w.creed, r.creed);
            for (int i = 0; i < 50; i++) Assert.Contains(r.RollCard(new[] { 1, 1, 1, 1, 1, 1 }), l);
        }
        Assert.AreEqual(9, Relations.Pairs.Length); Assert.IsTrue(Relations.Pairs.All(p => d.Character(p.Item1).creed == d.Character(p.Item2).creed));
    }

    [Test] public void 인연을_맺은_같은_사상_캐릭터의_고유_카드를_함께_쓴다()
    {
        var m = MetaState.New(d); var a = Own(m, "H1"); Own(m, "H3");
        Assert.IsEmpty(Relations.SharedPartners(d, m, a));
        var other = d.cards.Where(c => c.owner == "H3").ToList(); Assert.IsFalse(d.CardsFor("H1", Relations.SharedPartners(d, m, a)).Any(c => other.Contains(c)));
        m.GetBond("H1", "H3").exp = d.tuning.social.bondExp[d.tuning.social.shareBondLevel - 1];
        CollectionAssert.AreEqual(new[] { "H3" }, Relations.SharedPartners(d, m, a).ToArray());
        var l = d.CardsFor("H1", Relations.SharedPartners(d, m, a)); Assert.IsTrue(other.All(c => l.Contains(c)));
        var r = new RunState(d, a, 0, 1, m); Assert.IsTrue(other.All(c => r.cards.Contains(c)));
        m.collected.AddRange(other.Select(c => c.id)); m.accountLevel = 9; a.rank = 20;
        var deck = new List<string>(MetaState.DeckOf(d, a)); deck[0] = other.First(c => c.starter).id; Assert.IsTrue(m.DeckValid(d, a, deck), "인연 상대의 고유 카드를 시작 덱에 넣는다");
        Assert.IsFalse(Relations.SharedPartners(d, m, Own(m, "H2")).Contains("H1"));
    }
    static CharacterState Own(MetaState m, string id) { var c = m.Owned(id); if (c == null) m.characters.Add(c = new CharacterState { id = id }); return c;
    }

    [Test] public void 시작_덱은_모은_카드와_별_예산_안에서만_바꾼다()
    {
        var m = MetaState.New(d); var c = m.characters[0]; m.accountLevel = 4;
        Assert.IsFalse(m.SwapDeck(d, c, 0, "C01")); // 아직 모으지 않았다
        var r = new RunState(d, c, 0, 1, m); r.AddCard(r.cards.Find(x => x.id == "C01")); r.AddCard(r.cards.Find(x => x.id == "C05")); r.deck.Find(x => x.def.id == "C05").destroyed = true;
        r.Escape(m, false); Assert.AreEqual(new[] { "C01" }, m.collected.ToArray()); Assert.AreEqual(new[] { "C01" }, r.newCards.ToArray());
        Assert.IsTrue(m.SwapDeck(d, c, 0, "C01")); Assert.IsTrue(m.SwapDeck(d, c, 1, "C01")); Assert.IsFalse(m.SwapDeck(d, c, 2, "C01")); // 같은 카드는 2장
        m.collected.Add("C05"); Assert.IsFalse(m.SwapDeck(d, c, 2, "C05")); // 별 예산 6
        c.coins = 1; Assert.IsTrue(m.RankUp(d, c)); Assert.AreEqual(0, c.coins); Assert.AreEqual(6, MetaState.Budget(d, c)); Assert.IsFalse(m.SwapDeck(d, c, 2, "C05")); // 10성 전에는 별이 그대로
        c.rank = 9; c.coins = 99; Assert.IsTrue(m.RankUp(d, c)); Assert.AreEqual(10, c.rank); Assert.AreEqual(8, MetaState.Budget(d, c)); Assert.IsTrue(m.SwapDeck(d, c, 2, "C05"));
        Assert.AreEqual(1, new RunState(d, c, 0, 1, m).deck.Count(x => x.def.id == "C05")); c.coins = 0; Assert.IsFalse(m.RankUp(d, c));
        m.accountLevel = 3; Assert.IsFalse(m.SwapDeck(d, c, 2, "U01"));
    }

    [Test] public void 레벨_보너스는_2레벨마다_내구도_4레벨마다_위력이다()
    {
        ch.level = 4; var c = Run(1, "C01").deck[0]; Assert.AreEqual(5, c.Power); Assert.AreEqual(7, c.MaxDurability);
        ch.level = 10; c = Run(1, "C01").deck[0]; Assert.AreEqual(6, c.Power); Assert.AreEqual(10, c.MaxDurability);
        Assert.AreEqual(Run(1).MaxHp - d.tuning.hpPerLevel * (ch.level - 1) + 9 * d.tuning.hpPerLevel, new RunState(d, new CharacterState { level = 10 }, 0, 1).MaxHp);
    }

    [Test] public void 크리스탈로_연구를_바로_끝내고_재료를_산다()
    {
        var m = MetaState.New(d); m.crystals = 40;
        m.blueprints.Add("E01"); m.notes = 2; m.StartResearch(d, "E01"); Assert.IsTrue(m.SkipResearch(d, m.labJobs[0])); Assert.AreEqual(20, m.crystals); Assert.Contains("E01", m.known);
        Assert.IsFalse(m.BuyCrystalMats(d, MatLine.Beast, 2)); m.crystals = 120; Assert.IsTrue(m.BuyCrystalMats(d, MatLine.Beast, 2)); Assert.AreEqual(2, m.mats[Mats.Id(MatLine.Beast, 2)]); m.crystals = 9999; Assert.IsFalse(m.BuyCrystalMats(d, MatLine.Beast, 3));
    }

    [Test] public void 퀘스트는_판이_끝나면_오르고_날과_주가_바뀌면_새로_채운다()
    {
        var m = MetaState.New(d); m.Refresh(d, Noon, new Rng(1)); Assert.IsEmpty(m.daily); Assert.IsEmpty(m.weekly);
        m.accountLevel = 5; m.Refresh(d, Noon, new Rng(1)); Assert.AreEqual(3, m.daily.Count); Assert.AreEqual(3, m.weekly.Count);
        m.daily = new List<Quest> { new Quest { kind = QuestKind.Win, goal = 5 }, new Quest { kind = QuestKind.Altar } };
        var r = new RunState(d, m.characters[0], 0, 1, m) { battlesWon = 7 }; r.UseAltar(r.deck[0]); Assert.IsFalse(m.daily[1].Done); r.Die(m);
        Assert.AreEqual(5, m.daily[0].progress); Assert.IsTrue(m.daily[1].Done);
        int cr = m.crystals; Assert.IsTrue(m.Claim(d, m.daily[0], new Rng(1))); Assert.IsFalse(m.Claim(d, m.daily[0], new Rng(1))); Assert.GreaterOrEqual(m.crystals, cr + 20); Assert.AreEqual(1, m.weekly.Find(q => q.kind == QuestKind.Daily).progress);
        string week = m.weeklyKey; Assert.AreEqual("20261214", week);
        m.Refresh(d, Noon.AddDays(1), new Rng(2)); Assert.IsTrue(m.daily.All(q => q.progress == 0)); Assert.AreEqual(1, m.weekly.Find(q => q.kind == QuestKind.Daily).progress);
        m.Refresh(d, new System.DateTime(2026, 12, 21, 4, 59, 0), new Rng(2)); Assert.AreEqual(week, m.weeklyKey); m.Refresh(d, new System.DateTime(2026, 12, 21, 5, 0, 0), new Rng(2)); Assert.AreEqual("20261221", m.weeklyKey); Assert.IsTrue(m.weekly.All(q => q.progress == 0));
    }

    [Test] public void 업적은_한_번만_받고_장비_없이_탈출을_구분한다()
    {
        var m = MetaState.New(d); var naked = Achievement.All.Find(a => a.id == "naked"); var boss = Achievement.All.Find(a => a.id == "stage1");
        Assert.IsTrue(m.Equip(d, m.characters[0], "E05")); new RunState(d, m.characters[0], 9, 1, m).Escape(m, true); // 1-10 보스: 1챕터 클리어
        Assert.IsFalse(m.CanClaim(naked)); Assert.AreEqual(1, m.characters[0].coins); int c = m.crystals; Assert.IsTrue(m.Claim(boss)); Assert.IsFalse(m.Claim(boss)); Assert.AreEqual(c + 100, m.crystals);
        new RunState(d, m.characters[1], 0, 1, m).Escape(m, false); Assert.IsTrue(m.CanClaim(naked));
    }

    [Test] public void 개조는_조건을_지키고_저장된_id로_수치를_더한다()
    {
        var m = MetaState.New(d); var c = m.characters[0]; m.mats[Mats.Id(MatLine.Metal, 1)] = 5; m.mats[Mats.Id(MatLine.Metal, 2)] = 3;
        Assert.IsFalse(m.Mod(d, null, "E05", 'H')); m.accountLevel = 6; m.facilities[(int)Facility.ModShop] = 3;
        Assert.IsFalse(m.Mod(d, null, "E05", 'P')); Assert.IsTrue(m.Mod(d, null, "E05", 'H')); Assert.IsFalse(m.CanMod(d, "E05+H", 'H'));
        Assert.IsTrue(m.Equip(d, c, "E05+H")); Assert.IsTrue(m.Mod(d, c, "E05+H", 'D')); Assert.AreEqual("E05+HD", c.equipped[1]);
        var e = d.Equip("E05+HD"); Assert.AreEqual(18, e.hpFlat); Assert.AreEqual(2, e.durFlat); Assert.AreEqual(10, d.Equip("E05").hpFlat);
        m.Normalize(d); Assert.AreEqual("E05+HD", c.equipped[1]);
        var r = new RunState(d, c, 0, 1, m); Assert.AreEqual(48, r.MaxHp); r.Escape(m, false); Assert.AreEqual("E05+HD", c.equipped[1]);
        new RunState(d, c, 0, 1, m).Die(m); Assert.AreEqual("", c.equipped[1]);
    }

    [Test] public void 장비_키는_강화_접두사_모듈을_함께_담는다()
    {
        string k = Gear.Make("E05", "HD", "P01", new[] { "MH2", "MP3" });
        Assert.AreEqual("E05+HD~P01#MH2.MP3", k); Assert.AreEqual("E05", Mods.Base(k)); Assert.AreEqual("HD", Mods.Of(k)); Assert.AreEqual("P01", Gear.Prefix(k));
        CollectionAssert.AreEqual(new[] { "MH2", "MP3" }, Gear.Modules(k)); Assert.AreEqual("E05+HDP~P01#MH2.MP3", Mods.Add(k, 'P'));
        Assert.AreEqual("E05~P01", Gear.WithPrefix("E05", "P01")); Assert.AreEqual("E05+H#MD1", Gear.WithModules("E05+H", new[] { "MD1" }));
        var b = d.Equip("E05"); var e = d.Equip(k);
        Assert.AreEqual(b.hpFlat + d.tuning.growth.modHp + 4 + 6, e.hpFlat, "강화 + 단단한(1랭크 1배) + 생명 모듈 2랭크");
        Assert.AreEqual(b.durFlat + d.tuning.growth.modDurability, e.durFlat); Assert.AreEqual(b.powFlat + 1, e.powFlat);
        StringAssert.StartsWith("단단한 ", e.name);
        // 장비마다 모듈 칸이 다르다
        var counts = d.equips.Select(Gear.Sockets).ToList(); Assert.AreEqual(0, counts.Min()); Assert.AreEqual(3, counts.Max());
        Assert.AreNotEqual(Gear.Sockets(d.Equip("E01")), Gear.Sockets(d.Equip("E05")) + 99);
        foreach (var x in d.equips) Assert.LessOrEqual(Gear.Sockets(x), (x.star + 1) / 2, x.id);
        // 접두사 목록은 부위 묶음마다 다르다
        Assert.IsTrue(Gear.PoolFor(EquipSlot.Head).All(p => p.group == 0)); Assert.IsTrue(Gear.PoolFor(EquipSlot.LeftArm).All(p => p.group == 1));
        CollectionAssert.AreEquivalent(Gear.PoolFor(EquipSlot.Head), Gear.PoolFor(EquipSlot.Body)); CollectionAssert.AreNotEquivalent(Gear.PoolFor(EquipSlot.Head), Gear.PoolFor(EquipSlot.RightArm));
        Assert.AreEqual(2, Gear.Scale(3)); Assert.AreEqual(3, Gear.Scale(6));
    }

    [Test] public void 모듈은_칸에_끼우고_골드로_빼며_랭크업하면_돌아온다()
    {
        var m = MetaState.New(d); var c = m.characters[0]; m.gold = 10000;
        var three = d.equips.First(x => x.star == 1 && Gear.Sockets(x) == 1).id; m.stash.Add(three); m.modules.AddRange(new[] { "MH1", "MP1", "MD1" });
        Assert.IsTrue(m.CanSocket(d, three, "MH1")); Assert.IsFalse(m.CanSocket(d, three, "MH2"), "없는 모듈");
        string k = m.Socket(d, null, three, "MH1"); Assert.AreEqual(three + "#MH1", k); Assert.Contains(k, m.stash); Assert.AreEqual(2, m.modules.Count);
        Assert.IsFalse(m.CanSocket(d, k, "MP1"), "칸이 다 찼다");
        int gold = m.gold; string back = m.Unsocket(d, null, k, 0); Assert.AreEqual(three, back); Assert.AreEqual(gold - m.UnsocketCost(d, k), m.gold); Assert.AreEqual(3, m.modules.Count);
        Assert.IsNull(m.Socket(d, c, three, "MH1"), "장착하지 않은 장비");
        // 접두사 재련은 골드를 쓰고 키를 바꾼다
        gold = m.gold; string re = m.Reforge(d, null, back, new Rng(1)); Assert.IsNotNull(re); Assert.AreEqual(three, Mods.Base(re)); Assert.AreEqual(gold - m.ReforgeCost(d, back), m.gold);
        // 랭크업: 장비는 사라지고 끼운 모듈은 돌아온다
        var ones = d.equips.Where(x => x.star == 1 && !x.unique).GroupBy(x => x.slot).Select(g => g.First().id).ToList(); Assert.AreEqual(6, ones.Count);
        foreach (var id in ones) { m.stash.Add(id); Assert.IsTrue(m.Equip(d, c, id)); }
        int slot = c.equipped.ToList().FindIndex(x => Gear.Sockets(d.Equip(x)) > 0); Assert.GreaterOrEqual(slot, 0);
        Assert.IsNotNull(m.Socket(d, c, c.equipped[slot], "MP1")); Assert.AreEqual(2, m.modules.Count);
        Assert.IsTrue(m.GearUp(d, c)); Assert.AreEqual(3, m.modules.Count); Assert.Contains("MP1", m.modules);
    }

    [Test] public void 떨어진_장비에는_접두사가_붙고_모듈이_나온다()
    {
        var m = MetaState.New(d); var c = m.characters[0]; int prefixed = 0, modules = 0, n = 0;
        for (int seed = 0; seed < 60; seed++)
        {
            var r = new RunState(d, c, 5, seed, m); r.firstBoss = false; var w = r.RollReward(EnemyTier.Boss); n += w.equips.Count;
            prefixed += w.equips.Count(e => Gear.Prefix(e.id) != ""); if (w.module != null) modules++;
            Assert.IsNotNull(Gear.Module(w.module));
        }
        Assert.Greater(prefixed, n / 2); Assert.Less(prefixed, n); Assert.AreEqual(60, modules);
        var run = new RunState(d, c, 0, 3, m); run.Grant(new Reward { module = "MD2" }); run.Escape(m, false); Assert.Contains("MD2", m.modules);
        var dead = new RunState(d, c, 0, 3, m); dead.Grant(new Reward { module = "MH3" }); dead.Die(m); Assert.IsFalse(m.modules.Contains("MH3"));
    }

    [Test] public void 예전_시설_단계는_새_시설_레벨로_옮긴다()
    {
        var m = MetaState.New(d); m.version = 6; m.facilities = new[] { 3, 2, 0, 1, 2 }; m.research = "E07"; m.researchEnd = MetaState.Clock() + 600;
        m.Normalize(d);
        CollectionAssert.AreEqual(new[] { 5, 5, 5, 3, 1 }, m.facilities); Assert.AreEqual(1, m.labJobs.Count); Assert.AreEqual("", m.research); Assert.AreEqual(7, m.version);
        m.version = 6; m.facilities = new[] { 2, 0, 0, 0, 0 }; m.research = "F4"; m.Normalize(d); CollectionAssert.AreEqual(new[] { 3, 3, 3, 1, 1 }, m.facilities); Assert.AreEqual(1, m.labJobs.Count);
    }

    [Test] public void 탐사는_시간에_따라_보상을_주고_스킬을_익힌다()
    {
        var m = MetaState.New(d); var a = m.characters[0]; var rng = new Rng(3);
        foreach (var w in d.characters) if (m.Owned(w.id) == null) m.characters.Add(new CharacterState { id = w.id, name = w.name });
        Assert.AreEqual(2, Buildings.SkillsOf(d, a).Count); Assert.AreEqual(1, Buildings.SkillsOf(d, m.Owned("H4")).Count); Assert.AreEqual(0, Buildings.SkillsOf(d, m.Owned("H8")).Count);
        var e1 = Buildings.Expect(d, m, m.Owned("H8"), 1); var e10 = Buildings.Expect(d, m, m.Owned("H8"), 10);
        Assert.Greater(e10.gold, e1.gold * 10); Assert.Greater(e10.mats, e1.mats * 10); Assert.AreEqual(0, e1.notes); Assert.AreEqual(2, e10.notes);
        Assert.AreEqual(Buildings.Expect(d, m, m.Owned("H8"), 5).gold * 3 / 2, Buildings.Expect(d, m, m.Owned("H1"), 5).gold, "아린은 수색");
        Assert.IsFalse(m.Send(d, a, 3)); Assert.IsTrue(m.Send(d, a, 10)); Assert.IsFalse(m.Send(d, m.Owned("H2"), 1), "자리 1개");
        Assert.IsTrue(m.Exploring(a)); Assert.IsFalse(m.CanDeploy(d, a)); m.ToggleGuest(a.id); Assert.IsEmpty(m.guests);
        var e = m.expeditions[0]; Assert.IsNull(m.Collect(d, e, rng)); Later(m, 36000);
        int gold = m.gold; var o = m.Collect(d, e, rng); Assert.IsNotNull(o); Assert.AreEqual(gold + o.gold, m.gold); Assert.AreEqual(Buildings.Expect(d, m, m.Owned("H8"), 10).gold * 3 / 2, o.gold);
        Assert.AreEqual(e10.mats * 3 / 2, Mats.Total(o.mats)); Assert.AreEqual(10, a.exploreHours); Assert.AreEqual("X3", o.learned); Assert.AreEqual(3, Buildings.SkillsOf(d, a).Count);
        Assert.IsFalse(m.Exploring(a)); Assert.IsTrue(m.CanDeploy(d, a)); Assert.IsEmpty(m.expeditions);
        var h8 = m.Owned("H8"); h8.exploreHours = 29; Assert.AreEqual(1, Buildings.SkillsOf(d, h8).Count); Assert.AreEqual(30, Buildings.NextLearn(d, h8));
        m.facilities[(int)Facility.Explore] = 5; Assert.AreEqual(3, m.ExploreSlots(d)); Assert.Greater(Buildings.Expect(d, m, h8, 1).gold, e1.gold);
    }

    [Test] public void 첫_성장_이전_세이브와_설정은_캐릭터와_크리스탈을_받는다()
    {
        var m = new MetaState { escapes = 3, deaths = 2, bossKills = 1, facilities = new[] { 2, 1, 0, 0 } }; // 예전 순서: 연구소, 다시 뽑기, 치료, 야전 정비
        foreach (var n in new[] { "조련사 아린", "조련사 도윤", "조련사 세라" }) m.characters.Add(new CharacterState { name = n, level = 3 });
        m.Normalize(d); Assert.AreEqual(new[] { "H1", "H2", "H3" }, m.characters.Select(c => c.id).ToArray());
        Assert.Greater(m.accountLevel, 2); Assert.AreEqual(1500 + 100 * (m.accountLevel - 1), m.crystals); Assert.AreEqual(3, m.Level(Facility.Lab)); Assert.AreEqual(1, m.Level(Facility.ModShop));
        int cr = m.crystals; m.Normalize(d); Assert.AreEqual(cr, m.crystals);
        d.version = 4; d.characters.Clear(); d.tuning.weak.goldMin = 99; System.Array.Resize(ref d.tuning.facilities, 4);
        Assert.IsTrue(d.Migrate()); Assert.AreEqual(9, d.characters.Count); Assert.AreEqual(5, d.tuning.facilities.Length); Assert.AreEqual(99, d.tuning.weak.goldMin);
    }

    // ---------- 본체 회복 제거와 깊이 ----------
    [Test] public void 스테이지에서는_어떤_방법으로도_본체가_회복되지_않는다()
    {
        foreach (var e in GameEvents.All()) foreach (var c in e.choices)
            for (int s = 0; s < 30; s++)
            {
                var r = new RunState(d, new CharacterState { id = "H1" }, 0, s) { missingHp = 15 }; r.deck[0].missing = 1;
                if (!c.available(r)) continue;
                c.apply(r); Assert.GreaterOrEqual(r.missingHp, 15, e.title);
            }
        var q = Run(1); q.missingHp = 20; int hp = q.Hp; q.loot.Add(d.Equip("E05")); Assert.IsTrue(q.EquipFromLoot(q.loot[0]));
        Assert.AreEqual(40, q.MaxHp); Assert.AreEqual(hp, q.Hp); q.Rest(); Assert.AreEqual(hp, q.Hp);
        for (int s = 0; s < 40; s++)
        {
            var r = Run(s); r.mend = 2; r.missingHp = 5; r.deck[0].missing = 1; int before = r.Hp; var b = new Battle(r, Enemy(1, "N02")); while (b.result == BattleResult.None) b.Fight();
            Assert.LessOrEqual(r.Hp, before); if (b.result == BattleResult.Win) Assert.AreEqual(0, r.deck[0].missing);
        }
    }

    [Test] public void 깊이_들어갈수록_적의_위력과_내구도와_체력이_오른다()
    {
        d.tuning.stages[0].depthPct = 100;
        var r = Run(1); var e = Enemy(10, "N04"); int row = 0;
        Battle At(int to) { r.map.Current.row = to; row = to; r.battlesWon = 9 - to; return new Battle(r, e); } // 이긴 전투 수는 상관없다
        var a = At(1); var b = At(5); Assert.AreEqual(5, row);
        Assert.AreEqual(d.EnemyCard("N04").power, a.Theirs[0].Power); Assert.AreEqual(a.Theirs[0].Power + 2, b.Theirs[0].Power);
        Assert.Greater(b.Theirs[0].MaxDurability, a.Theirs[0].MaxDurability); Assert.AreEqual(10, a.enemyMaxHp); Assert.AreEqual(15, b.enemyMaxHp);
        e.tier = EnemyTier.Boss; Assert.Less(At(5).enemyMaxHp, 15);
    }

    [Test] public void 예전_수치_에셋은_새_난이도로_바뀌고_다른_값은_지킨다()
    {
        d.version = 5; d.tuning.enemyPowerPerRow = 0.25f; d.tuning.enemyHpPctPerRow = 0; d.enemies.Find(e => e.id == "W1").hp = 8; d.enemies.Find(e => e.id == "D1").hp = 77; d.EnemyCard("N03").power = 1; d.tuning.facilities[3].name = "화톳불 정비"; d.tuning.weak.goldMin = 99;
        Assert.IsTrue(d.Migrate()); Assert.AreEqual(0.5f, d.tuning.enemyPowerPerRow); Assert.AreEqual(12, d.tuning.enemyHpPctPerRow); Assert.AreEqual(12, d.enemies.Find(e => e.id == "W1").hp);
        Assert.AreEqual(77, d.enemies.Find(e => e.id == "D1").hp); Assert.AreEqual(2, d.EnemyCard("N03").power); Assert.AreEqual("개조소", d.tuning.facilities[3].name); Assert.AreEqual(99, d.tuning.weak.goldMin); Assert.IsFalse(d.Migrate());
    }

    [Test] public void 공용_카드는_같은_성급_고유_카드보다_기초_수치가_높다()
    {
        for (int star = 1; star <= 3; star++)
        {
            var com = d.cards.Where(c => !c.Own && c.star == star).ToList(); var uni = d.cards.Where(c => c.Own && c.star == star).ToList();
            if (com.Count == 0 || uni.Count == 0) continue;
            Assert.Greater(com.Average(c => c.power + c.durability), uni.Average(c => c.power + c.durability) + 1.5, star + "성");
        }
    }

    [Test] public void 잠근_장비_하나는_사망해도_남는다()
    {
        var m = MetaState.New(d); ch = m.characters[0]; m.Equip(d, ch, "E05"); m.Equip(d, ch, "E12");
        Assert.AreEqual("E05", ch.equipped[1]); Assert.AreEqual("E12", ch.equipped[3]);
        m.ToggleLock(ch, 1); Assert.IsTrue(ch.Locked(1)); m.ToggleLock(ch, 3); Assert.IsFalse(ch.Locked(1)); m.ToggleLock(ch, 1);
        var r = Run(1); Assert.AreEqual("E05", r.Kept); r.Die(m);
        Assert.AreEqual("E05", ch.equipped[1]); Assert.AreEqual("", ch.equipped[3]);
        d.tuning.equipLock = false; Run(1).Die(m); Assert.AreEqual("", ch.equipped[1]);
    }


    [Test] public void 예전_세이브의_남은_연구_날은_30분_단위로_바뀐다()
    {
        var m = MetaState.New(d); m.version = 6; m.research = "E01"; m.researchDaysLeft = 3;
        m.Normalize(d);
        Assert.AreEqual(5400, MetaState.Left(m.labJobs[0].end)); Assert.IsTrue(m.Researching); Later(m, 5400); Assert.IsFalse(m.Researching);
    }

    [Test] public void 긴급_탈출은_절반만_챙기고_장비와_설계도는_하나씩_확률로_남는다()
    {
        int keptEquip = 0, keptPrint = 0, n = 200;
        for (int s = 0; s < n; s++)
        {
            var m = MetaState.New(d); ch = m.characters[0]; m.Equip(d, ch, "E05"); m.Equip(d, ch, "E12"); m.ToggleLock(ch, 3);
            int gold = m.gold, orbs = m.orbs, notes = m.notes, mat = m.mats[2];
            var r = new RunState(d, ch, 0, s, m) { gold = 71, orbs = 5, notes = 3 }; r.mats[2] = 9; r.loot.Add(d.Equip("E20")); r.blueprints.Add("E02");
            r.Abandon(); r.Escape(m, false, true);
            Assert.AreEqual(gold + 35, m.gold); Assert.AreEqual(orbs + 2, m.orbs); Assert.AreEqual(notes + 1, m.notes); Assert.AreEqual(mat + 4, m.mats[2]);
            Assert.AreEqual("E12", ch.equipped[3]); // 잠근 장비는 반드시 남는다
            Assert.AreEqual(0, m.unlockedStage); Assert.AreEqual(0, m.escapes); Assert.IsEmpty(m.collected);
            if (ch.equipped[1] == "E05") keptEquip++; if (m.stash.Contains("E20")) keptEquip++; if (m.blueprints.Contains("E02")) keptPrint++;
        }
        Assert.That(keptEquip, Is.InRange(n - 60, n + 60)); Assert.That(keptPrint, Is.InRange(n / 2 - 35, n / 2 + 35));
    }

    [Test] public void 전투력은_레벨과_장비와_덱을_합친다()
    {
        var m = MetaState.New(d); ch = m.characters[0];
        int bare = new RunState(d, ch, 0, 1).Power;
        Assert.AreEqual(RunState.CombatPower(new RunState(d, ch, 0, 1).deck, new RunState(d, ch, 0, 1).MaxHp), bare);
        m.Equip(d, ch, "E05"); int gear = new RunState(d, ch, 0, 1).Power; Assert.AreEqual(bare + 10, gear); // 체력 +10
        ch.level = 5; Assert.Greater(new RunState(d, ch, 0, 1).Power, gear + 20);
        var b = new Battle(Run(1), d.enemies.Find(x => x.id == "W1"));
        Assert.AreEqual(b.Theirs.Where(c => c != null).Sum(c => c.Power * 2 + c.Durability) + b.enemyHp, RunState.CombatPower(b.Theirs, b.enemyHp));
    }

    [Test] public void 보스는_드롭_테이블의_장비와_첫_처치_때만_크리스탈을_준다()
    {
        var m = MetaState.New(d); var boss = RunState.BossOf(d, 0); Assert.AreEqual("B1", boss.id); Assert.IsNotEmpty(boss.drops);
        var r = new RunState(d, m.characters[0], 0, 3, m); Assert.AreEqual(boss, r.map.nodes.Find(n => n.type == NodeType.Boss).enemy);
        var w = r.RollReward(boss);
        Assert.AreEqual(d.tuning.bossDrops, w.equips.Count); Assert.IsTrue(w.equips.All(e => boss.drops.Contains(Mods.Base(e.id))));
        Assert.AreEqual(0, w.gold); Assert.AreEqual(0, w.orbs); Assert.AreEqual(0, Mats.Total(w.mats)); Assert.IsNull(w.blueprint);
        Assert.AreEqual(d.tuning.bossFirstCrystals, w.crystals);
        int c = m.crystals; r.Grant(w); Assert.AreEqual(d.tuning.bossFirstCrystals, r.crystals); r.Escape(m, true); Assert.GreaterOrEqual(m.crystals, c + d.tuning.bossFirstCrystals); // 계정 레벨 보상이 더해질 수 있다
        var again = new RunState(d, m.characters[1], 0, 4, m); Assert.IsFalse(again.firstBoss); Assert.AreEqual(0, again.RollReward(boss).crystals);
        Assert.IsTrue(new RunState(d, m.characters[1], 1, 4, m).firstBoss); // 스테이지마다 한 번
    }

    [Test] public void 챕터는_3개에_10스테이지씩이고_적정_전투력과_적이_함께_오른다()
    {
        var st = DefaultContent.Create().tuning.stages; Assert.AreEqual(30, st.Count); Assert.AreEqual("2-1", st[10].name); Assert.AreEqual(2, st[29].chapter); Assert.AreEqual("B3", st[29].boss);
        for (int k = 1; k < 30; k++) { Assert.Greater(st[k].recommendCp, st[k - 1].recommendCp); Assert.GreaterOrEqual(st[k].enemyHpPct, st[k - 1].enemyHpPct); }
        Assert.Greater(st[10].recommendCp - st[9].recommendCp, st[9].recommendCp - st[8].recommendCp); // 챕터가 바뀔 때 크게 오른다
        Assert.Less(st[0].enemyPowerPct, 100); Assert.Greater(st[29].enemyPowerPct, 100);
        d = DefaultContent.Create(); var e = d.enemies.Find(x => x.id == "D1");
        int low = new Battle(new RunState(d, ch, 0, 1), e).Theirs[0].Power, high = new Battle(new RunState(d, ch, 29, 1), e).Theirs[0].Power; Assert.Greater(high, low);
    }

    [Test] public void 노력은_출전마다_공용과_캐릭터에서_하나씩_쓰고_시간이나_크리스탈로_찬다()
    {
        var m = MetaState.New(d); var a = m.characters[0]; m.Normalize(d); var g = d.tuning.growth;
        Assert.AreEqual(10, m.effort); Assert.AreEqual(3, a.effort);
        for (int i = 0; i < 3; i++) Assert.IsTrue(m.SpendEffort(d, a));
        Assert.IsFalse(m.CanDeploy(d, a)); Assert.AreEqual(7, m.effort); Assert.IsTrue(m.SpendEffort(d, m.characters[1]));
        Later(m, g.effortMinutes * 60 - 1); Assert.AreEqual(0, a.effort); Later(m, 1); m.RegenEffort(d); Assert.AreEqual(1, a.effort);
        Assert.AreEqual(8, m.effort); // 공용은 30분마다: 1시간에 2
        m.effort = 0; Assert.IsFalse(m.CanDeploy(d, a)); // 공용이 없으면 누구도 못 나간다
        m.crystals = 100; Assert.IsTrue(m.RefillEffort(d, null)); Assert.AreEqual(10, m.effort); Assert.AreEqual(40, m.crystals);
        Assert.IsTrue(m.RefillEffort(d, a)); Assert.AreEqual(3, a.effort); Assert.AreEqual(10, m.crystals); Assert.IsFalse(m.RefillEffort(d, a));
    }

    [Test] public void 보스를_잡은_스테이지만_면제로_보상을_받는다()
    {
        var m = MetaState.New(d); var c = m.characters[0]; Assert.IsFalse(m.Cleared(0)); c.level = 30; c.rank = 20;
        new RunState(d, c, 0, 1, m).Escape(m, true); Assert.IsTrue(m.Cleared(0)); Assert.AreEqual(1, c.coins);
        int stash = m.stash.Count, crystals = m.crystals; var r = new RunState(d, c, 0, 2, m); r.Sweep();
        Assert.AreEqual(0, r.crystals); Assert.Greater(r.gold, 0); Assert.GreaterOrEqual(r.loot.Count, d.tuning.bossDrops);
        r.Escape(m, true); Assert.GreaterOrEqual(m.stash.Count, stash + d.tuning.bossDrops); Assert.AreEqual(2, m.stageBoss[0]);
    }

    [Test] public void 승급은_캐릭터_코인을_쓰고_스탯을_올린다()
    {
        var m = MetaState.New(d); m.accountLevel = 10; var c = m.characters[0]; var other = m.characters[1];
        int hp = new RunState(d, c, 0, 1).MaxHp, cp = new RunState(d, c, 0, 1).Power;
        other.coins = 5; Assert.IsFalse(m.RankUp(d, c)); // 다른 캐릭터의 코인은 못 쓴다
        c.coins = 200; for (int i = 0; i < 20; i++) Assert.IsTrue(m.RankUp(d, c)); Assert.IsFalse(m.RankUp(d, c)); Assert.AreEqual(20, c.rank);
        Assert.AreEqual(200 - d.tuning.growth.rankCost.Sum(), c.coins); Assert.IsTrue(MetaState.Awakened(d, c));
        var r = new RunState(d, c, 0, 1); Assert.AreEqual(hp + 60, r.MaxHp); Assert.Greater(r.Power, cp + 100); Assert.AreEqual(28, MetaState.Budget(d, c));
    }

    [Test] public void 예전_세이브의_스테이지와_인장은_새_구조로_옮긴다()
    {
        var m = MetaState.New(d); m.version = 2; m.stageBoss = new[] { 1, 1, 0 }; m.unlockedStage = 2; m.seals = 6; m.effort = -1;
        m.Normalize(d);
        Assert.AreEqual(30, m.stageBoss.Length); Assert.IsTrue(m.Cleared(0)); Assert.IsTrue(m.Cleared(10)); Assert.IsFalse(m.Cleared(1)); Assert.AreEqual(20, m.unlockedStage);
        Assert.AreEqual(6, m.characters.Sum(c => c.coins)); Assert.AreEqual(0, m.seals); Assert.AreEqual(7, m.version); Assert.AreEqual(10, m.effort);
    }

    [Test] public void 장비는_캐릭터의_랭크만_끼고_6칸을_채우면_랭크업한다()
    {
        var m = MetaState.New(d); var c = m.characters[0];
        for (int s = 0; s < 6; s++) for (int r = 1; r <= 6; r++) Assert.IsTrue(d.equips.Exists(e => (int)e.slot == s && e.star == r && !e.unique), s + "부위 " + r + "랭크");
        m.stash.Add("E02"); Assert.IsFalse(m.Equip(d, c, "E02")); // 2랭크는 아직 못 낀다
        Assert.IsFalse(MetaState.CanGearUp(d, c));
        foreach (var id in new[] { "E01", "E05", "E09", "E12", "E15", "E34" }) { m.stash.Add(id); Assert.IsTrue(m.Equip(d, c, id)); }
        int hp = new RunState(d, c, 0, 1).MaxHp - 18; // 낀 장비의 체력(조끼 10, 부츠 8)
        Assert.IsTrue(MetaState.CanGearUp(d, c)); Assert.IsTrue(m.GearUp(d, c)); Assert.AreEqual(2, c.gearRank); Assert.IsTrue(c.equipped.All(e => e == ""));
        Assert.AreEqual(hp + d.tuning.gearRankHp, new RunState(d, c, 0, 1).MaxHp); Assert.IsTrue(m.Equip(d, c, "E02"));
        var r2 = new RunState(d, c, 0, 1); r2.loot.Add(d.Equip("E03")); Assert.IsFalse(r2.EquipFromLoot(d.Equip("E03"))); r2.loot.Add(d.Equip("E06")); Assert.IsTrue(r2.EquipFromLoot(d.Equip("E06")));
    }

    [Test] public void 장비_드롭_랭크는_스테이지를_따라_오르고_보스는_위쪽이_많다()
    {
        var st = d.tuning.stages; Assert.AreEqual(1, st[0].gearRank); Assert.AreEqual(2, st[3].gearRank); Assert.AreEqual(3, st[9].gearRank); Assert.AreEqual(6, st[29].gearRank);
        var r = new RunState(d, ch, 0, 1); for (int i = 0; i < 50; i++) Assert.AreEqual(1, r.RollEquip(null).star);
        var late = new RunState(d, ch, 29, 1); var ranks = Enumerable.Range(0, 300).Select(i => late.RollEquip(null).star).ToList();
        Assert.IsTrue(ranks.All(x => x >= 4)); Assert.Greater(ranks.Count(x => x == 6), ranks.Count(x => x == 4));
        var boss = RunState.BossOf(d, 29); Assert.IsTrue(RunState.BossTable(d, boss, 29).All(id => d.Equip(id).star >= 5));
        Assert.IsTrue(late.RollReward(boss).equips.All(e => e.star >= 5));
    }

    [Test] public void 세이브_데이터는_스테이지마다_하나이고_덱을_그대로_되살린다()
    {
        var m = MetaState.New(d); var c = m.characters[0]; var r = new RunState(d, c, 0, 1, m);
        r.AddCard(d.cards.First(x => !x.unique && x.star >= 3)); r.deck[0].upgrade = 2;
        var s = r.Snapshot(); Assert.AreEqual(r.deck.Count + r.waiting.Count, s.cards.Count); Assert.AreEqual(r.deck.Concat(r.waiting).Sum(x => x.def.star + x.upgrade), s.value);
        var back = new RunState(d, c, 0, 5, m); back.LoadSave(s);
        CollectionAssert.AreEqual(s.cards, back.deck.Concat(back.waiting).Select(x => x.def.id).ToList()); Assert.AreEqual(2, back.deck[0].upgrade);
        m.StoreSave(c, s); m.StoreSave(c, new RunState(d, c, 0, 9, m).Snapshot()); m.StoreSave(c, new RunState(d, c, 3, 9, m).Snapshot());
        Assert.AreEqual(2, c.saves.Count); Assert.AreNotSame(s, m.SaveOf(c, 0)); Assert.IsNotNull(m.SaveOf(c, 3)); Assert.IsNull(m.SaveOf(c, 1));
    }

    [Test] public void 다음_스테이지는_개구멍이나_보스로_탈출해야_열린다()
    {
        var m = MetaState.New(d); var c = m.characters[0];
        new RunState(d, c, 0, 1, m).Die(m); Assert.AreEqual(0, m.unlockedStage);
        var e = new RunState(d, c, 0, 1, m); e.Abandon(); e.Escape(m, false, true); Assert.AreEqual(0, m.unlockedStage);
        new RunState(d, c, 0, 1, m).Escape(m, false); Assert.AreEqual(1, m.unlockedStage); Assert.IsFalse(m.Cleared(0));
        new RunState(d, c, 1, 1, m).Escape(m, true); Assert.AreEqual(2, m.unlockedStage); Assert.IsTrue(m.Cleared(1));
    }

    [Test] public void 숙련도는_고유_카드_수치만_올린다()
    {
        var m = MetaState.New(d); var c = m.characters[0];
        var common = d.cards.First(x => !x.unique);
        var before = new RunState(d, c, 0, 1); before.AddCard(common); before.Recalc(); c.mastery = d.tuning.social.masteryExp[5]; Assert.AreEqual(6, Relations.MasteryLevel(d, c)); var after = new RunState(d, c, 0, 1); after.AddCard(common); after.Recalc();
        for (int i = 0; i < before.deck.Count; i++)
        {
            bool u = before.deck[i].def.unique; Assert.AreEqual(before.deck[i].def.id, after.deck[i].def.id);
            Assert.AreEqual(before.deck[i].Durability + (u ? 6 : 0), after.deck[i].Durability, before.deck[i].def.name);
            Assert.AreEqual(before.deck[i].Power + (u ? 2 : 0), after.deck[i].Power, before.deck[i].def.name);
        }
        Assert.IsTrue(before.deck.Any(x => x.def.unique)); Assert.IsTrue(before.deck.Any(x => !x.def.unique));
    }

    [Test] public void 연회에서_선물을_줘야_친밀도와_인연이_오르고_인연이_고등급_카드를_연다()
    {
        var m = MetaState.New(d); foreach (var w in d.characters) if (m.Owned(w.id) == null) m.characters.Add(new CharacterState { id = w.id, name = w.name });
        var a = m.Owned("H1"); var b = m.Owned("H3"); int hp = new RunState(d, a, 0, 1).MaxHp;
        new RunState(d, a, 0, 1, m).Escape(m, false); Assert.AreEqual(0, a.affinity); // 출전만으로는 오르지 않는다
        // 요리: 재료와 골드를 쓴다
        var jerky = Relations.Gift("F01"); Assert.IsFalse(m.Cook(jerky)); m.mats[Mats.Id(MatLine.Beast, 0)] = 3; m.gold = 10; Assert.IsTrue(m.Cook(jerky)); Assert.AreEqual(0, m.gold); Assert.AreEqual(1, m.GiftCount("F01"));
        Assert.IsTrue(Relations.Gifts.Count(g => g.food) >= 5 && Relations.Gifts.Count(g => !g.food) >= 5);
        // 상점
        m.gold = 300; Assert.IsTrue(m.BuyGift(Relations.Gift("G05"))); Assert.IsFalse(m.BuyGift(jerky));
        // 혼자 초대: 친밀도만
        m.ToggleGuest("H1"); var got = m.Give(d, "F01"); Assert.AreEqual(1, got.Count); Assert.AreEqual(10, a.affinity); Assert.AreEqual(0, m.bonds.Count);
        Assert.AreEqual(1, Relations.AffinityLevel(d, a)); Assert.AreEqual(hp + d.tuning.social.affinityHp, new RunState(d, a, 0, 1).MaxHp);
        // 인연 쌍: 둘 다 오르고 인연도. 좋아하는 선물은 더 오른다(아린은 오래된 지도를 좋아한다).
        m.ToggleGuest("H3"); m.Give(d, "G05"); Assert.AreEqual(10 + 45, a.affinity); Assert.AreEqual(30, b.affinity); Assert.AreEqual(30, m.FindBond("H1", "H3").exp);
        Assert.AreEqual(0, m.Give(d, "G05").Count); // 다 썼다
        // 고등급 카드: 인연 Lv.1이면 ★4, Lv.3이면 ★5
        var c4 = d.cards.First(x => x.star == 4); var c5 = d.cards.First(x => x.star == 5);
        Assert.AreEqual(1, Relations.TopBond(d, m, a)); Assert.IsTrue(Relations.DeckUnlocked(d, m, a, c4)); Assert.IsFalse(Relations.DeckUnlocked(d, m, a, c5));
        Assert.IsFalse(Relations.DeckUnlocked(d, m, m.Owned("H5"), c4));
        m.ToggleGuest("H5"); Assert.AreEqual(2, m.guests.Count); Assert.IsFalse(m.guests.Contains("H1"));
        Assert.AreEqual(9, Relations.Personal.Count); Assert.IsTrue(Relations.Pairs.All(p => Relations.PairStory(p.a, p.b).Length == 3));
    }

    [Test] public void 재료도_랭크로_부르고_뒤_스테이지일수록_높은_랭크가_나온다()
    {
        Assert.AreEqual("1랭크", Mats.GradeName(Mats.Id(MatLine.Metal, 0))); Assert.AreEqual("4랭크", Mats.GradeName(Mats.Id(MatLine.Beast, 3)));
        Assert.AreEqual("5랭크", Mats.GradeName(Mats.Core)); Assert.AreEqual("6랭크", Mats.GradeName(Mats.Lord));
        var early = new RunState(d, ch, 0, 1); var late = new RunState(d, ch, 29, 1); int lo = 0, hi = 0;
        for (int i = 0; i < 200; i++)
        {
            var a = early.RollReward(EnemyTier.Danger).mats; var b = late.RollReward(EnemyTier.Danger).mats;
            for (int m = 0; m < Mats.Grades * 4; m++) { if (a[m] > 0) lo = System.Math.Max(lo, Mats.Rank(m)); if (b[m] > 0) Assert.GreaterOrEqual(Mats.Rank(m), 3); }
            hi += late.RollReward(EnemyTier.Despair).mats[Mats.Lord];
        }
        Assert.LessOrEqual(lo, 3); Assert.Greater(hi, 0);
    }
}
