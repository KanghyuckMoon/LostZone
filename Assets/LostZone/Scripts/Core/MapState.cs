using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    public enum NodeType { Start, Battle, Elite, Event, Shop, Camp, Altar, Burrow, Boss }

    public class MapNode
    {
        public int id, row, col;
        public NodeType type;
        public EnemyTier tier;
        /// <summary>싸울 적. 들어가기 전에 재료 계열을 보여 주려고 미리 정한다.</summary>
        public EnemyDef enemy;
        public List<int> next = new List<int>(), prev = new List<int>();
        public bool visited, seen;
    }

    /// <summary>분기형 맵. 앞으로는 연결된 노드, 뒤로는 방문한 노드로만 이동한다.</summary>
    public class MapState
    {
        public readonly List<MapNode> nodes = new List<MapNode>();
        public int rows, cols, current;
        public MapNode Current { get { return nodes[current]; } }

        public static bool Fights(MapNode n) { return n.type == NodeType.Battle || n.type == NodeType.Elite; }
        List<MapNode> Row(int r) { return nodes.Where(n => n.row == r).ToList(); }
        MapNode At(int r, int c) { return nodes.Find(n => n.row == r && n.col == c); }
        MapNode Add(int r, int c, NodeType t)
        {
            var n = new MapNode { id = nodes.Count, row = r, col = c, type = t };
            nodes.Add(n); return n;
        }
        static void Link(MapNode a, MapNode b)
        {
            if (!a.next.Contains(b.id)) { a.next.Add(b.id); b.prev.Add(a.id); }
        }

        public static MapState Generate(GameTuning t, Rng rng)
        {
            for (int i = 0; i < 200; i++) { var m = TryGenerate(t, rng); if (m.Valid()) return m; }
            throw new Exception("맵 생성 실패: 맵 수치를 확인하세요.");
        }

        static MapState TryGenerate(GameTuning t, Rng rng)
        {
            var m = new MapState { rows = t.mapRows, cols = t.mapColumns };
            var start = m.Add(0, t.mapColumns / 2, NodeType.Start);
            var edges = new HashSet<(int r, int a, int b)>();
            for (int p = 0; p < t.mapPaths; p++)
            {
                int c = p == 0 ? 0 : p == 1 ? t.mapColumns - 1 : rng.Next(t.mapColumns);
                MapNode cur = m.At(1, c) ?? m.Add(1, c, NodeType.Battle);
                Link(start, cur);
                for (int r = 2; r <= t.midRowFrom; r++)
                {
                    int nc = Math.Max(0, Math.Min(t.mapColumns - 1, cur.col + rng.Range(-1, 1)));
                    if (edges.Contains((r, nc, cur.col))) nc = cur.col; // 선이 교차하지 않게
                    edges.Add((r, cur.col, nc));
                    var n = m.At(r, nc) ?? m.Add(r, nc, NodeType.Battle);
                    Link(cur, n); cur = n;
                }
            }
            // 중반: 줄마다 갈래 수만큼 노드를 두고 모두 잇는다. 어느 길로 와도 선택지가 같은 수만큼 있다.
            for (int r = t.midRowFrom; r <= t.midRowTo; r++)
            {
                var cols = Enumerable.Range(0, t.mapColumns).ToList(); rng.Shuffle(cols);
                foreach (int c in cols.Take(t.midBranches)) m.Add(r + 1, c, NodeType.Battle);
                foreach (var a in m.Row(r)) foreach (var b in m.Row(r + 1)) Link(a, b);
            }
            for (int r = t.midRowTo + 1; r < t.mapRows; r++)
                foreach (var a in m.Row(r))
                {
                    int nc = Math.Max(0, Math.Min(t.mapColumns - 1, a.col + rng.Range(-1, 1)));
                    if (edges.Contains((r + 1, nc, a.col))) nc = a.col;
                    edges.Add((r + 1, a.col, nc));
                    Link(a, m.At(r + 1, nc) ?? m.Add(r + 1, nc, NodeType.Battle));
                }
            // 막다른 길. 하나는 개구멍이 된다.
            if (!m.AddLeaf(t, rng, t.burrowRowMin, t.burrowRowMax, NodeType.Burrow)) return m;
            for (int i = 0; i < t.mapDeadEnds; i++) m.AddLeaf(t, rng, 3, t.mapRows - 1, NodeType.Battle);

            foreach (var row in m.nodes.Where(n => n.type == NodeType.Battle).GroupBy(n => n.row).OrderBy(g => g.Key).ToList())
            {
                var main = row.Where(n => n.next.Count > 0).ToList();
                bool mid = row.Key > t.midRowFrom && row.Key <= t.midRowTo + 1;
                var sure = mid && (row.Key == t.campRow || row.Key == t.altarRow) ? rng.Pick(main) : null;
                if (sure != null) sure.type = row.Key == t.campRow ? NodeType.Camp : NodeType.Altar;
                foreach (var n in row) if (n != sure) m.RollType(n, t, rng);
                // 전투만, 또는 비전투만 나온 갈래는 선택이 아니므로 다시 굴린다.
                for (int i = 0; mid && i < 50 && (main.All(Fights) || !main.Any(Fights)); i++) { var n = rng.Pick(main); if (n != sure) m.RollType(n, t, rng); }
            }
            var boss = m.Add(t.mapRows + 1, t.mapColumns / 2, NodeType.Boss);
            boss.tier = EnemyTier.Boss;
            foreach (var n in m.nodes.Where(x => x.row == t.mapRows).ToList()) { n.type = NodeType.Camp; Link(n, boss); }
            start.visited = true;
            m.Reveal();
            return m;
        }

        bool AddLeaf(GameTuning t, Rng rng, int rowMin, int rowMax, NodeType type)
        {
            var spots = new List<(MapNode from, int col)>();
            foreach (var n in nodes)
            {
                // 막다른 노드에서 다시 가지를 치지 않는다.
                if (n.row + 1 < rowMin || n.row + 1 > rowMax || n.next.Count == 0) continue;
                for (int d = -1; d <= 1; d++)
                {
                    int c = n.col + d;
                    if (c < 0 || c >= t.mapColumns || At(n.row + 1, c) != null) continue;
                    bool mid = n.row >= t.midRowFrom && n.row <= t.midRowTo; // 중반은 원래 선이 교차한다
                    if (d != 0 && !mid) { var side = At(n.row, c); if (side != null && side.next.Any(x => nodes[x].col == n.col)) continue; }
                    spots.Add((n, c));
                }
            }
            if (spots.Count == 0) return false;
            var s = rng.Pick(spots);
            Link(s.from, Add(s.from.row + 1, s.col, type));
            return true;
        }

        void RollType(MapNode n, GameTuning t, Rng rng)
        {
            if (n.row > 1)
            {
                bool deadEnd = n.next.Count == 0;
                bool parentCamp = n.prev.Any(p => nodes[p].type == NodeType.Camp);
                bool parentShop = n.prev.Any(p => nodes[p].type == NodeType.Shop);
                bool parentAltar = n.prev.Any(p => nodes[p].type == NodeType.Altar);
                int elite = n.row >= t.eliteFromRow ? t.weightElite * (deadEnd ? 2 : 1) : 0;
                var types = new[] { NodeType.Battle, NodeType.Elite, NodeType.Event, NodeType.Shop, NodeType.Camp, NodeType.Altar };
                n.type = types[rng.Weighted(new[] { t.weightBattle, elite, t.weightEvent, parentShop ? 0 : t.weightShop, parentCamp || n.row >= t.mapRows - 1 || n.row == t.campRow - 1 ? 0 : t.weightCamp, parentAltar || n.row == t.altarRow - 1 ? 0 : t.weightAltar })];
            }
            if (n.type == NodeType.Elite) n.tier = EnemyTier.Despair;
            else n.tier = n.row > t.weakOnlyRows && rng.Chance((n.row - t.weakOnlyRows) * t.dangerChancePerRow) ? EnemyTier.Danger : EnemyTier.Weak;
        }

        /// <summary>개구멍과 보스가 모두 시작점에서 도달 가능하고, 초중반에 화톳불이 있어야 한다.</summary>
        public bool Valid()
        {
            var r = Reachable();
            return r.Any(n => n.type == NodeType.Burrow) && r.Any(n => n.type == NodeType.Boss)
                && r.Count == nodes.Count && nodes.Any(n => n.type == NodeType.Camp && n.row >= 2 && n.row <= rows / 2);
        }
        public HashSet<MapNode> Reachable()
        {
            var set = new HashSet<MapNode> { nodes[0] };
            var q = new Queue<MapNode>(set);
            while (q.Count > 0) foreach (var i in q.Dequeue().next) if (set.Add(nodes[i])) q.Enqueue(nodes[i]);
            return set;
        }

        void Reveal()
        {
            Current.seen = true;
            foreach (var i in Current.next) nodes[i].seen = true;
            foreach (var i in Current.prev) nodes[i].seen = true;
        }

        /// <summary>앞은 연결된 노드만. 뒤는 비용이 없으므로 방문한 노드면 어디든 한 번에 간다.</summary>
        public bool CanMove(int id) { return id != current && (nodes[id].visited || Current.next.Contains(id)); }

        /// <summary>처음 방문하면 true. 재방문한 노드에서는 아무 일도 없다.</summary>
        public bool Move(int id)
        {
            if (!CanMove(id)) throw new InvalidOperationException("이동할 수 없는 노드");
            current = id;
            bool first = !Current.visited;
            Current.visited = true;
            Reveal();
            return first;
        }
    }
}
