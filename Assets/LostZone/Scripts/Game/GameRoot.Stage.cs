using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LostZone.Core;
using UnityEngine;

namespace LostZone.Game
{
    public partial class GameRoot
    {
        string mapMessage = "";

        static string NodeName(NodeType t)
        {
            switch (t)
            {
                case NodeType.Start: return "입구";
                case NodeType.Battle: return "전투";
                case NodeType.Elite: return "강적";
                case NodeType.Event: return "이벤트";
                case NodeType.Shop: return "상점";
                case NodeType.Camp: return "화톳불";
                case NodeType.Altar: return "강화제단";
                case NodeType.Burrow: return "개구멍";
                default: return "보스";
            }
        }
        static Color NodeColor(NodeType t)
        {
            switch (t)
            {
                case NodeType.Battle: return Ui.Hex(0x7a4a3a);
                case NodeType.Elite: return Ui.Hex(0xa32e3e);
                case NodeType.Event: return Ui.Hex(0x5a4a8a);
                case NodeType.Shop: return Ui.Hex(0x8a7430);
                case NodeType.Camp: return Ui.Hex(0xb0622a);
                case NodeType.Altar: return Ui.Hex(0x2f7f9a);
                case NodeType.Burrow: return Ui.Hex(0x2f8a5a);
                case NodeType.Boss: return Ui.Hex(0xd0203a);
                default: return Ui.PanelHi;
            }
        }

        // ---------- 맵 ----------
        const float MapStep = 290, MapTop = 92, MapH = 790;

