using System;
using System.Linq;
using System.Collections.Generic;

namespace LostZone.Core
{
    [Flags]
    public enum Keyword
    {
        None = 0, Tough = 1, Shield = 2, Taunt = 4, Reborn = 8, Battlecry = 16,
        Deathrattle = 32, Rally = 64, Quest = 128, Windfury = 256
    }

    /// <summary>사상. 캐릭터의 삶을 대하는 태도. 같은 사상의 캐릭터는 사상 카드와 사상 효과(울음, 기도)를 함께 쓴다.</summary>
    public enum Creed { None, Violence, Faith }

    /// <summary>카드 효과의 종류. 수치는 CardDef.value로 조정한다.</summary>
    public enum CardEffect
    {
        None,
        EmptySlotBonus,         // 빈 슬롯 공격 시 본체 피해 +v
        BattlecryTauntRight,    // 오른쪽 카드에 이번 전투 도발
        BattlecryHealLeft,      // 왼쪽 카드 내구도 v 회복
        BattlecryHealLowest,    // 가장 낮은 아군 내구도 v 회복
        BattlecryShieldLeft,    // 왼쪽 카드에 이번 전투 보호막
        RallyVsTaunt,           // 표적이 도발이면 피해 +v
        RallyVsCard,            // 표적이 카드면 피해 +v
        RallyBuffRight,         // 오른쪽 카드 다음 공격 +v
        RallyBuffLeft,          // 왼쪽 카드 다음 공격 +v
        DeathDamage,            // 무작위 적 카드에 피해 v
        DeathHealAdjacent,      // 인접 아군 내구도 v 회복
        QuestAllyAttacks,       // 아군 공격 questGoal회 -> 위력 +v
        QuestUniqueAttacks,     // 고유 카드 공격 questGoal회 -> 위력 +v
        FirstHand,              // 첫 손패 보장
        HowlOnKill,             // 적 카드 파괴 시 울음 v회
        HowlOnDeath,            // 파괴 시 울음 v회
        RallyHowlLeftUnique,    // 왼쪽에 고유 카드가 있으면 울음 v회
        RallyHowlRightUnique,   // 오른쪽에 고유 카드가 있으면 울음 v회
        RallyHowl,              // 공격마다 울음 v회
        ShieldAtHowls,          // 누적 울음 questGoal회 이상이면 보호막
        RallyGrowPower,         // 공격할 때마다 스테이지 동안 위력 +v
        RallyGrow,              // 공격할 때마다 스테이지 동안 위력 +v, 내구도 +v
        // ---------- 사상 개편 ----------
        RallyHowlIfLeftOwn,     // 집결: 왼쪽에 사상 카드가 있으면 울음 v회
        HowlOnHit,              // 공격받을 때마다 울음 v회
        GrowSelfOnDeath,        // 메아리 울음 뒤 스테이지 동안 이 카드 울음 +v
        GrowSelfOnSurvive,      // 전투에서 살아남으면 스테이지 동안 이 카드 울음 +v
        GrowSelfOnReborn,       // 환생하면 스테이지 동안 이 카드 울음 +v
        GrowSelfOnKill,         // 적 카드를 파괴하면 스테이지 동안 이 카드 울음 +v
        BattlecryGrowLeft,      // 함성: 스테이지 동안 왼쪽 카드 울음 +v
        BattlecryGrowRight,     // 함성: 스테이지 동안 오른쪽 카드 울음 +v
        BattlecryGrowSides,     // 함성: 스테이지 동안 양옆 카드 울음 +v
        RallyDoubleRight,       // 오른쪽 카드의 집결이 두 번 발동
        AuraHowlPlus,           // 살아 있는 동안 아군의 울음 +v
        AuraHowlDouble,         // 살아 있는 동안 아군의 울음 두 배
        RallyHealLeft,          // 집결: 왼쪽 카드 v 회복
        RallyHealAll,           // 집결: 모든 아군 v 회복
        RallyHealTwoLowest,     // 집결: 내구도가 낮은 아군 둘 v 회복
        GrowShieldOnSurvive,    // 전투에서 살아남으면 스테이지 동안 매 전투 보호막
        PrayOnShieldBreak,      // 이 카드의 보호막이 깨지면 기도 v회 더
        PrayOnHit,              // 공격받으면 기도 v회 더
        RebornHealAll,          // 환생하면 모든 아군 v 회복
        HealAllOnAllyReborn,    // 아군이 환생할 때마다 모든 아군 v 회복
        DeathShieldAll,         // 메아리: 모든 아군에 이번 전투 보호막
        BattlecryShieldSides,   // 함성: 양옆 카드에 이번 전투 보호막
        ShieldRegen,            // 보호막이 깨지면 전투마다 한 번 다시 생긴다
        AuraPrayPlus            // 살아 있는 동안 아군의 기도 +v
    }

