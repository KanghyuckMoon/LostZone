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
        enum Pose { Attack, Guard, Break, Hit }
        public bool Replaying { get; private set; }

        static Vector2 SlotPos(int side, int slot) { return new Vector2(RowX + slot * StepX, side == 0 ? MyY : EnemyY); }

        /// <summary>전투 시작 때의 전투력. 나는 덱 전체와 본체, 적은 내놓은 카드와 본체.</summary>
        readonly int[] cp = new int[2];
        void StartBattle(EnemyDef e)
        {
            Fight = new Battle(Run, e);
            cp[0] = Run.Power; cp[1] = RunState.CombatPower(Fight.Theirs, Fight.enemyHp);
            battleLog.Clear(); mulligan.Clear();
            battleLog.Add(Ui.Tag(Ui.Bad, "<b>" + e.name + "</b> 조우"));
            ShowPrep();
        }

        Transform BattleFrame(string screen, int keywordCount = 0)
        {
            var p = NewScreen(screen);
            hpLayer = Ui.Rect(p, "Hp", 0, 0, 1920, 1080);
            // The legacy opaque stage sits behind the screen. Draw transparent slots over the ruins.
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 6; i++)
                {
                    var at = SlotPos(side, i);
                    Ui.Box(p, at.x, at.y, Ui.CardW, Ui.CardH, new Color(.08f, .08f, .09f, .72f));
                    Ui.Label(p, at.x, at.y, Ui.CardW, Ui.CardH, "빈 슬롯\n<size=16>맞으면 본체 피해</size>", 20, Ui.Dim, TextAnchor.MiddleCenter);
                }
            var tier = Fight.enemy.tier;
            figureH[0] = 205; figureH[1] = tier == EnemyTier.Weak ? 165 : tier == EnemyTier.Danger ? 195 : tier == EnemyTier.Despair ? 225 : 245;
            figures[0] = Figure.Trainer(p, FigureX[0], FloorY - 8, figureH[0], Look(Run.character));
            figures[1] = Figure.Enemy(p, FigureX[1], FloorY - 8, figureH[1], Fight.enemy);
            var s3 = Stage3D;
            if (s3 != null) // 3D 무대가 있으면 2D 캐릭터와 무대 바닥 대신 그것을 보여 준다
            {
                s3.speed = speed;
                s3.Show((int)tier, Figure.Accent(Look(Run.character)));
                figures[0].gameObject.SetActive(false); figures[1].gameObject.SetActive(false);
                if (battleStage != null) foreach (var n in new[] { "Stage", "Floor" }) { var c = battleStage.transform.Find(n); if (c != null) c.gameObject.SetActive(false); }
            }
            hpLayer.SetAsLastSibling(); // 체력바는 캐릭터 위에 그린다
            // Keep tutorial copy and the log legible across bright 3D stage lighting.
            bool preparing = screen == "Prep";
            Ui.Art(p, "Dialogue", 746, preparing ? 375 : 422, 428, preparing ? 220 : 126);
            banner = Ui.Label(p, 775, 390, 370, 190, "", 26, null, TextAnchor.MiddleCenter, true);
            Ui.Art(p, "Dock", 1490, 300, 415, 336);
            int logTop = keywordCount == 0 ? 310 : 368 + keywordCount * 46;
            logText = Ui.Label(p, 1505, logTop, 385, Mathf.Max(0, 626 - logTop), "", 21, null, TextAnchor.LowerLeft);
            cardLayer = Ui.Rect(p, "Cards", 0, 0, 1920, 1080);
            System.Array.Clear(cardViews, 0, 12); System.Array.Clear(shown, 0, 12); System.Array.Clear(figureScale, 0, 2);
            DrawLog();
            return p;
        }

        /// <summary>전투 무대의 기본 모양(무대, 바닥, 빈 슬롯 12칸). 에디터가 이것으로 BattleStage 프리팹을 굽는다.</summary>
        public static GameObject BuildBattleStage(Transform parent)
        {
            var g = Layer(parent, "BattleStage");
            Ui.Box(g, 0, 300, 1920, FloorY - 300, Ui.Hex(0x1a1e28), "Stage");
            Ui.Box(g, 0, FloorY - 14, 1920, 20, Ui.Hex(0x2c3242), "Floor");
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 6; i++)
                {
                    var s = SlotPos(side, i);
                    var slot = Ui.Box(g, s.x, s.y, Ui.CardW, Ui.CardH, Ui.Hex(0x1c2029), (side == 0 ? "MySlot " : "EnemySlot ") + i);
                    Ui.Label(slot.transform, 0, 0, Ui.CardW, Ui.CardH, "빈 슬롯\n<size=16>맞으면 본체 피해</size>", 20, Ui.PanelHi, TextAnchor.MiddleCenter);
                }
            return g.gameObject;
        }

        void DrawLog()
        {
            int lines = Mathf.Min(9, Mathf.FloorToInt(logText.rectTransform.rect.height / 32));
            logText.text = string.Join("\n", battleLog.Skip(Mathf.Max(0, battleLog.Count - lines)));
        }

        void DrawHp(int mine, int enemy)
        {
            Wipe(hpLayer);
            HpOver(0, Run.character.name + "  <size=19>" + Ui.Tag(Ui.Gold, "전투력 " + cp[0]) + "</size>", Ui.Hex(0x2f9a60), Mathf.Max(0, mine), Run.MaxHp);
            HpOver(1, Fight.enemy.name + "  <size=17>" + Ui.Tag(Ui.Bad, Names.Tier(Fight.enemy.tier)) + "</size>  <size=19>" + Ui.Tag(Ui.Gold, "전투력 " + cp[1]) + "</size>", Ui.Hex(0xb83a3a), enemy, Fight.enemyMaxHp);
            Ui.Art(hpLayer, "Dock", 30, 309, 430, 174);
            Ui.Label(hpLayer, 54, 300, 382, 190, Fight.turn + "번째 턴\n" + Ui.Tag(Ui.Good, "누적 " + Run.StackName + " " + Run.Stack) + "\n" + GaugeText() + "\n뽑기 더미 " + Fight.PileCount + "장", 24);
        }

        string GaugeText()
        {
            if (Fight != null && Fight.ultimate) return Ui.Tag(Ui.Gold, "필살기 발동 중 (" + Run.StackName + " " + Fight.ultSpent + " 소비" + "" + ")");
            return "필살기 게이지 " + Run.gauge + "/" + Run.T.ultGauge;
        }

        /// <summary>전투 시작 전 필살기 버튼: 게이지가 차고 누적 수치가 있을 때만 누를 수 있다.</summary>
        void UltimateButton(Transform p)
        {
            var w = Run.who; bool can = Fight.CanUltimate;
            string head = Fight.ultimate ? "필살기 " + w.ultName + " 준비됨 (" + Run.StackName + " " + Fight.ultSpent + " 소비" + "" + ")"
                : "필살기 " + w.ultName + (can ? " (누적 " + Run.StackName + " " + Run.Stack + " 소비" + "" + ")" : "");
            string body = Fight.ultimate ? w.UltDescribe(0, Fight.ultSpent) : can ? w.UltDescribe(0, Run.Stack) : Run.gauge < Run.T.ultGauge ? "게이지 " + Run.gauge + "/" + Run.T.ultGauge + ": 전투를 마칠 때마다 1 찬다" : "누적 " + Run.StackName + "이 없다";
            var bt = Ui.Button(p, 30, 500, 470, 140, "<b>" + head + "</b>\n<size=17>" + body + "</size>", () => { if (Fight.UseUltimate()) ShowPrep(); }, Fight.ultimate ? Ui.Hex(0x8a6a1a) : can ? Ui.Hex(0x7a3fb0) : Ui.Panel, can || Fight.ultimate, 20);
            bt.name = "Ultimate"; if (Fight.ultimate) bt.interactable = true;
        }

        /// <summary>캐릭터 머리 바로 위의 이름과 체력바.</summary>
        void HpOver(int side, string name, Color c, int hp, int max)
        {
            float top = FloorY - 8 - figureH[side] - 42, x = FigureX[side] - 150;
            Ui.Box(hpLayer, x - 60, top - 38, 420, 36, new Color(.06f, .06f, .07f, .82f));
            Ui.Label(hpLayer, x - 60, top - 38, 420, 36, name, 22, null, TextAnchor.MiddleCenter, true);
            Ui.Round(hpLayer, x - 4, top - 4, 308, 38, Ui.Hex(0x0b0c10));
            float f = Mathf.Clamp01((float)hp / max);
            if (f > 0) Ui.Box(hpLayer, x, top, 300 * f, 30, c);
            Ui.Label(hpLayer, x, top, 300, 30, hp + " / " + max, 22, Color.white, TextAnchor.MiddleCenter, true);
        }

        // ---------- 준비 ----------
        public void ShowPrep()
        {
            var fresh = FreshKeywords();
            var p = BattleFrame("Prep", fresh.Count);
            AutoButton(p, 1690, 958, 200, 70, 26);
            DrawHp(Run.Hp, Fight.enemyHp);
            banner.text = Fight.turn > 1 ? "교착\n보충된 카드로 다시 준비한다" : Meta.escapes + Meta.deaths == 0 && Run.battlesWon == 0 ? "카드는 캐릭터의 기술\n왼쪽부터 차례로 쓴다\n빈 자리를 맞으면\n본체가 다친다" : "카드를 끌어 자리를 바꾼다\n왼쪽부터 기술을 쓴다";
            // 처음 보는 키워드만 짧게 설명한다.
            if (fresh.Count > 0)
            {
                Ui.Label(p, 1512, 308, 380, 44, "처음 보는 키워드", 22, Ui.Gold, TextAnchor.MiddleLeft, true);
                for (int i = 0; i < fresh.Count; i++) Ui.Label(p, 1512, 356 + i * 46, 385, 46, "<b>" + fresh[i].n + "</b>  " + fresh[i].help, 20);
            }
            for (int i = 0; i < 6; i++)
            {
                if (Fight.Theirs[i] != null) { var s = SlotPos(1, i); Ui.Card(cardLayer, s.x, s.y, Battle.Snap(Fight.Theirs[i]), true); }
                if (Fight.Mine[i] == null) continue;
                int slot = i; var pos = SlotPos(0, i);
                var v = Ui.Card(cardLayer, pos.x, pos.y, Battle.Snap(Fight.Mine[i]), false, mulligan.Contains(i));
                var sc = Ui.Get<SlotCard>(v);
                sc.onClick = () => ToggleMulligan(slot);
                sc.onDrop = at => DropCard(slot, at);
            }
            int max = Run.T.mulliganMax;
            Ui.Button(p, 250, 958, 430, 70, Fight.mulliganAvailable ? "고른 카드 교체 (" + mulligan.Count + "/" + max + ")" : "교체할 수 없음", DoMulligan, null, Fight.mulliganAvailable && mulligan.Count > 0, 26);
            Ui.Art(p, "Dialogue", 204, 1026, 720, 52);
            Ui.Label(p, 250, 1032, 900, 36, Fight.mulliganAvailable ? "카드를 누르면 교체 대상으로 고른다. 교체는 한 번뿐이다." : Fight.PileCount == 0 ? "뽑기 더미가 비어 있어 배치만 바꿀 수 있다." : "교체를 이미 사용했다.", 19, Ui.Dim);
            Ui.Button(p, 700, 958, 200, 70, "규칙", ShowRules);
            if (Fight.turn == 1) UltimateButton(p);
            Ui.Button(p, 1210, 958, 460, 100, "전투 시작", BeginFight, Deployed, true, 34);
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
            foreach (var h in FreshKeywords()) Meta.seen.Add(h.n);
            var before = Fight.Snapshot(new BattleEvent());
            Fight.Fight();
            var p = BattleFrame("Battle");
            AutoButton(p, 1690, 958, 200, 70, 26);
            DrawState(before);
            SpeedButtons(p);
            StartCoroutine(Replay(Fight.events));
        }

        List<(Keyword k, string n, string help)> FreshKeywords()
        {
            var cards = Fight.Mine.Concat(Fight.Theirs).Where(c => c != null).ToList();
            return Names.Help.Where(h => !Meta.seen.Contains(h.n) && cards.Any(c => (c.def.keywords & h.k) != 0)).ToList();
        }

        /// <summary>배속만 고른다. 결과를 건너뛰는 버튼은 없다.</summary>
        void SpeedButtons(Transform p)
        {
            int[] s = { 1, 2, 4 };
            for (int i = 0; i < 3; i++)
            {
                int v = s[i];
                Ui.Button(p, 250 + i * 130, 965, 120, 80, "x" + v, () => { speed = v; SpeedButtons(p); }, speed == v ? Ui.Primary : Ui.Panel, true, 28).name = "Speed " + v;
            }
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
                Ui.Transient(cardViews[i]); // 재생 중에 계속 바뀌는 카드: 모양은 Card 프리팹에서 고친다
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
                DrawLog();
                if (e.type == EventType.Attack)
                {
                    // 카드는 캐릭터가 쓰는 기술이다. 카드는 빛나기만 하고, 캐릭터가 기술 이름을 외치며 뛰어든다.
                    DrawState(e);
                    var atk = e.cards[e.side * 6 + e.slot]; float dir = e.side == 0 ? 1 : -1;
                    Act(e.side, Pose.Attack);
                    if (atk.HasValue) FloatAt(FigureX[e.side] + dir * 70, FloorY - figureH[e.side] * 0.62f, atk.Value.def.name, Ui.Gold, 34);
                    var v = cardViews[e.side * 6 + e.slot]; if (v != null) StartCoroutine(Pulse(v));
                    if (e.targetSlot >= 0) { if (aim != null) Destroy(aim.gameObject); aim = Aim(e.side, e.slot, e.targetSide, e.targetSlot, e.cards[e.targetSide * 6 + e.targetSlot].HasValue); }
                    yield return Wait(0.3f);
                    if (e.targetSlot >= 0)
                    {
                        var t = SlotPos(e.targetSide, e.targetSlot);
                        StartCoroutine(e.cards[e.targetSide * 6 + e.targetSlot].HasValue ? Slash(new Vector2(t.x + Ui.CardW / 2, t.y + Ui.CardH / 2), Color.white) : Slash(new Vector2(FigureX[e.targetSide], FloorY - figureH[e.targetSide] * 0.5f), Ui.Bad));
                    }
                    continue;
                }
                // 파괴된 카드는 여파(메아리)가 끝날 때까지 내구도 0으로 남아 보인다.
                DrawState(e);
                if (e.text != "" && e.type != EventType.CardHit) banner.text = e.text;
                if (e.targetSlot >= 0)
                {
                    // 맞는 쪽: 카드가 버티면 막고, 부서지면 막다가 무너지고, 빈 자리면 몸으로 맞는다.
                    if (e.type == EventType.BodyHit) { Act(e.targetSide, Pose.Hit); FloatAt(FigureX[e.targetSide], FloorY - 150, "-" + e.amount, Ui.Bad, 64); }
                    else if (e.type == EventType.CardHit) { Act(e.targetSide, Pose.Guard); Float(e.targetSide, e.targetSlot, "-" + e.amount, Ui.Bad); }
                    else if (e.type == EventType.Destroyed) { Act(e.targetSide, Pose.Break); Float(e.targetSide, e.targetSlot, "파괴", Ui.Bad); }
                    else if (e.type == EventType.Blocked) { Act(e.targetSide, Pose.Guard); Float(e.targetSide, e.targetSlot, "막음", Ui.Gold); }
                    else if (e.type == EventType.Reborn) Float(e.targetSide, e.targetSlot, "환생", Ui.Good);
                }
                if (e.type == EventType.Howl && e.slot >= 0) Float(0, e.slot, "울음 " + e.amount + "회  위력 +" + e.amount * Run.T.howlPower, Ui.Good);
                if (e.type == EventType.Pray) { if (e.slot >= 0) Float(0, e.slot, "기도", Ui.Gold); Float(1, e.targetSlot, "-" + e.amount, Ui.Gold); }
                yield return Wait(e.type == EventType.Pray ? 0.25f : e.type == EventType.Ultimate ? 0.9f : e.type == EventType.TurnStart || e.type == EventType.Skip ? 0.6f : e.type == EventType.BodyHit || e.type == EventType.Destroyed ? 0.55f : e.type == EventType.CardHit || e.type == EventType.Blocked ? 0.4f : 0.4f);
            }
            if (aim != null) { Destroy(aim.gameObject); aim = null; }
            if (events.Count > 0) DrawState(events[events.Count - 1]);
            DrawLog();
            Replaying = false;
            var r = Fight.result;
            if (r != BattleResult.None) // 쓰러진 쪽을 눕힌다
            {
                int loser = r == BattleResult.Win ? 1 : 0;
                if (Stage3D != null) Stage3D.Fall(loser);
                if (figureMove[loser] != null) StopCoroutine(figureMove[loser]);
                var arm = Figure.ArmOf(figures[loser]); if (arm != null) arm.localRotation = Quaternion.identity; figures[loser].localScale = figureScale[loser];
                bool beast = loser == 1 && Fight.enemy.shape == FigureShape.Beast; // 짐승은 뒤집어 눕힌다
                figures[loser].localRotation = Quaternion.Euler(0, 0, beast ? 180 : loser == 0 ? 80 : -80);
                figures[loser].anchoredPosition = new Vector2(FigureX[loser], -(FloorY - 8) + (beast ? figureH[loser] * 0.6f : 20));
            }
            banner.text = r == BattleResult.Win ? Ui.Tag(Ui.Good, "승리") : r == BattleResult.Lose ? Ui.Tag(Ui.Bad, "패배: " + Fight.endReason) : "교착\n양쪽 모두 공격할 카드가 없다";
            Ui.Button(root, 1210, 958, 460, 100, "계속", AfterFight, Ui.Primary, true, 32);
        }

        // ---------- AUTO: 지도와 전투를 봇과 같은 규칙으로 진행한다 ----------
        static bool auto;
        float autoAt;
        LootState loot;
        GameEvent curEvent;
        void AutoButton(Transform p, float x, float y, float w, float h, int size)
        {
            Button b = null;
            b = Ui.Button(p, x, y, w, h, auto ? "AUTO 켬" : "AUTO", () =>
            {
                auto = !auto; autoAt = Time.unscaledTime + 0.3f;
                b.GetComponentInChildren<Text>().text = auto ? "AUTO 켬" : "AUTO";
                b.image.sprite = Ui.S.Find(auto ? "ButtonSelected" : "Currency");
                b.image.color = b.image.sprite != null ? Color.white : auto ? Ui.Selected : Ui.Tile;
            }, auto ? Ui.Good : Glass, true, size);
            b.name = "Auto";
        }

        void Update()
        {
            if (!auto || Run == null || OverlayOpen || Time.unscaledTime < autoAt) return;
            autoAt = Time.unscaledTime + 0.8f / speed;
            AutoStep();
        }

        void AutoStep()
        {
            switch (Screen)
            {
                case "Map":
                {
                    bool aimBoss = Run.Hp * 100 >= Run.MaxHp * 35; // 본체가 많이 다치면 개구멍으로 나간다
                    if (Run.map.Current.type == NodeType.Burrow && !aimBoss) { FinishRun(true, false, "탈출했다"); return; }
                    var n = Autoplayer.Choose(Run, aimBoss);
                    if (n == null) { auto = false; ShowMap("AUTO: 더 갈 곳이 없어 멈췄다."); return; }
                    MoveTo(n.id); return;
                }
                case "Prep": Autoplayer.Prepare(Fight, Run.rng); BeginFight(); return;
                case "Battle": if (!Replaying) AfterFight(); return;
                case "Reward":
                {
                    var s = loot; if (s == null) { ShowMap(""); return; }
                    foreach (var k in new[] { "crystal", "gold", "orb", "mats", "notes", "blueprint" }) TakeLoot(s, k);
                    Run.loot.AddRange(s.equips); s.equips.Clear();
                    Autoplayer.EquipBest(Run); loot = null;
                    if (s.tier == EnemyTier.Boss) FinishRun(true, true, "보스를 쓰러뜨렸다"); else ShowCardShop();
                    return;
                }
                case "CardShop": Autoplayer.Shop(Run); ShowMap("AUTO: 카드 상점을 들렀다."); return;
                case "Camp": Run.Rest(); ShowMap("AUTO: 화톳불에서 쉬었다."); return;
                case "Altar": { var c = Run.Usable.OrderByDescending(x => x.def.star).First(); Run.UseAltar(c); ShowMap("AUTO: 강화 완료 " + c.def.name); return; }
                case "Event":
                {
                    var e = curEvent; var c = e == null ? null : e.choices.Find(x => x.available(Run));
                    if (c == null) { ShowMap(""); return; }
                    ShowEventResult(e.title, c.apply(Run)); return;
                }
                case "Shop": case "Pick": case "EventResult": ShowMap(""); return;
                default: auto = false; return;
            }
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
                case EventType.Howl: battleLog.Add("   " + Who(0, e.slot) + " " + Ui.Tag(Ui.Good, "울음 " + e.amount + "회: 이 카드 위력 +" + e.amount * Run.T.howlPower + " (누적 울음 " + e.howls + ")")); break;
                case EventType.Pray: battleLog.Add("   " + Ui.Tag(Ui.Gold, "기도") + " > " + Who(1, e.targetSlot) + " (" + e.amount + ", 누적 " + e.howls + ")"); break;
                case EventType.Ultimate: battleLog.Add(Ui.Tag(Ui.Gold, e.text)); break;
                case EventType.TurnStart: battleLog.Add(Ui.Tag(Ui.Gold, e.text)); break;
                default: battleLog.Add("   " + (e.slot >= 0 ? Who(e.side, e.slot) + " " : "") + e.text); break;
            }
        }

        IEnumerator Wait(float t)
        {
            for (float s = 0; s < t; s += Time.deltaTime * speed) yield return null;
        }

        RectTransform aim;
        /// <summary>누가 누구를 치는지: 공격 카드는 금색 테두리, 맞는 자리는 붉은 테두리, 둘 사이에 화살표. 다음 공격 때까지 남는다.</summary>
        RectTransform Aim(int side, int slot, int tSide, int tSlot, bool card)
        {
            var g = Ui.Rect(root, "Aim", 0, 0, 1920, 1080); Ui.Transient(g);
            void Frame(Vector2 s, Color c, float w)
            {
                Ui.Box(g, s.x - w, s.y - w, Ui.CardW + w * 2, w, c); Ui.Box(g, s.x - w, s.y + Ui.CardH, Ui.CardW + w * 2, w, c);
                Ui.Box(g, s.x - w, s.y, w, Ui.CardH, c); Ui.Box(g, s.x + Ui.CardW, s.y, w, Ui.CardH, c);
            }
            Vector2 a = SlotPos(side, slot), b = SlotPos(tSide, tSlot);
            Frame(a, Ui.Gold, 8); Frame(b, Ui.Bad, 10);
            if (!card) Ui.Get<Outline>(Ui.Label(g, b.x, b.y + Ui.CardH / 2 - 40, Ui.CardW, 80, "본체로!", 34, Ui.Bad, TextAnchor.MiddleCenter, true)).effectDistance = new Vector2(2, -2);
            // 공격 카드의 안쪽 가장자리에서 맞는 카드의 안쪽 가장자리까지
            var from = new Vector2(a.x + Ui.CardW / 2, side == 0 ? a.y - 12 : a.y + Ui.CardH + 12);
            var to = new Vector2(b.x + Ui.CardW / 2, tSide == 0 ? b.y - 22 : b.y + Ui.CardH + 22);
            var col = new Color(1f, 0.36f, 0.3f, 0.95f);
            Ui.Line(g, from, to, 12, col);
            var dir = (to - from).normalized; var n = new Vector2(-dir.y, dir.x);
            Ui.Line(g, to, to - dir * 46 + n * 30, 12, col); Ui.Line(g, to, to - dir * 46 - n * 30, 12, col);
            return g;
        }

        IEnumerator Pulse(RectTransform v)
        {
            v.SetAsLastSibling();
            for (float s = 0; s < 1 && v != null; s += Time.deltaTime * speed / 0.35f) { v.localScale = Vector3.one * (1 + 0.1f * Mathf.Sin(s * Mathf.PI)); yield return null; }
            if (v != null) v.localScale = Vector3.one;
        }

        /// <summary>맞은 자리에 남는 베기 자국</summary>
        IEnumerator Slash(Vector2 c, Color col)
        {
            RectTransform g; List<Image> lines;
            if (Ui.S.slash != null)
            {
                g = Ui.Place(Ui.S.slash, root, "Slash", c.x, c.y, 0, 0);
                lines = g.GetComponentsInChildren<Image>().ToList();
            }
            else { g = Ui.Rect(root, "Slash", c.x, c.y, 0, 0); lines = BuildSlash(g); }
            Ui.Transient(g);
            col = col == Color.white && lines.Count > 0 ? lines[0].color : col; // 카드를 벤 자국은 프리팹 색을 따른다
            for (float s = 0; s < 1; s += Time.deltaTime * speed / 0.3f)
            {
                g.localScale = new Vector3(0.3f + s, 1, 1);
                foreach (var l in lines) l.color = new Color(col.r, col.g, col.b, 1 - s * s);
                yield return null;
            }
            Destroy(g.gameObject);
        }

        /// <summary>베기 자국의 기본 모양(사선 세 줄). 에디터가 이것으로 Slash 프리팹을 굽는다.</summary>
        public static List<Image> BuildSlash(Transform g)
        {
            var lines = new List<Image>();
            for (int i = -1; i <= 1; i++)
            {
                var l = Ui.Box(g, -90, i * 26 - 4, 180, 8, Color.white, "Line"); l.rectTransform.localRotation = Quaternion.Euler(0, 0, 35); lines.Add(l);
            }
            return lines;
        }

        /// <summary>캐릭터 앞에 세우는 방어막. 부서지면 조각이 흩어진다.</summary>
        IEnumerator Shield(int side, bool broken)
        {
            float dir = side == 0 ? 1 : -1, h = figureH[side] * 0.95f, cx = FigureX[side] + dir * 95, top = FloorY - 8 - h;
            var g = Ui.Rect(root, "Guard", cx - 20, top, 40, h); Ui.Transient(g); var col = new Color(0.62f, 0.86f, 1f, 0.8f);
            var parts = new List<Image>();
            for (int i = 0; i < 4; i++)
            {
                if (Ui.S.guardPiece != null) { var pc = Ui.Place(Ui.S.guardPiece, g, "Piece", 0, i * h / 4, 40, h / 4 - 3).GetComponent<Image>(); col = pc.color; parts.Add(pc); }
                else parts.Add(Ui.Round(g, 0, i * h / 4, 40, h / 4 - 3, col));
            }
            for (float s = 0; s < 1; s += Time.deltaTime * speed / (broken ? 0.6f : 0.45f))
            {
                for (int i = 0; i < 4; i++)
                {
                    var rt = parts[i].rectTransform; float k = broken ? Mathf.Clamp01((s - 0.3f) / 0.7f) : 0;
                    rt.anchoredPosition = new Vector2(20 + dir * (k * 120 + i * k * 30), -(i * h / 4 + h / 8) - k * k * 160 * (i % 2 == 0 ? 1 : 0.4f));
                    rt.localRotation = Quaternion.Euler(0, 0, k * (i % 2 == 0 ? 160 : -120));
                    parts[i].color = new Color(broken && s > 0.3f ? 1 : col.r, broken && s > 0.3f ? 0.55f : col.g, broken && s > 0.3f ? 0.45f : col.b, col.a * (broken ? 1 - k : s < 0.6f ? 1 : (1 - s) / 0.4f));
                }
                yield return null;
            }
            Destroy(g.gameObject);
        }

        readonly Vector3[] figureScale = new Vector3[2];
        /// <summary>캐릭터의 몸짓. 공격은 뛰어들어 휘두르고, 막기는 몸을 굳히고, 방어 실패는 휘청이고, 직접 맞으면 크게 밀려난다.</summary>
        BattleStage3D Stage3D { get { return frame != null && frame.stage3D != null ? frame.stage3D : null; } }

        void Act(int side, Pose pose)
        {
            if (Stage3D != null) { Stage3D.speed = speed; Stage3D.Act(side, (BattleStage3D.Pose)(int)pose); }
            if (figureMove[side] != null) StopCoroutine(figureMove[side]);
            if (figureScale[side] == Vector3.zero) figureScale[side] = figures[side].localScale;
            if (pose == Pose.Guard || pose == Pose.Break) StartCoroutine(Shield(side, pose == Pose.Break));
            figureMove[side] = StartCoroutine(PoseMotion(side, pose));
        }
        IEnumerator PoseMotion(int side, Pose pose)
        {
            var f = figures[side]; var arm = Figure.ArmOf(f); var home = new Vector2(FigureX[side], -(FloorY - 8)); float dir = side == 0 ? 1 : -1;
            var baseScale = figureScale[side]; float dur = pose == Pose.Attack ? 0.55f : pose == Pose.Guard ? 0.4f : 0.65f;
            for (float s = 0; s < 1; s += Time.deltaTime * speed / dur)
            {
                float x = 0, rot = 0, armRot = 0, squash = 1;
                switch (pose)
                {
                    case Pose.Attack: // 움츠렸다가 뛰어들며 휘두르고 돌아온다
                        if (s < 0.3f) { float k = s / 0.3f; x = -25 * k; rot = 8 * k; armRot = 75 * k; }
                        else if (s < 0.55f) { float k = (s - 0.3f) / 0.25f; x = -25 + 215 * k; rot = 8 - 22 * k; armRot = 75 - 175 * k; }
                        else { float k = (s - 0.55f) / 0.45f; x = 190 * (1 - k); rot = -14 * (1 - k); armRot = -100 * (1 - k); }
                        break;
                    case Pose.Guard: // 무기를 앞으로 들어 막고 조금 밀린다
                        { float a = Mathf.Sin(s * Mathf.PI); x = -22 * a; rot = 5 * a; armRot = -55 * a; squash = 1 - 0.04f * a; }
                        break;
                    case Pose.Break: // 막다가 무너져 휘청인다
                        { float a = Mathf.Sin(s * Mathf.PI); float k = Mathf.Clamp01((s - 0.3f) / 0.7f); x = s < 0.3f ? -15 * s / 0.3f : -15 - 60 * Mathf.Sin(k * Mathf.PI); rot = s < 0.3f ? 4 : 4 + 14 * Mathf.Sin(k * Mathf.PI * 3) * (1 - k); armRot = s < 0.3f ? -55 : -55 + 140 * Mathf.Sin(k * Mathf.PI); squash = 1 - 0.05f * a; }
                        break;
                    default: // 몸으로 맞는다
                        { float a = Mathf.Sin(s * Mathf.PI); x = -95 * a + Mathf.Sin(s * 50) * 7 * (1 - s); rot = 20 * a; armRot = 60 * a; squash = 1 - 0.1f * a; }
                        break;
                }
                f.anchoredPosition = home + new Vector2(dir * x, 0); f.localRotation = Quaternion.Euler(0, 0, rot);
                f.localScale = new Vector3(baseScale.x, baseScale.y * squash, 1);
                if (arm != null) arm.localRotation = Quaternion.Euler(0, 0, armRot);
                yield return null;
            }
            f.anchoredPosition = home; f.localRotation = Quaternion.identity; f.localScale = baseScale;
            if (arm != null) arm.localRotation = Quaternion.identity;
        }

        void Float(int side, int slot, string s, Color c)
        {
            if (slot < 0) return;
            var p = SlotPos(side, slot);
            FloatAt(p.x + Ui.CardW / 2, p.y + 105, s, c, 46);
        }

        void FloatAt(float cx, float cy, string s, Color c, int size)
        {
            Text t;
            if (Ui.S.floatText != null)
            {
                t = Ui.Place(Ui.S.floatText, root, "Float", cx - 130, cy - 45, 260, 90).GetComponent<Text>();
                t.text = s; t.fontSize = size; t.color = c;
            }
            else
            {
                t = Ui.Label(root, cx - 130, cy - 45, 260, 90, s, size, c, TextAnchor.MiddleCenter, true);
                Ui.Get<Outline>(t).effectDistance = new Vector2(3, -3);
            }
            Ui.Transient(t);
            StartCoroutine(FloatUp(t));
        }
        IEnumerator FloatUp(Text t)
        {
            var from = t.rectTransform.anchoredPosition;
            for (float s = 0; s < 1; s += Time.deltaTime * speed / 0.7f) { t.rectTransform.anchoredPosition = from + Vector2.up * 60 * s; yield return null; }
            Destroy(t.gameObject);
        }
    }
}
