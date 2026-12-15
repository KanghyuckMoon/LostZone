using System.Linq;
using System.Collections.Generic;
using K = LostZone.Core.Keyword;
using F = LostZone.Core.CardEffect;
using S = LostZone.Core.EquipSlot;
using Q = LostZone.Core.EquipEffect;

namespace LostZone.Core
{
    /// <summary>『프로토타입 카드·장비 도감』 0.1의 기본값. 조정은 설정 에셋에서 한다.</summary>
    public static class DefaultContent
    {
        public static GameData Create()
        {
            var d = new GameData { version = GameData.CurrentVersion };
            Cards(d.cards); Equips(d.equips); Enemies(d); CharacterContent.Fill(d);
            return d;
        }

        static CardDef C(string id, string name, int star, int p, int hp, K k = K.None, F f = F.None, int v = 0, string text = "", int q = 0)
        {
            return new CardDef { id = id, name = name, star = star, power = p, durability = hp, keywords = k, effect = f, value = v, text = text, questGoal = q };
        }

        static void Cards(List<CardDef> l)
        {
            // 공용 카드: 모든 캐릭터가 쓴다. 기초 수치가 높아 저점이 높고, 사상 효과로 자라지 않아 고점은 낮다.
            l.Add(C("C01", "규격형 전투원", 1, 4, 5));
            l.Add(C("C02", "미끼 병사", 1, 2, 6, K.Taunt, text: "도발"));
            l.Add(C("C03", "철제 견습병", 1, 3, 6));
            l.Add(C("C04", "초병", 1, 5, 3, K.None, F.EmptySlotBonus, 1, "빈 슬롯을 공격하면 본체 피해 +{v}"));
            l.Add(C("C05", "강철 수호병", 2, 3, 7, K.Tough, text: "튼튼함"));
            l.Add(C("C06", "돌격대원", 2, 3, 5, K.Windfury, text: "질풍"));
            l.Add(C("C07", "수색병", 2, 3, 6, K.Battlecry, F.BattlecryTauntRight, 0, "함성: 오른쪽 카드에 이번 전투 도발 부여"));
            l.Add(C("C08", "정비병", 2, 2, 7, K.Battlecry, F.BattlecryHealLeft, 2, "함성: 왼쪽 카드 내구도 {v} 회복"));
            l.Add(C("C09", "차폐 경비", 2, 4, 5, K.Shield, text: "천상의 보호막"));
            l.Add(C("C10", "포위 타격병", 2, 5, 5, K.Rally, F.RallyVsTaunt, 1, "집결: 표적이 도발이면 피해 +{v}"));
            l.Add(C("C11", "재기 수호병", 3, 4, 6, K.Reborn, text: "환생"));
            l.Add(C("C12", "폭발 운반병", 3, 3, 5, K.Deathrattle, F.DeathDamage, 2, "메아리: 무작위 적 카드에 피해 {v}"));
            l.Add(C("C13", "전선 지휘병", 3, 4, 7, K.Rally, F.RallyBuffRight, 1, "집결: 오른쪽 카드의 다음 공격 피해 +{v}"));
            l.Add(C("C14", "야전 의무병", 3, 3, 6, K.Battlecry, F.BattlecryHealLowest, 2, "함성: 내구도가 가장 낮은 아군 {v} 회복"));
            l.Add(C("C15", "전과 기록관", 3, 4, 6, K.Quest, F.QuestAllyAttacks, 1, "임무: 아군이 {q}회 공격하면 위력 +{v}", 3));
            l.Add(C("C16", "연쇄 돌격병", 4, 4, 7, K.Windfury | K.Rally, F.RallyVsCard, 1, "질풍, 집결: 카드를 공격하면 피해 +{v}"));
            l.Add(C("C17", "거울 방패병", 4, 4, 7, K.Taunt | K.Shield, text: "도발, 천상의 보호막"));
            l.Add(C("C18", "사후 보급병", 4, 4, 8, K.Deathrattle, F.DeathHealAdjacent, 1, "메아리: 인접 아군 내구도 {v} 회복"));
            l.Add(C("C19", "철벽 전술가", 5, 6, 10, K.Taunt | K.Tough, text: "도발, 튼튼함"));
            l.Add(C("C20", "기동 지휘관", 5, 6, 9, K.Rally, F.RallyBuffLeft, 1, "집결: 왼쪽 카드의 다음 공격 피해 +{v}"));

            // 폭력 사상 카드: 울음을 내거나(내기) 울음 횟수를 늘린다(늘리기). 울음 한 번마다 그 카드 위력 +1이 스테이지 동안 남는다.
            var V = Creed.Violence;
            l.Add(P(V, "U01", "첫 울음", 1, 3, 3, K.Rally, F.FirstHand, 0, F.RallyHowl, 1, "매 전투 첫 손패에 반드시 포함. 집결: 울음 {w}회"));
            l.Add(P(V, "U02", "수풀 파수", 1, 2, 4, K.Taunt | K.Deathrattle, F.HowlOnDeath, 1, text: "도발. 메아리: 울음 {v}회"));
            l.Add(P(V, "U03", "발톱 추격자", 1, 2, 3, K.None, F.HowlOnKill, 1, text: "적 카드를 파괴하면 울음 {v}회"));
            l.Add(P(V, "U04", "산울림", 1, 1, 3, K.Deathrattle, F.HowlOnDeath, 1, F.GrowSelfOnDeath, 1, "메아리: 울음 {v}회. 그 뒤 이번 스테이지 동안 이 카드가 울 때마다 {w}번 더 운다"));
            l.Add(P(V, "U05", "질주하는 새끼", 1, 2, 2, K.Windfury | K.Rally, F.RallyHowl, 1, text: "질풍. 집결: 울음 {v}회"));
            l.Add(P(V, "U06", "길잡이 야수", 1, 2, 4, K.Rally, F.RallyHowl, 1, F.GrowSelfOnSurvive, 1, "집결: 울음 {v}회. 전투에서 살아남으면 이번 스테이지 동안 이 카드가 울 때마다 {w}번 더 운다"));
            l.Add(P(V, "U07", "송곳니 전령", 2, 2, 4, K.Battlecry, F.BattlecryGrowLeft, 1, text: "함성: 이번 스테이지 동안 왼쪽 카드가 울 때마다 {v}번 더 운다"));
            l.Add(P(V, "U08", "피 냄새 추적자", 3, 3, 3, K.Rally, F.RallyHowlIfLeftOwn, 2, text: "집결: 왼쪽에 폭력 카드가 있으면 울음 {v}회"));
            l.Add(P(V, "U09", "반향 수호수", 3, 2, 5, K.Tough | K.Taunt, F.HowlOnHit, 1, text: "튼튼함, 도발. 공격받을 때마다 울음 {v}회"));
            l.Add(P(V, "U10", "쌍울음 사냥개", 4, 3, 3, K.Windfury, F.RallyDoubleRight, 0, text: "질풍. 오른쪽 카드의 집결이 두 번 발동한다"));
            l.Add(P(V, "U11", "검은 갈기", 5, 3, 4, K.Reborn | K.Deathrattle, F.HowlOnDeath, 2, F.GrowSelfOnReborn, 1, "환생. 메아리: 울음 {v}회. 환생하면 이번 스테이지 동안 이 카드가 울 때마다 {w}번 더 운다"));
            l.Add(P(V, "U12", "무리의 우두머리", 6, 3, 5, K.Rally, F.RallyHowl, 2, F.AuraHowlPlus, 1, "집결: 울음 {v}회. 살아 있는 동안 아군이 울 때마다 {w}번 더 운다"));

            // 신앙 사상 카드: 기도가 일어나는 횟수를 늘린다. 기도는 보호막이 피해를 막을 때, 도발 카드가 공격받을 때, 회복 효과가 날 때 일어나고, 적 6자리 중 하나에 피해 1을 준다.
            var R = Creed.Faith;
            l.Add(P(R, "R01", "촛불지기", 1, 2, 4, K.Battlecry, F.FirstHand, 0, F.BattlecryHealLowest, 1, "매 전투 첫 손패에 반드시 포함. 함성: 내구도가 가장 낮은 아군 {w} 회복"));
            l.Add(P(R, "R02", "성소 문지기", 1, 1, 5, K.Taunt | K.Shield, text: "도발, 보호막"));
            l.Add(P(R, "R03", "견습 수도자", 1, 2, 4, K.Rally, F.RallyHealLeft, 1, text: "집결: 왼쪽 카드 내구도 {v} 회복"));
            l.Add(P(R, "R04", "기도하는 아이", 1, 1, 3, K.Deathrattle, F.DeathHealAdjacent, 1, text: "메아리: 인접 아군 내구도 {v} 회복"));
            l.Add(P(R, "R05", "은총의 손", 1, 1, 4, K.Battlecry, F.BattlecryShieldLeft, 0, text: "함성: 왼쪽 카드에 이번 전투 보호막 부여"));
            l.Add(P(R, "R06", "순례자", 1, 2, 4, K.Taunt, F.GrowShieldOnSurvive, 0, text: "도발. 전투에서 살아남으면 이번 스테이지 동안 매 전투 보호막을 얻는다"));
            l.Add(P(R, "R07", "서약 기사", 2, 2, 5, K.Shield, F.PrayOnShieldBreak, 1, text: "보호막. 이 카드의 보호막이 깨지면 기도 {v}회 더"));
            l.Add(P(R, "R08", "부활 사제", 3, 2, 5, K.Reborn, F.RebornHealAll, 1, text: "환생. 환생하면 모든 아군 내구도 {v} 회복"));
            l.Add(P(R, "R09", "신전 수호상", 3, 2, 7, K.Tough | K.Taunt, F.PrayOnHit, 1, text: "튼튼함, 도발. 공격받으면 기도 {v}회 더"));
            l.Add(P(R, "R10", "순교자", 4, 3, 5, K.Reborn | K.Deathrattle, F.DeathShieldAll, 0, text: "환생. 메아리: 모든 아군에 이번 전투 보호막"));
            l.Add(P(R, "R11", "대사제", 5, 3, 7, K.Rally, F.RallyHealAll, 1, text: "집결: 모든 아군 내구도 {v} 회복"));
            l.Add(P(R, "R12", "성인", 6, 4, 8, K.Taunt | K.Shield, F.AuraPrayPlus, 1, text: "도발, 보호막. 살아 있는 동안 아군의 기도 +{v}"));
            foreach (var c in l) if (c.creed != Creed.None && c.star == 1) c.starter = true;
        }