    /// <summary>캐릭터 필살기. 게이지가 차면 전투 시작 전에 누적 수치를 모두 소모해 그 전투 동안 사상 효과를 키운다.</summary>
    public enum UltKind
    {
        None,
        HowlGrowBoth,   // 울음마다 그 카드 위력 +k, 내구도 +k
        HowlPower,      // 울음마다 그 카드 위력 +2k, k가 2 이상이면 질풍
        HowlStrike,     // 울음마다 무작위 적 카드에 피해 k
        KillHowlPower,  // 적을 파괴해 낸 울음마다 그 카드 위력 +3k
        HowlAll,        // 울음마다 모든 사상 카드 위력 +k
        PrayTaunt,      // 기도 피해 +k, 기도한 도발 카드 내구도 +1
        PrayHeal,       // 기도 피해 +k, 기도마다 본체 체력 1 회복
        PraySnipe,      // 기도 피해 +k, 위력이 가장 높은 적 카드를 노린다
        PrayReborn      // 기도 피해 +k, 아군이 환생하면 적 6자리 모두에 기도
    }

    [Serializable]
    public class CardDef
    {
        public string id, name;
        public int star = 1, power, durability;
        public Keyword keywords;
        public bool unique, starter;
        public CardEffect effect;
        public int value, questGoal;
        /// <summary>두 번째 효과. 없으면 None.</summary>
        public CardEffect effect2;
        public int value2;
        /// <summary>사상 카드와 고유 카드의 사상. 공용 카드는 None.</summary>
        public Creed creed;
        /// <summary>고유 카드의 주인(캐릭터 id). 공용, 사상 카드는 빈 문자열.</summary>
        public string owner = "";
        /// <summary>{v}는 효과 수치, {w}는 두 번째 효과 수치, {q}는 목표 횟수로 바뀐다.</summary>
        public string text = "";

        /// <summary>사상 카드거나 고유 카드</summary>
        public bool Own { get { return creed != Creed.None; } }
        public bool Is(CardEffect f) { return effect == f || effect2 == f; }
        public string Kind { get { return unique ? "고유" : creed != Creed.None ? Names.Creed(creed) : "공용"; } }

        public string Describe(int upgrade)
        {
            return string.IsNullOrEmpty(text) ? "효과 없음"
                : text.Replace("{v}", (value + upgrade).ToString()).Replace("{w}", (value2 + upgrade).ToString()).Replace("{q}", questGoal.ToString());
        }
    }

    public enum EquipSlot { Head, Body, LeftArm, RightArm, LeftLeg, RightLeg }

    public enum EquipEffect
    {
        None,
        VsTaunt, LeftmostDamage, WindfurySecond, TauntDurability, HealLowestAtStart,
        BattlecryShieldDamage, RallyDamage, RightmostDurability, TauntReduce, EmptySlotDamage,
        LeftmostShield, ShieldBreakTough,
        // 야수 조련사 전용
        ShieldBlockNextDamage, UniqueTauntReduce, UniqueRallyDamage, UniqueKillHowl,
        UniqueWindfurySecond, AttackHowl
    }

    [Serializable]
    public class EquipDef
    {
        public string id, name;
        public int star = 1;
        public EquipSlot slot;
        public bool unique;
        public int hpFlat, hpPct, powFlat, powPct, durFlat, durPct;
        public EquipEffect effect;
        public int value;
        public string text = "";
        public EquipDef Clone() { return (EquipDef)MemberwiseClone(); }

        public string Describe()
        {
            var p = new List<string>();
            if (hpFlat != 0) p.Add("본체 체력 +" + hpFlat);
            if (hpPct != 0) p.Add("본체 체력 +" + hpPct + "%");
            if (powFlat != 0) p.Add("카드 위력 +" + powFlat);
            if (powPct != 0) p.Add("카드 위력 +" + powPct + "%");
            if (durFlat != 0) p.Add("카드 내구도 +" + durFlat);
            if (durPct != 0) p.Add("카드 내구도 +" + durPct + "%");
            var s = string.Join(", ", p);
            return string.IsNullOrEmpty(text) ? s : s + "\n" + text.Replace("{v}", value.ToString());
        }
    }

    /// <summary>전투 화면에 세울 플레이스홀더 캐릭터의 모양.</summary>
    public enum FigureShape { Human, Beast, Machine, Lord }

    public enum EnemyTier { Weak, Danger, Despair, Boss }

    [Serializable]
    public class EnemyDef
    {
        public string id, name;
        public EnemyTier tier;
        public int hp;
        /// <summary>왼쪽부터 6칸. enemyCards의 id.</summary>
        public string[] cards = new string[6];
        public string hint = "";
        public FigureShape shape;
        /// <summary>떨어뜨리는 재료의 계열</summary>
        public MatLine[] lines = new MatLine[0];
        /// <summary>보스의 장비 드롭 테이블(장비 id). 보스를 이기면 여기서만 장비가 나온다.</summary>
        public string[] drops = new string[0];
    }

