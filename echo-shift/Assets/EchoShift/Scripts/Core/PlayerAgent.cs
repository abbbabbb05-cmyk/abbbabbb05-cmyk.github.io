// ECHO SHIFT - Tek parmak kontrolü: dokunulan kareye yürü / dokunulan nesneyle etkileş.
//  * Boş kareye dokun  => oraya yürür (kapı / ritim karosu açılana kadar bekler).
//  * Nesneye dokun     => yanına yürür; canlıysa ZAMANINI ÇALAR, ölüyse ZAMAN VERİR.
using System.Collections.Generic;

namespace EchoShift.Core
{
    public sealed class PlayerAgent
    {
        readonly List<int> _path = new List<int>();   // r*cols+c, sıradaki adımlar
        int _interactObj = -1;
        int _cols;

        public bool Idle { get { return _path.Count == 0 && _interactObj < 0; } }
        public int TargetR = -1, TargetC = -1;

        public void Clear() { _path.Clear(); _interactObj = -1; TargetR = TargetC = -1; }

        /// <summary>Dokunuşu işler. false => ulaşılamaz.</summary>
        public bool OnTap(Simulation sim, int r, int c)
        {
            Clear();
            var b = sim.Board;
            if (!b.InBounds(r, c)) return false;
            _cols = b.Cols;
            var p = sim.Player;
            int oi = b.ObjectAt(r, c);

            if (oi >= 0)
            {
                var o = b.Objects[oi];
                bool walkableObj = o.Kind == ObjKind.Bridge && o.Alive || o.Kind == ObjKind.Tree && !o.Alive;
                // Canlı köprüye / kuru ağaca dokunmak: oyuncu yanındaysa etkileşim, değilse oraya yürü.
                if (!walkableObj || sim.IsAdjacent(p, o))
                {
                    _interactObj = oi;
                    TargetR = r; TargetC = c;
                    if (sim.IsAdjacent(p, o)) return true;
                    return FindPath(sim, p.R, p.C, r, c, true, false) || FindPath(sim, p.R, p.C, r, c, true, true);
                }
            }
            if (p.R == r && p.C == c) return true;
            TargetR = r; TargetC = c;
            // Önce bugünkü dünyada yol ara; yoksa geçmişin değiştirebileceği engelleri (ağaç, yıkık köprü)
            // geçilebilir say: oyuncu engelin önüne gidip bekler.
            return FindPath(sim, p.R, p.C, r, c, false, false) || FindPath(sim, p.R, p.C, r, c, false, true);
        }

        /// <summary>Bu tik için oyuncunun niyeti.</summary>
        public Act NextIntent(Simulation sim)
        {
            var p = sim.Player;
            if (_path.Count > 0)
            {
                int nr = _path[0] / _cols, nc = _path[0] % _cols;
                if (!sim.CanEnter(nr, nc)) return Act.Wait; // kapı/ritim açılmasını bekle
                _path.RemoveAt(0);
                return Act.Move(Act.DirTo(p.R, p.C, nr, nc));
            }
            if (_interactObj >= 0)
            {
                var o = sim.Board.Objects[_interactObj];
                int id = _interactObj;
                _interactObj = -1;
                TargetR = TargetC = -1;
                if (!sim.IsAdjacent(p, o)) return Act.Wait;
                return o.Alive ? Act.Steal(id) : Act.Give(id);
            }
            TargetR = TargetC = -1;
            return Act.Wait;
        }

        static bool Changeable(Board b, int r, int c)
        {
            int oi = b.ObjectAt(r, c);
            if (oi < 0) return false;
            var k = b.Objects[oi].Kind;
            return k == ObjKind.Tree || k == ObjKind.Bridge;
        }

        // BFS. adjacentGoal: hedefin kendisi değil, ona komşu bir kareye git.
        bool FindPath(Simulation sim, int sr, int sc, int gr, int gc, bool adjacentGoal, bool lenient)
        {
            var b = sim.Board;
            int n = b.Rows * b.Cols;
            var prev = new int[n];
            for (int i = 0; i < n; i++) prev[i] = -2;
            var q = new Queue<int>();
            int start = sr * b.Cols + sc;
            prev[start] = -1;
            q.Enqueue(start);
            int found = -1;
            int[] dr = { -1, 1, 0, 0 }, dc = { 0, 0, -1, 1 };
            while (q.Count > 0)
            {
                int cur = q.Dequeue();
                int r = cur / b.Cols, c = cur % b.Cols;
                bool goal = adjacentGoal ? (System.Math.Abs(r - gr) + System.Math.Abs(c - gc) == 1) : (r == gr && c == gc);
                if (goal) { found = cur; break; }
                for (int k = 0; k < 4; k++)
                {
                    int nr = r + dr[k], nc = c + dc[k];
                    if (!b.InBounds(nr, nc)) continue;
                    int ni = nr * b.Cols + nc;
                    if (prev[ni] != -2) continue;
                    if (!sim.PotentiallyPassable(nr, nc) && !(lenient && Changeable(b, nr, nc))) continue;
                    prev[ni] = cur;
                    q.Enqueue(ni);
                }
            }
            if (found < 0) { Clear(); return false; }
            var rev = new List<int>();
            for (int cur = found; cur != start; cur = prev[cur]) rev.Add(cur);
            rev.Reverse();
            _path.AddRange(rev);
            return true;
        }
    }
}
