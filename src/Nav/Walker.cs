using System.Collections.Generic;
using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Follows a planned way with the eight stick directions of the game (automatic walking). No engine calls,
    /// so the offline test can run it through every level.</summary>
    public class Walker
    {
        public struct Cmd { public int X, Y; public bool Jump, Hit; }

        // the heroes need about 30 px to stop
        private const float Tol = 24f;

        private readonly List<Step> _p = new List<Step>();
        private int _i;
        private Vector2 _lastPos;
        private float _movedAt, _hitAt, _jumpAt, _smashAt;
        public List<Wayfinder.Obstacle> Obstacles = new List<Wayfinder.Obstacle>();
        /// <summary>Is this obstacle still standing?</summary>
        public System.Func<int, bool> Alive;
        public float HalfWidth = 100f;
        /// <summary>Hit obstacles in the way himself; otherwise he stops in front of them and the player hits.</summary>
        public bool AutoSmash = true;
        /// <summary>Standing in front of an obstacle that the player has to smash.</summary>
        public bool Waiting;
        /// <summary>Seconds spent hitting the current obstacle.</summary>
        public float SmashFor;
        private bool _wasLadder;

        public int Index { get { return _i; } }
        public int Count { get { return _p.Count; } }
        public bool Done { get { return _i >= _p.Count; } }
        /// <summary>Seconds without any movement although the stick is held.</summary>
        public float StuckFor;
        public Act CurrentAct { get { return Done ? Act.Walk : _p[_i].Act; } }
        public Step Current { get { return _p[Mathf.Min(_i, _p.Count - 1)]; } }

        public void Set(List<Step> raw, Vector2 pos, float now)
        {
            _p.Clear();
            _p.AddRange(raw);
            _i = 1;
            _lastPos = pos;
            _movedAt = now;
            StuckFor = 0f;
            SmashFor = 0f;
            _smashAt = 0f;
            _wasLadder = false;
        }

        public void Clear() { _p.Clear(); _i = 0; Waiting = false; StuckFor = 0f; SmashFor = 0f; }

        /// <summary>The hero cannot act now (being hit, hitting): this time does not count as being stuck.</summary>
        public void Hold(Vector2 pos, float now) { _lastPos = pos; _movedAt = now; StuckFor = 0f; }

        private static int Sign(float v, float tol) { return v > tol ? 1 : v < -tol ? -1 : 0; }

        public Cmd Next(Vector2 pos, bool ladder, bool air, float now)
        {
            Cmd c = new Cmd();
            Waiting = false;
            if (Done) return c;
            Step s = _p[_i];
            Vector2 from = _p[_i - 1].Pos;
            switch (s.Act)
            {
                case Act.LadderUp:
                case Act.LadderDown:
                    if (ladder) _wasLadder = true;
                    else if (_wasLadder && !air) { _wasLadder = false; _i++; break; }
                    c.Y = s.Act == Act.LadderUp ? 1 : -1;
                    if (!ladder) c.X = Sign(from.x - pos.x, 45f);
                    break;
                case Act.Jump:
                    c.X = Sign(s.Pos.x - pos.x, 8f);
                    c.Y = 1;
                    if (!air && now - _jumpAt > 0.7f) { _jumpAt = now; c.Jump = true; }
                    if (!air && pos.y > (from.y + s.Pos.y) * 0.5f && Mathf.Abs(pos.y - s.Pos.y) < 120f) _i++;
                    break;
                case Act.Drop:
                    c.X = Sign(s.Pos.x - from.x, 5f);
                    if (c.X == 0) c.Y = -1;
                    if (!air && Mathf.Abs(pos.y - s.Pos.y) < 150f) { _i++; }
                    break;
                case Act.Smash:
                    int side = s.Pos.x >= from.x ? 1 : -1;
                    bool alive = s.Obj >= 0 && s.Obj < Obstacles.Count && (Alive == null || Alive(s.Obj));
                    if (!alive)
                    {
                        // gone: walk on through the place where it stood
                        _smashAt = 0f;
                        if (_i == _p.Count - 1) { _i++; break; }
                        c.X = Sign(s.Pos.x - pos.x, Tol);
                        c.Y = Sign(s.Pos.y - pos.y, 45f);
                        if (c.X != side) { _i++; }
                        break;
                    }
                    Wayfinder.Obstacle o = Obstacles[s.Obj];
                    float gap = (side > 0 ? o.Min.x - pos.x : pos.x - o.Max.x) - HalfWidth;
                    c.Y = Sign(s.Pos.y - pos.y, 40f);
                    if (gap > 25f) { c.X = side; _smashAt = 0f; break; }
                    if (c.Y != 0 && _smashAt == 0f) break;
                    c.Y = 0;
                    if (_smashAt == 0f) _smashAt = now;
                    SmashFor = now - _smashAt;
                    if (!AutoSmash) { Waiting = true; break; }
                    // every 1.5 s one short step towards it, in case the hits do not reach it
                    if ((now - _smashAt) % 1.5f > 1.35f) c.X = side;
                    else if (now - _hitAt > 0.24f) { _hitAt = now; c.Hit = true; }
                    break;
                default:
                    c.X = Sign(s.Pos.x - pos.x, Tol);
                    c.Y = Sign(s.Pos.y - pos.y, Tol);
                    bool there = c.X == 0 && c.Y == 0;
                    if (!there && _i + 1 < _p.Count)
                    {
                        // already past this point on the way to the next one
                        Vector2 d = s.Pos - from, e = pos - from;
                        float l = d.sqrMagnitude;
                        if (l > 1f)
                        {
                            float t = (d.x * e.x + d.y * e.y) / l;
                            if (t >= 1f && Vector2.Distance(pos, s.Pos) < 60f) there = true;
                        }
                    }
                    // a border keeps him a little away from the point: close enough, go on
                    if (!there && StuckFor > 0.25f && Vector2.Distance(pos, s.Pos) < 70f) there = true;
                    if (there)
                    {
                        _i++;
                        _movedAt = now; StuckFor = 0f;
                        if (!Done && _p[_i].Act == Act.Walk) return Next(pos, ladder, air, now);
                    }
                    break;
            }
            // movement check
            if (Vector2.Distance(pos, _lastPos) > 3f || (c.X == 0 && c.Y == 0)) { _lastPos = pos; _movedAt = now; }
            StuckFor = now - _movedAt;
            return c;
        }
    }
}
