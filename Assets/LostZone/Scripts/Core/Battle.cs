using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    public enum BattleResult { None, Win, Lose }
    public enum EventType { TurnStart, Attack, BodyHit, CardHit, Blocked, Destroyed, Reborn, Howl, Effect, Skip, End, Pray, Ultimate }

    public struct CardSnap
    {
        public CardDef def;
        public int uid, upgrade, power, durability, maxDurability, questProgress, howlBonus;
        public bool shield, taunt, tough, rebornReady, questDone, windfury;
    }

    /// <summary>연출용 기록. 각 사건 직후의 전장 상태를 함께 담아 화면은 이것만 재생하면 된다.</summary>
    public class BattleEvent
    {
        public EventType type;
        /// <summary>0 = 플레이어, 1 = 적. 슬롯이 없으면 -1.</summary>
        public int side = -1, slot = -1, targetSide = -1, targetSlot = -1, amount;
        public string text = "";
        /// <summary>howls는 지금 캐릭터 사상의 누적 수치(울음이나 기도)</summary>
        public int playerHp, enemyHp, howls;
        public CardSnap?[] cards = new CardSnap?[12];
    }

    /// <summary>전투 한 번(조우). 준비 → 자동 전투 턴 → (교착이면 보충 후 다시 준비).</summary>
    public class Battle
    {
        public const int Slots = 6;
        public readonly RunState run;
        public readonly EnemyDef enemy;
        public readonly CardInstance[][] field = { new CardInstance[Slots], new CardInstance[Slots] };
        public readonly int enemyMaxHp;
        public int enemyHp, turn = 1, attacksTotal;
        public BattleResult result;
        public string endReason = "";
        public bool mulliganAvailable;
        public List<BattleEvent> events = new List<BattleEvent>();
        public bool record = true;
        /// <summary>이번 전투에 필살기를 썼는가, 그 위력 k</summary>
        public bool ultimate;
        public int ultK;
        bool started;
        int prayDepth;

        readonly Rng rng;
        readonly List<CardInstance> pile = new List<CardInstance>();
        readonly HashSet<CardInstance> deployed = new HashSet<CardInstance>();
        readonly int[] pointer = new int[2];

        GameTuning T { get { return run.T; } }
        public CardInstance[] Mine { get { return field[0]; } }
        public CardInstance[] Theirs { get { return field[1]; } }
        public int PileCount { get { return pile.Count; } }

        public Battle(RunState run, EnemyDef enemy, int? seed = null)
        {
            this.run = run; this.enemy = enemy;
            rng = seed.HasValue ? new Rng(seed.Value) : run.rng;
            enemyMaxHp = enemyHp = Math.Max(1, (enemy.hp * (run.Stage.enemyHpPct + (int)(Depth * T.enemyHpPctPerRow)) + 99) / 100);
            run.Recalc();
            foreach (var c in run.AllCards) { c.ClearBattleState(); c.shield = c.Has(Keyword.Shield) || c.stageShield; }
            for (int i = 0; i < Slots; i++) SpawnEnemy(i);
            run.FillDeck();
            pile.AddRange(run.Usable);
            rng.Shuffle(pile);
            var first = pile.Find(c => c.def.effect == CardEffect.FirstHand);
            if (first != null) { pile.Remove(first); pile.Insert(0, first); }
            int n = Math.Min(T.handSize, Math.Min(Slots, pile.Count));
            var hand = pile.GetRange(0, n); pile.RemoveRange(0, n);
            rng.Shuffle(hand);
            for (int i = 0; i < n; i++) Mine[i] = hand[i];
            mulliganAvailable = pile.Count > 0;
        }

        /// <summary>첫 줄에서 얼마나 깊이 들어왔는지. 스테이지와 보스 배율을 곱한다.</summary>
        float Depth { get { return Math.Max(0, run.map.Current.row - 1) * run.Stage.depthPct * (enemy.tier == EnemyTier.Boss ? T.bossDepthPct : 100) / 10000f; } }

        UltKind Ult { get { return ultimate ? run.who.ult : UltKind.None; } }
        /// <summary>전투 시작 전, 게이지가 차고 누적 수치가 1 이상이면 쓸 수 있다.</summary>
        /// <summary>이번 전투에 쓴 필살기가 소비한 누적 수치</summary>
        public int ultSpent;
        public bool CanUltimate { get { return !started && !ultimate && result == BattleResult.None && run.UltReady && run.who.ult != UltKind.None; } }
        public bool UseUltimate()
        {
            if (!CanUltimate) return false;
            ultK = run.UseUltimate(); ultSpent = run.lastUltSpent; ultimate = true;
            ApplyUltimate();
            return true;
        }

        /// <summary>
        /// 필살기: 누적을 모두 소비하고, 소비한 수(n)만큼 바로 효과. 모두 이번 전투에만 남는다.
        /// 카드에 붙는 효과는 쓰는 순간, 적에게 주는 피해는 전투가 시작될 때 들어간다.
        /// </summary>
        void ApplyUltimate()
        {
            int n = ultSpent;
            bool Creed(CardInstance c) { return c.Alive && c.def.creed == run.creed && !c.def.unique; }
            switch (run.who.ult)
            {
                case UltKind.HowlGrowBoth: foreach (var c in run.deck) if (Creed(c)) { c.battlePower += n; c.ultDurability += n; } break;          // 아린
                case UltKind.HowlPower:                                                                                                             // 세라
                {
                    var best = Mine.Where(c => c != null && Creed(c)).OrderByDescending(c => c.Power).FirstOrDefault();
                    if (best != null) { best.battlePower += 2 * n; best.battleWindfury = true; }
                    break;
                }
                case UltKind.HowlAll: foreach (var c in run.deck) if (c.Alive) c.battlePower += n; break;                                          // 이레
                case UltKind.PrayTaunt: foreach (var c in run.deck) if (c.Alive && c.Taunt) c.ultDurability += 2 * n; break;                      // 도윤
                case UltKind.PrayHeal: run.missingHp = Math.Max(0, run.missingHp - n); foreach (var c in run.deck) if (Creed(c)) c.ultDurability += n; break; // 하율
                case UltKind.PrayReborn: foreach (var c in run.deck) if (Creed(c)) { c.ultDurability += n; c.battleReborn = true; } break;       // 라온
            }
        }

        /// <summary>전투가 시작될 때 들어가는 필살기 피해(진우, 소희)</summary>
        void UltimateStrike()
        {
            int n = ultSpent;
            if (Ult == UltKind.HowlStrike)
                for (int t = 0; t < Slots; t++) if (Alive(1, t)) { Log(EventType.Effect, 0, -1, 1, t, n, run.who.ultName + ": 피해 " + n); Damage(1, t, n, false); }
            if (Ult == UltKind.PraySnipe)
            {
                var l = Enumerable.Range(0, Slots).Where(x => Alive(1, x)).OrderByDescending(x => Theirs[x].Power).ToList();
                if (l.Count > 0) { Log(EventType.Effect, 0, -1, 1, l[0], 2 * n, run.who.ultName + ": 피해 " + 2 * n); Damage(1, l[0], 2 * n, false); }
            }
        }

        void SpawnEnemy(int slot)
        {
            if (string.IsNullOrEmpty(enemy.cards[slot])) return;
            var def = run.data.EnemyCard(enemy.cards[slot]);
            var c = new CardInstance(def) { eqDurPct = run.Stage.enemyDurabilityPct - 100 + T.DepthDurabilityPct(Depth) };
            if (def.power > 0) { c.eqPowFlat = run.Stage.enemyPowerAdd + T.DepthPower(Depth); c.eqPowPct = run.Stage.enemyPowerPct - 100; }
            c.shield = c.Has(Keyword.Shield);
            Theirs[slot] = c;
        }

        // ---------- 준비 단계 ----------
        public void Swap(int a, int b) { var t = Mine[a]; Mine[a] = Mine[b]; Mine[b] = t; }

        public bool Mulligan(IList<int> slots)
        {
            if (!mulliganAvailable || slots.Count == 0 || slots.Count > T.mulliganMax) return false;
            mulliganAvailable = false;
            var returned = new List<CardInstance>();
            foreach (var s in slots) if (Mine[s] != null) returned.Add(Mine[s]);
            rng.Shuffle(pile); rng.Shuffle(returned);
            pile.AddRange(returned);
            if (!T.mulliganAvoidReturned) rng.Shuffle(pile);
            foreach (var s in slots) { if (Mine[s] == null) continue; Mine[s] = pile[0]; pile.RemoveAt(0); }
            return true;
        }

        // ---------- 자동 전투 ----------
        public BattleResult Fight()
        {
            if (result != BattleResult.None) return result;
            events = new List<BattleEvent>();
            pointer[0] = pointer[1] = 0;
            Log(EventType.TurnStart, text: turn + "번째 자동 전투");
            if (ultimate && !started) { Log(EventType.Ultimate, text: "필살기 " + run.who.ultName + ": " + run.who.UltDescribe(ultK, ultSpent)); UltimateStrike(); }
            started = true;
            StartEffects();
            if (!CheckEnd())
            {
                int side = rng.Next(2);
                Log(EventType.Effect, side, text: side == 0 ? "아군 선공" : "적 선공");
                for (int n = 0; result == BattleResult.None; n++)
                {
                    int slot = NextAttacker(side);
                    if (slot < 0) { side = 1 - side; slot = NextAttacker(side); }
                    if (slot < 0 || n >= T.maxAttacksPerTurn) { Stalemate(); break; }
                    pointer[side] = (slot + 1) % Slots;
                    TakeTurn(side, slot);
                    side = 1 - side;
                }
            }
            if (result != BattleResult.None)
            {
                if (result == BattleResult.Win)
                {
                    // 살아남은 카드의 늘리기
                    for (int i = 0; i < Slots; i++)
                    {
                        if (!Alive(0, i)) continue;
                        var c = Mine[i];
                        if (c.def.Is(CardEffect.GrowSelfOnSurvive)) { c.howlBonus += ValueOf(c, CardEffect.GrowSelfOnSurvive); Log(EventType.Effect, 0, i, 0, i, text: "살아남음: 울음 횟수 +" + ValueOf(c, CardEffect.GrowSelfOnSurvive)); }
                        if (c.def.Is(CardEffect.GrowShieldOnSurvive) && !c.stageShield) { c.stageShield = true; Log(EventType.Effect, 0, i, 0, i, text: "살아남음: 매 전투 보호막"); }
                    }
                    run.battlesWon++; run.BattleDone();
                    if (run.mend > 0) run.MendCards(run.mend); if (enemy.tier != EnemyTier.Weak) run.dangerKills++;
                }
                foreach (var c in run.AllCards) c.ClearBattleState();
                Log(EventType.End, text: endReason);
            }
            return result;
        }

        static int ValueOf(CardInstance c, CardEffect f) { return c.def.effect == f ? c.Value : c.def.effect2 == f ? c.Value2 : 0; }
        static IEnumerable<(CardEffect f, int v)> Effects(CardInstance c)
        {
            if (c.def.effect != CardEffect.None) yield return (c.def.effect, c.Value);
            if (c.def.effect2 != CardEffect.None) yield return (c.def.effect2, c.Value2);
        }

        void StartEffects()
        {
            foreach (var c in Mine) if (c != null) { c.battleDurability = 0; c.ClampAlive(); }
            int right = run.EquipValue(EquipEffect.RightmostDurability);
            if (right > 0) { int i = Array.FindLastIndex(Mine, c => c != null); if (i >= 0) Mine[i].battleDurability = right; }

            if (turn == 1)
            {
                int l = LeftmostAlive(0);
                if (l >= 0 && run.EquipValue(EquipEffect.LeftmostShield) > 0) { Mine[l].shield = true; Log(EventType.Effect, 0, l, text: "선봉 부츠: 보호막"); }
                int heal = run.EquipValue(EquipEffect.HealLowestAtStart);
                if (heal > 0) HealLowest(0, -1, heal, "전장 응급복");
            }
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < Slots; i++)
                {
                    var c = field[side][i];
                    // 이번 조우에 처음 투입된 카드만. 재배치로는 다시 발동하지 않는다.
                    if (c == null || !deployed.Add(c) || !c.Has(Keyword.Battlecry)) continue;
                    Battlecry(side, i, c);
                }
        }

        void Battlecry(int side, int i, CardInstance c)
        {
            var f = field[side];
            var left = i > 0 ? f[i - 1] : null; var right = i < Slots - 1 ? f[i + 1] : null;
            foreach (var (e, v) in Effects(c))
                switch (e)
                {
                    case CardEffect.BattlecryTauntRight:
                        if (right != null) { right.battleTaunt = true; Log(EventType.Effect, side, i, side, i + 1, text: "함성: 도발 부여"); }
                        break;
                    case CardEffect.BattlecryHealLeft:
                        if (left != null) { int h = left.Heal(v); Log(EventType.Effect, side, i, side, i - 1, h, "함성: 내구도 " + h + " 회복"); Pray(side, c, 1); }
                        break;
                    case CardEffect.BattlecryHealLowest: HealLowest(side, i, v, "함성"); break;
                    case CardEffect.BattlecryShieldLeft:
                        if (left != null)
                        {
                            left.shield = true;
                            if (side == 0) left.battleDamageBonus += run.EquipValue(EquipEffect.BattlecryShieldDamage);
                            Log(EventType.Effect, side, i, side, i - 1, text: "함성: 보호막 부여");
                        }
                        break;
                    case CardEffect.BattlecryShieldSides:
                        foreach (var (x, at) in new[] { (left, i - 1), (right, i + 1) })
                            if (x != null) { x.shield = true; if (side == 0) x.battleDamageBonus += run.EquipValue(EquipEffect.BattlecryShieldDamage); Log(EventType.Effect, side, i, side, at, text: "함성: 보호막 부여"); }
                        break;
                    case CardEffect.BattlecryGrowLeft: GrowHowl(side, i, left, i - 1, v); break;
                    case CardEffect.BattlecryGrowRight: GrowHowl(side, i, right, i + 1, v); break;
                    case CardEffect.BattlecryGrowSides: GrowHowl(side, i, left, i - 1, v); GrowHowl(side, i, right, i + 1, v); break;
                }
        }

        void GrowHowl(int side, int from, CardInstance to, int at, int v)
        {
            if (to == null || !to.Alive) return;
            to.howlBonus += v;
            Log(EventType.Effect, side, from, side, at, v, "함성: 이번 스테이지 울음 횟수 +" + v);
        }

        bool HealLowest(int side, int from, int amount, string label)
        {
            int best = -1;
            for (int i = 0; i < Slots; i++)
                if (Alive(side, i) && (best < 0 || field[side][i].Durability < field[side][best].Durability)) best = i;
            if (best < 0) return false;
            int h = field[side][best].Heal(amount);
            Log(EventType.Effect, side, from, side, best, h, label + ": 내구도 " + h + " 회복");
            Pray(side, from >= 0 ? field[side][from] : null, 1);
            return true;
        }

        /// <summary>모든 아군 회복. 회복 효과 한 번에 기도 한 번.</summary>
        void HealAll(int side, int from, CardInstance src, int amount, string label)
        {
            bool any = false;
            for (int i = 0; i < Slots; i++) if (Alive(side, i)) { any = true; int h = field[side][i].Heal(amount); if (h > 0) Log(EventType.Effect, side, from, side, i, h, label + ": 내구도 " + h + " 회복"); }
            if (any) Pray(side, src, 1);
        }

        bool Alive(int side, int i) { return i >= 0 && i < Slots && field[side][i] != null && field[side][i].Alive; }
        int LeftmostAlive(int side) { for (int i = 0; i < Slots; i++) if (Alive(side, i)) return i; return -1; }
        int NextAttacker(int side)
        {
            for (int k = 0; k < Slots; k++)
            {
                int i = (pointer[side] + k) % Slots;
                if (Alive(side, i) && field[side][i].Power > 0) return i;
            }
            return -1;
        }

        void TakeTurn(int side, int slot)
        {
            var c = field[side][slot];
            int n = c.Windfury ? 2 : 1;
            for (int k = 0; k < n; k++)
            {
                // 첫 공격의 여파로 사라졌다면 두 번째 공격은 취소. 환생했다면 계속한다.
                if (!Alive(side, slot) || field[side][slot] != c || c.Power <= 0) return;
                Attack(side, slot, c, k);
                if (CheckEnd()) return;
            }
        }

        /// <summary>집결 효과. 하나라도 발동하면 true.</summary>
        bool Rally(int side, int slot, CardInstance c)
        {
            bool rallied = false;
            var left = Alive(side, slot - 1) ? field[side][slot - 1] : null;
            foreach (var (e, v) in Effects(c))
                switch (e)
                {
                    case CardEffect.RallyBuffRight: rallied |= BuffNext(side, slot, slot + 1, v); break;
                    case CardEffect.RallyBuffLeft: rallied |= BuffNext(side, slot, slot - 1, v); break;
                    case CardEffect.RallyGrow: case CardEffect.RallyGrowPower:
                        rallied = true; c.permPower += v; if (e == CardEffect.RallyGrow) c.permDurability += v;
                        Log(EventType.Effect, side, slot, side, slot, v, "집결: 성장 +" + v);
                        break;
                    case CardEffect.RallyHowl: rallied = true; Howl(side, c, v); break;
                    case CardEffect.RallyHowlIfLeftOwn: if (left != null && left.def.Own) { rallied = true; Howl(side, c, v); } break;
                    case CardEffect.RallyHealLeft:
                        if (left != null) { rallied = true; int h = left.Heal(v); Log(EventType.Effect, side, slot, side, slot - 1, h, "집결: 내구도 " + h + " 회복"); Pray(side, c, 1); }
                        break;
                    case CardEffect.RallyHealAll: rallied = true; HealAll(side, slot, c, v, "집결"); break;
                    case CardEffect.RallyHealTwoLowest:
                    {
                        var l = Enumerable.Range(0, Slots).Where(i => Alive(side, i)).OrderBy(i => field[side][i].Durability).Take(2).ToList();
                        if (l.Count == 0) break;
                        rallied = true;
                        foreach (var i in l) { int h = field[side][i].Heal(v); Log(EventType.Effect, side, slot, side, i, h, "집결: 내구도 " + h + " 회복"); }
                        Pray(side, c, 1);
                        break;
                    }
                }
            return rallied;
        }

        void Attack(int side, int slot, CardInstance c, int strike)
        {
            attacksTotal++;
            bool mine = side == 0;

            // 1. 공격 선언: 집결. 왼쪽에 쌍울음 사냥개가 있으면 두 번 발동한다.
            int foe = 1 - side, bonus = c.nextAttackBonus + c.battleDamageBonus;
            c.nextAttackBonus = 0;
            bool rallied = false;
            int reps = Alive(side, slot - 1) && field[side][slot - 1].def.Is(CardEffect.RallyDoubleRight) ? 2 : 1;
            for (int r = 0; r < reps; r++) rallied |= Rally(side, slot, c);
            if (mine) Howl(side, c, run.EquipValue(EquipEffect.AttackHowl));

            // 2. 대상 결정
            int tSide = foe, tSlot = PickTarget(foe);
            var target = Alive(tSide, tSlot) ? field[tSide][tSlot] : null;

            if (c.def.Is(CardEffect.RallyVsTaunt) && target != null && target.Taunt) { rallied = true; bonus += ValueOf(c, CardEffect.RallyVsTaunt); }
            if (c.def.Is(CardEffect.RallyVsCard) && target != null) { rallied = true; bonus += ValueOf(c, CardEffect.RallyVsCard); }
            if (mine)
            {
                if (rallied) bonus += run.EquipValue(EquipEffect.RallyDamage);
                if (rallied && c.def.Own) bonus += run.EquipValue(EquipEffect.UniqueRallyDamage);
                if (LeftmostAlive(0) == slot) bonus += run.EquipValue(EquipEffect.LeftmostDamage);
                if (strike == 1)
                {
                    bonus += run.EquipValue(EquipEffect.WindfurySecond);
                    if (c.def.Own) bonus += run.EquipValue(EquipEffect.UniqueWindfurySecond);
                }
                if (target != null && target.Taunt) bonus += run.EquipValue(EquipEffect.VsTaunt);
                if (target == null) bonus += run.EquipValue(EquipEffect.EmptySlotDamage);
            }
            if (target == null && c.def.Is(CardEffect.EmptySlotBonus)) bonus += ValueOf(c, CardEffect.EmptySlotBonus);

            int dmg = c.Power + bonus;
            Log(EventType.Attack, side, slot, tSide, tSlot, dmg);

            // 3. 피해, 파괴
            if (target == null)
            {
                if (foe == 0) run.missingHp += dmg; else enemyHp -= dmg;
                Log(EventType.BodyHit, side, slot, foe, tSlot, dmg);
            }
            else
            {
                bool taunt = target.Taunt;
                bool killed = Damage(tSide, tSlot, dmg, true);
                if (tSide == 0)
                {
                    // 아군 카드가 공격받았다: 울음(반향 수호수)과 기도(도발, 신전 수호상)
                    Howl(0, target, ValueOf(target, CardEffect.HowlOnHit));
                    Pray(0, target, (taunt ? 1 : 0) + ValueOf(target, CardEffect.PrayOnHit));
                }
                else if (killed && mine)
                {
                    if (c.Alive && c.def.Is(CardEffect.HowlOnKill))
                    {
                        Howl(side, c, ValueOf(c, CardEffect.HowlOnKill), true);
                        if (c.def.Is(CardEffect.GrowSelfOnKill)) c.howlBonus += ValueOf(c, CardEffect.GrowSelfOnKill);
                    }
                    if (Ult == UltKind.KillHowlPower && c.Alive && c.def.creed == run.creed && !c.def.unique)
                    { c.battlePower += ultSpent; Log(EventType.Effect, side, slot, side, slot, ultSpent, run.who.ultName + ": 위력 +" + ultSpent); }
                    if (c.def.Own) Howl(side, c, run.EquipValue(EquipEffect.UniqueKillHowl), true);
                }
            }

            // 4. 공격 후: 임무
            for (int i = 0; i < Slots; i++)
            {
                if (!Alive(side, i)) continue;
                var q = field[side][i];
                bool counts = q.def.Is(CardEffect.QuestAllyAttacks) || (q.def.Is(CardEffect.QuestUniqueAttacks) && c.def.Own);
                if (!counts || q.questDone) continue;
                if (++q.questProgress < q.def.questGoal) continue;
                q.questDone = true; q.permPower += q.Value;
                Log(EventType.Effect, side, i, side, i, q.Value, "임무 완료: 위력 +" + q.Value);
            }
        }

        bool BuffNext(int side, int from, int to, int v)
        {
            if (!Alive(side, to)) return false;
            field[side][to].nextAttackBonus += v;
            Log(EventType.Effect, side, from, side, to, v, "집결: 다음 공격 +" + v);
            return true;
        }

        /// <summary>도발이 있으면 도발 카드만, 없으면 빈 슬롯까지 6칸이 같은 확률.</summary>
        public int PickTarget(int side)
        {
            var taunts = Enumerable.Range(0, Slots).Where(i => Alive(side, i) && field[side][i].Taunt).ToList();
            return taunts.Count > 0 ? rng.Pick(taunts) : rng.Next(Slots);
        }

        /// <summary>
        /// 야수 울음. 한 번 낼 때 횟수 = 효과 수치 + 그 카드의 늘리기 + 무리의 우두머리, 울음의 주인이 있으면 두 배.
        /// 울음 한 번마다 그 카드 위력 +1(스테이지 동안)과 누적 울음 +1. 필살기를 쓴 전투면 필살기 효과가 더해진다.
        /// </summary>
        void Howl(int side, CardInstance src, int times, bool kill = false)
        {
            if (side != 0 || src == null || times <= 0) return;
            int n = times + src.howlBonus;
            for (int i = 0; i < Slots; i++) if (Alive(0, i)) n += ValueOf(Mine[i], CardEffect.AuraHowlPlus);
            if (Enumerable.Range(0, Slots).Any(i => Alive(0, i) && Mine[i].def.Is(CardEffect.AuraHowlDouble))) n *= 2;
            int slot = Array.IndexOf(Mine, src);
            for (int i = 0; i < n; i++)
            {
                run.howls++; run.totalStack++;
                src.permPower += T.howlPower; src.permDurability += T.howlDurability;
            }
            Log(EventType.Howl, 0, slot, amount: n, text: "울음 " + n + "회: 이 카드 위력 +" + n * T.howlPower);
        }

        /// <summary>
        /// 기도(신앙 캐릭터만). 횟수 = times + 성인. 기도 한 번마다 적 6자리 중 무작위 한 곳에 피해, 빈 자리면 적 본체가 맞는다.
        /// all이면 6자리 모두에 떨어진다(라온의 필살기).
        /// </summary>
        void Pray(int side, CardInstance src, int times, bool all = false)
        {
            if (side != 0 || times <= 0 || run.creed != Creed.Faith || prayDepth > 8) return;
            prayDepth++;
            int n = times;
            for (int i = 0; i < Slots; i++) if (Alive(0, i)) n += ValueOf(Mine[i], CardEffect.AuraPrayPlus);
            int dmg = T.prayerDamage, from = src == null ? -1 : Array.IndexOf(Mine, src);
            for (int i = 0; i < n && enemyHp > 0; i++)
            {
                run.prayers++; run.totalStack++;
                if (all) { for (int t = 0; t < Slots; t++) PrayerHit(from, t, dmg); continue; }
                PrayerHit(from, rng.Next(Slots), dmg);
            }
            prayDepth--;
        }

        void PrayerHit(int from, int at, int dmg)
        {
            Log(EventType.Pray, 0, from, 1, at, dmg, "기도");
            if (Alive(1, at)) Damage(1, at, dmg, false);
            else { enemyHp -= dmg; Log(EventType.BodyHit, -1, -1, 1, at, dmg); }
        }

        /// <summary>카드가 파괴되면 true(환생하더라도 파괴된 것이다).</summary>
        bool Damage(int side, int slot, int amount, bool isAttack)
        {
            var c = field[side][slot];
            bool mine = side == 0;
            if (c.shield)
            {
                c.shield = false;
                if (mine)
                {
                    c.nextAttackBonus += run.EquipValue(EquipEffect.ShieldBlockNextDamage);
                    if (c.Taunt && run.EquipValue(EquipEffect.ShieldBreakTough) > 0) c.battleTough = true;
                }
                Log(EventType.Blocked, targetSide: side, targetSlot: slot, text: "보호막");
                if (c.def.Is(CardEffect.ShieldRegen) && !c.shieldRegenUsed) { c.shieldRegenUsed = true; c.shield = true; Log(EventType.Effect, side, slot, side, slot, text: "보호막이 다시 생겼다"); }
                Pray(side, c, 1 + ValueOf(c, CardEffect.PrayOnShieldBreak));
                return false;
            }
            if (isAttack)
            {
                if (c.Tough) amount = (amount + 1) / 2;
                if (mine && c.Taunt)
                {
                    int cut = run.EquipValue(EquipEffect.TauntReduce) + (c.def.Own ? run.EquipValue(EquipEffect.UniqueTauntReduce) : 0);
                    if (cut > 0) amount = Math.Max(1, amount - cut);
                }
            }
            c.missing += amount;
            if (c.Durability > 0) { Log(EventType.CardHit, targetSide: side, targetSlot: slot, amount: amount); return false; }

            c.destroyed = true;
            Log(EventType.Destroyed, targetSide: side, targetSlot: slot, amount: amount, text: "파괴");
            Deathrattle(side, slot, c);
            if (c.Has(Keyword.Reborn) && !c.rebornUsed || c.battleReborn)
            {
                if (c.battleReborn) c.battleReborn = false; else c.rebornUsed = true;
                c.destroyed = false;
                c.missing = c.MaxDurability - 1;
                Log(EventType.Reborn, targetSide: side, targetSlot: slot, text: "환생");
                if (mine) Reborn(slot, c);
            }
            else field[side][slot] = null;
            return true;
        }

        void Reborn(int slot, CardInstance c)
        {
            if (c.def.Is(CardEffect.GrowSelfOnReborn)) { int v = ValueOf(c, CardEffect.GrowSelfOnReborn); c.howlBonus += v; Log(EventType.Effect, 0, slot, 0, slot, v, "환생: 이번 스테이지 울음 횟수 +" + v); }
            if (c.def.Is(CardEffect.RebornHealAll)) HealAll(0, slot, c, ValueOf(c, CardEffect.RebornHealAll), "환생");
            for (int i = 0; i < Slots; i++)
                if (Alive(0, i) && Mine[i].def.Is(CardEffect.HealAllOnAllyReborn)) HealAll(0, i, Mine[i], ValueOf(Mine[i], CardEffect.HealAllOnAllyReborn), "재의 사제");
        }

        void Deathrattle(int side, int slot, CardInstance c)
        {
            foreach (var (e, v) in Effects(c))
                switch (e)
                {
                    case CardEffect.HowlOnDeath:
                        Howl(side, c, v);
                        if (side == 0 && c.def.Is(CardEffect.GrowSelfOnDeath)) { int g = ValueOf(c, CardEffect.GrowSelfOnDeath); c.howlBonus += g; Log(EventType.Effect, side, slot, side, slot, g, "메아리: 이번 스테이지 울음 횟수 +" + g); }
                        break;
                    case CardEffect.DeathDamage:
                        var l = Enumerable.Range(0, Slots).Where(i => Alive(1 - side, i)).ToList();
                        if (l.Count == 0) break;
                        int t = rng.Pick(l);
                        Log(EventType.Effect, side, slot, 1 - side, t, v, "메아리: 피해 " + v);
                        Damage(1 - side, t, v, false);
                        break;
                    case CardEffect.DeathHealAdjacent:
                    {
                        bool any = false;
                        for (int d = -1; d <= 1; d += 2)
                            if (Alive(side, slot + d)) { any = true; int h = field[side][slot + d].Heal(v); Log(EventType.Effect, side, slot, side, slot + d, h, "메아리: 내구도 " + h + " 회복"); }
                        if (any) Pray(side, c, 1);
                        break;
                    }
                    case CardEffect.DeathShieldAll:
                        for (int i = 0; i < Slots; i++) if (i != slot && Alive(side, i)) field[side][i].shield = true;
                        Log(EventType.Effect, side, slot, text: "메아리: 모든 아군 보호막");
                        break;
                }
        }

        bool CheckEnd()
        {
            if (run.Hp <= 0) { result = BattleResult.Lose; endReason = "본체 체력이 0이 되었다"; } // 동시 사망도 패배
            else if (enemyHp <= 0) { result = BattleResult.Win; endReason = "승리"; }
            return result != BattleResult.None;
        }

        void Stalemate()
        {
            Log(EventType.Effect, text: "교착: 보충 후 다시 준비한다");
            turn++;
            for (int i = 0; i < Slots; i++) if (Theirs[i] == null) SpawnEnemy(i);
            int drawn = 0;
            rng.Shuffle(pile);
            for (int i = 0; i < Slots && pile.Count > 0; i++)
            {
                if (Mine[i] != null) continue;
                Mine[i] = pile[0]; pile.RemoveAt(0); drawn++;
            }
            mulliganAvailable = drawn > 0 && pile.Count > 0;
            pointer[0] = pointer[1] = 0;
            bool nobody = NextAttacker(0) < 0 && NextAttacker(1) < 0 && drawn == 0;
            if (nobody || turn > T.maxTurns) { result = BattleResult.Lose; endReason = "완전 교착"; }
        }

        // ---------- 기록 ----------
        void Log(EventType type, int side = -1, int slot = -1, int targetSide = -1, int targetSlot = -1, int amount = 0, string text = "")
        {
            if (record) events.Add(Snapshot(new BattleEvent { type = type, side = side, slot = slot, targetSide = targetSide, targetSlot = targetSlot, amount = amount, text = text }));
        }

        public BattleEvent Snapshot(BattleEvent e)
        {
            e.playerHp = Math.Max(0, run.Hp); e.enemyHp = Math.Max(0, enemyHp); e.howls = run.Stack;
            for (int i = 0; i < 12; i++) { var c = field[i / 6][i % 6]; if (c != null) e.cards[i] = Snap(c); }
            return e;
        }

        public static CardSnap Snap(CardInstance c)
        {
            return new CardSnap
            {
                def = c.def, uid = c.uid, upgrade = c.upgrade, power = c.Power, durability = Math.Max(0, c.Durability), maxDurability = c.MaxDurability,
                questProgress = c.questProgress, questDone = c.questDone, shield = c.shield, taunt = c.Taunt, tough = c.Tough,
                rebornReady = c.Has(Keyword.Reborn) && !c.rebornUsed || c.battleReborn, howlBonus = c.howlBonus, windfury = c.Windfury
            };
        }
    }
}