        /// <summary>사상 카드(owner 없음)나 고유 카드(owner = 캐릭터 id)</summary>
        public static CardDef P(Creed creed, string id, string name, int star, int p, int hp, K k = K.None, F f = F.None, int v = 0, F f2 = F.None, int v2 = 0, string text = "", string owner = "")
        {
            return new CardDef { id = id, name = name, star = star, power = p, durability = hp, keywords = k, effect = f, value = v, effect2 = f2, value2 = v2, text = text, creed = creed, owner = owner, unique = owner != "" };
        }

        static EquipDef E(string id, string name, int star, S s, Q f = Q.None, string text = "", int hp = 0, int hpP = 0, int pow = 0, int powP = 0, int dur = 0, int durP = 0, int v = 1)
        {
            return new EquipDef { id = id, name = name, star = star, slot = s, unique = id[0] == 'X', effect = f, value = f == Q.None ? 0 : v, text = text, hpFlat = hp, hpPct = hpP, powFlat = pow, powPct = powP, durFlat = dur, durPct = durP };
        }

        static void Equips(List<EquipDef> l)
        {
            l.Add(E("E01", "조준 고글", 1, S.Head, pow: 1, dur: 1));
            l.Add(E("E02", "생존 헬멧", 2, S.Head, Q.VsTaunt, "도발 카드를 공격할 때 피해 +{v}", hp: 10, v: 2));
            l.Add(E("E03", "전술 바이저", 3, S.Head, Q.LeftmostDamage, "가장 왼쪽 아군 카드의 공격 피해 +{v}", pow: 2, powP: 15, v: 2));
            l.Add(E("E04", "폭풍 헤드셋", 4, S.Head, Q.WindfurySecond, "질풍의 두 번째 공격 피해 +{v}", hpP: 30, v: 3));
            l.Add(E("E05", "판금 조끼", 1, S.Body, hp: 10));
            l.Add(E("E06", "압축 방탄복", 2, S.Body, dur: 3));
            l.Add(E("E07", "고정형 흉갑", 3, S.Body, Q.TauntDurability, "도발 카드의 내구도 +{v}", hpP: 20, v: 3));
            l.Add(E("E08", "전장 응급복", 4, S.Body, Q.HealLowestAtStart, "전투 시작 시 내구도가 가장 낮은 카드 {v} 회복", hp: 20, v: 3));
            l.Add(E("E09", "작업 완갑", 1, S.LeftArm, pow: 1, dur: 1));
            l.Add(E("E10", "보호 아대", 2, S.LeftArm, dur: 2, durP: 15));
            l.Add(E("E11", "신호 완갑", 4, S.LeftArm, Q.BattlecryShieldDamage, "함성으로 보호막을 얻은 카드의 이번 전투 피해 +{v}", hp: 18, v: 3));
            l.Add(E("E12", "타격 장갑", 1, S.RightArm, pow: 2));
            l.Add(E("E13", "연동 아대", 3, S.RightArm, Q.RallyDamage, "집결이 발동한 공격의 피해 +{v}", pow: 2, powP: 15, v: 2));
            l.Add(E("E14", "폭풍 완갑", 5, S.RightArm, Q.WindfurySecond, "질풍의 두 번째 공격 피해 +{v}", pow: 4, powP: 30, v: 3));
            l.Add(E("E15", "경량 부츠", 1, S.LeftLeg, hp: 8));
            l.Add(E("E16", "방진 각반", 2, S.LeftLeg, Q.RightmostDurability, "가장 오른쪽 카드의 내구도 +{v}", dur: 2, v: 2));
            l.Add(E("E17", "충격 흡수 각반", 4, S.LeftLeg, Q.TauntReduce, "도발 카드가 받는 공격 피해 -{v} (최소 1)", dur: 3, durP: 25, v: 2));
            l.Add(E("E18", "이탈화", 2, S.RightLeg, Q.EmptySlotDamage, "빈 슬롯을 공격하면 본체 피해 +{v}", hp: 10, v: 2));
            l.Add(E("E19", "선봉 부츠", 4, S.RightLeg, Q.LeftmostShield, "전투 시작 시 가장 왼쪽 카드에 보호막", hpP: 30));
            l.Add(E("E20", "경계 장화", 5, S.RightLeg, Q.ShieldBreakTough, "보호막이 깨진 도발 카드에 이번 전투 튼튼함", dur: 5, durP: 35));
            // 부위마다 1~6랭크가 하나 이상 있게 채운다(랭크업은 같은 랭크 6칸을 모두 채워야 한다).
            l.Add(E("E21", "강화 투구", 5, S.Head, pow: 3, dur: 5));
            l.Add(E("E22", "심층 관측 투구", 6, S.Head, pow: 4, dur: 6));
            l.Add(E("E23", "복합 장갑복", 5, S.Body, hp: 40, dur: 4));
            l.Add(E("E24", "군주의 갑주", 6, S.Body, hp: 50, dur: 5));
            l.Add(E("E25", "강화 완갑", 3, S.LeftArm, dur: 4, durP: 15));
            l.Add(E("E26", "중장 완갑", 5, S.LeftArm, dur: 8, durP: 25));
            l.Add(E("E27", "심층 방패 완갑", 6, S.LeftArm, dur: 10, durP: 30));
            l.Add(E("E28", "가시 장갑", 2, S.RightArm, pow: 2, dur: 1));
            l.Add(E("E29", "충격 장갑", 4, S.RightArm, pow: 4));
            l.Add(E("E30", "파쇄 건틀릿", 6, S.RightArm, pow: 6));
            l.Add(E("E31", "보강 각반", 3, S.LeftLeg, hp: 24));
            l.Add(E("E32", "중장 각반", 5, S.LeftLeg, hp: 40));
            l.Add(E("E33", "심층 각반", 6, S.LeftLeg, hp: 48));
            l.Add(E("E34", "헌 운동화", 1, S.RightLeg, dur: 1));
            l.Add(E("E35", "전술 장화", 3, S.RightLeg, pow: 1, dur: 3));
            l.Add(E("E36", "질주 장화", 6, S.RightLeg, pow: 3, dur: 6));
            l.Add(E("X01", "울음의 골편", 2, S.Head, Q.ShieldBlockNextDamage, "조련사: 보호막이 막으면 그 카드의 다음 공격 피해 +{v}", hp: 8, v: 2));
            l.Add(E("X02", "조련사의 외투", 3, S.Body, Q.UniqueTauntReduce, "조련사: 도발 고유 카드가 받는 공격 피해 -{v} (최소 1)", hp: 16, v: 2));
            l.Add(E("X03", "무리의 장갑", 4, S.RightArm, Q.UniqueRallyDamage, "조련사: 집결 고유 카드의 공격 피해 +{v}", pow: 3, powP: 20, v: 2));
            l.Add(E("X04", "무리의 발톱", 5, S.LeftArm, Q.UniqueKillHowl, "조련사: 고유 카드가 적 카드를 파괴하면 야수 울음 {v}회", pow: 4, powP: 25));
            l.Add(E("X05", "추격 각반", 4, S.LeftLeg, Q.UniqueWindfurySecond, "조련사: 질풍 고유 카드의 두 번째 공격 피해 +{v}", dur: 3, durP: 20, v: 3));
            l.Add(E("X06", "야수 신발", 6, S.RightLeg, Q.AttackHowl, "조련사: 아군 카드가 공격할 때마다 야수 울음 {v}회", dur: 6, durP: 40));
        }