    /// <summary>전투 후 카드 상점. 그 판에서 얻은 골드로 사고, 팔고, 다시 뽑고, 등급을 올린다.</summary>
    [Serializable]
    public class CardShopTuning
    {
        public int buy = 12, sell = 4, reroll = 4;
        /// <summary>등급 n에서 n+1로 올리는 기본 비용. 전투를 한 번 끝낼 때마다 discount씩 싸진다.</summary>
        public int[] upgrade = { 20, 28, 36, 44, 52 };
        public int discount = 4;
        /// <summary>등급별 진열 장수</summary>
        public int[] offers = { 3, 3, 3, 4, 4, 4 };
    }

    [Serializable]
    public class RewardTuning
    {
        public int goldMin, goldMax, exp;
        /// <summary>경험치 구슬 개수</summary>
        public int orbMin, orbMax;
        /// <summary>장비 획득 확률(%)</summary>
        public int equipChance;
        public int equipCount = 1;
        /// <summary>1~6성 카드 가중치</summary>
        public int[] cardStar = new int[6];
        public int[] equipStar = new int[6];
        /// <summary>일반, 고급, 희귀, 영웅 재료 개수</summary>
        public int[] matMin = new int[4], matMax = new int[4];
        /// <summary>일반, 고급, 희귀, 영웅, 심층 핵, 군주의 파편을 하나 더 얻을 확률(%)</summary>
        public int[] matExtra = new int[6];
        /// <summary>연구 자료 개수, 설계도 확률(%)</summary>
        public int notes, blueprintChance;
    }

    [Serializable]
    public class StageTuning
    {
        public string name = "";
        /// <summary>적 위력/내구도/체력에 더하는 값과 배율(%). 플레이어 성장과 무관하게 스테이지로만 정해진다.</summary>
        public int enemyPowerAdd;
        public int enemyDurabilityPct = 100, enemyHpPct = 100;
        public int rewardStarBonus;
        /// <summary>깊이 보정을 이 비율(%)만 준다. 첫 스테이지는 규칙을 익히는 곳이라 완만하다.</summary>
        public int depthPct = 100;
        /// <summary>이 스테이지 끝에서 만나는 보스의 id</summary>
        public string boss = "B1";
        /// <summary>몇 번째 챕터인가(0부터), 적 카드 위력 배율(%), 적정 전투력</summary>
        public int chapter, enemyPowerPct = 100, recommendCp;
        /// <summary>이 스테이지에서 나오는 가장 높은 장비 랭크. 아래 두 랭크까지 섞여 나온다.</summary>
        public int gearRank = 1;

        /// <summary>그 랭크 장비가 처음 나오는 스테이지(0부터). 트릭컬처럼 앞쪽 랭크는 빨리, 뒤 랭크는 천천히 열린다.</summary>
        public static readonly int[] GearFrom = { 0, 3, 7, 12, 17, 24 };

        /// <summary>적정 전투력: 봇이 보스를 50% 잡는 전투력을 시뮬레이터로 재서 챕터마다 직선으로 다듬은 값. 챕터 안에서는 꾸준히, 챕터가 바뀔 때 크게 오른다.</summary>
        public static readonly int[] Recommend =
        {
            155, 160, 165, 175, 180, 190, 200, 210, 225, 240,
            295, 305, 320, 340, 360, 385, 410, 435, 460, 490,
            690, 725, 765, 805, 840, 875, 910, 945, 995, 1045,
        };
        /// <summary>적 세기를 정하는 설계 곡선. 값이 RefCp면 적이 기본 세기다.</summary>
        public static readonly int[] Curve =
        {
            110, 125, 140, 155, 170, 190, 210, 230, 255, 280,
            355, 375, 400, 420, 445, 470, 500, 525, 555, 585,
            700, 730, 760, 790, 820, 850, 880, 910, 940, 975,
        };
        /// <summary>챕터 3개, 챕터마다 10스테이지. 적의 세기는 적정 전투력에 비례해 오른다.</summary>
        public static List<StageTuning> Chapters(int perChapter = 10)
        {
            var l = new List<StageTuning>();
            for (int k = 0; k < Curve.Length; k++)
            {
                int c = k / perChapter, i = k % perChapter; float f = (float)Math.Pow(Curve[k] / RefCp, Exp);
                l.Add(new StageTuning
                {
                    name = (c + 1) + "-" + (i + 1), chapter = c, recommendCp = Recommend[k], boss = "B" + (c + 1),
                    enemyPowerPct = (int)(100 * (1 + PowerSlope * (f - 1))), enemyDurabilityPct = (int)(100 * (1 + BulkSlope * (f - 1))), enemyHpPct = (int)(100 * (1 + BulkSlope * (f - 1))),
                    rewardStarBonus = c * 10 + i, depthPct = 100, gearRank = GearFrom.Count(g => g <= k),
                });
            }
            return l;
        }
        /// <summary>적정 전투력이 RefCp일 때 적이 기본 세기(100%)다.</summary>
        public static float PowerSlope = 0.6f, BulkSlope = 0.9f, RefCp = 320, Exp = 1.3f;
    }

    [Serializable]
    public class GameTuning
    {
        public GrowthTuning growth = new GrowthTuning();
        public SocialTuning social = new SocialTuning();