        /// <summary>가로로 넘겨 보는 지도. 금색 길은 지금 바로 갈 수 있는 곳, 회색 길은 되돌아가야 갈 수 있는 곳이다.</summary>
        public void ShowMap(string message)
        {
            if (message != "") mapMessage = message;
            Fight = null;
            var p = NewScreen("Map"); var m = Run.map; TopBar(p, StageName(Run.stage));
            Ui.Box(p, -400, 76, 2720, 1004, Ui.Hex(0x161a24));
            // 본 곳의 한 줄 뒤까지만 넓힌다. 맵의 끝이 어디인지는 알 수 없다.
            int last = m.nodes.Where(n => n.seen).Max(n => n.row); float width = Mathf.Max(1920, 250 + (last + 1) * MapStep);
            var map = Scroll(p, "map", 0, MapTop, 1920, MapH, width, true);
            Vector2 Pos(MapNode n) { return new Vector2(170 + n.row * MapStep, 70 + (n.col + 0.5f) * (MapH - 85) / m.cols); }

            // 깊이가 한 칸 늘 때마다 바탕이 조금씩 붉어진다.
            for (int r = 0; 25 + r * MapStep < width; r++)
            {
                float k = Mathf.Clamp01(r / 10f); bool on = r == m.Current.row;
                Ui.Box(map, 25 + r * MapStep, 0, MapStep - 6, MapH, Color.Lerp(Ui.Hex(0x1c2230), Ui.Hex(0x3a1a22), k), "Depth");
                Ui.Label(map, 25 + r * MapStep, 8, MapStep - 6, 42, r == 0 ? "입구" : "깊이 " + r, 22, on ? Ui.Gold : Ui.Dim, TextAnchor.MiddleCenter, on);
            }

            void Road(MapNode a, MapNode b, float w, Color c) { Ui.Line(map, Pos(a), Pos(b), w, c); }
            foreach (var n in m.nodes.Where(x => x.visited))
                foreach (var i in n.next)
                {
                    var b = m.nodes[i]; if (!b.seen || n.id == m.current && !b.visited) continue;
                    Road(n, b, b.visited ? 9 : 4, b.visited ? Ui.Hex(0x8a93a8) : Ui.Hex(0x4a5266));
                }
            foreach (var i in m.Current.next) if (!m.nodes[i].visited) { Road(m.Current, m.nodes[i], 16, Ui.Hex(0x4a3a18)); Road(m.Current, m.nodes[i], 8, Ui.Gold); }

            foreach (var n in m.nodes.Where(x => x.seen))
            {
                var at = Pos(n); int id = n.id;
                bool here = id == m.current, can = !here && (n.visited || Entrance(n) >= 0), fresh = can && !n.visited, near = fresh && m.Current.next.Contains(id);
                float s = n.type == NodeType.Boss ? 110 : near || here ? 84 : 76;
                if (near) StartCoroutine(Pulse(Ui.Disc(map, at.x, at.y, s + 26, new Color(0.94f, 0.78f, 0.37f, 0.5f)).transform));
                if (here || fresh) Ui.Disc(map, at.x, at.y, s + 12, here ? Color.white : near ? Ui.Gold : Ui.Hex(0x9aa3b5));
                var col = NodeColor(n.type);
                if (n.visited && !here && n.type != NodeType.Burrow) col = Color.Lerp(col, Ui.Bg, 0.7f);
                var b = Ui.Button(map, at.x - s / 2, at.y - s / 2, s, s, "", can ? () => MoveTo(id) : (Action)null, col, can || here); b.name = "Node " + id;
                var img = (UnityEngine.UI.Image)b.targetGraphic; img.sprite = Ui.Circle; img.type = UnityEngine.UI.Image.Type.Simple;
                NodeIcon(map, at.x, at.y, s * 0.56f, n.type);
                if (n.visited && !here) Ui.Disc(map, at.x, at.y, s, new Color(0.08f, 0.09f, 0.13f, 0.6f));
                Ui.Label(map, at.x - 130, at.y + s / 2 + 5, 260, 30, here ? "현재 위치" : NodeName(n.type), here || near ? 24 : 21, here ? Color.white : near ? Ui.Gold : Ui.Dim, TextAnchor.MiddleCenter, here || near);
                // 들어가기 전에 나올 재료 계열을 알려 준다.
                if (n.enemy != null && !n.visited)
                    for (int k = 0; k < n.enemy.lines.Length; k++) Glyph(map, at.x + s / 2 + 28, at.y + (k - (n.enemy.lines.Length - 1) / 2f) * 36, 32, "m" + Mats.Id(n.enemy.lines[k], 0));
                if (here) Figure.Trainer(map, at.x - s / 2 - 34, at.y + s / 2, 96, Look(Run.character), false);
            }

            float goal = Mathf.Clamp(Pos(m.Current).x - 700, 0, width - 1920);
            StartCoroutine(GlideMap(map, goal));

            Ui.Box(p, 0, 910, 1920, 170, Ui.Panel);
            Ui.Label(p, 50, 915, 1000, 160, mapMessage, 26);
            Ui.Box(p, 1080, 962, 50, 8, Ui.Gold); Ui.Label(p, 1145, 944, 260, 44, "바로 갈 수 있다", 21, Ui.Dim);
            Ui.Box(p, 1080, 1014, 50, 5, Ui.Hex(0x8a93a8)); Ui.Label(p, 1145, 994, 260, 44, "되돌아가서 간다", 21, Ui.Dim);
            if (m.Current.type == NodeType.Burrow) Ui.Button(p, 1420, 940, 450, 110, "개구멍으로 탈출", () => FinishRun(true, false, "탈출했다"), NodeColor(NodeType.Burrow), true, 34).name = "Escape";
            else if (width > 1925) Ui.Button(p, 1590, 955, 280, 80, "내 위치로", () => StartCoroutine(GlideMap(map, goal)), null, true, 26).name = "Find me";
        }

        IEnumerator GlideMap(RectTransform map, float goal)
        {
            scrolls.TryGetValue("map", out float from);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.35f) { if (map == null) yield break; ScrollTo(map, "map", Mathf.Lerp(from, goal, t * t * (3 - 2 * t)), true); yield return null; }
            if (map != null) ScrollTo(map, "map", goal, true);
        }
        static IEnumerator Pulse(Transform t) { while (t != null) { t.localScale = Vector3.one * (1 + 0.07f * Mathf.Sin(Time.unscaledTime * 4)); yield return null; } }

