using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AOSTAccess
{
    public enum Act { Walk, Jump, Drop, LadderUp, LadderDown, Smash }

    public struct Step
    {
        public Vector2 Pos;
        public Act Act;      // how this point is reached from the previous one
        public int Ground;
        public int Obj;      // obstacle to smash (index given to AddBorder), -1 = none
    }

    /// <summary>Finds the way through a level. Pure geometry without any call into the engine: it runs in a background
    /// thread and in the offline test against the level files of the game (tools/navtest).
    /// Model, taken from the game's own movement code (GroundedObject):
    /// - the hero stands on a ground (surface polygon in screen space); leaving the surface drops him to the ground below,
    /// - every border line blocks his feet box, but only from one side (the ground's outline from the inside, an
    ///   obstacle's outline from the outside), whatever ground he stands on,
    /// - destructible obstacles have such an outline until they are smashed,
    /// - ladders connect grounds, a jump against a border lands on a higher ground if it is close enough,
    /// - "slices" are pieces of one ground that the game exchanges while the camera moves on: here they are one ground.</summary>
    public class Wayfinder
    {
        public class Ground
        {
            public string Name;
            public float Height;
            public readonly List<Vector2[]> Surf = new List<Vector2[]>();
            public readonly List<Vector2[]> Loops = new List<Vector2[]>();   // one per slice
            public float X0 = float.MaxValue, X1 = float.MinValue, Y0 = float.MaxValue, Y1 = float.MinValue;
        }

        private struct Seg
        {
            public Vector2 A, B, N;   // N = normal towards the side it blocks from (not normalised)
            public bool Both;
            public int Obj;           // -1 = solid
            public int Ground, Loop;  // outline of this ground (loop index), -1 for obstacles
        }

        public class Obstacle
        {
            public Vector2 Center;    // where the game measures the strike depth
            public Vector2 Min, Max;
            public string Name = "";
            /// <summary>Scene object (for the mod: does it still stand?).</summary>
            public object Ref, Owner;
        }

        private class Slope { public int Ground; public Vector2[] Zone, Line; public float X0, X1; }

        private class Ladder { public Vector2 Min, Max; }

        private class Portal
        {
            public Vector2 From, To;
            public int FromG, ToG;
            public Act Act;
        }

        public struct Goal { public Vector2 Min, Max; public int Tag; }

        public class Result
        {
            /// <summary>Straight stretches in the eight stick directions, for the automatic walking.</summary>
            public readonly List<Step> Raw = new List<Step>();
            /// <summary>Corners only, for the guidance by ear.</summary>
            public readonly List<Step> Path = new List<Step>();
            public bool Partial;
            public int Tag = -1;
            public float Length;
            public int Expanded;
            public string Info = "";
        }

        public readonly List<Ground> Grounds = new List<Ground>();
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        private readonly List<Seg> _segs = new List<Seg>();
        private readonly List<Ladder> _ladders = new List<Ladder>();
        private readonly List<Portal> _portals = new List<Portal>();
        private readonly List<Slope> _slopes = new List<Slope>();
        private readonly Dictionary<int, List<int>> _bucket = new Dictionary<int, List<int>>();
        private float _hx = 99f, _hy = 3f;
        private int[] _stamp = new int[0];
        private int _stampNo;
        private const float Bucket = 256f;
        public float Cell = 30f;
        public float MaxJump = 380f;
        private const float SmashCost = 450f, JumpCost = 900f, DropCost = 300f, LadderCost = 150f;

        public Wayfinder(Vector2 feet)
        {
            if (feet.x >= 10f && feet.x <= 400f) _hx = feet.x * 0.5f - 1f;
            if (feet.y >= 2f && feet.y <= 200f) _hy = Mathf.Max(1f, feet.y * 0.5f - 1f);
        }

        // ================= building =================

        public int AddGround(string name, float height)
        {
            Grounds.Add(new Ground { Name = name, Height = height });
            return Grounds.Count - 1;
        }

        public void AddSurface(int g, Vector2[] poly)
        {
            if (poly == null || poly.Length < 3) return;
            Ground gr = Grounds[g];
            gr.Surf.Add(poly);
            foreach (Vector2 v in poly)
            {
                gr.X0 = Mathf.Min(gr.X0, v.x); gr.X1 = Mathf.Max(gr.X1, v.x);
                gr.Y0 = Mathf.Min(gr.Y0, v.y); gr.Y1 = Mathf.Max(gr.Y1, v.y);
            }
        }

        /// <summary>side: the game's SideMode (1 = SideA, 2 = SideB, anything else blocks from both sides).
        /// ground: the ground this line is the outline of, -1 for an obstacle.</summary>
        public void AddBorder(Vector2[] pts, int side, int ground, int obstacle)
        {
            if (pts == null || pts.Length < 2) return;
            int loop = -1;
            if (ground >= 0) { loop = Grounds[ground].Loops.Count; Grounds[ground].Loops.Add(pts); }
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                Vector2 left = new Vector2(-(b.y - a.y), b.x - a.x);
                if (left.sqrMagnitude < 0.01f) continue;
                Seg s = new Seg { A = a, B = b, N = side == 1 ? -left : left, Both = side != 1 && side != 2, Obj = obstacle, Ground = ground, Loop = loop };
                int idx = _segs.Count;
                _segs.Add(s);
                int b0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) / Bucket), b1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x) / Bucket);
                for (int k = b0; k <= b1; k++)
                {
                    List<int> l;
                    if (!_bucket.TryGetValue(k, out l)) { l = new List<int>(); _bucket[k] = l; }
                    l.Add(idx);
                }
            }
        }

        public int AddObstacle(Vector2 center, Vector2[] outline, int side)
        {
            Obstacle o = new Obstacle { Center = center, Min = new Vector2(float.MaxValue, float.MaxValue), Max = new Vector2(float.MinValue, float.MinValue) };
            foreach (Vector2 v in outline) { o.Min = Vector2.Min(o.Min, v); o.Max = Vector2.Max(o.Max, v); }
            Obstacles.Add(o);
            AddBorder(outline, side, -1, Obstacles.Count - 1);
            return Obstacles.Count - 1;
        }

        public void AddLadder(Vector2 min, Vector2 max) { _ladders.Add(new Ladder { Min = min, Max = max }); }

        /// <summary>Slope: inside the zone walking sideways also moves the hero up or down along the line.</summary>
        public void AddSlope(int ground, Vector2[] zone, Vector2[] line)
        {
            if (zone == null || zone.Length < 3 || line == null || line.Length < 2) return;
            Slope sl = new Slope { Ground = ground, Zone = zone, Line = line, X0 = float.MaxValue, X1 = float.MinValue };
            foreach (Vector2 v in line) { sl.X0 = Mathf.Min(sl.X0, v.x); sl.X1 = Mathf.Max(sl.X1, v.x); }
            _slopes.Add(sl);
        }

        private static float LineY(Vector2[] l, float x)
        {
            float best = float.MinValue;
            for (int i = 0; i + 1 < l.Length; i++)
            {
                Vector2 a = l[i], b = l[i + 1];
                if ((x < a.x && x < b.x) || (x > a.x && x > b.x) || Mathf.Abs(b.x - a.x) < 0.01f) continue;
                best = Mathf.Max(best, a.y + (b.y - a.y) * (x - a.x) / (b.x - a.x));
            }
            return best;
        }

        public float SlopeShift(int ground, Vector2 p, float toX)
        {
            for (int i = 0; i < _slopes.Count; i++)
            {
                Slope sl = _slopes[i];
                if (sl.Ground != ground || p.x < sl.X0 || p.x > sl.X1 || toX < sl.X0 || toX > sl.X1 || !InPoly(sl.Zone, p)) continue;
                return LineY(sl.Line, toX) - LineY(sl.Line, p.x);
            }
            return 0f;
        }

        public void Finish()
        {
            _stamp = new int[_segs.Count];
            _portals.Clear();
            foreach (Ladder l in _ladders) AddPortals(l);
        }

        public string Describe()
        {
            StringBuilder sb = new StringBuilder("Fuesse " + (_hx + 1) * 2 + "x" + (_hy + 1) * 2 + ", Boeden");
            for (int i = 0; i < Grounds.Count; i++) sb.Append(' ').Append(i).Append('=').Append(Grounds[i].Name).Append('/').Append(Grounds[i].Loops.Count);
            sb.Append(", Randstuecke ").Append(_segs.Count).Append(", Hindernisse ").Append(Obstacles.Count).Append(", Leiterwege");
            foreach (Portal p in _portals) sb.Append(' ').Append(p.Act).Append(F(p.From)).Append("B").Append(p.FromG).Append("->").Append(F(p.To)).Append("B").Append(p.ToG);
            return sb.ToString();
        }

        public static string F(Vector2 v) { return "(" + Mathf.RoundToInt(v.x) + ";" + Mathf.RoundToInt(v.y) + ")"; }

        // ================= geometry =================

        public static bool InPoly(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        public bool OnSurface(int g, Vector2 p)
        {
            Ground gr = Grounds[g];
            if (p.x < gr.X0 || p.x > gr.X1 || p.y < gr.Y0 || p.y > gr.Y1) return false;
            foreach (Vector2[] s in gr.Surf) if (InPoly(s, p)) return true;
            return false;
        }

        public bool InOutline(int g, Vector2 p)
        {
            foreach (Vector2[] l in Grounds[g].Loops) if (InPoly(l, p)) return true;
            return false;
        }

        /// <summary>The highest ground at a point, as the game chooses it after a ladder.</summary>
        public int GroundAt(Vector2 p)
        {
            int best = -1;
            for (int i = 0; i < Grounds.Count; i++)
                if (OnSurface(i, p) && (best < 0 || Grounds[i].Height > Grounds[best].Height)) best = i;
            return best;
        }

        private static float Dot(Vector2 a, Vector2 b) { return a.x * b.x + a.y * b.y; }

        private static bool Cross(float ax, float ay, float bx, float by, ref Vector2 c, ref Vector2 d)
        {
            float ex = d.x - c.x, ey = d.y - c.y;
            float d1 = ex * (ay - c.y) - ey * (ax - c.x);
            float d2 = ex * (by - c.y) - ey * (bx - c.x);
            if (!((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0))) return false;
            float fx = bx - ax, fy = by - ay;
            float d3 = fx * (c.y - ay) - fy * (c.x - ax);
            float d4 = fx * (d.y - ay) - fy * (d.x - ax);
            return (d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0);
        }

        private static bool BoxHit(Vector2 p, float hx, float hy, ref Vector2 a, ref Vector2 b)
        {
            float x0 = p.x - hx, x1 = p.x + hx, y0 = p.y - hy, y1 = p.y + hy;
            if ((a.x < x0 && b.x < x0) || (a.x > x1 && b.x > x1) || (a.y < y0 && b.y < y0) || (a.y > y1 && b.y > y1)) return false;
            if (a.x > x0 && a.x < x1 && a.y > y0 && a.y < y1) return true;
            return Cross(x0, y1, x1, y1, ref a, ref b) || Cross(x1, y1, x1, y0, ref a, ref b)
                || Cross(x1, y0, x0, y0, ref a, ref b) || Cross(x0, y0, x0, y1, ref a, ref b);
        }

        /// <summary>The game exchanges slices: the outline of one slice does not count where another one continues.</summary>
        private bool Continues(ref Seg s, Vector2 p)
        {
            if (s.Ground < 0) return false;
            List<Vector2[]> loops = Grounds[s.Ground].Loops;
            if (loops.Count < 2) return false;
            for (int i = 0; i < loops.Count; i++) if (i != s.Loop && InPoly(loops[i], p)) return true;
            return false;
        }

        /// <summary>0 = free, 1 = only a destructible obstacle is in the way, 2 = a solid border.</summary>
        public int Blocked(Vector2 a, Vector2 b, out int obj)
        {
            obj = -1;
            int r = 0;
            Vector2 d = b - a;
            float x0 = Mathf.Min(a.x, b.x) - _hx - 1f, x1 = Mathf.Max(a.x, b.x) + _hx + 1f;
            float y0 = Mathf.Min(a.y, b.y) - _hy - 1f, y1 = Mathf.Max(a.y, b.y) + _hy + 1f;
            int b0 = Mathf.FloorToInt(x0 / Bucket), b1 = Mathf.FloorToInt(x1 / Bucket);
            _stampNo++;
            for (int k = b0; k <= b1; k++)
            {
                List<int> l;
                if (!_bucket.TryGetValue(k, out l)) continue;
                for (int li = 0; li < l.Count; li++)
                {
                    int i = l[li];
                    if (_stamp[i] == _stampNo) continue;
                    _stamp[i] = _stampNo;
                    Seg s = _segs[i];
                    if ((s.A.x < x0 && s.B.x < x0) || (s.A.x > x1 && s.B.x > x1) || (s.A.y < y0 && s.B.y < y0) || (s.A.y > y1 && s.B.y > y1)) continue;
                    if (!s.Both && (Dot(d, s.N) > -0.001f || Dot(a - s.A, s.N) <= 0f)) continue;
                    bool hit = Cross(a.x, a.y, b.x, b.y, ref s.A, ref s.B) || BoxHit(b, _hx, _hy, ref s.A, ref s.B)
                        || Cross(a.x - _hx, a.y - _hy, b.x - _hx, b.y - _hy, ref s.A, ref s.B) || Cross(a.x + _hx, a.y - _hy, b.x + _hx, b.y - _hy, ref s.A, ref s.B)
                        || Cross(a.x - _hx, a.y + _hy, b.x - _hx, b.y + _hy, ref s.A, ref s.B) || Cross(a.x + _hx, a.y + _hy, b.x + _hx, b.y + _hy, ref s.A, ref s.B);
                    if (!hit) continue;
                    if (s.Obj < 0)
                    {
                        if (Continues(ref s, b)) continue;
                        return 2;
                    }
                    r = 1;
                    obj = s.Obj;
                }
            }
            return r;
        }

        /// <summary>Close to a border: allowed, but the way should rather keep a little distance.</summary>
        private bool Tight(Vector2 p, float m)
        {
            float hx = _hx + m, hy = _hy + m;
            int b0 = Mathf.FloorToInt((p.x - hx) / Bucket), b1 = Mathf.FloorToInt((p.x + hx) / Bucket);
            for (int k = b0; k <= b1; k++)
            {
                List<int> l;
                if (!_bucket.TryGetValue(k, out l)) continue;
                for (int li = 0; li < l.Count; li++)
                {
                    Seg s = _segs[l[li]];
                    if (!s.Both && Dot(p - s.A, s.N) <= 0f) continue;
                    if (BoxHit(p, hx, hy, ref s.A, ref s.B) && !Continues(ref s, p)) return true;
                }
            }
            return false;
        }

        private bool Free(Vector2 p)
        {
            int b0 = Mathf.FloorToInt((p.x - _hx) / Bucket), b1 = Mathf.FloorToInt((p.x + _hx) / Bucket);
            for (int k = b0; k <= b1; k++)
            {
                List<int> l;
                if (!_bucket.TryGetValue(k, out l)) continue;
                for (int li = 0; li < l.Count; li++)
                {
                    Seg s = _segs[l[li]];
                    if (BoxHit(p, _hx, _hy, ref s.A, ref s.B) && !Continues(ref s, p)) return false;
                }
            }
            return true;
        }

        private static bool In(Ladder l, Vector2 p) { return p.x > l.Min.x && p.x < l.Max.x && p.y > l.Min.y && p.y < l.Max.y; }

        private int StandAt(Vector2 p, int except)
        {
            int best = -1;
            for (int i = 0; i < Grounds.Count; i++)
                if (i != except && OnSurface(i, p) && InOutline(i, p) && (best < 0 || Grounds[i].Height > Grounds[best].Height)) best = i;
            return best;
        }

        /// <summary>Climbing up starts when the hero and the point 200 px above are inside the ladder (down: 200 px below);
        /// the game puts him on the middle of the ladder. Up he gets off at the top on the highest ground there.</summary>
        private void AddPortals(Ladder l)
        {
            float cx = (l.Min.x + l.Max.x) * 0.5f, hw = (l.Max.x - l.Min.x) * 0.5f - 12f;
            float[] offs = { 0f, 40f, -40f, 80f, -80f, 120f, -120f };
            Vector2 foot = Vector2.zero, top = Vector2.zero, topStart = Vector2.zero;
            int footG = -1, topG = -1, topStartG = -1;
            for (int o = 0; o < offs.Length && footG < 0; o++)
            {
                if (Mathf.Abs(offs[o]) > hw) continue;
                for (float y = l.Min.y + 3f; y < l.Max.y - 201f; y += 3f)
                {
                    Vector2 q = new Vector2(cx + offs[o], y);
                    int g = StandAt(q, -1);
                    if (g >= 0 && Free(q)) { foot = q; footG = g; break; }
                }
            }
            for (float y = l.Max.y - 60f; y <= l.Max.y + 500f && topG < 0; y += 5f)
            {
                Vector2 q = new Vector2(cx, y);
                int g = StandAt(q, footG);
                if (g >= 0 && Free(q)) { top = q; topG = g; }
            }
            for (int o = 0; o < offs.Length && topStartG < 0; o++)
            {
                if (Mathf.Abs(offs[o]) > hw) continue;
                for (float y = l.Max.y - 3f; y > l.Min.y + 201f; y -= 3f)
                {
                    Vector2 q = new Vector2(cx + offs[o], y);
                    int g = StandAt(q, footG);
                    if (g >= 0 && Free(q)) { topStart = q; topStartG = g; break; }
                }
            }
            if (footG >= 0 && topG >= 0) _portals.Add(new Portal { From = foot, FromG = footG, To = top, ToG = topG, Act = Act.LadderUp });
            if (footG >= 0 && topStartG >= 0) _portals.Add(new Portal { From = topStart, FromG = topStartG, To = foot, ToG = footG, Act = Act.LadderDown });
        }

        /// <summary>A higher ground straight above within jumping height. The hero must not stand on its surface already.</summary>
        private int UpperGround(Vector2 pos, int from, out Vector2 land)
        {
            land = pos;
            for (float h = 10f; h <= MaxJump; h += 10f)
            {
                Vector2 q = new Vector2(pos.x, pos.y + h);
                for (int g = 0; g < Grounds.Count; g++)
                {
                    if (g == from || !OnSurface(g, q) || OnSurface(g, pos)) continue;
                    land = new Vector2(pos.x, pos.y + h + 5f);
                    return g;
                }
            }
            return -1;
        }

        private int GroundBelow(Vector2 pos, int from, out Vector2 land)
        {
            land = pos;
            for (float dy = 0f; dy <= 6000f; dy += 20f)
            {
                Vector2 q = new Vector2(pos.x, pos.y - dy);
                int g = StandAt(q, from);
                if (g >= 0) { land = q; return g; }
            }
            return -1;
        }

        // ================= planning =================

        private struct Node
        {
            public float G, H;
            public int From;
            public Act Act;
            public Vector2 Pos;
            public int Ground, Portal, Obj;
            public bool Done;
        }

        private readonly List<Node> _nodes = new List<Node>();
        private readonly Dictionary<long, int> _index = new Dictionary<long, int>();
        private readonly List<KeyValuePair<float, int>> _heap = new List<KeyValuePair<float, int>>();
        private Goal[] _goals;
        private Vector2 _origin;

        private void Push(float f, int n)
        {
            _heap.Add(new KeyValuePair<float, int>(f, n));
            int i = _heap.Count - 1;
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (_heap[p].Key <= _heap[i].Key) break;
                KeyValuePair<float, int> t = _heap[p]; _heap[p] = _heap[i]; _heap[i] = t;
                i = p;
            }
        }

        private int Pop()
        {
            int r = _heap[0].Value;
            int last = _heap.Count - 1;
            _heap[0] = _heap[last];
            _heap.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int c = i * 2 + 1;
                if (c >= last) break;
                if (c + 1 < last && _heap[c + 1].Key < _heap[c].Key) c++;
                if (_heap[i].Key <= _heap[c].Key) break;
                KeyValuePair<float, int> t = _heap[c]; _heap[c] = _heap[i]; _heap[i] = t;
                i = c;
            }
            return r;
        }

        private float Heur(Vector2 v, out int tag)
        {
            float best = float.MaxValue;
            tag = -1;
            for (int i = 0; i < _goals.Length; i++)
            {
                Goal g = _goals[i];
                float dx = v.x < g.Min.x ? g.Min.x - v.x : v.x > g.Max.x ? v.x - g.Max.x : 0f;
                float dy = v.y < g.Min.y ? g.Min.y - v.y : v.y > g.Max.y ? v.y - g.Max.y : 0f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < best) { best = d; tag = g.Tag; }
            }
            return best;
        }

        private int Cx(float x) { return Mathf.RoundToInt((x - _origin.x) / Cell); }
        private int Cy(float y) { return Mathf.RoundToInt((y - _origin.y) / Cell); }
        private static long Key(int cx, int cy, int g) { return ((long)(cx + 100000) << 32) | ((long)(cy + 100000) << 8) | (uint)g; }

        private void Relax(int from, long key, Vector2 pos, int ground, Act act, int portal, int obj, float cost)
        {
            float g = _nodes[from].G + cost;
            int n;
            int tag;
            if (_index.TryGetValue(key, out n))
            {
                Node o = _nodes[n];
                if (o.Done || g >= o.G - 0.01f) return;
                o.G = g; o.From = from; o.Act = act; o.Pos = pos; o.Obj = obj;
                _nodes[n] = o;
                Push(g + o.H, n);
                return;
            }
            Node w = new Node { G = g, H = Heur(pos, out tag), From = from, Act = act, Pos = pos, Ground = ground, Portal = portal, Obj = obj };
            _nodes.Add(w);
            _index[key] = _nodes.Count - 1;
            Push(g + w.H, _nodes.Count - 1);
        }

        private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] Dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// <summary>Plans on a 30 px grid; if that finds no complete way (narrow slanting passages), on finer ones.</summary>
        public Result Plan(Vector2 start, int startGround, Goal[] goals, int maxNodes)
        {
            Result best = null;
            float[] cells = { 30f, 21f, 13f };
            foreach (float c in cells)
            {
                Cell = c;
                Result r = PlanGrid(start, startGround, goals, c < 15f ? maxNodes * 2 : maxNodes);
                if (!r.Partial) return r;
                if (best == null) best = r;
                if (r.Raw.Count == 0) break;
            }
            return best;
        }

        /// <summary>Way from the hero to the goal that is nearest to walk to. Without a complete way the result leads to
        /// the reachable point that is closest to a goal (Partial).</summary>
        private Result PlanGrid(Vector2 start, int startGround, Goal[] goals, int maxNodes)
        {
            Result r = new Result();
            _nodes.Clear(); _index.Clear(); _heap.Clear();
            _goals = goals;
            _origin = start;
            if (startGround < 0 || startGround >= Grounds.Count) startGround = GroundAt(start);
            if (startGround < 0) { r.Info = "kein Boden am Spieler"; r.Partial = true; return r; }
            if (goals.Length == 0) { r.Info = "kein Ziel"; r.Partial = true; return r; }
            int tag;
            _nodes.Add(new Node { G = 0, H = Heur(start, out tag), From = -1, Act = Act.Walk, Pos = start, Ground = startGround, Portal = -1, Obj = -1 });
            _index[Key(0, 0, startGround)] = 0;
            Push(_nodes[0].H, 0);
            int best = 0, goal = -1;
            float bestH = float.MaxValue;
            while (_heap.Count > 0 && r.Expanded < maxNodes)
            {
                int cur = Pop();
                Node c = _nodes[cur];
                if (c.Done) continue;
                c.Done = true;
                _nodes[cur] = c;
                r.Expanded++;
                if (c.H <= 0f) { goal = cur; break; }
                if (c.H + c.G * 0.001f < bestH) { bestH = c.H + c.G * 0.001f; best = cur; }
                if (c.Portal >= 0)
                {
                    Portal po = _portals[c.Portal];
                    Relax(cur, Key(Cx(po.To.x), Cy(po.To.y), po.ToG), po.To, po.ToG, po.Act, -1, -1, LadderCost + Mathf.Abs(po.To.y - po.From.y) * 1.5f);
                }
                bool side = false;
                for (int k = 0; k < 8; k++)
                {
                    Vector2 q = new Vector2(c.Pos.x + Dx[k] * Cell, c.Pos.y + Dy[k] * Cell);
                    if (Dx[k] != 0 && _slopes.Count > 0) q.y += SlopeShift(c.Ground, c.Pos, q.x);
                    int obj;
                    int bl = Blocked(c.Pos, q, out obj);
                    if (bl == 2)
                    {
                        if (k >= 4) continue;
                        side = true;
                        if (k >= 2) continue;
                        // pushing sideways against a slanting border slides along it
                        for (int t = 1; t <= 7 && bl == 2; t++)
                            for (int sg = -1; sg <= 1 && bl == 2; sg += 2)
                            {
                                Vector2 q2 = new Vector2(q.x, q.y + sg * t * 5f);
                                int o2;
                                int b2 = Blocked(c.Pos, q2, out o2);
                                if (b2 != 2) { bl = b2; obj = o2; q = q2; }
                            }
                        if (bl == 2) continue;
                    }
                    int nx = Cx(q.x), ny = Cy(q.y);
                    bool on = OnSurface(c.Ground, q);
                    if (bl == 1)
                    {
                        // smash only from the side: the heroes hit to the left and to the right
                        if (k >= 2 || !on) { if (k < 4) side = true; continue; }
                        if (c.Act == Act.Smash && c.Obj == obj) { Relax(cur, Key(nx, ny, c.Ground), q, c.Ground, Act.Smash, -1, obj, Cell); continue; }
                        float off = Mathf.Abs(q.y - Obstacles[obj].Center.y);
                        if (off > 125f) continue;
                        Relax(cur, Key(nx, ny, c.Ground), q, c.Ground, Act.Smash, -1, obj, SmashCost + off * 1.5f);
                        continue;
                    }
                    if (on)
                    {
                        float len = k >= 4 ? Cell * 1.4142f : Cell;
                        Relax(cur, Key(nx, ny, c.Ground), q, c.Ground, Act.Walk, -1, -1, Tight(q, 28f) ? (Tight(q, 9f) ? len * 10f : len * 1.6f) : len);
                    }
                    else if (k < 4)
                    {
                        Vector2 land;
                        int g2 = GroundBelow(q, c.Ground, out land);
                        if (g2 >= 0) Relax(cur, Key(Cx(land.x), Cy(land.y), g2), land, g2, Act.Drop, -1, -1, DropCost + Mathf.Abs(land.y - q.y));
                    }
                }
                if (side)
                {
                    Vector2 land;
                    int g2 = UpperGround(c.Pos, c.Ground, out land);
                    if (g2 >= 0) Relax(cur, Key(Cx(land.x), Cy(land.y), g2), land, g2, Act.Jump, -1, -1, JumpCost + Mathf.Abs(land.y - c.Pos.y));
                }
                if (c.Portal < 0)
                    for (int i = 0; i < _portals.Count; i++)
                    {
                        Portal po = _portals[i];
                        if (po.FromG != c.Ground || Mathf.Abs(c.Pos.x - po.From.x) > Cell * 2f || Mathf.Abs(c.Pos.y - po.From.y) > Cell * 2f) continue;
                        int obj;
                        if (Blocked(c.Pos, po.From, out obj) != 0) continue;
                        Relax(cur, (1L << 62) | (long)i, po.From, c.Ground, Act.Walk, i, -1, Vector2.Distance(c.Pos, po.From) + 1f);
                    }
            }
            int end = goal >= 0 ? goal : best;
            r.Partial = goal < 0;
            Heur(_nodes[end].Pos, out r.Tag);
            r.Length = _nodes[end].G;
            List<int> chain = new List<int>();
            for (int n = end; n >= 0; n = _nodes[n].From) chain.Add(n);
            chain.Reverse();
            BuildRaw(chain, r);
            BuildCorners(chain, r);
            float len2 = 0f;
            for (int i = 1; i < r.Path.Count; i++) len2 += Vector2.Distance(r.Path[i - 1].Pos, r.Path[i].Pos);
            r.Length = len2;
            return r;
        }

        private Step ToStep(int n)
        {
            Node a = _nodes[n];
            return new Step { Pos = a.Pos, Act = a.Act, Ground = a.Ground, Obj = a.Obj };
        }

        private void BuildRaw(List<int> chain, Result r)
        {
            r.Raw.Add(ToStep(chain[0]));
            Vector2 dir = Vector2.zero;
            for (int i = 1; i < chain.Count; i++)
            {
                Step s = ToStep(chain[i]);
                Vector2 d = (s.Pos - _nodes[chain[i - 1]].Pos).normalized;
                Step last = r.Raw[r.Raw.Count - 1];
                if (s.Act == Act.Smash && last.Act == Act.Smash && last.Obj == s.Obj) r.Raw[r.Raw.Count - 1] = s;
                else if (s.Act == Act.Walk && last.Act == Act.Walk && r.Raw.Count > 1 && Vector2.Distance(d, dir) < 0.02f) r.Raw[r.Raw.Count - 1] = s;
                else r.Raw.Add(s);
                dir = d;
            }
        }

        private void BuildCorners(List<int> chain, Result r)
        {
            r.Path.Add(ToStep(chain[0]));
            int at = 0;
            while (at < chain.Count - 1)
            {
                int next = at + 1;
                if (_nodes[chain[next]].Act == Act.Walk)
                {
                    int lim = next;
                    while (lim + 1 < chain.Count && _nodes[chain[lim + 1]].Act == Act.Walk && lim - at < 400) lim++;
                    // halve the stretch until the direct line is free
                    int j = lim;
                    while (j > next && !StraightOk(_nodes[chain[at]].Pos, _nodes[chain[j]].Pos, _nodes[chain[at]].Ground)) j = Mathf.Max(next, j - Mathf.Max(1, (j - at) / 6));
                    next = j;
                }
                else if (_nodes[chain[next]].Act == Act.Smash)
                    while (next + 1 < chain.Count && _nodes[chain[next + 1]].Act == Act.Smash && _nodes[chain[next + 1]].Obj == _nodes[chain[next]].Obj) next++;
                r.Path.Add(ToStep(chain[next]));
                at = next;
            }
        }

        private bool StraightOk(Vector2 a, Vector2 b, int ground)
        {
            float d = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(d / Cell));
            Vector2 p = a;
            for (int i = 1; i <= steps; i++)
            {
                Vector2 q = Vector2.Lerp(a, b, (float)i / steps);
                int obj;
                if (Blocked(p, q, out obj) != 0 || !OnSurface(ground, q)) return false;
                p = q;
            }
            return true;
        }

        /// <summary>An obstacle has been smashed.</summary>
        public void Remove(int obstacle)
        {
            foreach (List<int> l in _bucket.Values) l.RemoveAll(delegate (int i) { return _segs[i].Obj == obstacle; });
        }

        public static string Text(List<Step> path)
        {
            StringBuilder sb = new StringBuilder();
            foreach (Step s in path) sb.Append(s.Act).Append(F(s.Pos)).Append('B').Append(s.Ground).Append(' ');
            return sb.ToString();
        }
    }
}