        // 전투
        public int baseHp = 30;
        public int hpPerLevel = 4;
        public int expPerLevel = 60;
        public int maxLevel = 30;
        /// <summary>경험치 구슬 하나가 주는 경험치</summary>
        public int orbExp = 20;
        public int handSize = 6;
        public int mulliganMax = 4;
        /// <summary>멀리건한 카드는 다른 카드가 모자랄 때만 다시 뽑힌다.</summary>
        public bool mulliganAvoidReturned = true;
        public int maxTurns = 12;
        public int maxAttacksPerTurn = 400;
        /// <summary>true면 뽑히지 않은 덱의 고유 카드까지 울음 강화를 받는다.</summary>
        public bool howlAffectsWholeDeck = true;
        /// <summary>야수 울음 한 번에 오르는 위력과 내구도</summary>
        public int howlPower = 1, howlDurability = 0;
        /// <summary>기도 한 번의 피해</summary>
        public int prayerDamage = 1;
        /// <summary>필살기: 전투마다 게이지 1, 이만큼 차면 쓴다. 스테이지는 가득 찬 상태로 시작한다. 위력 k = 소모한 누적 수치 / ultPerK (최소 1).</summary>
        public int ultGauge = 3, ultPerK = 5;
        /// <summary>전투 후 카드 상점</summary>
        public CardShopTuning shop = new CardShopTuning();

        // 덱
        public int deckMax = 20;
        public int rewardChoices = 3;
        /// <summary>보상 카드가 고유 카드일 확률(%)</summary>
        public int uniqueCardChance = 55;

        // 화톳불, 강화제단, 상점
        public int upgradePower = 1, upgradeDurability = 2;
        public int shopCards = 0, shopMats = 3;
        public int cardPriceBase = 12, cardPricePerStar = 9;
        /// <summary>상점에서 한 번에 파는 재료 개수와 가격: 일반, 고급, 희귀</summary>
        public int[] shopMatCount = { 5, 3, 1 }, shopMatPrice = { 14, 28, 34 };
        public int[] shopMatWeight = { 30, 45, 25 };
        /// <summary>새 설계도가 더 없을 때 대신 주는 연구 자료</summary>
        public int duplicateNotes = 3;
        public int repairPrice = 15;

        // 맵
        public int mapRows = 9, mapColumns = 5, mapPaths = 4, mapDeadEnds = 3;
        public int burrowRowMin = 5, burrowRowMax = 7;
        public int weightBattle = 46, weightElite = 12, weightEvent = 22, weightShop = 8, weightCamp = 8, weightAltar = 8;
        public int eliteFromRow = 3;
        /// <summary>중반 구간(이 줄에서 출발하는 길). 어느 노드에서든 앞으로 midBranches갈래 이상이고, 전투와 비전투가 섞인다.</summary>
        public int midRowFrom = 3, midRowTo = 6, midBranches = 3;
        /// <summary>이 줄의 갈래 중 하나는 반드시 화톳불이다. 중반 구간 안이어야 한다.</summary>
        public int campRow = 4;
        /// <summary>이 줄의 갈래 중 하나는 반드시 강화제단이다. 중반 구간 안이어야 한다.</summary>
        public int altarRow = 6;
        /// <summary>이 줄까지는 약한 적만, 이후 줄마다 위험한 적 확률이 늘어난다.</summary>
        public int weakOnlyRows = 2;
        public int dangerChancePerRow = 18;
        /// <summary>깊이 들어갈수록 적이 강해진다. 첫 줄은 0이고 줄마다 더한다. 플레이어의 성장과는 무관하다.</summary>
        public float enemyPowerPerRow = 0.5f;
        public int enemyDurabilityPctPerRow = 18, enemyHpPctPerRow = 12;
        /// <summary>보스에게는 깊이 보정을 이 비율(%)만 준다.</summary>
        public int bossDepthPct = 30;
        public int DepthPower(float depth) { return (int)(depth * enemyPowerPerRow); }
        public int DepthDurabilityPct(float depth) { return (int)(depth * enemyDurabilityPctPerRow); }