        void NodeIcon(Transform p, float cx, float cy, float s, NodeType t)
        {
            var light = Ui.Hex(0xf0ece2); var dark = Ui.Hex(0x1a1f2b);
            void Bar(float dx, float dy, float w, float h, Color c, float rot) { Ui.Box(p, cx + dx * s - w * s / 2, cy + dy * s - h * s / 2, w * s, h * s, c, "Icon").rectTransform.localRotation = Quaternion.Euler(0, 0, rot); }
            switch (t)
            {
                case NodeType.Battle: foreach (int a in new[] { 45, -45 }) { Bar(0, 0, 0.13f, 1.1f, light, a); Bar(a > 0 ? 0.25f : -0.25f, 0.25f, 0.42f, 0.11f, Ui.Gold, a); } break;
                case NodeType.Elite: case NodeType.Boss:
                    Ui.Disc(p, cx, cy - s * 0.08f, s * 0.86f, light); Bar(0, 0.34f, 0.44f, 0.3f, light, 0);
                    foreach (int d in new[] { -1, 1 }) { Ui.Disc(p, cx + d * s * 0.18f, cy - s * 0.06f, s * 0.24f, dark); Bar(d * 0.08f, 0.4f, 0.05f, 0.18f, dark, 0); }
                    if (t == NodeType.Boss) for (int d = -1; d <= 1; d++) Bar(d * 0.27f, -0.56f, 0.24f, 0.24f, Ui.Gold, 45);
                    break;
                case NodeType.Event: Ui.Label(p, cx - s, cy - s, s * 2, s * 2, "?", Mathf.RoundToInt(s * 1.1f), light, TextAnchor.MiddleCenter, true); break;
                case NodeType.Shop: DockIcon(p, cx, cy, s, "상점"); break;
                case NodeType.Camp: foreach (int a in new[] { 15, -15 }) Bar(0, 0.4f, 0.9f, 0.13f, Ui.Hex(0x5a3a20), a); Ui.Disc(p, cx, cy + s * 0.08f, s * 0.6f, Ui.Hex(0xe8862e)); Bar(0, -0.16f, 0.4f, 0.4f, Ui.Hex(0xe8862e), 45); Ui.Disc(p, cx, cy + s * 0.14f, s * 0.32f, Ui.Gold); break;
                case NodeType.Altar: Bar(0, 0.4f, 0.8f, 0.2f, light, 0); Bar(0, -0.12f, 0.48f, 0.48f, Ui.Hex(0x8fe8f8), 45); break;
                case NodeType.Burrow: Ui.Disc(p, cx, cy, s, Ui.Hex(0x123a26)); Ui.Disc(p, cx, cy + s * 0.08f, s * 0.7f, Color.black); break;
                default: Bar(0, 0, 0.62f, 0.9f, light, 0); Bar(0, 0.06f, 0.42f, 0.78f, dark, 0); break;
            }
        }

        /// <summary>미방문 노드로 들어갈 수 있는 방문한 노드. 후퇴가 공짜이므로 한 번에 이어서 이동시킨다.</summary>
        int Entrance(MapNode n)
        {
            if (Run.map.Current.next.Contains(n.id)) return Run.map.current;
            int k = n.prev.FindIndex(i => Run.map.nodes[i].visited);
            return k >= 0 ? n.prev[k] : -1;
        }

