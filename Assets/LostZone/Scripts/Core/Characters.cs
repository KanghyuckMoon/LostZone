using System;
using System.Collections.Generic;
using K = LostZone.Core.Keyword;
using F = LostZone.Core.CardEffect;

namespace LostZone.Core
{
    /// <summary>Base는 처음부터 가진 캐릭터로 가챠에 나오지 않는다.</summary>
    public enum Grade { Base, R, SR, SSR }

    [Serializable]
    public class CharacterDef
    {
        public string id = "", name = "", style = "", text = "";
        public Grade grade;
        /// <summary>사상. 같은 사상의 사상 카드와 사상 효과를 쓴다.</summary>
        public Creed creed;
        /// <summary>필살기: 종류, 이름, 설명({k}는 위력)</summary>
        public UltKind ult;
        public string ultName = "", ultText = "";
        /// <summary>예전 데이터의 캐릭터별 카드 변형. 지금은 쓰지 않는다(고유 카드는 GameData.cards에 owner로 들어간다).</summary>
        public List<CardDef> cards = new List<CardDef>();
        public string UltDescribe(int k, int n = -1) { return ultText.Replace("{2n}", n < 0 ? "(소비한 수 x2)" : (2 * n).ToString()).Replace("{n}", n < 0 ? "(소비한 수)" : n.ToString()).Replace("{k}", k.ToString()).Replace("{2k}", (2 * k).ToString()).Replace("{3k}", (3 * k).ToString()); }
    }

