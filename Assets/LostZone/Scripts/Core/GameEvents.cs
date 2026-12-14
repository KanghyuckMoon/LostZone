using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    public class EventChoice
    {
        public string label;
        public Func<RunState, bool> available;
        /// <summary>결과 문장을 돌려준다.</summary>
        public Func<RunState, string> apply;
    }

    public class GameEvent
    {
        public string title, body;
        public List<EventChoice> choices = new List<EventChoice>();
        public GameEvent Add(string label, Func<RunState, string> apply, Func<RunState, bool> available = null)
        {
            choices.Add(new EventChoice { label = label, apply = apply, available = available ?? (r => true) });
            return this;
        }
    }

    /// <summary>? 노드. 결과를 확신할 수 없는 선택이 중심이다.</summary>
    public static class GameEvents
    {
        public static List<GameEvent> All()
        {
            string Leave(RunState r) { return "그냥 지나쳤다."; }
            return new List<GameEvent>
            {
                new GameEvent { title = "정체불명의 버섯", body = "허기가 진다. 축축한 벽에 버섯이 돋아 있다.\n독버섯인지 식용 버섯인지 알 수 없다." }
                    .Add("먹는다 (결과를 알 수 없음)", r =>
                    {
                        if (r.rng.Chance(55)) { r.MendCards(3); return "먹을 만했다. 무리와 나눠 먹었다. 살아 있는 카드의 내구도 3 회복."; }
                        r.HurtBodyNonLethal(8); return "독버섯이었다. 본체 체력 8 감소.";
                    })
                    .Add("지나친다", Leave),
                new GameEvent { title = "버려진 수리대", body = "아직 전원이 들어오는 수리대다.\n한 번은 쓸 수 있을 것 같다." }
                    .Add("가장 많이 손상된 카드를 완전히 수리한다", r =>
                    {
                        var c = r.Usable.OrderByDescending(x => x.missing).First(); c.missing = 0;
                        return c.def.name + "의 내구도를 모두 회복했다.";
                    }, r => r.Usable.Any(c => c.missing > 0))
                    .Add("부품을 뜯어 판다 (골드 +25)", r => { r.gold += 25; return "골드 25를 얻었다."; }),
                new GameEvent { title = "봉인된 상자", body = "경고 문구가 지워진 상자다.\n안에서 무언가 덜그럭거린다." }
                    .Add("연다 (60% 재료나 설계도 / 40% 함정)", r =>
                    {
                        if (r.rng.Chance(60))
                        {
                            var b = r.rng.Chance(25) ? r.RollBlueprint(r.T.danger.equipStar) : null;
                            if (b != null) { r.blueprints.Add(b); return "설계도 획득: " + r.data.Equip(b).name; }
                            int m = Mats.Id((MatLine)r.rng.Next(4), 1); r.mats[m] += 4; r.notes++;
                            return "재료 획득: " + Mats.Name(m) + " 4개, 연구 자료 1개";
                        }
                        r.HurtBodyNonLethal(9); return "함정이었다. 본체 체력 9 감소.";
                    })
                    .Add("지나친다", Leave),
                new GameEvent { title = "거래를 원하는 방랑자", body = "\"피를 조금 나눠 주면, 쓸 만한 녀석을 주지.\"" }
                    .Add("본체 체력 7을 준다 (2성 이상 카드 획득)", r =>
                    {
                        r.HurtBodyNonLethal(7);
                        var c = r.RollCard(new[] { 0, 55, 38, 7, 0, 0 }); r.AddCard(c);
                        return "카드 획득: " + c.name + " (" + c.star + "성)";
                    }, r => r.Hp > 7)
                    .Add("거절한다", Leave),
                new GameEvent { title = "짐승의 제단", body = "제단이 제물을 요구한다.\n남은 무리는 그 울음을 기억할 것이다." }
                    .Add("무작위 덱 카드 1장을 영영 잃는다 (야수 울음 2회)", r =>
                    {
                        var c = r.rng.Pick(r.Usable.ToList()); r.deck.Remove(c); // 제물은 휴식해도 돌아오지 않는다
                        r.Howl(null); r.Howl(null);
                        return "바친 카드: " + c.def.name + ". 살아 있는 고유 카드가 +2/+2를 얻었다.";
                    }, r => r.Usable.Count() > 1)
                    .Add("물러난다", Leave),
                new GameEvent { title = "속삭이는 어둠", body = "어둠이 힘을 약속한다. 대가는 정신이다.\n이 결손은 탈출해도 남는다." }
                    .Add("받아들인다 (4성 이상 카드 획득, 무작위 정신적 결손)", r =>
                    {
                        int k = r.rng.Next(4); r.character.AddInjury(false, k);
                        var c = r.RollCard(new[] { 0, 0, 0, 85, 15, 0 }); r.AddCard(c); r.Recalc();
                        return "카드 획득: " + c.name + "\n결손: " + r.character.injuries.Find(i => !i.physical && i.kind == k).Name;
                    })
                    .Add("귀를 막는다", Leave),
            };
        }
    }
}
