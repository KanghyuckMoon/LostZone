using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LostZone.Core;
using UnityEngine;
using UnityEngine.UI;
using EventType = LostZone.Core.EventType;

namespace LostZone.Game
{
    public partial class GameRoot
    {
        // 위: 적 카드, 가운데: 마주 선 두 캐릭터, 아래: 내 카드
        const float RowX = 250, EnemyY = 12, MyY = 662, StepX = 240, FloorY = 640;
        static readonly float[] FigureX = { 640, 1280 };

        readonly HashSet<int> mulligan = new HashSet<int>();
        readonly RectTransform[] cardViews = new RectTransform[12];
        readonly CardSnap?[] shown = new CardSnap?[12];
        readonly List<string> battleLog = new List<string>();
        readonly RectTransform[] figures = new RectTransform[2];
        readonly float[] figureH = new float[2];
        readonly Coroutine[] figureMove = new Coroutine[2];
        Transform cardLayer, hpLayer;
        Text logText, banner;
        static int speed = 1;
        bool skip;
        public bool Replaying { get; private set; }

        static Vector2 SlotPos(int side, int slot) { return new Vector2(RowX + slot * StepX, side == 0 ? MyY : EnemyY); }

        void StartBattle(EnemyDef e)
        {
            Fight = new Battle(Run, e);
            battleLog.Clear(); mulligan.Clear();
            battleLog.Add(Ui.Tag(Ui.Bad, "<b>" + e.name + "</b> 조우"));
            ShowPrep();
        }

        Transform BattleFrame(string screen)
        {
            var p = NewScreen(screen);
            hpLayer = Ui.Rect(p, "Hp", 0, 0, 1920, 1080);
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 6; i++)
                {
                    var s = SlotPos(side, i);
                    Ui.Box(p, s.x, s.y, Ui.CardW, Ui.CardH, Ui.Hex(0x1c2029), "Slot");
                    Ui.Label(p, s.x, s.y, Ui.CardW, Ui.CardH, "빈 슬롯\n<size=16>맞으면 본체 피해</size>", 20, Ui.PanelHi, TextAnchor.MiddleCenter);
                }
            Ui.Box(p, 0, 300, 1920, FloorY - 300, Ui.Hex(0x1a1e28), "Stage");
            Ui.Box(p, 0, FloorY - 14, 1920, 20, Ui.Hex(0x2c3242), "Floor");
            var tier = Fight.enemy.tier;
            figureH[0] = 205; figureH[1] = tier == EnemyTier.Weak ? 165 : tier == EnemyTier.Danger ? 195 : tier == EnemyTier.Despair ? 225 : 245;
            figures[0] = Figure.Trainer(p, FigureX[0], FloorY - 8, figureH[0], Look(Run.character));
            figures[1] = Figure.Enemy(p, FigureX[1], FloorY - 8, figureH[1], Fight.enemy);
            hpLayer.SetAsLastSibling(); // 체력바는 캐릭터 위에 그린다
            banner = Ui.Label(p, 775, 390, 370, 190, "", 26, null, TextAnchor.MiddleCenter, true);
            logText = Ui.Label(p, 1500, 306, 400, 316, "", 16, null, TextAnchor.LowerLeft);
            cardLayer = Ui.Rect(p, "Cards", 0, 0, 1920, 1080);
            System.Array.Clear(cardViews, 0, 12); System.Array.Clear(shown, 0, 12);
            DrawLog();
            return p;
        }

        void DrawLog() { logText.text = string.Join("\n", battleLog.Skip(Mathf.Max(0, battleLog.Count - 14))); }

        void DrawHp(int mine, int enemy)
        {
            Wipe(hpLayer);
            HpOver(0, Run.character.name, Ui.Hex(0x2f9a60), Mathf.Max(0, mine), Run.MaxHp);
            HpOver(1, Fight.enemy.name + "  <size=17>" + Ui.Tag(Ui.Bad, Names.Tier(Fight.enemy.tier)) + "</size>", Ui.Hex(0xb83a3a), enemy, Fight.enemyMaxHp);
            Ui.Label(hpLayer, 40, 320, 400, 290, Fight.turn + "번째 턴\n" + Ui.Tag(Ui.Good, "누적 울음 " + Run.howls) + "\n뽑기 더미 " + Fight.PileCount + "장", 24);
        }