        public RewardTuning weak = new RewardTuning { goldMin = 10, goldMax = 16, exp = 8, orbMin = 1, orbMax = 1, equipChance = 0, cardStar = new[] { 70, 26, 4, 0, 0, 0 }, equipStar = new[] { 60, 30, 10, 0, 0, 0 }, matMin = new[] { 2, 0, 0, 0 }, matMax = new[] { 3, 0, 0, 0 } };
        public RewardTuning danger = new RewardTuning { goldMin = 18, goldMax = 28, exp = 16, orbMin = 1, orbMax = 2, equipChance = 1, cardStar = new[] { 45, 38, 14, 3, 0, 0 }, equipStar = new[] { 30, 40, 22, 8, 0, 0 }, matMin = new[] { 2, 1, 0, 0 }, matMax = new[] { 3, 2, 0, 0 }, matExtra = new[] { 0, 0, 15, 0, 0, 0 }, notes = 2, blueprintChance = 12 };
        public RewardTuning despair = new RewardTuning { goldMin = 35, goldMax = 50, exp = 35, orbMin = 3, orbMax = 4, equipChance = 5, cardStar = new[] { 15, 35, 33, 13, 4, 0 }, equipStar = new[] { 0, 15, 40, 32, 11, 2 }, matMin = new[] { 0, 3, 1, 0 }, matMax = new[] { 0, 4, 2, 0 }, matExtra = new[] { 0, 0, 0, 20, 10, 10 }, notes = 4, blueprintChance = 30 };
        public RewardTuning boss = new RewardTuning { goldMin = 0, goldMax = 0, exp = 100, orbMin = 10, orbMax = 10, equipChance = 25, cardStar = new[] { 0, 0, 10, 40, 35, 15 }, equipStar = new[] { 0, 0, 25, 40, 25, 10 }, matMin = new[] { 0, 0, 3, 1 }, matMax = new[] { 0, 0, 3, 2 }, matExtra = new[] { 0, 0, 0, 0, 100, 100 }, notes = 8, blueprintChance = 100 };

        /// <summary>긴급 탈출: 장비와 설계도를 하나씩 이 확률(%)로 챙기고, 골드, 재료, 구슬, 연구 자료, 경험치는 이 비율(%)만 챙긴다(내림).</summary>
        public int emergencyKeepPct = 50, emergencyLootPct = 50;
        /// <summary>장비 랭크업마다 본체 체력, 카드 내구도, 카드 위력. 최고 6랭크.</summary>
        public int gearRankHp = 8, gearRankDurability = 2, gearRankPower = 1, gearRankMax = 6;
        /// <summary>드롭 랭크 가중치: 스테이지의 최고 랭크, 그 아래, 그 아래. 보스와 절망은 위쪽이 많다.</summary>
        public int[] gearDrop = { 50, 35, 15 }, gearDropBoss = { 70, 30, 0 };
        public string[] chapters = { "폐허 외곽", "무너진 시가지", "심층 격리구역" };
        public int stagesPerChapter = 10;
        /// <summary>보스 보상: 드롭 테이블에서 장비 몇 개, 스테이지마다 첫 처치 때 한 번만 주는 크리스탈</summary>
        public int bossDrops = 2, bossFirstCrystals = 300;
        /// <summary>캐릭터마다 장비 하나를 잠가 사망해도 지킨다. 끄면 잠금 버튼이 사라지고 모두 잃는다.</summary>
        public bool equipLock = true;

        public string[] startingEquips = { "E05", "E12" };

        // 거점: 설계도 연구, 제작, 시설
        /// <summary>1~6성 장비</summary>
        public CraftTuning[] craft =
        {
            new CraftTuning { mats = new[] { 8, 0, 0, 0 }, notes = 2, minutes = 30, lab = 1 },
            new CraftTuning { mats = new[] { 12, 3, 0, 0 }, notes = 4, minutes = 60, lab = 1 },
            new CraftTuning { mats = new[] { 0, 8, 2, 0 }, notes = 8, minutes = 120, lab = 2 },
            new CraftTuning { mats = new[] { 0, 12, 5, 0 }, core = 1, notes = 14, minutes = 180, lab = 3 },
            new CraftTuning { mats = new[] { 0, 0, 10, 3 }, core = 2, notes = 22, minutes = 240, lab = 4 },
            new CraftTuning { mats = new[] { 0, 0, 15, 6 }, core = 3, lord = 2, notes = 35, minutes = 360, lab = 5 },
        };
        /// <summary>시설 연구는 단계마다 이만큼(분) 길어진다.</summary>
        public int facilityMinutes = 30;
        /// <summary>순서는 Facility와 같다.</summary>
        public FacilityTuning[] facilities =
        {
            new FacilityTuning { name = "거점", text = "다른 시설의 최대 레벨. 보상 다시 뽑기와 야전 정비", gold = 150, lineA = MatLine.Metal, lineB = MatLine.Fabric },
            new FacilityTuning { name = "연구소", text = "연구할 수 있는 랭크, 동시 연구, 연구 시간", gold = 100, lineA = MatLine.Electronic, lineB = MatLine.Metal },
            new FacilityTuning { name = "제작소", text = "제작할 수 있는 랭크, 동시 제작, 제작 시간", gold = 100, lineA = MatLine.Metal, lineB = MatLine.Beast },
            new FacilityTuning { name = "개조소", text = "장비마다 개조 횟수, 개조 재료", gold = 100, lineA = MatLine.Electronic, lineB = MatLine.Fabric },
            new FacilityTuning { name = "탐사소", text = "동시 탐사, 탐사 보상", gold = 100, lineA = MatLine.Beast, lineB = MatLine.Fabric },
        };
        /// <summary>시설 레벨 효과</summary>
        public BaseTuning buildings = new BaseTuning();
        /// <summary>모듈 빼기와 접두사 재련 비용</summary>
        public GearModTuning gearMods = new GearModTuning();
        /// <summary>재료 하나를 분해해 얻는 한 단계 낮은 재료 개수</summary>
        public int recycleCount = 3;

