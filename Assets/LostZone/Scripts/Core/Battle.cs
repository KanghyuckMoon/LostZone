using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    public enum BattleResult { None, Win, Lose }
    public enum EventType { TurnStart, Attack, BodyHit, CardHit, Blocked, Destroyed, Reborn, Howl, Effect, Skip, End }

    public struct CardSnap
    {
        public CardDef def;
        public int uid, upgrade, power, durability, maxDurability, questProgress;
        public bool shield, taunt, tough, rebornReady, questDone;
    }

    /// <summary>연출용 기록. 각 사건 직후의 전장 상태를 함께 담아 화면은 이것만 재생하면 된다.</summary>
    public class BattleEvent
    {
        public EventType type;
        /// <summary>0 = 플레이어, 1 = 적. 슬롯이 없으면 -1.</summary>
        public int side = -1, slot = -1, targetSide = -1, targetSlot = -1, amount;
        public string text = "";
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
            enemyMaxHp = enemyHp = Math.Max(1, (enemy.hp * (run.Stage.enemyHpPct + (int)(Depth * T.enemyHpPctPerFight)) + 99) / 100);
            run.Recalc();
            foreach (var c in run.AllCards) { c.ClearBattleState(); c.shield = c.Has(Keyword.Shield) || HowlShieldReady(c); }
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

        /// <summary>첫 줄에서 얼마나 깊이 들어왔는지.</summary>
        /// <summary>이 판에서 앞서 이긴 전투 수에 따른 강화 단계</summary>
        float Depth { get { return run.battlesWon * run.Stage.depthPct * (enemy.tier == EnemyTier.Boss ? T.bossDepthPct : 100) / 10000f; } }

        bool HowlShieldReady(CardInstance c) { return c.def.effect == CardEffect.ShieldAtHowls && run.howls >= c.def.questGoal; }

        void SpawnEnemy(int slot)
        {
            if (string.IsNullOrEmpty(enemy.cards[slot])) return;
            var def = run.data.EnemyCard(enemy.cards[slot]);
            var c = new CardInstance(def) { eqDurPct = run.Stage.enemyDurabilityPct - 100 + T.DepthDurabilityPct(Depth) };
            if (def.power > 0) c.eqPowFlat = run.Stage.enemyPowerAdd + T.DepthPower(Depth);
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
                foreach (var c in run.AllCards) c.ClearBattleState();
                if (result == BattleResult.Win) { run.battlesWon++; if (run.mend > 0) run.MendCards(run.mend); if (enemy.tier != EnemyTier.Weak) run.dangerKills++; }
                Log(EventType.End, text: endReason);
            }
            return result;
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
                if (heal > 0) HealLowest(0, 0, heal, "전장 응급복");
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
            switch (c.def.effect)
            {
                case CardEffect.BattlecryTauntRight:
                    if (right != null) { right.battleTaunt = true; Log(EventType.Effect, side, i, side, i + 1, text: "함성: 도발 부여"); }
                    break;
                case CardEffect.BattlecryHealLeft:
                    if (left != null) { int h = left.Heal(c.Value); Log(EventType.Effect, side, i, side, i - 1, h, "함성: 내구도 " + h + " 회복"); }
                    break;
                case CardEffect.BattlecryHealLowest: HealLowest(side, i, c.Value, "함성"); break;
                case CardEffect.BattlecryShieldLeft:
                    if (left != null)
                    {
                        left.shield = true;
                        if (side == 0) left.battleDamageBonus += run.EquipValue(EquipEffect.BattlecryShieldDamage);
                        Log(EventType.Effect, side, i, side, i - 1, text: "함성: 보호막 부여");
                    }
                    break;
            }
        }

        void HealLowest(int side, int from, int amount, string label)
        {
            int best = -1;
            for (int i = 0; i < Slots; i++)
                if (Alive(side, i) && (best < 0 || field[side][i].Durability < field[side][best].Durability)) best = i;
            if (best < 0) return;
            int h = field[side][best].Heal(amount);
            Log(EventType.Effect, side, from, side, best, h, label + ": 내구도 " + h + " 회복");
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
            int n = c.Has(Keyword.Windfury) ? 2 : 1;
            for (int k = 0; k < n; k++)
            {
                // 첫 공격의 여파로 사라졌다면 두 번째 공격은 취소. 환생했다면 계속한다.
                if (!Alive(side, slot) || field[side][slot] != c || c.Power <= 0) return;
                Attack(side, slot, c, k);
                if (CheckEnd()) return;
            }
        }

        void Attack(int side, int slot, CardInstance c, int strike)
        {
            attacksTotal++;
            var ch = run.character;
            bool mine = side == 0;
            if (mine && rng.Chance(ch.Mental(MentalInjury.Fear) * T.fearSkipPct)) { Log(EventType.Skip, side, slot, text: "공포: 움직이지 못한다"); return; }

            // 1. 공격 선언: 집결
            int foe = 1 - side, bonus = c.nextAttackBonus + c.battleDamageBonus;
            c.nextAttackBonus = 0;
            bool distrust = mine && c.Has(Keyword.Rally) && rng.Chance(ch.Mental(MentalInjury.Distrust) * T.distrustPct);
            bool rallied = false;
            if (distrust) Log(EventType.Skip, side, slot, text: "불신: 집결 실패");
            else
                switch (c.def.effect)
                {
                    case CardEffect.RallyBuffRight: rallied = BuffNext(side, slot, slot + 1, c.Value); break;
                    case CardEffect.RallyBuffLeft: rallied = BuffNext(side, slot, slot - 1, c.Value); break;
                    case CardEffect.RallyGrow: case CardEffect.RallyGrowPower:
                        rallied = true; c.permPower += c.Value; if (c.def.effect == CardEffect.RallyGrow) c.permDurability += c.Value;
                        Log(EventType.Effect, side, slot, side, slot, c.Value, "집결: 성장 +" + c.Value);
                        break;
                    case CardEffect.RallyHowl: rallied = true; Howl(side, slot, c.Value); break;
                    case CardEffect.RallyHowlLeftUnique:
                        if (Alive(side, slot - 1) && field[side][slot - 1].def.unique) { rallied = true; Howl(side, slot, c.Value); }
                        break;
                    case CardEffect.RallyHowlRightUnique:
                        if (Alive(side, slot + 1) && field[side][slot + 1].def.unique) { rallied = true; Howl(side, slot, c.Value); }
                        break;
                }
            if (mine) Howl(side, slot, run.EquipValue(EquipEffect.AttackHowl));

            // 2. 대상 결정
            int tSide = foe, tSlot;
            if (mine && rng.Chance(ch.Mental(MentalInjury.Hallucination) * T.hallucinationPct) && PickAlly(side, slot, out tSlot))
            { tSide = side; Log(EventType.Skip, side, slot, text: "환각: 아군을 공격한다"); }
            else tSlot = PickTarget(foe);
            var target = Alive(tSide, tSlot) ? field[tSide][tSlot] : null;

            if (!distrust && c.def.effect == CardEffect.RallyVsTaunt && target != null && target.Taunt) { rallied = true; bonus += c.Value; }
            if (!distrust && c.def.effect == CardEffect.RallyVsCard && target != null) { rallied = true; bonus += c.Value; }
            if (mine)
            {
                if (rallied) bonus += run.EquipValue(EquipEffect.RallyDamage);
                if (rallied && c.def.unique) bonus += run.EquipValue(EquipEffect.UniqueRallyDamage);
                if (LeftmostAlive(0) == slot) bonus += run.EquipValue(EquipEffect.LeftmostDamage);
                if (strike == 1)
                {
                    bonus += run.EquipValue(EquipEffect.WindfurySecond);
                    if (c.def.unique) bonus += run.EquipValue(EquipEffect.UniqueWindfurySecond);
                }
                if (target != null && target.Taunt) bonus += run.EquipValue(EquipEffect.VsTaunt);
                if (target == null) bonus += run.EquipValue(EquipEffect.EmptySlotDamage);
            }
            if (target == null && c.def.effect == CardEffect.EmptySlotBonus) bonus += c.Value;

            int dmg = c.Power + bonus;
            Log(EventType.Attack, side, slot, tSide, tSlot, dmg);

            // 3. 피해, 파괴
            if (target == null)
            {
                if (foe == 0) run.missingHp += dmg; else enemyHp -= dmg;
                Log(EventType.BodyHit, side, slot, foe, tSlot, dmg);
            }
            else if (Damage(tSide, tSlot, dmg, true) && tSide == foe)
            {
                if (c.Alive && c.def.effect == CardEffect.HowlOnKill) Howl(side, slot, c.Value);
                if (mine && c.def.unique) Howl(side, slot, run.EquipValue(EquipEffect.UniqueKillHowl));
            }

            // 4. 공격 후: 임무
            for (int i = 0; i < Slots; i++)
            {
                if (!Alive(side, i)) continue;
                var q = field[side][i];
                bool counts = q.def.effect == CardEffect.QuestAllyAttacks || (q.def.effect == CardEffect.QuestUniqueAttacks && c.def.unique);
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

        bool PickAlly(int side, int self, out int slot)
        {
            var l = Enumerable.Range(0, Slots).Where(i => i != self && Alive(side, i)).ToList();
            slot = l.Count > 0 ? rng.Pick(l) : -1;
            return l.Count > 0;
        }

        /// <summary>도발이 있으면 도발 카드만, 없으면 빈 슬롯까지 6칸이 같은 확률.</summary>
        public int PickTarget(int side)
        {
            var taunts = Enumerable.Range(0, Slots).Where(i => Alive(side, i) && field[side][i].Taunt).ToList();
            return taunts.Count > 0 ? rng.Pick(taunts) : rng.Next(Slots);
        }

        void Howl(int side, int slot, int times)
        {
            if (side != 0) return;
            for (int i = 0; i < times; i++)
            {
                run.Howl(Mine);
                foreach (var c in run.AllCards) if (c.Alive && c.def.effect == CardEffect.ShieldAtHowls && run.howls == c.def.questGoal) c.shield = true;
                Log(EventType.Howl, side, slot, amount: run.howls, text: "야수 울음! 고유 카드 +" + T.howlPower + "/+" + T.howlDurability);
            }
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
                return false;
            }
            if (isAttack)
            {
                if (c.Tough) amount = (amount + 1) / 2;
                if (mine && c.Taunt)
                {
                    int cut = run.EquipValue(EquipEffect.TauntReduce) + (c.def.unique ? run.EquipValue(EquipEffect.UniqueTauntReduce) : 0);
                    if (cut > 0) amount = Math.Max(1, amount - cut);
                }
            }
            c.missing += amount;
            if (c.Durability > 0) { Log(EventType.CardHit, targetSide: side, targetSlot: slot, amount: amount); return false; }

            c.destroyed = true;
            Log(EventType.Destroyed, targetSide: side, targetSlot: slot, amount: amount, text: "파괴");
            Deathrattle(side, slot, c);
            if (c.Has(Keyword.Reborn) && !c.rebornUsed)
            {
                c.rebornUsed = true; c.destroyed = false;
                c.missing = c.MaxDurability - 1;
                Log(EventType.Reborn, targetSide: side, targetSlot: slot, text: "환생");
            }
            else field[side][slot] = null;
            return true;
        }

        void Deathrattle(int side, int slot, CardInstance c)
        {
            switch (c.def.effect)
            {
                case CardEffect.HowlOnDeath: Howl(side, slot, c.Value); break;
                case CardEffect.DeathDamage:
                    var l = Enumerable.Range(0, Slots).Where(i => Alive(1 - side, i)).ToList();
                    if (l.Count == 0) break;
                    int t = rng.Pick(l);
                    Log(EventType.Effect, side, slot, 1 - side, t, c.Value, "메아리: 피해 " + c.Value);
                    Damage(1 - side, t, c.Value, false);
                    break;
                case CardEffect.DeathHealAdjacent:
                    for (int d = -1; d <= 1; d += 2)
                        if (Alive(side, slot + d)) { int h = field[side][slot + d].Heal(c.Value); Log(EventType.Effect, side, slot, side, slot + d, h, "메아리: 내구도 " + h + " 회복"); }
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
            e.playerHp = Math.Max(0, run.Hp); e.enemyHp = Math.Max(0, enemyHp); e.howls = run.howls;
            for (int i = 0; i < 12; i++) { var c = field[i / 6][i % 6]; if (c != null) e.cards[i] = Snap(c); }
            return e;
        }

        public static CardSnap Snap(CardInstance c)
        {
            return new CardSnap
            {
                def = c.def, uid = c.uid, upgrade = c.upgrade, power = c.Power, durability = Math.Max(0, c.Durability), maxDurability = c.MaxDurability,
                questProgress = c.questProgress, questDone = c.questDone, shield = c.shield, taunt = c.Taunt, tough = c.Tough,
                rebornReady = c.Has(Keyword.Reborn) && !c.rebornUsed
            };
        }
    }
}