        public void MoveTo(int id)
        {
            var target = Run.map.nodes[id];
            if (!target.visited && Entrance(target) != Run.map.current) Run.map.Move(Entrance(target));
            bool first = Run.map.Move(id);
            var n = Run.map.Current;
            if (!first) { ShowMap(n.type == NodeType.Burrow ? "개구멍 앞이다." : "이미 지나온 곳이다. 아무 일도 일어나지 않는다."); return; }
            switch (n.type)
            {
                case NodeType.Battle: case NodeType.Elite: case NodeType.Boss: StartBattle(n.enemy); break;
                case NodeType.Event: ShowEvent(Run.rng.Pick(GameEvents.All())); break;
                case NodeType.Shop: ShowShop(Run.RollShop()); break;
                case NodeType.Camp: ShowCamp(false, ""); break;
                case NodeType.Altar: ShowAltar(); break;
                case NodeType.Burrow: ShowMap("개구멍을 찾았다. 지금 나가면 얻은 것을 모두 지킨다. 더 탐색하다가 돌아와도 된다."); break;
                default: ShowMap(""); break;
            }
        }

        // ---------- 전투 보상 ----------
        class LootState { public Reward r; public EnemyTier tier; public bool crystals, gold, orbs, mats, notes, blueprint; public List<EquipDef> equips; }

        void ShowReward(EnemyDef enemy)
        {
            var r = Run.RollReward(enemy);
            Run.exp += r.exp; // 경험치만 자동. 나머지는 직접 집는다.
            ShowLoot(new LootState { r = r, tier = enemy.tier, crystals = r.crystals > 0, gold = r.gold > 0, orbs = r.orbs > 0, mats = Mats.Total(r.mats) > 0, notes = r.notes > 0, blueprint = r.blueprint != null, equips = r.equips.ToList() });
        }