        public List<StageTuning> stages = StageTuning.Chapters();

        public RewardTuning Reward(EnemyTier t)
        {
            switch (t) { case EnemyTier.Weak: return weak; case EnemyTier.Danger: return danger; case EnemyTier.Despair: return despair; default: return boss; }
        }
    }

    /// <summary>모든 콘텐츠와 수치. Unity에서는 LostZoneConfig 에셋이 이 데이터를 담는다.</summary>
    [Serializable]
    public class GameData
    {
        /// <summary>데이터 형식 버전. 값이 없던 예전 에셋은 0으로 읽힌다.</summary>
        public int version;
        public const int CurrentVersion = 15;
        public GameTuning tuning = new GameTuning();
        public List<CardDef> cards = new List<CardDef>();
        public List<EquipDef> equips = new List<EquipDef>();
        public List<CardDef> enemyCards = new List<CardDef>();
        public List<EnemyDef> enemies = new List<EnemyDef>();
        public List<CharacterDef> characters = new List<CharacterDef>();

        /// <summary>예전 에셋에 없던 항목과, 버전이 오르며 밸런스를 바꾼 항목만 기본값으로 채운다. 나머지 수치는 그대로 둔다.</summary>
        public bool Migrate()
        {
            if (version >= CurrentVersion) return false;
            var d = DefaultContent.Create();
            // 15: 사상 개편. 카드와 캐릭터를 새로 쓰고, 울음은 그 카드 위력만 올린다.
            cards = d.cards; characters = d.characters; tuning.shop = d.tuning.shop;
            tuning.howlPower = d.tuning.howlPower; tuning.howlDurability = d.tuning.howlDurability; tuning.prayerDamage = d.tuning.prayerDamage;
            tuning.ultGauge = d.tuning.ultGauge; tuning.ultPerK = d.tuning.ultPerK; tuning.shopCards = d.tuning.shopCards; tuning.social = d.tuning.social;
            // 14: 모듈과 접두사
            tuning.gearMods = d.tuning.gearMods;
            // 13: 거점 시설 업그레이드, 제작 시간, 탐사
            tuning.buildings = d.tuning.buildings; tuning.facilities = d.tuning.facilities;
            // 5: 캐릭터와 개조 작업대
            if (characters == null || characters.Count == 0) characters = d.characters;
            // 6: 깊이에 따른 강화, 약한 적, 본체 회복 대신 카드 회복
            tuning.enemyPowerPerRow = d.tuning.enemyPowerPerRow; tuning.enemyDurabilityPctPerRow = d.tuning.enemyDurabilityPctPerRow;
            tuning.enemyHpPctPerRow = d.tuning.enemyHpPctPerRow; tuning.bossDepthPct = d.tuning.bossDepthPct;
            foreach (var e in enemies) { var b = d.enemies.Find(x => x.id == e.id); if (b != null && b.tier == EnemyTier.Weak) { e.hp = b.hp; e.cards = b.cards; } }
            foreach (var id in new[] { "N01", "N03", "N04" }) { var c = enemyCards.Find(x => x.id == id); var b = d.EnemyCard(id); if (c != null) { c.power = b.power; c.durability = b.durability; } }
            // 7: 성장 체감. 카드, 장비, 캐릭터 수치와 레벨 보정을 통째로 바꾸고 대기 시간을 현실 시간으로 바꾼다.
            cards = d.cards; equips = d.equips; characters = d.characters;
            tuning.enemyPowerPerRow = d.tuning.enemyPowerPerRow; tuning.enemyDurabilityPctPerRow = d.tuning.enemyDurabilityPctPerRow; tuning.enemyHpPctPerRow = d.tuning.enemyHpPctPerRow;
            tuning.hpPerLevel = d.tuning.hpPerLevel; tuning.howlPower = d.tuning.howlPower; tuning.howlDurability = d.tuning.howlDurability;
            tuning.growth.levelsPerDurability = d.tuning.growth.levelsPerDurability; tuning.growth.levelsPerPower = d.tuning.growth.levelsPerPower;
            tuning.growth.modHp = d.tuning.growth.modHp; tuning.growth.modDurability = d.tuning.growth.modDurability; tuning.growth.modPower = d.tuning.growth.modPower;
            tuning.growth.researchSkip = d.tuning.growth.researchSkip;
            tuning.emergencyKeepPct = d.tuning.emergencyKeepPct; tuning.emergencyLootPct = d.tuning.emergencyLootPct; tuning.equipLock = d.tuning.equipLock; tuning.facilityMinutes = d.tuning.facilityMinutes;
                tuning.bossDrops = d.tuning.bossDrops; tuning.bossFirstCrystals = d.tuning.bossFirstCrystals;
                // 12: 연회(선물, 음식), 숙련도는 고유 카드 수치, 정신 피해 제거
                tuning.social = d.tuning.social;
                // 11: 숙련도, 친밀도, 인연, 세이브 데이터, 재료 랭크
                tuning.social = d.tuning.social; tuning.despair.matExtra = d.tuning.despair.matExtra;
                // 10: 부위마다 1~6랭크, 장비 랭크업, 스테이지별 드롭 랭크
                foreach (var e in d.equips) if (!equips.Exists(q => q.id == e.id)) equips.Add(e);
                tuning.gearRankHp = d.tuning.gearRankHp; tuning.gearRankDurability = d.tuning.gearRankDurability; tuning.gearRankPower = d.tuning.gearRankPower; tuning.gearRankMax = d.tuning.gearRankMax; tuning.gearDrop = d.tuning.gearDrop; tuning.gearDropBoss = d.tuning.gearDropBoss;
                // 9: 챕터와 30스테이지, 챕터마다 보스, 승급(성), 노력
                tuning.stages = d.tuning.stages; tuning.chapters = d.tuning.chapters; tuning.stagesPerChapter = d.tuning.stagesPerChapter;
                foreach (var de in d.enemies) if (!enemies.Exists(e => e.id == de.id)) enemies.Add(de);
                foreach (var e in enemies) { var de = d.enemies.Find(x => x.id == e.id); if (de != null && de.tier == EnemyTier.Boss) e.drops = de.drops; }
                var g0 = d.tuning.growth; var g1 = tuning.growth;
                g1.rankMax = g0.rankMax; g1.rankHp = g0.rankHp; g1.rankPerDurability = g0.rankPerDurability; g1.rankPerPower = g0.rankPerPower; g1.rankCost = g0.rankCost;
                g1.deckStars = g0.deckStars; g1.deckStarFrom = g0.deckStarFrom; g1.deckStarPerRank = g0.deckStarPerRank; g1.awakenRank = g0.awakenRank;
                g1.effortMax = g0.effortMax; g1.commonEffortMax = g0.commonEffortMax; g1.effortMinutes = g0.effortMinutes; g1.commonEffortMinutes = g0.commonEffortMinutes; g1.effortRefill = g0.effortRefill; g1.commonEffortRefill = g0.commonEffortRefill;
                foreach (var st in tuning.stages) if (string.IsNullOrEmpty(st.boss)) st.boss = "B1";
                foreach (var e in enemies) { var de = d.enemies.Find(x => x.id == e.id); if (de != null && (e.drops == null || e.drops.Length == 0)) e.drops = de.drops; }
            for (int i = 0; i < tuning.stages.Count; i++) tuning.stages[i].depthPct = i < d.tuning.stages.Count ? d.tuning.stages[i].depthPct : 100;
            for (int i = 0; i < tuning.craft.Length && i < d.tuning.craft.Length; i++) tuning.craft[i].minutes = d.tuning.craft[i].minutes;
            if (version >= 4)
            {
                int had = tuning.facilities.Length;
                if (had < d.tuning.facilities.Length) Array.Resize(ref tuning.facilities, d.tuning.facilities.Length);
                for (int i = had; i < tuning.facilities.Length; i++) tuning.facilities[i] = d.tuning.facilities[i];
                version = CurrentVersion;
                return true;
            }
            foreach (EnemyTier t in Enum.GetValues(typeof(EnemyTier)))
            {
                var a = tuning.Reward(t); var b = d.tuning.Reward(t);
                if (version < 2) { a.orbMin = b.orbMin; a.orbMax = b.orbMax; }
                if (version < 3) a.cardStar = b.cardStar; // 고티어 카드가 덜 나오게
                // 4: 장비 대신 재료와 설계도
                a.equipChance = b.equipChance; a.equipCount = b.equipCount;
                a.matMin = b.matMin; a.matMax = b.matMax; a.matExtra = b.matExtra; a.notes = b.notes; a.blueprintChance = b.blueprintChance;
            }
            if (version < 2) foreach (var e in enemies) { var b = d.enemies.Find(x => x.id == e.id); if (b != null) e.shape = b.shape; }
            foreach (var e in enemies) { var b = d.enemies.Find(x => x.id == e.id); if (b != null) e.lines = b.lines; }
            tuning.weightCamp = d.tuning.weightCamp; tuning.weightAltar = d.tuning.weightAltar; tuning.altarRow = d.tuning.altarRow;
            tuning.craft = d.tuning.craft; tuning.facilities = d.tuning.facilities;
            version = CurrentVersion;
            return true;
        }

