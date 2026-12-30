using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using AOSTAccess;

/// <summary>Offline test of the way finder with the geometry of every level of the game (see extract_levels.py, to_text.py).</summary>
public static class NavTest
{
    class Obst { public int Side; public Vector2 C; public Vector2[] P; }
    class Bord { public int G, Side; public Vector2[] P; }
    class Zone { public string Name; public int Mode; public Vector2 Min, Max; public bool End; }
    class Level
    {
        public string Name; public Vector2 Start;
        public List<string> GN = new List<string>(); public List<float> GH = new List<float>();
        public List<KeyValuePair<int, Vector2[]>> S = new List<KeyValuePair<int, Vector2[]>>();
        public List<Bord> B = new List<Bord>(); public List<Obst> O = new List<Obst>();
        public List<KeyValuePair<int, Vector2[][]>> C = new List<KeyValuePair<int, Vector2[][]>>();
        public List<Vector2[]> L = new List<Vector2[]>(); public List<Zone> Z = new List<Zone>();
    }
    static float N(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
    static Vector2[] Pts(string[] p, int from)
    {
        List<Vector2> l = new List<Vector2>();
        for (int i = from; i < p.Length; i++) { if (p[i].Length == 0) continue; string[] q = p[i].Split(new char[] { ',' }); l.Add(new Vector2(N(q[0]), N(q[1]))); }
        return l.ToArray();
    }
    static Wayfinder Build(Level v, float fx, float fy)
    {
        Wayfinder w = new Wayfinder(new Vector2(fx, fy));
        for (int i = 0; i < v.GN.Count; i++) w.AddGround(v.GN[i], v.GH[i]);
        foreach (KeyValuePair<int, Vector2[]> s in v.S) w.AddSurface(s.Key, s.Value);
        foreach (Bord b in v.B) w.AddBorder(b.P, b.Side, b.G, -1);
        foreach (Obst o in v.O) w.AddObstacle(o.C, o.P, o.Side);
        foreach (Vector2[] l in v.L) w.AddLadder(l[0], l[1]);
        foreach (KeyValuePair<int, Vector2[][]> s in v.C) w.AddSlope(s.Key, s.Value[0], s.Value[1]);
        w.Finish();
        return w;
    }
    /// <summary>Walks the way like the game does: speed with inertia, eight directions, sliding along borders, slopes.</summary>
    static int replans; static List<string> why = new List<string>();
    static string Simulate(Wayfinder w, Wayfinder.Result r, ref Vector2 pos, float speed, Wayfinder.Goal[] goals)
    {
        int tries = 0;
        Walker k = new Walker();
        k.Set(r.Raw, pos, 1f); k.Obstacles = w.Obstacles;
        Vector2 v = Vector2.zero, p = pos;
        int ground = r.Raw[0].Ground; int ladder = 0; Vector2 lto = Vector2.zero;
        HashSet<int> dead = new HashSet<int>(); int hits = 0; k.Alive = delegate (int o) { return !dead.Contains(o); };
        for (int f = 0; f < 60 * 200; f++)
        {
            float now = 1f + f / 60f;
            Walker.Cmd c = k.Next(p, ladder != 0, false, now);
            if (k.Done) { pos = p; return null; }
            if (k.StuckFor > 1f && ladder == 0 && tries < 4)
            {
                // like the mod: plan again from where he really is
                tries++; replans++; why.Add("   NEU " + Wayfinder.F(p) + " Schritt " + k.Index + "/" + k.Count + " " + k.Current.Act + Wayfinder.F(k.Current.Pos) + " von " + Wayfinder.F(r.Raw[k.Index-1].Pos));
                Wayfinder.Goal[] one = new Wayfinder.Goal[] { goals[r.Tag] };
                Wayfinder.Result r2 = w.Plan(p, ground, one, 60000);
                if (!r2.Partial) { r2.Tag = r.Tag; r = r2; k.Set(r.Raw, p, now); continue; }
            }
            if (k.StuckFor > 3f) return "haengt bei " + Wayfinder.F(p) + " Schritt " + k.Index + " " + k.Current.Act + Wayfinder.F(k.Current.Pos) + " nach " + (f / 60) + " s";
            Step s = k.Current;
            if (ladder != 0)
            {
                p.y += 8f * c.Y;
                if (ladder > 0 ? p.y >= lto.y : p.y <= lto.y) { p = lto; ladder = 0; ground = s.Ground; v = Vector2.zero; }
                continue;
            }
            if ((s.Act == Act.LadderUp || s.Act == Act.LadderDown) && c.Y != 0 && Mathf.Abs(p.x - r.Raw[k.Index - 1].Pos.x) < 100f && Mathf.Abs(p.y - r.Raw[k.Index - 1].Pos.y) < 40f)
            { ladder = c.Y; lto = s.Pos; p.x = s.Pos.x; continue; }
            if (s.Act == Act.Jump || s.Act == Act.Drop) { p = s.Pos; ground = s.Ground; continue; }
            if (c.Hit && s.Act == Act.Smash && ++hits >= 5) { hits = 0; w.Remove(s.Obj); dead.Add(s.Obj); }
            Vector2 t = new Vector2(c.X, c.Y); if (c.X != 0 && c.Y != 0) t *= 0.7071f; t *= speed;
            v = Vector2.MoveTowards(v, t, 2.5f);
            Vector2 q = p + v;
            if (v.x != 0) q.y += w.SlopeShift(ground, p, q.x);
            int o;
            if (w.Blocked(p, q, out o) != 0)
            {
                bool ok = false;
                for (int a = 5; a <= 75 && !ok; a += 5)
                    for (int sg = -1; sg <= 1 && !ok; sg += 2)
                    {
                        float ang = a * sg * 0.01745329f; Vector2 d = q - p;
                        Vector2 q2 = p + new Vector2(d.x * Mathf.Cos(ang) - d.y * Mathf.Sin(ang), d.x * Mathf.Sin(ang) + d.y * Mathf.Cos(ang));
                        if (w.Blocked(p, q2, out o) == 0) { q = q2; ok = true; }
                    }
                if (!ok) { q = p; v = Vector2.zero; }
            }
            p = q;
        }
        return "Zeit abgelaufen bei " + Wayfinder.F(p) + " Schritt " + k.Index;
    }

    static bool walk = true; static float speed = 9f;

    public static string Run(string file, float fx, float fy, string only, bool verbose)
    {
        List<Level> all = new List<Level>(); Level c = null;
        foreach (string line in File.ReadAllLines(file))
        {
            string[] p = line.Split(new char[] { ' ' });
            switch (p[0])
            {
                case "LEVEL": c = new Level { Name = p[1] }; all.Add(c); break;
                case "START": c.Start = new Vector2(N(p[1]), N(p[2])); break;
                case "G": c.GN.Add(p[2]); c.GH.Add(N(p[3])); break;
                case "S": c.S.Add(new KeyValuePair<int, Vector2[]>(int.Parse(p[1]), Pts(p, 2))); break;
                case "B": c.B.Add(new Bord { G = int.Parse(p[1]), Side = int.Parse(p[2]), P = Pts(p, 3) }); break;
                case "O": c.O.Add(new Obst { Side = int.Parse(p[1]), C = new Vector2(N(p[2]), N(p[3])), P = Pts(p, 4) }); break;
                case "C":
                    int bar = Array.IndexOf(p, "|"); string[] zp = new string[bar]; Array.Copy(p, zp, bar);
                    c.C.Add(new KeyValuePair<int, Vector2[][]>(int.Parse(p[1]), new Vector2[][] { Pts(zp, 2), Pts(p, bar + 1) })); break;
                case "L": c.L.Add(new Vector2[] { new Vector2(N(p[1]), N(p[2])), new Vector2(N(p[3]), N(p[4])) }); break;
                case "Z": c.Z.Add(new Zone { Name = p[1], Mode = int.Parse(p[2]), Min = new Vector2(N(p[3]), N(p[4])), Max = new Vector2(N(p[5]), N(p[6])), End = p[7] == "1" }); break;
            }
        }
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        int fails = 0, plans = 0; double maxMs = 0, sumMs = 0;
        foreach (Level v in all)
        {
            if (only.Length > 0 && v.Name.IndexOf(only) < 0) continue;
            if (v.Z.Count == 0) { sb.AppendLine(v.Name + ": keine Kampfzonen"); continue; }
            Vector2 pos = v.Start; int ground = -1;
            Vector2 off = new Vector2(100, 300), half = new Vector2(960, 540);
            string order = ""; bool bad = false; int jumps = 0, drops = 0, smash = 0, ladders = 0;
            List<string> det = new List<string>();
            List<Zone> open = new List<Zone>(v.Z);
            while (open.Count > 0)
            {
                Wayfinder w = Build(v, fx, fy);
                if (verbose && open.Count == v.Z.Count) det.Add("   " + w.Describe());
                Wayfinder.Goal[] goals = new Wayfinder.Goal[open.Count];
                for (int i = 0; i < open.Count; i++)
                {
                    Zone z = open[i];
                    if (z.Mode == 1) goals[i] = new Wayfinder.Goal { Min = z.Min - half - off + new Vector2(120, 30), Max = z.Max + half - off - new Vector2(120, 30), Tag = i };
                    else goals[i] = new Wayfinder.Goal { Min = z.Min, Max = z.Max, Tag = i };
                }
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                Wayfinder.Result r = w.Plan(pos, ground, goals, 60000);
                double ms = sw.Elapsed.TotalMilliseconds; plans++; sumMs += ms; if (ms > maxMs) maxMs = ms;
                string zn = r.Tag >= 0 ? open[r.Tag].Name : "?";
                if (verbose || r.Partial) det.Add("   -> " + zn + " " + (r.Partial ? "TEILWEG" : "ok") + " " + r.Expanded + " Knoten " + ms.ToString("F0") + " ms, " + r.Info + " " + Wayfinder.Text(verbose ? r.Raw : r.Path));
                if (r.Partial) { bad = true; fails++; break; }
                List<int> gone = new List<int>();
                foreach (Step s in r.Path)
                {
                    if (s.Act == Act.Jump) jumps++; else if (s.Act == Act.Drop) drops++; else if (s.Act == Act.LadderUp || s.Act == Act.LadderDown) ladders++;
                    else if (s.Act == Act.Smash) { smash++; if (!gone.Contains(s.Obj)) gone.Add(s.Obj); }
                }
                if (walk)
                {
                    string why = Simulate(w, r, ref pos, speed, goals);
                    if (why != null) { bad = true; fails++; det.Add("   LAUFEN " + zn + ": " + why + " | " + Wayfinder.Text(r.Raw)); }
                }
                gone.Sort(); for (int i = gone.Count - 1; i >= 0; i--) v.O.RemoveAt(gone[i]);
                if (!walk) pos = r.Path[r.Path.Count - 1].Pos; ground = r.Path[r.Path.Count - 1].Ground;
                order += " " + zn;
                open.RemoveAt(r.Tag);
            }
            sb.AppendLine((bad ? "FEHLER " : "ok     ") + v.Name + ": Leitern " + ladders + ", Spruenge " + jumps + ", Hinunter " + drops + ", Zerschlagen " + smash + ", Reihenfolge" + order);
            foreach (string d in det) sb.AppendLine(d);
        }
        foreach (string y in why) sb.AppendLine(y);
        sb.AppendLine("Fehlschlaege " + fails + ", Planungen " + plans + ", im Mittel " + (sumMs / Math.Max(1, plans)).ToString("F0") + " ms, Neuplanungen " + replans + ", laengste " + maxMs.ToString("F0") + " ms");
        return sb.ToString();
    }
}