        /// <summary>캐릭터 머리 바로 위의 이름과 체력바.</summary>
        void HpOver(int side, string name, Color c, int hp, int max)
        {
            float top = FloorY - 8 - figureH[side] - 42, x = FigureX[side] - 150;
            Ui.Label(hpLayer, x - 60, top - 34, 420, 32, name, 22, null, TextAnchor.MiddleCenter, true);
            Ui.Round(hpLayer, x - 4, top - 4, 308, 38, Ui.Hex(0x0b0c10));
            float f = Mathf.Clamp01((float)hp / max);
            if (f > 0) Ui.Box(hpLayer, x, top, 300 * f, 30, c);
            Ui.Label(hpLayer, x, top, 300, 30, hp + " / " + max, 22, Color.white, TextAnchor.MiddleCenter, true);
        }

        // ---------- 준비 ----------
        public void ShowPrep()
        {
            var p = BattleFrame("Prep");
            DrawHp(Run.Hp, Fight.enemyHp);
            banner.text = Fight.turn > 1 ? "교착\n보충된 카드로 다시 준비한다" : "카드를 끌어 자리를 바꾼다\n왼쪽부터 공격한다";
            for (int i = 0; i < 6; i++)
            {
                if (Fight.Theirs[i] != null) { var s = SlotPos(1, i); Ui.Card(cardLayer, s.x, s.y, Battle.Snap(Fight.Theirs[i]), true); }
                if (Fight.Mine[i] == null) continue;
                int slot = i; var pos = SlotPos(0, i);
                var v = Ui.Card(cardLayer, pos.x, pos.y, Battle.Snap(Fight.Mine[i]), false, mulligan.Contains(i));
                var sc = v.gameObject.AddComponent<SlotCard>();
                sc.onClick = () => ToggleMulligan(slot);
                sc.onDrop = at => DropCard(slot, at);
            }
            int max = Run.T.mulliganMax;
            Ui.Button(p, 250, 958, 430, 70, Fight.mulliganAvailable ? "고른 카드 교체 (" + mulligan.Count + "/" + max + ")" : "교체할 수 없음", DoMulligan, null, Fight.mulliganAvailable && mulligan.Count > 0, 26);
            Ui.Label(p, 250, 1032, 900, 36, Fight.mulliganAvailable ? "카드를 누르면 교체 대상으로 고른다. 교체는 한 번뿐이다." : Fight.PileCount == 0 ? "뽑기 더미가 비어 있어 배치만 바꿀 수 있다." : "교체를 이미 사용했다.", 19, Ui.Dim);
            Ui.Button(p, 700, 958, 200, 70, "규칙", ShowRules);
            Ui.Button(p, 1210, 958, 460, 100, "전투 시작", BeginFight, Ui.Hex(0x9a4a32), true, 34);
        }

        public void ToggleMulligan(int slot)
        {
            if (!Fight.mulliganAvailable) return;
            if (!mulligan.Remove(slot) && mulligan.Count < Run.T.mulliganMax) mulligan.Add(slot);
            ShowPrep();
        }
        void DoMulligan() { Fight.Mulligan(mulligan.ToList()); mulligan.Clear(); ShowPrep(); }

        void DropCard(int from, Vector2 center)
        {
            // 중심이 가장 가까운 아군 슬롯. 줄에서 너무 멀면 취소.
            float x = center.x - Ui.CardW / 2, y = -center.y - Ui.CardH / 2;
            int to = Mathf.Clamp(Mathf.RoundToInt((x - RowX) / StepX), 0, 5);
            if (Mathf.Abs(y - MyY) < Ui.CardH && to != from)
            {
                Fight.Swap(from, to);
                bool a = mulligan.Contains(from), b = mulligan.Contains(to);
                mulligan.Remove(from); mulligan.Remove(to);
                if (a) mulligan.Add(to);
                if (b) mulligan.Add(from);
            }
            ShowPrep();
        }

        // ---------- 자동 전투 재생 ----------
        public void BeginFight()
        {
            mulligan.Clear();
            var before = Fight.Snapshot(new BattleEvent());
            Fight.Fight();
            var p = BattleFrame("Battle");
            skip = false;
            DrawState(before);
            SpeedButtons(p);
            StartCoroutine(Replay(Fight.events));
        }