    /// <summary>캐릭터 9명. 폭력 5명, 신앙 4명. 각자 고유 카드 2~3장과 필살기를 가진다.</summary>
    public static class CharacterContent
    {
        public static void Fill(GameData d)
        {
            CharacterDef c = null;
            void Who(string id, string name, Grade g, Creed creed, string style, string text, UltKind ult, string ultName, string ultText)
            { c = new CharacterDef { id = id, name = "조련사 " + name, grade = g, creed = creed, style = style, text = text, ult = ult, ultName = ultName, ultText = ultText }; d.characters.Add(c); }
            int n = 0;
            void U(string name, int star, int p, int hp, K k = K.None, F f = F.None, int v = 0, F f2 = F.None, int v2 = 0, string text = "")
            {
                var card = DefaultContent.P(c.creed, "Q" + c.id.Substring(1) + (++n), name, star, p, hp, k, f, v, f2, v2, text, c.id);
                card.starter = star == 1; d.cards.Add(card);
            }

            // ---------- 폭력: 울음을 쌓는다 ----------
            Who("H1", "아린", Grade.Base, Creed.Violence, "균형", "울음을 고르게 낸다", UltKind.HowlGrowBoth, "무리의 맹세", "누적 울음을 모두 소비해, 이번 전투 동안 내 폭력 사상 카드 전부에 위력 +{n}, 내구도 +{n}");
            n = 0;
            U("아린의 늑대", 1, 3, 4, K.Rally, F.RallyHowl, 1, text: "집결: 울음 {v}회");
            U("무리 지도자", 3, 3, 5, K.Battlecry, F.BattlecryGrowSides, 1, text: "함성: 스테이지 동안 양옆 카드는 울 때마다 {v}번 더 운다");

            Who("H3", "세라", Grade.Base, Creed.Violence, "질주", "질풍으로 몰아치며 울음을 낸다", UltKind.HowlPower, "질주 본능", "누적 울음을 모두 소비해, 이번 전투 동안 전장의 폭력 사상 카드 중 위력이 가장 높은 한 장에 위력 +{2n}과 질풍");
            n = 0;
            U("바람 송곳니", 1, 3, 2, K.Windfury | K.Rally, F.RallyHowl, 1, text: "질풍. 집결: 울음 {v}회");
            U("돌풍 사냥개", 3, 4, 3, K.Windfury, F.HowlOnKill, 1, text: "질풍. 적 카드를 파괴하면 울음 {v}회");

            Who("H5", "진우", Grade.R, Creed.Violence, "메아리", "쓰러질 때 울음을 남긴다", UltKind.HowlStrike, "마지막 울림", "누적 울음을 모두 소비해, 전투가 시작될 때 적 카드 전부에 피해 {n}");
            n = 0;
            U("울림통", 1, 3, 3, K.Deathrattle, F.HowlOnDeath, 1, F.DeathDamage, 2, "메아리: 울음 {v}회, 무작위 적 카드에 피해 {w}");
            U("잿빛 요괴", 3, 3, 4, K.Reborn | K.Deathrattle, F.HowlOnDeath, 2, text: "환생. 메아리: 울음 {v}회");

            Who("H7", "태오", Grade.SR, Creed.Violence, "사냥", "적 카드를 사냥할 때마다 울음을 낸다", UltKind.KillHowlPower, "사냥꾼의 포효", "누적 울음을 모두 소비해, 이번 전투 동안 폭력 사상 카드가 적 카드를 파괴할 때마다 그 카드 위력 +{n}");
            n = 0;
            U("추적 매", 1, 4, 2, K.None, F.HowlOnKill, 1, text: "적 카드를 파괴하면 울음 {v}회");
            U("덫 사냥꾼", 3, 3, 4, K.Battlecry, F.BattlecryGrowRight, 1, text: "함성: 스테이지 동안 오른쪽 카드는 울 때마다 {v}번 더 운다");
            U("우두머리 사냥꾼", 5, 5, 5, K.None, F.HowlOnKill, 1, F.GrowSelfOnKill, 1, "적 카드를 파괴하면 울음 {v}회. 그 뒤 스테이지 동안 울 때마다 {w}번 더 운다");

            Who("H8", "이레", Grade.SSR, Creed.Violence, "울음 폭주", "누적 울음을 모두 소비해, 이번 전투 동안 내 카드 전부(공용, 고유 포함)에 위력 +{n}", UltKind.HowlAll, "울음 폭주", "이번 전투 동안 울음마다 모든 아군 폭력 카드 위력 +{k}");
            n = 0;
            U("울부짖는 새끼", 1, 2, 2, K.Rally, F.RallyHowl, 1, text: "집결: 울음 {v}회");
            U("광란의 울음", 3, 3, 3, K.Rally, F.RallyHowl, 2, text: "집결: 울음 {v}회");
            U("울음의 주인", 6, 5, 5, K.Windfury, F.AuraHowlDouble, 0, text: "질풍. 살아 있는 동안 아군의 울음이 두 배가 된다");

            // ---------- 신앙: 지키면서 기도한다 ----------
            Who("H2", "도윤", Grade.Base, Creed.Faith, "방벽", "도발로 공격을 받아 내며 기도한다", UltKind.PrayTaunt, "방벽의 기도", "누적 기도를 모두 소비해, 이번 전투 동안 내 도발 카드 전부에 내구도 +{2n}");
            n = 0;
            U("방패 서원자", 1, 2, 6, K.Taunt, text: "도발");
            U("철벽 수도사", 3, 2, 8, K.Taunt | K.Tough, F.PrayOnHit, 1, text: "도발, 튼튼함. 공격받으면 기도 {v}회 더");

            Who("H4", "하율", Grade.R, Creed.Faith, "치유", "회복할 때마다 기도한다", UltKind.PrayHeal, "치유의 기도", "누적 기도를 모두 소비해, 본체 체력을 {n} 회복하고 이번 전투 동안 신앙 사상 카드 전부에 내구도 +{n}");
            n = 0;
            U("약초 수녀", 1, 2, 4, K.Battlecry, F.BattlecryHealLeft, 2, text: "함성: 왼쪽 카드 내구도 {v} 회복");
            U("치유의 샘", 3, 2, 6, K.Rally, F.RallyHealTwoLowest, 1, text: "집결: 내구도가 가장 낮은 아군 둘을 {v}씩 회복");

            Who("H6", "소희", Grade.SR, Creed.Faith, "수호", "보호막으로 막을 때마다 기도한다", UltKind.PraySnipe, "심판의 기도", "누적 기도를 모두 소비해, 전투가 시작될 때 위력이 가장 높은 적 카드에 피해 {2n}");
            n = 0;
            U("빛의 방패", 1, 2, 4, K.Shield, text: "보호막");
            U("수호 서약", 3, 3, 4, K.Battlecry, F.BattlecryShieldSides, 0, text: "함성: 양옆 카드에 이번 전투 보호막 부여");
            U("성녀의 검", 5, 4, 5, K.Shield, F.ShieldRegen, 0, text: "보호막. 보호막이 깨지면 전투마다 한 번 다시 생긴다");

            Who("H9", "라온", Grade.SSR, Creed.Faith, "불멸", "쓰러져도 다시 일어나 기도를 잇는다", UltKind.PrayReborn, "불멸의 기도", "누적 기도를 모두 소비해, 이번 전투 동안 신앙 사상 카드 전부에 내구도 +{n}과 환생 1회");
            n = 0;
            U("되돌아온 자", 1, 3, 3, K.Reborn, text: "환생");
            U("재의 사제", 3, 2, 5, K.Reborn, F.HealAllOnAllyReborn, 1, text: "환생. 아군이 환생할 때마다 모든 아군 내구도 {v} 회복");
            U("불멸자", 6, 5, 6, K.Reborn | K.Shield | K.Taunt, text: "환생, 보호막, 도발");

            // 화면과 저장 순서는 캐릭터 id 순으로 둔다.
            d.characters.Sort((x, y) => string.CompareOrdinal(x.id, y.id));
        }
    }
}
