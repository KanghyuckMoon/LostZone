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
        /// <summary>기본 고유 카드와 다른 것만. 같은 id의 카드를 대신한다.</summary>
        public List<CardDef> cards = new List<CardDef>();
    }

    /// <summary>캐릭터 9명. 고유 카드는 이름과 성급을 유지하고 방향에 맞춰 수치나 효과를 조금씩 바꾼다.</summary>
    public static class CharacterContent
    {
        public static void Fill(GameData d)
        {
            CharacterDef c = null;
            void Who(string id, string name, Grade g, string style, string text) { c = new CharacterDef { id = id, name = "조련사 " + name, grade = g, style = style, text = text }; d.characters.Add(c); }
            void V(string id, int p, int hp, K k = K.None, F f = F.None, int v = 0, string text = "", int q = 0)
            {
                var b = d.cards.Find(x => x.id == id); if (b == null) return;
                c.cards.Add(new CardDef { id = id, name = b.name, star = b.star, unique = true, starter = b.starter, power = p, durability = hp, keywords = k, effect = f, value = v, text = text, questGoal = q });
            }
            const string first = "매 전투 첫 손패에 반드시 포함", kill = "공격으로 적 카드를 파괴하면 야수 울음 {v}회", dead = "메아리: 야수 울음 {v}회";
            const string grow = "집결: 이번 스테이지 동안 이 카드 위력 +{v}, 내구도 +{v}";
            const string left = "집결: 왼쪽에 고유 카드가 있으면 야수 울음 {v}회", right = "집결: 오른쪽에 고유 카드가 있으면 야수 울음 {v}회";

            Who("H1", "아린", Grade.Base, "균형", "기본 고유 카드를 그대로 쓴다");

            Who("H2", "도윤", Grade.Base, "방벽", "도발하는 카드가 많고 내구도가 높다");
            V("U01", 2, 5, K.Taunt, F.FirstHand, 0, "도발. " + first);
            V("U02", 2, 5, K.Taunt, text: "도발");
            V("U04", 1, 4, K.Taunt | K.Deathrattle, F.HowlOnDeath, 1, "도발, " + dead);
            V("U06", 2, 6, K.Rally, F.RallyGrow, 1, grow);
            V("U08", 2, 5, K.Rally | K.Taunt, F.RallyHowlLeftUnique, 1, "도발, " + left);
            V("U09", 2, 6, K.Tough | K.Taunt, F.ShieldAtHowls, 0, "튼튼함, 도발. 누적 울음 {q}회 이상이면 보호막", 3);
            V("U12", 2, 7, K.Rally | K.Taunt, F.RallyHowl, 2, "도발, 집결: 야수 울음 {v}회");

            Who("H3", "세라", Grade.Base, "질주", "질풍과 높은 위력으로 몰아치고 내구도가 낮다");
            V("U01", 4, 2, K.None, F.FirstHand, 0, first);
            V("U02", 3, 3, K.Taunt, text: "도발");
            V("U05", 3, 2, K.Windfury, text: "질풍");
            V("U06", 2, 3, K.Windfury, text: "질풍");
            V("U08", 4, 2, K.Rally, F.RallyHowlLeftUnique, 1, left);
            V("U10", 3, 3, K.Windfury | K.Rally, F.RallyHowlRightUnique, 1, "질풍, " + right);
            V("U11", 3, 3, K.Windfury | K.Deathrattle, F.HowlOnDeath, 2, "질풍, " + dead);

            Who("H4", "하율", Grade.R, "치유", "함성으로 아군을 회복해 오래 버틴다");
            V("U02", 2, 4, K.Taunt | K.Battlecry, F.BattlecryHealLeft, 2, "도발, 함성: 왼쪽 카드 내구도 {v} 회복");
            V("U04", 2, 4, K.Battlecry, F.BattlecryHealLowest, 3, "함성: 내구도가 가장 낮은 아군 {v} 회복");
            V("U05", 2, 2, K.Windfury | K.Battlecry, F.BattlecryHealLeft, 2, "질풍, 함성: 왼쪽 카드 내구도 {v} 회복");
            V("U06", 2, 5, K.Battlecry, F.BattlecryHealLowest, 2, "함성: 내구도가 가장 낮은 아군 {v} 회복");
            V("U07", 3, 4, K.Battlecry, F.BattlecryHealLeft, 4, "함성: 왼쪽 카드 내구도 {v} 회복");
            V("U09", 2, 6, K.Tough | K.Taunt | K.Battlecry, F.BattlecryHealLowest, 3, "튼튼함, 도발, 함성: 내구도가 가장 낮은 아군 {v} 회복");

            Who("H5", "진우", Grade.R, "메아리", "카드가 파괴될 때마다 효과를 낸다");
            V("U01", 3, 4, K.Deathrattle, F.DeathDamage, 2, "메아리: 무작위 적 카드에 피해 {v}");
            V("U02", 2, 4, K.Taunt | K.Deathrattle, F.DeathHealAdjacent, 1, "도발, 메아리: 인접 아군 내구도 {v} 회복");
            V("U05", 2, 2, K.Windfury | K.Deathrattle, F.HowlOnDeath, 1, "질풍, " + dead);
            V("U07", 3, 4, K.Deathrattle, F.DeathDamage, 4, "메아리: 무작위 적 카드에 피해 {v}");
            V("U04", 1, 3, K.Deathrattle, F.HowlOnDeath, 2, dead);
            V("U11", 3, 3, K.Reborn | K.Deathrattle, F.HowlOnDeath, 3, "환생, " + dead);

            Who("H6", "소희", Grade.SR, "수호", "보호막으로 첫 공격을 막아 낸다");
            V("U01", 3, 3, K.Shield, F.FirstHand, 0, "보호막. " + first);
            V("U02", 2, 3, K.Taunt | K.Shield, text: "도발, 보호막");
            V("U05", 2, 2, K.Windfury | K.Shield, text: "질풍, 보호막");
            V("U07", 3, 4, K.Battlecry, F.BattlecryShieldLeft, 0, "함성: 왼쪽 카드에 이번 전투 보호막 부여");
            V("U09", 2, 5, K.Tough | K.Taunt, F.ShieldAtHowls, 0, "튼튼함, 도발. 누적 울음 {q}회 이상이면 보호막", 1);
            V("U10", 2, 3, K.Windfury | K.Rally | K.Shield, F.RallyHowlRightUnique, 1, "질풍, 보호막, " + right);
            V("U12", 3, 5, K.Rally | K.Shield, F.RallyHowl, 2, "보호막, 집결: 야수 울음 {v}회");

            Who("H7", "태오", Grade.SR, "사냥", "적 카드를 파괴할 때마다 무리가 강해진다");
            V("U01", 4, 3, K.None, F.FirstHand, 0, first);
            V("U03", 3, 2, K.None, F.HowlOnKill, 1, kill);
            V("U07", 3, 4, K.None, F.HowlOnKill, 1, kill);
            V("U08", 4, 3, K.None, F.HowlOnKill, 2, kill);
            V("U10", 3, 3, K.Windfury, F.HowlOnKill, 1, "질풍. " + kill);
            V("U11", 4, 4, K.Reborn, F.HowlOnKill, 2, "환생. " + kill);

            Who("H8", "이레", Grade.SSR, "울음 폭주", "울음 횟수가 많지만 내구도가 낮다");
            V("U03", 2, 1, K.None, F.HowlOnKill, 2, kill);
            V("U04", 1, 2, K.Deathrattle, F.HowlOnDeath, 2, dead);
            V("U08", 3, 2, K.Rally, F.RallyHowlLeftUnique, 2, left);
            V("U10", 2, 2, K.Windfury | K.Rally, F.RallyHowlRightUnique, 2, "질풍, " + right);
            V("U11", 3, 3, K.Reborn | K.Deathrattle, F.HowlOnDeath, 4, "환생, " + dead);
            V("U12", 3, 4, K.Rally, F.RallyHowl, 3, "집결: 야수 울음 {v}회");

            Who("H9", "라온", Grade.SSR, "불멸", "환생하는 카드가 많아 쉽게 무너지지 않는다");
            V("U01", 4, 3, K.Reborn, F.FirstHand, 0, "환생. " + first);
            V("U02", 3, 4, K.Taunt | K.Reborn, text: "도발, 환생");
            V("U04", 1, 3, K.Deathrattle | K.Reborn, F.HowlOnDeath, 1, "환생, " + dead);
            V("U05", 2, 2, K.Windfury | K.Reborn, text: "질풍, 환생");
            V("U06", 2, 5, K.Rally | K.Reborn, F.RallyGrow, 1, "환생, " + grow);
            V("U07", 3, 4, K.Battlecry | K.Reborn, F.BattlecryShieldLeft, 0, "환생, 함성: 왼쪽 카드에 이번 전투 보호막 부여");
            V("U08", 4, 3, K.Rally | K.Reborn, F.RallyHowlLeftUnique, 1, "환생, " + left);
            V("U09", 2, 5, K.Tough | K.Taunt | K.Reborn, F.ShieldAtHowls, 0, "튼튼함, 도발, 환생. 누적 울음 {q}회 이상이면 보호막", 3);
            V("U12", 4, 5, K.Rally | K.Reborn, F.RallyHowl, 2, "환생, 집결: 야수 울음 {v}회");
        }
    }
}
