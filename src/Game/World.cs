using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Gameplay;
using Gameplay.Actor;
using Gameplay.Player;
using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Takes a snapshot of the level's collision for the Wayfinder (main thread, only reads the scene).</summary>
    public static class World
    {
        private static readonly Dictionary<GroundCollider, int> _index = new Dictionary<GroundCollider, int>();
        private static string _sig = "";

        public static void OnSceneLoaded() { _index.Clear(); _sig = ""; }

        public static Vector2 Feet(Main p)
        {
            Vector2 f = new Vector2(200f, 8f);
            try { Vector2 g = p.groundedObject.groundFeetColliderSize; if (g.x >= 10f && g.x <= 400f && g.y >= 1f && g.y <= 200f) f = g; } catch { }
            return f;
        }

        public static Wayfinder Build(Main p)
        {
            Wayfinder w = new Wayfinder(Feet(p));
            _index.Clear();
            // slices: the game keeps only one of them active, all belong to one ground
            HashSet<GroundCollider> slices = new HashSet<GroundCollider>();
            foreach (PlatformCutAreas pa in UnityEngine.Object.FindObjectsOfType<PlatformCutAreas>())
            {
                int gi = -1;
                foreach (GroundCollider g in pa.GetComponentsInChildren<GroundCollider>(true))
                {
                    if (g.GetComponentsInChildren<PlatformCutArea>(true).Length == 0) continue;
                    if (gi < 0) gi = w.AddGround(g.name, Height(g));
                    _index[g] = gi;
                    slices.Add(g);
                }
            }
            GroundCollider[] active = UnityEngine.Object.FindObjectsOfType<GroundCollider>();
            foreach (GroundCollider g in active)
            {
                if (_index.ContainsKey(g)) continue;
                int gi = -1;
                foreach (GroundCollider l in g.links) if (l != null && _index.TryGetValue(l, out gi)) break; else gi = -1;
                if (gi < 0) gi = w.AddGround(g.name, Height(g));
                _index[g] = gi;
            }
            HashSet<BorderCollider> done = new HashSet<BorderCollider>();
            foreach (KeyValuePair<GroundCollider, int> kv in _index)
            {
                GroundCollider g = kv.Key;
                bool slice = slices.Contains(g);
                PolygonCollider2D c = g.surface != null ? g.surface : g.GetComponent<PolygonCollider2D>();
                if (c != null)
                    for (int i = 0; i < c.pathCount; i++)
                    {
                        Vector2[] pts = c.GetPath(i);
                        for (int k = 0; k < pts.Length; k++) pts[k] = c.transform.TransformPoint(pts[k] + c.offset);
                        w.AddSurface(kv.Value, pts);
                    }
                foreach (BorderCollider b in g.GetComponentsInChildren<BorderCollider>(slice))
                {
                    if (!done.Add(b)) continue;
                    if (slice && !ActiveBelow(b.transform, g.transform)) continue;
                    if (b.simpleBorder) { AddObstacle(w, b); continue; }
                    w.AddBorder(Points(b), (int)b.sideMode, kv.Value, -1);
                }
                foreach (SlopeLine sl in g.GetComponentsInChildren<SlopeLine>(slice))
                {
                    PolygonCollider2D z = sl.GetComponent<PolygonCollider2D>();
                    EdgeCollider2D e = sl.GetComponent<EdgeCollider2D>();
                    if (z == null || e == null || z.pathCount == 0) continue;
                    Vector2[] pts = z.GetPath(0);
                    for (int k = 0; k < pts.Length; k++) pts[k] = z.transform.TransformPoint(pts[k] + z.offset);
                    w.AddSlope(kv.Value, pts, EdgePoints(e));
                }
            }
            foreach (BorderCollider b in UnityEngine.Object.FindObjectsOfType<BorderCollider>())
            {
                if (!done.Add(b)) continue;
                if (b.simpleBorder) AddObstacle(w, b);
                else w.AddBorder(Points(b), (int)b.sideMode, -1, -1);
            }
            // obstacles that the game switches on when the camera comes closer
            foreach (TriggerZoneActivate t in UnityEngine.Object.FindObjectsOfType<TriggerZoneActivate>())
                foreach (BorderCollider b in t.GetComponentsInChildren<BorderCollider>(true))
                    if (b.simpleBorder && done.Add(b)) AddObstacle(w, b);
            foreach (LadderCollider l in UnityEngine.Object.FindObjectsOfType<LadderCollider>())
            {
                Bounds b = l.bounds;
                w.AddLadder(b.min, b.max);
            }
            w.Finish();
            string sig = w.Describe();
            if (sig != _sig) { _sig = sig; Log.Write("Wegfinder-Welt: " + sig); }
            return w;
        }

        private static float Height(GroundCollider g)
        {
            if (g.heightValue != 0f) return g.heightValue;
            PolygonCollider2D c = g.GetComponent<PolygonCollider2D>();
            return c != null ? c.transform.TransformPoint(c.offset).y + g.heightOffset : 0f;
        }

        private static bool ActiveBelow(Transform t, Transform top)
        {
            while (t != null && t != top) { if (!t.gameObject.activeSelf) return false; t = t.parent; }
            return true;
        }

        private static Vector2[] Points(BorderCollider b)
        {
            if (b.points != null && b.points.Length > 1) return b.points;
            EdgeCollider2D e = b.GetComponent<EdgeCollider2D>();
            return e != null ? EdgePoints(e) : null;
        }

        private static Vector2[] EdgePoints(EdgeCollider2D e)
        {
            // like the game: position and offset, no scale
            Vector2 o = (Vector2)e.transform.position + e.offset;
            Vector2[] pts = e.points;
            for (int i = 0; i < pts.Length; i++) pts[i] += o;
            return pts;
        }

        private static void AddObstacle(Wayfinder w, BorderCollider b)
        {
            Vector2[] pts = Points(b);
            if (pts == null || pts.Length < 2) return;
            Vector2 mid = Vector2.zero;
            foreach (Vector2 v in pts) mid += v;
            mid /= pts.Length;
            DecoratorObject d = b.GetComponentInParent<DecoratorObject>();
            Transform t = b.transform.parent;
            while (d == null && t != null) { d = t.GetComponent<DecoratorObject>(); t = t.parent; }
            if (d == null) { w.AddBorder(pts, (int)b.sideMode, -1, -1); return; }   // a mast: cannot be smashed
            if (d.state != null && d.state.KO) return;
            int i = w.AddObstacle(Center(d, mid), pts, (int)b.sideMode);
            w.Obstacles[i].Name = Name(d.transform);
            w.Obstacles[i].Ref = b;
            w.Obstacles[i].Owner = d;
        }

        /// <summary>Where the game measures the strike depth.</summary>
        public static Vector2 Center(DecoratorObject d, Vector2 near)
        {
            Vector2 c = d.transform.position;
            try { if (d.isActiveAndEnabled) { Vector2 m = d.motion.Position; if (Vector2.Distance(m, near) < 700f) c = m; } } catch { }
            return Vector2.Distance(c, near) < 700f ? c : near;
        }

        public static int GroundOf(GroundCollider g)
        {
            int i;
            if (g == null) return -1;
            if (_index.TryGetValue(g, out i)) return i;
            foreach (GroundCollider l in g.links) if (l != null && _index.TryGetValue(l, out i)) return i;
            return -1;
        }

        public static bool Standing(Wayfinder.Obstacle o)
        {
            BorderCollider b = o.Ref as BorderCollider;
            return b != null && b.gameObject != null;
        }

        /// <summary>Spoken name of a destructible object from its object names (barrel, rock, barricade ...).</summary>
        public static string Name(Transform t)
        {
            for (int i = 0; t != null && i < 4; i++, t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (n.StartsWith("tonneau")) return Loc.T("obj_barrel");
                if (n.StartsWith("barricade")) return Loc.T("obj_barricade");
                if (n.StartsWith("rock")) return Loc.T("obj_rock");
                if (n.StartsWith("cata")) return Loc.T("obj_catapult");
                if (n.StartsWith("portegeole_pierre")) return Loc.T("obj_stonedoor");
                if (n.StartsWith("portegeole")) return Loc.T("obj_celldoor");
                if (n.StartsWith("portecamp")) return Loc.T("obj_gate");
                if (n.StartsWith("boatmast")) return Loc.T("obj_mast");
            }
            return Loc.T("obj_any");
        }
    }
}