        /// <summary>전리품 목록. 항목을 누르면 집는다. 카드는 전리품이 아니라 다음 화면의 카드 상점에서 산다.</summary>
        void ShowLoot(LootState s)
        {
            loot = s;
            var p = NewScreen("Reward");
            TopBar(p, "승리", false);
            Ui.Round(p, 560, 130, 800, 720, Ui.Panel);
            Ui.Round(p, 660, 100, 600, 80, Ui.Hex(0x8a5a2a));
            Ui.Label(p, 660, 100, 600, 80, "전리품", 40, null, TextAnchor.MiddleCenter, true);
            Ui.Label(p, 580, 190, 760, 40, Names.Tier(s.tier) + " 처치   경험치 +" + s.r.exp, 22, Ui.Dim, TextAnchor.MiddleCenter);
            int rows = (s.crystals ? 1 : 0) + (s.gold ? 1 : 0) + (s.orbs ? 1 : 0) + (s.mats ? 1 : 0) + (s.notes ? 1 : 0) + (s.blueprint ? 1 : 0) + s.equips.Count;
            float y = 5, step = 98, h = step - 10; var t = Scroll(p, "reward", 590, 240, 740, 595, rows * step);
            void Row(string id, Color icon, bool disc, string text, Action take)
            {
                Ui.Button(t, 10, y, 720, h, "", take, Ui.PanelHi).name = "Loot " + id;
                if (disc) Ui.Disc(t, 62, y + h / 2, 48, icon); else Ui.Round(t, 40, y + 12, 44, h - 24, icon);
                Ui.Label(t, 120, y, 590, h, text, 25);
                y += step;
            }
            if (s.crystals) Row("crystal", Crystal, true, "크리스탈 " + s.r.crystals + "   " + Ui.Tag(Ui.Gold, "첫 처치 보상"), () => { TakeLoot(s, "crystal"); ShowLoot(s); });
            if (s.gold) Row("gold", Ui.Gold, true, "골드 " + s.r.gold, () => { TakeLoot(s, "gold"); ShowLoot(s); });
            if (s.orbs) Row("orb", Ui.Orb, true, "경험치 구슬 " + s.r.orbs + "개", () => { TakeLoot(s, "orb"); ShowLoot(s); });
            if (s.blueprint) { var b = Data.Equip(s.r.blueprint); Row("blueprint", Ui.Hex(0x4a7fd0), false, "설계도: " + Ui.Rank(b.star) + " <b>" + b.name + "</b>\n<size=17>" + Ui.Tag(Ui.Dim, "거점으로 가져가 연구하면 만들 수 있다") + "</size>", () => { TakeLoot(s, "blueprint"); ShowLoot(s); }); }
            if (s.notes) Row("notes", Ui.Hex(0xd8d2b0), false, "연구 자료 " + s.r.notes + "개", () => { TakeLoot(s, "notes"); ShowLoot(s); });
            if (s.mats) Row("mats", Ui.Hex(0x9a7a5a), true, "<size=21>" + MatText(s.r.mats) + "</size>", () => { TakeLoot(s, "mats"); ShowLoot(s); });
            foreach (var e0 in s.equips)
            {
                var e = e0;
                Row("equip", Ui.Hex(0x9aa3b5), false, Ui.Rank(e.star) + " <b>" + e.name + "</b>   " + Ui.Tag(Ui.Dim, Names.Slots[(int)e.slot]) + "\n<size=17>" + e.Describe().Replace("\n", "   ") + "</size>", () => { Run.loot.Add(e); s.equips.Remove(e); ShowLoot(s); });
            }
            bool items = rows > 0, left = rows > 0;
            if (items) Ui.Button(p, 1430, 650, 400, 90, "모두 챙긴다", () => { foreach (var k in new[] { "crystal", "gold", "orb", "mats", "notes", "blueprint" }) TakeLoot(s, k); Run.loot.AddRange(s.equips); s.equips.Clear(); ShowLoot(s); }, Ui.Primary, true, 28).name = "Take all";
            if (!left) Ui.Label(p, 600, 245, 720, 100, "모두 챙겼다.", 26, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Button(p, 1430, 760, 400, 90, s.tier == EnemyTier.Boss ? (left ? "두고 탈출한다" : "탈출한다") : left ? "두고 카드 상점으로" : "카드 상점으로", () =>
            {
                if (s.tier == EnemyTier.Boss) FinishRun(true, true, "보스를 쓰러뜨렸다"); else ShowCardShop();
            }, left ? Ui.PanelHi : Ui.Primary, true, 28).name = "Proceed";
        }

        void TakeLoot(LootState s, string kind)
        {
            switch (kind)
            {
                case "crystal": if (s.crystals) Run.crystals += s.r.crystals; s.crystals = false; break;
                case "gold": if (s.gold) Run.gold += s.r.gold; s.gold = false; break;
                case "orb": if (s.orbs) Run.orbs += s.r.orbs; s.orbs = false; break;
                case "mats": if (s.mats) Mats.Add(Run.mats, s.r.mats); s.mats = false; break;
                case "notes": if (s.notes) Run.notes += s.r.notes; s.notes = false; break;
                case "blueprint": if (s.blueprint) Run.blueprints.Add(s.r.blueprint); s.blueprint = false; break;
            }
        }

        // ---------- 전투 후 카드 상점 ----------
        CardInstance sellPick;
        /// <summary>전투가 끝날 때마다 들른다. 그 판의 골드로 카드를 사고, 팔고, 다시 뽑고, 상점 등급을 올린다. 동결한 카드는 다음 상점에도 남는다.</summary>
        public void ShowCardShop() { sellPick = null; Run.OpenShop(); DrawCardShop(""); }
        void DrawCardShop(string msg)
        {
            var p = NewScreen("CardShop");
            TopBar(p, "카드 상점", false);
            var t = Run.T.shop;
            Ui.Round(p, 60, 96, 1800, 84, Ui.Panel);
            Ui.Label(p, 90, 96, 560, 84, "상점 등급 " + Ui.Tag(Ui.Gold, Run.shopTier + "/" + (t.upgrade.Length + 1)) + "  <size=19>" + Ui.Tag(Ui.Dim, Run.shopTier + "성 이하 카드가 나온다") + "</size>", 28, null, TextAnchor.MiddleLeft, true);
            bool top = Run.shopTier > t.upgrade.Length;
            Ui.Button(p, 660, 108, 420, 60, top ? "최고 등급" : "등급 올리기 (골드 " + Run.UpgradeCost + ")", () => { Run.UpgradeShop(); DrawCardShop("상점 등급 " + Run.shopTier + " 달성"); }, Ui.Hex(0x7a5a2a), !top && Run.CanUpgradeShop, 24).name = "Shop upgrade";
            string re = Run.rerolls > 0 ? "다시 뽑기 (무료 " + Run.rerolls + "회)" : "다시 뽑기 (골드 " + t.reroll + ")";
            Ui.Button(p, 1100, 108, 380, 60, re, () => { Run.RerollShop(); DrawCardShop(""); }, Ui.Hex(0x5a4a8a), Run.rerolls > 0 || Run.gold >= t.reroll, 24).name = "Shop reroll";
            Ui.Label(p, 1500, 96, 340, 84, "<size=18>" + Ui.Tag(Ui.Dim, "등급 올리기는 전투를 마칠 때마다 " + t.discount + "골드씩 싸진다") + "</size>", 18, null, TextAnchor.MiddleLeft);
            if (msg != "") Ui.Label(p, 60, 182, 1800, 36, msg, 22, Ui.Good, TextAnchor.MiddleCenter);

            // 진열: 카드 + 구매 + 동결
            var l = Run.offers; float x0 = 960 - (l.Count * 280 - 40) / 2f;
            for (int i = 0; i < l.Count; i++)
            {
                var o = l[i]; float x = x0 + i * 280;
                Ui.Card(p, x, 225, Ui.Preview(o.card, Run), false, o.frozen);
                if (o.frozen) Ui.Label(p, x, 200, Ui.CardW, 26, Ui.Tag(Ui.Accent, "동결됨"), 20, null, TextAnchor.MiddleCenter, true);
                Ui.Button(p, x, 520, Ui.CardW, 56, "구매 (골드 " + t.buy + ")", () => { if (Run.BuyOffer(o)) DrawCardShop("샀다: " + o.card.name); }, Ui.Primary, Run.gold >= t.buy, 22).name = "Shop buy";
                Ui.Button(p, x, 582, Ui.CardW, 46, o.frozen ? "동결 풀기" : "동결", () => { Run.ToggleFreeze(o); DrawCardShop(""); }, o.frozen ? Ui.Accent : Ui.PanelHi, true, 20).name = "Shop freeze";
            }
            if (l.Count == 0) Ui.Label(p, 60, 300, 1800, 60, "진열된 카드가 없다", 26, Ui.Dim, TextAnchor.MiddleCenter);

            // 판매: 덱에서 고른 뒤 판다
            Ui.Label(p, 60, 640, 1200, 40, "덱 " + Run.Usable.Count() + "/" + Run.T.deckMax + (Run.waiting.Count > 0 ? ", 대기 " + Run.waiting.Count : "") + "   <size=19>" + Ui.Tag(Ui.Dim, "카드를 고른 뒤 팔면 골드 " + t.sell + "를 받는다") + "</size>", 24);
            CardList(p, 60, 685, Run.AllCards.ToList(), c => { sellPick = c; DrawCardShop("팔 카드: " + c.def.name); }, 560, 370, "shopdeck");
            Ui.Button(p, 1260, 700, 600, 80, sellPick == null ? "팔 카드를 고른다" : "판매: " + sellPick.def.name + " (+" + t.sell + ")", () => { var c = sellPick; sellPick = null; if (Run.SellCard(c)) DrawCardShop("팔았다: " + c.def.name); else DrawCardShop("마지막 카드는 팔 수 없다."); }, Ui.Hex(0x9a4a32), sellPick != null, 24).name = "Shop sell";
            Ui.Button(p, 1460, 950, 400, 90, "떠난다", () => ShowMap("카드 상점을 떠났다."), Ui.Primary, true, 28).name = "Shop leave";
        }

        // ---------- 화톳불 ----------
        void ShowCamp(bool rested, string msg)
        {
            var p = NewScreen("Camp");
            TopBar(p, "화톳불");
            int dead = Run.deck.Count(c => c.destroyed), hurt = Run.Usable.Count(c => c.missing > 0);
            Ui.Label(p, 60, 85, 1800, 50, msg != "" ? msg : "불 앞에서 한 번 쉴 수 있다.", 24, msg != "" ? Ui.Good : Ui.Dim);
            Ui.Button(p, 60, 145, 1400, 120, rested ? "휴식 완료" : "휴식\n<size=20>모든 카드 회복 (파괴 " + dead + "장, 손상 " + hurt + "장)</size>",
                () => { int n = Run.Rest(); ShowCamp(true, "푹 쉬었다. 모든 카드가 회복됐다. 본체의 상처는 그대로다." + (n > 0 ? " 되살아난 카드 " + n + "장." : "")); }, Ui.Primary, !rested, 32).name = "Camp rest";
            Ui.Button(p, 1480, 145, 380, 120, "떠난다", () => ShowMap("화톳불을 뒤로했다."), rested ? Ui.Hex(0x9a4a32) : Ui.PanelHi, true, 32);
            Ui.Label(p, 60, 285, 860, 40, "덱 " + Run.Usable.Count() + "/" + Run.T.deckMax, 22);
            CardList(p, 60, 330, Run.Usable.ToList(), null);

            // 불 앞에 앉은 캐릭터 (플레이스홀더)
            Ui.Disc(p, 1500, 800, 560, new Color(0.9f, 0.45f, 0.15f, 0.10f)); Ui.Disc(p, 1500, 830, 340, new Color(0.9f, 0.45f, 0.15f, 0.14f));
            Figure.Trainer(p, 1230, 960, 380, Look(Run.character));
            foreach (int a in new[] { 12, -12 }) Ui.Box(p, 1410, 930, 180, 24, Ui.Hex(0x6a4a30), "Log").rectTransform.localRotation = Quaternion.Euler(0, 0, a);
            Ui.Disc(p, 1500, 880, 120, Ui.Hex(0xc8502a)); Ui.Disc(p, 1500, 850, 84, Ui.Hex(0xe8862e)); Ui.Disc(p, 1500, 835, 46, Ui.Gold);
        }

        // ---------- 강화제단 ----------
        void ShowAltar()
        {
            var p = NewScreen("Altar");
            TopBar(p, "강화제단");
            Ui.Label(p, 60, 85, 1400, 50, "강화할 카드 한 장을 고른다. 위력 +" + Run.T.upgradePower + ", 내구도 +" + Run.T.upgradeDurability + ", 효과 +1", 24, Ui.Dim);
            Ui.Button(p, 1480, 90, 380, 70, "강화하지 않고 떠난다", () => ShowMap("강화제단을 지나쳤다."), null, true, 24);
            CardList(p, 60, 180, Run.Usable.ToList(), c => { Run.UseAltar(c); ShowMap("강화 완료: " + c.def.name); }, 560, 850);
            // 제단 (플레이스홀더)
            Ui.Disc(p, 1530, 560, 560, new Color(0.2f, 0.7f, 0.85f, 0.08f)); Ui.Disc(p, 1530, 540, 340, new Color(0.2f, 0.7f, 0.85f, 0.12f));
            Ui.Round(p, 1350, 760, 360, 70, Ui.Hex(0x3a4050)); Ui.Round(p, 1400, 640, 260, 130, Ui.Hex(0x4a5266));
            var gem = Ui.Box(p, 1465, 455, 130, 130, Ui.Hex(0x5fd0e8), "Gem"); gem.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Figure.Trainer(p, 1250, 850, 300, Look(Run.character));
        }

        void PickCard(string title, IEnumerable<CardInstance> cards, Action<CardInstance> onPick, Action onCancel)
        {
            var p = NewScreen("Pick");
            TopBar(p, title);
            Ui.Button(p, 1560, 100, 300, 56, "취소", onCancel);
            CardList(p, 60, 180, cards.ToList(), onPick, 800, 850);
        }

        // ---------- 상점 ----------
        void ShowShop(List<ShopItem> items)
        {
            var p = NewScreen("Shop");
            TopBar(p, "상점");
            var cards = items.Where(i => i.card != null).ToList();
            for (int i = 0; i < cards.Count; i++)
            {
                var it = cards[i]; float x = 100 + i * 250;
                if (it.sold) { Ui.Box(p, x, 140, Ui.CardW, Ui.CardH, Ui.Panel); Ui.Label(p, x, 140, Ui.CardW, Ui.CardH, "판매됨", 24, Ui.Dim, TextAnchor.MiddleCenter); continue; }
                Ui.Card(p, x, 140, Ui.Preview(it.card, Run));
                Ui.Button(p, x, 430, Ui.CardW, 56, "골드 " + it.price, () => { Run.Buy(it); ShowShop(items); }, Ui.Primary, Run.gold >= it.price);
            }
            int k = 0;
            foreach (var it0 in items.Where(i => i.card == null))
            {
                var it = it0;
                Ui.Button(p, 1160, 140 + k * 135, 700, 120, it.sold ? "판매됨" : "<b>" + MatName(it.mat) + "</b>  " + it.count + "개     " + Ui.Tag(Ui.Dim, Mats.GradeName(it.mat) + " 재료, " + Mats.Lines[it.mat / Mats.Grades]) + "\n" + Ui.Tag(Ui.Gold, "골드 " + it.price),
                    () => { Run.Buy(it); ShowShop(items); }, Ui.Panel, !it.sold && Run.gold >= it.price, 24, TextAnchor.MiddleLeft).name = "Shop mat";
                k++;
            }
            bool canRepair = Run.gold >= Run.T.repairPrice && Run.Usable.Any(c => c.missing > 0);
            Ui.Button(p, 100, 560, 720, 80, "카드 한 장 완전 수리 (골드 " + Run.T.repairPrice + ")", () => PickCard("수리할 카드", Run.Usable.Where(c => c.missing > 0), c => { Run.gold -= Run.T.repairPrice; c.missing = 0; ShowShop(items); }, () => ShowShop(items)), null, canRepair);
            Ui.Label(p, 100, 650, 900, 40, "파괴된 카드는 수리할 수 없다. 화톳불에서 휴식해야 돌아온다.", 20, Ui.Dim);
            Ui.Button(p, 1460, 820, 400, 80, "떠난다", () => ShowMap("상점을 떠났다."), Ui.Hex(0x9a4a32), true, 28);
        }

        // ---------- 이벤트 ----------
        void ShowEvent(GameEvent e)
        {
            curEvent = e;
            var p = NewScreen("Event");
            TopBar(p, "이벤트");
            Ui.Label(p, 260, 150, 1400, 80, e.title, 44, null, TextAnchor.MiddleCenter, true);
            Ui.Label(p, 260, 250, 1400, 180, e.body, 28, null, TextAnchor.MiddleCenter);
            for (int i = 0; i < e.choices.Count; i++)
            {
                var c = e.choices[i];
                Ui.Button(p, 460, 480 + i * 110, 1000, 90, c.label, () => ShowEventResult(e.title, c.apply(Run)), Ui.PanelHi, c.available(Run), 26);
            }
        }
        void ShowEventResult(string title, string result)
        {
            var p = NewScreen("EventResult");
            TopBar(p, "이벤트");
            Ui.Label(p, 260, 150, 1400, 80, title, 44, null, TextAnchor.MiddleCenter, true);
            Ui.Label(p, 260, 280, 1400, 200, result, 30, Ui.Gold, TextAnchor.MiddleCenter);
            Ui.Button(p, 760, 540, 400, 80, "계속", () => ShowMap(result.Replace("\n", " ")), Ui.Primary, true, 28);
        }
    }
}