        void SpeedButtons(Transform p)
        {
            int[] s = { 1, 2, 4 };
            for (int i = 0; i < 3; i++)
            {
                int v = s[i];
                Ui.Button(p, 250 + i * 130, 965, 120, 80, "x" + v, () => { speed = v; SpeedButtons(p); }, speed == v ? Ui.Primary : Ui.Panel, true, 28);
            }
            Ui.Button(p, 660, 965, 230, 80, "결과 보기", () => skip = true, Ui.Panel, true, 24);
        }

        void DrawState(BattleEvent e)
        {
            for (int i = 0; i < 12; i++)
            {
                if (cardViews[i] != null && Same(shown[i], e.cards[i])) continue;
                if (cardViews[i] == null && !e.cards[i].HasValue) continue;
                if (cardViews[i] != null) { Destroy(cardViews[i].gameObject); cardViews[i] = null; }
                shown[i] = e.cards[i];
                if (!e.cards[i].HasValue) continue;
                var s = SlotPos(i / 6, i % 6);
                cardViews[i] = Ui.Card(cardLayer, s.x, s.y, e.cards[i].Value, i >= 6);
            }
            DrawHp(e.playerHp, e.enemyHp);
        }
        static bool Same(CardSnap? a, CardSnap? b) { return a.HasValue == b.HasValue && (!a.HasValue || a.Value.Equals(b.Value)); }

        IEnumerator Replay(List<BattleEvent> events)
        {
            Replaying = true;
            yield return Wait(0.4f);
            foreach (var e in events)
            {
                AddLog(e);
                if (skip) continue;
                DrawLog();
                if (e.type == EventType.Attack)
                {
                    DrawState(e);
                    MoveFigure(e.side, true);
                    yield return Lunge(e);
                    continue;
                }
                // 파괴된 카드는 여파(메아리)가 끝날 때까지 내구도 0으로 남아 보인다.
                DrawState(e);
                if (e.text != "" && e.type != EventType.CardHit) banner.text = e.text;
                if (e.targetSlot >= 0)
                {
                    if (e.type == EventType.BodyHit) { MoveFigure(e.targetSide, false); FloatAt(FigureX[e.targetSide], FloorY - 150, "-" + e.amount, Ui.Bad, 64); }
                    else if (e.type == EventType.CardHit) Float(e.targetSide, e.targetSlot, "-" + e.amount, Ui.Bad);
                    else if (e.type == EventType.Destroyed) Float(e.targetSide, e.targetSlot, "파괴", Ui.Bad);
                    else if (e.type == EventType.Blocked) Float(e.targetSide, e.targetSlot, "막음", Ui.Gold);
                    else if (e.type == EventType.Reborn) Float(e.targetSide, e.targetSlot, "환생", Ui.Good);
                }
                if (e.type == EventType.Howl) Float(0, e.slot, "울음!", Ui.Good);
                yield return Wait(e.type == EventType.TurnStart || e.type == EventType.Skip ? 0.6f : e.type == EventType.BodyHit || e.type == EventType.CardHit ? 0.3f : 0.4f);
            }
            if (events.Count > 0) DrawState(events[events.Count - 1]);
            DrawLog();
            Replaying = false;
            var r = Fight.result;
            if (r != BattleResult.None) // 쓰러진 쪽을 눕힌다
            {
                int loser = r == BattleResult.Win ? 1 : 0;
                if (figureMove[loser] != null) StopCoroutine(figureMove[loser]);
                bool beast = loser == 1 && Fight.enemy.shape == FigureShape.Beast; // 짐승은 뒤집어 눕힌다
                figures[loser].localRotation = Quaternion.Euler(0, 0, beast ? 180 : loser == 0 ? 80 : -80);
                figures[loser].anchoredPosition = new Vector2(FigureX[loser], -(FloorY - 8) + (beast ? figureH[loser] * 0.6f : 20));
            }
            banner.text = r == BattleResult.Win ? Ui.Tag(Ui.Good, "승리") : r == BattleResult.Lose ? Ui.Tag(Ui.Bad, "패배: " + Fight.endReason) : "교착\n양쪽 모두 공격할 카드가 없다";
            Ui.Button(root, 1210, 958, 460, 100, "계속", AfterFight, Ui.Primary, true, 32);
        }

        void AfterFight()
        {
            if (Fight.result == BattleResult.None) { ShowPrep(); return; }
            PlayLog("battle", Fight.enemy.name, Fight.result == BattleResult.Win ? "win" : "lose");
            if (Fight.result == BattleResult.Lose) FinishRun(false, false, "사망했다");
            else ShowReward(Fight.enemy);
        }