        public CardDef Card(string id) { return cards.Find(c => c.id == id) ?? throw new Exception("카드 없음: " + id); }
        public CardDef EnemyCard(string id) { return enemyCards.Find(c => c.id == id) ?? throw new Exception("적 카드 없음: " + id); }
        /// <summary>개조한 장비는 "E05+HD"처럼 id 뒤에 붙는다. 그때는 수치를 더한 복사본을 준다.</summary>
        public EquipDef Equip(string id)
        {
            string mods = Mods.Of(id), key = Mods.Base(id);
            var e = equips.Find(x => x.id == key) ?? throw new Exception("장비 없음: " + id);
            if (id == key) return e;
            e = e.Clone(); e.id = id; if (mods != "") e.name += " +" + mods.Length;
            foreach (char m in mods) { if (m == 'H') e.hpFlat += tuning.growth.modHp; else if (m == 'D') e.durFlat += tuning.growth.modDurability; else e.powFlat += tuning.growth.modPower; }
            Gear.Apply(e, id);
            return e;
        }
        public CharacterDef Character(string id) { return characters.Find(c => c.id == id); }
        /// <summary>id가 없거나 모르는 캐릭터면 첫 캐릭터로 본다(시험과 시뮬레이션용).</summary>
        public CharacterDef CharacterOr(string id) { return Character(id) ?? (characters.Count > 0 ? characters[0] : new CharacterDef()); }
        /// <summary>이 캐릭터가 쓰는 카드 전체: 공용 카드, 같은 사상의 사상 카드, 자기 고유 카드, 인연으로 연 다른 캐릭터의 고유 카드.</summary>
        public List<CardDef> CardsFor(string character, IEnumerable<string> partners = null)
        {
            var who = CharacterOr(character); var share = partners == null ? new HashSet<string>() : new HashSet<string>(partners);
            return cards.Where(c => c.creed == Creed.None || (c.owner == "" && c.creed == who.creed) || c.owner == who.id || (share.Contains(c.owner) && c.creed == who.creed)).ToList();
        }
    }

