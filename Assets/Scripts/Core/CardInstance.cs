using System;

namespace LostZone.Core
{
    /// <summary>보유한 카드 한 장. 위력/내구도/파괴 상태는 스테이지가 끝날 때까지 남는다.</summary>
    public class CardInstance
    {
        static int nextUid;
        public readonly int uid = ++nextUid;
        public CardDef def;
        public int upgrade;

        // 스테이지 지속 상태
        public int permPower, permDurability;
        /// <summary>현재 내구도 부족분. 장비를 벗거나 껴도 그대로 유지된다.</summary>
        public int missing;
        public bool destroyed, rebornUsed, questDone;
        public int questProgress;
        /// <summary>늘리기로 얻은, 이 카드가 울음을 낼 때마다 더 내는 횟수(스테이지 동안)</summary>
        public int howlBonus;
        /// <summary>순례자: 스테이지 동안 매 전투 보호막을 얻는다</summary>
        public bool stageShield;

        // 장비/결손 보정 (RunState.Recalc가 채운다)
        public int eqPowFlat, eqPowPct, eqDurFlat, eqDurPct, powerPenalty;

        // 이번 전투만
        public bool shield, battleTaunt, battleTough, battleWindfury, shieldRegenUsed, battleReborn;
        public int nextAttackBonus, battleDamageBonus, battleDurability, battlePower;
        /// <summary>필살기로 받은 이번 전투 내구도. 턴마다 초기화되지 않는다.</summary>
        public int ultDurability;

        public CardInstance(CardDef d) { def = d; }

        public bool Has(Keyword k) { return (def.keywords & k) != 0; }
        public bool Taunt { get { return Has(Keyword.Taunt) || battleTaunt; } }
        public bool Tough { get { return Has(Keyword.Tough) || battleTough; } }
        public int Value { get { return def.value + upgrade; } }
        public int Value2 { get { return def.value2 + upgrade; } }
        public bool Windfury { get { return Has(Keyword.Windfury) || battleWindfury; } }

        /// <summary>(기본+고정) x 퍼센트를 올림. 정수 계산이라 부동소수 오차가 없다.</summary>
        public static int Scale(int baseValue, int flat, int pct)
        {
            int n = (baseValue + flat) * (100 + pct);
            return n <= 0 ? 0 : (n + 99) / 100;
        }

        public int Power
        {
            get
            {
                int p = Scale(def.power, eqPowFlat, eqPowPct) + permPower + battlePower;
                return powerPenalty > 0 ? Math.Max(Math.Min(1, p), p - powerPenalty) : Math.Max(0, p);
            }
        }
        public int MaxDurability { get { return Math.Max(1, Scale(def.durability, eqDurFlat, eqDurPct) + permDurability + battleDurability + ultDurability); } }
        public int Durability { get { return destroyed ? 0 : MaxDurability - missing; } }
        public bool Alive { get { return !destroyed; } }

        public int Heal(int n)
        {
            int h = Math.Min(n, missing);
            missing -= h;
            return h;
        }

        /// <summary>보정이 사라져 내구도가 0 이하가 되더라도 1은 남긴다.</summary>
        public void ClampAlive() { if (!destroyed) missing = Math.Min(missing, MaxDurability - 1); }

        public void ClearBattleState()
        {
            shield = battleTaunt = battleTough = battleWindfury = shieldRegenUsed = battleReborn = false;
            nextAttackBonus = battleDamageBonus = battleDurability = battlePower = ultDurability = 0;
            ClampAlive();
        }

        public void ApplyUpgrade(GameTuning t)
        {
            upgrade++;
            permPower += t.upgradePower;
            permDurability += t.upgradeDurability;
        }
    }
}