        void AddLog(BattleEvent e)
        {
            string Who(int side, int slot)
            {
                if (slot < 0) return "";
                var c = e.cards[side * 6 + slot];
                return Ui.Tag(side == 0 ? Ui.Good : Ui.Bad, c.HasValue ? c.Value.def.name : "빈 슬롯");
            }
            switch (e.type)
            {
                case EventType.Attack: battleLog.Add(Who(e.side, e.slot) + " > " + Who(e.targetSide, e.targetSlot) + " (" + e.amount + ")"); break;
                case EventType.BodyHit: battleLog.Add("   " + (e.targetSide == 0 ? Ui.Tag(Ui.Bad, "아군 본체 -" + e.amount) : "적 본체 -" + e.amount)); break;
                case EventType.CardHit: break;
                case EventType.Blocked: case EventType.Destroyed: case EventType.Reborn: battleLog.Add("   " + Who(e.targetSide, e.targetSlot) + " " + e.text); break;
                case EventType.Howl: battleLog.Add("   " + Ui.Tag(Ui.Good, "야수 울음 (누적 " + e.amount + ")")); break;
                case EventType.TurnStart: battleLog.Add(Ui.Tag(Ui.Gold, e.text)); break;
                default: battleLog.Add("   " + (e.slot >= 0 ? Who(e.side, e.slot) + " " : "") + e.text); break;
            }
        }

        IEnumerator Wait(float t)
        {
            for (float s = 0; s < t && !skip; s += Time.deltaTime * speed) yield return null;
        }

        IEnumerator Lunge(BattleEvent e)
        {
            var v = cardViews[e.side * 6 + e.slot];
            if (v == null) yield break;
            v.SetAsLastSibling();
            var home = v.anchoredPosition;
            var t = SlotPos(e.targetSide, e.targetSlot);
            var to = new Vector2(t.x + Ui.CardW / 2, -t.y - Ui.CardH / 2);
            var hit = Vector2.Lerp(home, to, 0.6f);
            for (float s = 0; s < 1 && !skip; s += Time.deltaTime * speed / 0.22f) { v.anchoredPosition = Vector2.Lerp(home, hit, s * s); yield return null; }
            StartCoroutine(Return(v, hit, home));
        }
        IEnumerator Return(RectTransform v, Vector2 from, Vector2 home)
        {
            for (float s = 0; s < 1 && v != null; s += Time.deltaTime * speed / 0.2f) { v.anchoredPosition = Vector2.Lerp(from, home, s); yield return null; }
            if (v != null) v.anchoredPosition = home;
        }

        void Float(int side, int slot, string s, Color c)
        {
            if (slot < 0) return;
            var p = SlotPos(side, slot);
            FloatAt(p.x + Ui.CardW / 2, p.y + 105, s, c, 46);
        }

        void FloatAt(float cx, float cy, string s, Color c, int size)
        {
            var t = Ui.Label(root, cx - 130, cy - 45, 260, 90, s, size, c, TextAnchor.MiddleCenter, true);
            t.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3);
            StartCoroutine(FloatUp(t));
        }
        /// <summary>공격하면 상대 쪽으로 나서고, 맞으면 흔들리며 밀려난다.</summary>
        void MoveFigure(int side, bool attack)
        {
            if (figureMove[side] != null) StopCoroutine(figureMove[side]);
            figureMove[side] = StartCoroutine(FigureMotion(figures[side], side, attack));
        }
        IEnumerator FigureMotion(RectTransform f, int side, bool attack)
        {
            var home = new Vector2(FigureX[side], -(FloorY - 8)); float toFoe = side == 0 ? 1 : -1;
            for (float s = 0; s < 1; s += Time.deltaTime * speed / 0.35f)
            {
                float arc = Mathf.Sin(s * Mathf.PI);
                f.anchoredPosition = home + new Vector2(attack ? toFoe * 45 * arc : -toFoe * 30 * arc + Mathf.Sin(s * 40) * 8 * (1 - s), 0);
                yield return null;
            }
            f.anchoredPosition = home;
        }

        IEnumerator FloatUp(Text t)
        {
            var from = t.rectTransform.anchoredPosition;
            for (float s = 0; s < 1; s += Time.deltaTime * speed / 0.7f) { t.rectTransform.anchoredPosition = from + Vector2.up * 60 * s; yield return null; }
            Destroy(t.gameObject);
        }
    }
}
