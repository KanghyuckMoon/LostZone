using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    public class BattleRecord { public EnemyTier tier; public string enemy; public bool win; public int turns, attacks, hpLost, cardsLost, row; }
    public class RunRecord
    {
        public string outcome; public int battles, howls, ults, nodes, cardsLeft, hpLeft, stage;
        public List<BattleRecord> fights = new List<BattleRecord>();
    }

    /// <summary>밸런스 확인용 봇. 실력 있는 플레이어가 아니라 수치 변경의 전후 비교 기준이다.</summary>
    public static class Autoplayer
    {
        public static RunRecord PlayRun(GameData d, CharacterState ch, int stage, int seed, bool aimBoss, MetaState meta = null)
        {
            var r = new RunState(d, ch, stage, seed, meta);
            var rec = new RunRecord { stage = stage };
            var events = GameEvents.All();
            while (true)
            {
                var next = Choose(r, aimBoss);
                if (next == null) { rec.outcome = "막힘"; break; }
                if (!r.map.Move(next.id)) continue;
                rec.nodes++;
                var n = r.map.Current;
                if (n.type == NodeType.Burrow) { rec.outcome = "개구멍"; break; }
                if (n.type == NodeType.Battle || n.type == NodeType.Elite || n.type == NodeType.Boss)
                {
                    int hp = r.Hp, cards = r.Usable.Count();
                    var b = new Battle(r, n.enemy) { record = false };
                    while (b.result == BattleResult.None) { Prepare(b, r.rng); b.Fight(); }
                    rec.battles++;
                    rec.fights.Add(new BattleRecord { tier = n.tier, enemy = b.enemy.name, win = b.result == BattleResult.Win, turns = b.turn, attacks = b.attacksTotal, hpLost = hp - r.Hp, cardsLost = cards - r.Usable.Count(), row = n.row });
                    if (b.result == BattleResult.Lose) { rec.outcome = "사망"; break; }
                    var w = r.RollReward(n.enemy); r.Grant(w);
                    EquipBest(r);
                    if (n.type != NodeType.Boss) { r.OpenShop(); Shop(r); }
                    if (n.type == NodeType.Boss) { rec.outcome = "보스"; break; }
                }
                else if (n.type == NodeType.Camp) r.Rest();
                else if (n.type == NodeType.Altar) r.UseAltar(r.Usable.OrderByDescending(c => c.def.star).First());
                else if (n.type == NodeType.Shop)
                    foreach (var i in r.RollShop().OrderByDescending(i => i.card != null ? i.card.star : 0)) r.Buy(i);
                else if (n.type == NodeType.Event)
                {
                    var e = r.rng.Pick(events);
                    foreach (var c in e.choices) if (c.available(r)) { c.apply(r); break; }
                }
            }
            if (meta != null) { if (rec.outcome == "사망") r.Die(meta); else r.Escape(meta, rec.outcome == "보스"); }
            rec.howls = r.totalStack; rec.ults = r.ultsUsed; rec.cardsLeft = r.Usable.Count(); rec.hpLeft = r.Hp;
            return rec;
        }

        public static CardDef BestCard(List<CardDef> l) { return l.OrderByDescending(Value).First(); }
        static int Value(CardDef c) { return c.star * 2 + (c.Own ? 1 : 0); }

        /// <summary>
        /// 카드 상점: 등급 올리기가 카드 한 장 값 이하로 싸지면 올린다. 그다음 가장 좋은 카드를 산다.
        /// 덱이 가득 차면 가장 나쁜 카드를 팔고 산다. 살 만한 카드가 없고 골드가 남으면 한 번 다시 뽑는다.
        /// </summary>
        public static void Shop(RunState r)
        {
            var t = r.T.shop;
            if (r.shopTier <= t.upgrade.Length && r.UpgradeCost <= t.buy && r.gold >= r.UpgradeCost) r.UpgradeShop();
            for (int guard = 0; guard < 12; guard++)
            {
                var best = r.offers.OrderByDescending(o => Value(o.card)).FirstOrDefault();
                if (best == null || r.gold < t.buy)
                {
                    if (r.gold >= t.buy + t.reroll && guard == 0 && r.RerollShop()) continue;
                    break;
                }
                if (r.Usable.Count() + r.waiting.Count >= r.T.deckMax)
                {
                    var worst = r.AllCards.OrderBy(c => c.destroyed ? -1 : Value(c.def)).First();
                    if (Value(worst.def) >= Value(best.card) && !worst.destroyed) break;
                    r.SellCard(worst);
                }
                if (!r.BuyOffer(best)) break;
            }
        }

        /// <summary>필살기: 누적이 충분하거나 위험한 적 이상이면 쓴다.</summary>
        public static void Ultimate(Battle b)
        {
            if (b.CanUltimate && (b.run.Stack >= 2 * b.run.T.ultPerK || b.enemy.tier != EnemyTier.Weak)) b.UseUltimate();
        }

        public static void EquipBest(RunState r)
        {
            foreach (var e in r.loot.ToList()) if (e.star == r.character.gearRank && r.equipped[(int)e.slot] == null) r.EquipFromLoot(e);
        }

        public static MapNode Choose(RunState r, bool aimBoss)
        {
            var m = r.map;
            float Score(MapNode n)
            {
                float lost = r.deck.Count(c => c.destroyed) / (float)Math.Max(1, r.deck.Count); int cards = r.Usable.Count();
                switch (n.type)
                {
                    case NodeType.Camp: return 60 + lost * 40;
                    case NodeType.Altar: return 58;
                    case NodeType.Event: return 55;
                    case NodeType.Shop: return 30 + r.gold / 3f;
                    case NodeType.Battle: return cards < 4 ? 20 : 50 - n.row;
                    case NodeType.Elite: return cards >= 6 && r.Usable.Sum(c => c.Power + c.Durability) / (float)cards > 10 ? 45 : 5;
                    case NodeType.Burrow: return aimBoss ? -100 : 200;
                    default: return aimBoss ? 10 : -50;
                }
            }
            // 방문한 노드 어디서든 이어지는 미방문 노드를 후보로 본다(후퇴는 공짜).
            MapNode best = null, via = null; float bs = float.MinValue;
            foreach (var v in m.nodes.Where(n => n.visited))
                foreach (var i in v.next)
                {
                    var n = m.nodes[i]; if (n.visited) continue;
                    float s = Score(n) + (n.next.Count > 0 ? 3 : 0);
                    if (s > bs) { bs = s; best = n; via = v; }
                }
            if (best == null) return null;
            return m.CanMove(best.id) ? best : via;
        }

        /// <summary>약한 카드 멀리건 + 무작위 배치 200개 중 인접 시너지 점수가 가장 높은 것.</summary>
        public static void Prepare(Battle b, Rng rng)
        {
            Ultimate(b);
            if (b.mulliganAvailable)
            {
                var weak = Enumerable.Range(0, 6).Where(i => b.Mine[i] != null && b.Mine[i].Durability <= 1 && b.Mine[i].def.star < 4).Take(b.run.T.mulliganMax).ToList();
                b.Mulligan(weak);
            }
            var best = (CardInstance[])b.Mine.Clone(); int bs = Score(best);
            var cur = (CardInstance[])best.Clone();
            for (int i = 0; i < 200; i++) { rng.Shuffle(cur); int s = Score(cur); if (s > bs) { bs = s; best = (CardInstance[])cur.Clone(); } }
            Array.Copy(best, b.Mine, 6);
        }

        static int Score(CardInstance[] f)
        {
            int s = 0;
            for (int i = 0; i < 6; i++)
            {
                var c = f[i]; if (c == null) continue;
                var l = i > 0 ? f[i - 1] : null; var r = i < 5 ? f[i + 1] : null;
                switch (c.def.effect)
                {
                    case CardEffect.RallyHowl: s += (6 - i) * 2; break;
                    case CardEffect.RallyHowlIfLeftOwn: if (l != null && l.def.Own) s += 20 - i; break;
                    case CardEffect.RallyDoubleRight: if (r != null && r.Has(Keyword.Rally)) s += 30 - i; break;
                    case CardEffect.BattlecryGrowLeft: if (l != null && l.def.Own) s += 12; break;
                    case CardEffect.BattlecryGrowRight: if (r != null && r.def.Own) s += 12; break;
                    case CardEffect.BattlecryGrowSides: s += (l != null && l.def.Own ? 8 : 0) + (r != null && r.def.Own ? 8 : 0); break;
                    case CardEffect.BattlecryShieldSides: s += (l != null ? 5 : 0) + (r != null ? 5 : 0); break;
                    case CardEffect.RallyHealLeft: if (l != null) s += 4; break;
                    case CardEffect.BattlecryShieldLeft: if (l != null) s += l.Taunt ? 12 : l.Power; break;
                    case CardEffect.BattlecryTauntRight: if (r != null && r.Tough) s += 10; break;
                    case CardEffect.BattlecryHealLeft: if (l != null) s += Math.Min(c.Value, l.missing) * 4; break;
                    case CardEffect.RallyBuffRight: if (r != null) s += 4; break;
                    case CardEffect.RallyBuffLeft: if (l != null) s += 4; break;
                }
                if (c.Has(Keyword.Windfury)) s += 3 - i / 2;
            }
            return s;
        }
    }
}