    public static class Names
    {
        public static readonly string[] Slots = { "머리", "몸", "왼팔", "오른팔", "왼다리", "오른다리" };
        static readonly (Keyword k, string n)[] Kw =
        {
            (Keyword.Taunt, "도발"), (Keyword.Shield, "보호막"), (Keyword.Tough, "튼튼함"), (Keyword.Windfury, "질풍"),
            (Keyword.Reborn, "환생"), (Keyword.Rally, "집결"), (Keyword.Battlecry, "함성"), (Keyword.Deathrattle, "메아리"), (Keyword.Quest, "임무")
        };
        public static string Keywords(Keyword k)
        {
            var l = new List<string>();
            foreach (var e in Kw) if ((k & e.k) != 0) l.Add(e.n);
            return string.Join(" · ", l);
        }
        /// <summary>처음 만난 키워드를 설명할 때 쓴다.</summary>
        public static readonly (Keyword k, string n, string help)[] Help =
        {
            (Keyword.Taunt, "도발", "적의 공격을 끌어온다"), (Keyword.Shield, "보호막", "피해를 한 번 막는다"), (Keyword.Tough, "튼튼함", "공격 피해를 절반만 받는다"),
            (Keyword.Windfury, "질풍", "한 차례에 두 번 공격한다"), (Keyword.Reborn, "환생", "파괴되면 내구도 1로 한 번 부활한다"), (Keyword.Rally, "집결", "공격할 때 효과가 나온다"),
            (Keyword.Battlecry, "함성", "전투에 처음 나올 때 효과가 나온다"), (Keyword.Deathrattle, "메아리", "파괴될 때 효과가 나온다"), (Keyword.Quest, "임무", "조건을 채우면 한 번 강해진다")
        };
        /// <summary>"1시간 30분", "12분 5초"처럼 쓴다.</summary>
        public static string Time(long sec)
        {
            long h = sec / 3600, m = sec / 60 % 60, s = sec % 60;
            return h > 0 ? h + "시간" + (m > 0 ? " " + m + "분" : "") : m > 0 ? m + "분" + (s > 0 ? " " + s + "초" : "") : s + "초";
        }
        public static string Creed(Creed c) { return c == Core.Creed.Violence ? "폭력" : c == Core.Creed.Faith ? "신앙" : "공용"; }
        /// <summary>사상 효과(누적 수치)의 이름: 폭력은 울음, 신앙은 기도</summary>
        public static string Stack(Creed c) { return c == Core.Creed.Faith ? "기도" : "울음"; }
        public static string Tier(EnemyTier t)
        {
            switch (t) { case EnemyTier.Weak: return "약한 적"; case EnemyTier.Danger: return "위험한 적"; case EnemyTier.Despair: return "절망적인 적"; default: return "보스"; }
        }
    }

    public class Rng
    {
        readonly Random r;
        public Rng(int seed) { r = new Random(seed); }
        public int Next(int n) { return r.Next(n); }
        public int Range(int a, int bInclusive) { return bInclusive <= a ? a : r.Next(a, bInclusive + 1); }
        public bool Chance(int pct) { return r.Next(100) < pct; }
        public T Pick<T>(IList<T> l) { return l[r.Next(l.Count)]; }
        public void Shuffle<T>(IList<T> l)
        {
            for (int i = l.Count - 1; i > 0; i--) { int j = r.Next(i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; }
        }
        public int Weighted(int[] w)
        {
            int sum = 0; foreach (var x in w) sum += Math.Max(0, x);
            if (sum <= 0) return 0;
            int v = r.Next(sum);
            for (int i = 0; i < w.Length; i++) { v -= Math.Max(0, w[i]); if (v < 0) return i; }
            return w.Length - 1;
        }
    }
}