        static void Enemies(GameData d)
        {
            // 도감에 없는 임시 적. 효과는 기획서대로 단순하게 유지한다.
            var l = d.enemyCards;
            l.Add(C("N01", "쥐", 1, 1, 3));
            l.Add(C("N02", "고철 더미", 1, 0, 3, text: "공격하지 않는다"));
            l.Add(C("N03", "들개", 1, 2, 3));
            l.Add(C("N04", "약탈자", 1, 3, 4));
            l.Add(C("N05", "방패 약탈자", 2, 2, 5, K.Taunt, text: "도발"));
            l.Add(C("N06", "미친 사냥개", 2, 2, 3, K.Windfury, text: "질풍"));
            l.Add(C("N07", "저격수", 2, 4, 3));
            l.Add(C("N08", "폭탄병", 2, 2, 3, K.Deathrattle, F.DeathDamage, 2, "메아리: 무작위 적 카드에 피해 {v}"));
            l.Add(C("N09", "변이체", 3, 5, 10));
            l.Add(C("N10", "강철 파수꾼", 3, 4, 12, K.Taunt | K.Tough, text: "도발, 튼튼함"));
            l.Add(C("N11", "보호막 드론", 3, 3, 5, K.Shield, text: "천상의 보호막"));
            l.Add(C("N12", "도살자", 4, 7, 14));
            l.Add(C("N13", "되살아난 자", 3, 4, 8, K.Reborn, text: "환생"));
            l.Add(C("N14", "폐허의 군주", 6, 12, 40, K.Tough, text: "튼튼함"));
            l.Add(C("N15", "군주의 근위병", 4, 7, 22, K.Taunt | K.Shield, text: "도발, 천상의 보호막"));
            l.Add(C("N16", "군주의 사냥개", 4, 6, 16, K.Windfury, text: "질풍"));

            void En(string id, string name, EnemyTier t, int hp, string cards, FigureShape shape, params MatLine[] lines)
            { d.enemies.Add(new EnemyDef { id = id, name = name, tier = t, hp = hp, cards = cards.Split(' '), shape = shape, lines = lines }); }
            En("W1", "쥐 떼", EnemyTier.Weak, 12, "N01 N03 N01 N03 N02 N01", FigureShape.Beast, MatLine.Beast, MatLine.Electronic);
            En("W2", "굶주린 들개", EnemyTier.Weak, 13, "N03 N01 N03 N03 N03 N01", FigureShape.Beast, MatLine.Beast);
            En("W3", "외톨이 약탈자", EnemyTier.Weak, 14, "N03 N01 N04 N03 N04 N02", FigureShape.Human, MatLine.Fabric, MatLine.Metal);
            En("D1", "약탈자 무리", EnemyTier.Danger, 18, "N04 N05 N03 N07 N04 N02", FigureShape.Human, MatLine.Metal, MatLine.Fabric);
            En("D2", "사냥개 사육장", EnemyTier.Danger, 18, "N06 N03 N06 N05 N03 N06", FigureShape.Beast, MatLine.Beast);
            En("D3", "폭발물 처리반", EnemyTier.Danger, 18, "N08 N04 N08 N11 N08 N03", FigureShape.Human, MatLine.Electronic);
            En("S1", "강철 초소", EnemyTier.Despair, 35, "N10 N07 N09 N07 N10 N11", FigureShape.Machine, MatLine.Metal, MatLine.Electronic);
            En("S2", "도살장", EnemyTier.Despair, 35, "N12 N13 N04 N12 N13 N05", FigureShape.Human, MatLine.Fabric, MatLine.Beast);
            En("B1", "폐허의 군주", EnemyTier.Boss, 90, "N16 N15 N09 N14 N15 N13", FigureShape.Lord, MatLine.Metal, MatLine.Electronic, MatLine.Fabric, MatLine.Beast);
            En("B2", "시가지의 도살왕", EnemyTier.Boss, 95, "N12 N15 N13 N14 N10 N16", FigureShape.Human, MatLine.Fabric, MatLine.Beast, MatLine.Metal);
            En("B3", "격리구역의 감시자", EnemyTier.Boss, 100, "N11 N15 N14 N16 N10 N14", FigureShape.Machine, MatLine.Electronic, MatLine.Metal);
            // 보스마다 장비 드롭 테이블. 챕터가 깊을수록 높은 랭크가 나온다.
            // 그 챕터에서 나오는 랭크의 장비 전부. 스테이지가 연 랭크 중 위의 두 랭크만 떨어진다.
            foreach (var (id, lo, hi) in new[] { ("B1", 1, 3), ("B2", 3, 5), ("B3", 5, 6) })
                d.enemies.Find(e => e.id == id).drops = d.equips.Where(q => q.star >= lo && q.star <= hi).Select(q => q.id).ToArray();
        }
    }
}
