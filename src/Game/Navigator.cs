using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading;
using Gameplay;
using Gameplay.Actor;
using Gameplay.Fight;
using Gameplay.Player;
using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Way to the next fight area (the game moves on only when the next one is reached, the last one ends the
    /// mission) or, in the destruction missions, to the next object. Two ways to use it:
    /// - automatic walking: the hero walks, climbs and smashes obstacles by himself, any own input stops it,
    /// - guidance: a tone leads to the next waypoint, the player steers.
    /// The way is planned by the Wayfinder in a background thread on a snapshot of the level (World).</summary>
    public static class Navigator
    {
        public static bool Guide, Walk;

        // plan
        private class Job
        {
            public Wayfinder World;
            public Vector2 Start;
            public int Ground, Id;
            public Wayfinder.Goal[] Goals;
            public Target[] Targets;
            public Wayfinder.Result Result;
            public Exception Error;
            public int Ms;
            public volatile bool Done;
            public bool Speak;       // only tell the way (Shift+F8)
        }

        private class Target
        {
            public TriggerZoneFightZone Zone;
            public DecoratorObject Object;
            public bool Open { get { return Zone != null ? Zone.isActiveAndEnabled : Object != null && Object.state != null && !Object.state.KO; } }
            public string Name { get { return Zone != null && Zone.transform.parent != null ? Zone.transform.parent.name : Object != null ? Object.transform.parent != null ? Object.transform.parent.name : Object.name : "?"; } }
        }

        private static Job _job;
        private static int _jobId;
        private static bool _wantPlan, _wantSpeak;
        private static float _planAt;

        // current way
        private static Target _target;
        private static Wayfinder _world;
        private static readonly List<Step> _path = new List<Step>();
        private static bool _partial;
        private static int _wp;
        private static readonly Walker _walker = new Walker();
        private static readonly Dictionary<int, int> _tight = new Dictionary<int, int>();   // zone -> how far into it

        private static bool _paused;
        private static float _nextBeep, _nextLog, _fullPlanAt;
        private static int _saidWp = -1, _actSaidWp = -1;
        private static float _sceneAt;
        private static bool _roomLogged;
        private static float _noTargetSaid = -100f;
        private static float _maxHeight;

        // walking
        private static float _ownSince = -1f, _ownFree = -1f;
        private static bool _neutral;          // own stick was released since the start
        private static float _arrivedAt = -1f, _enemyAt = -100f, _enemyNoAt = -100f;
        private static bool _ignoreEnemy;
        private static bool _enemyHold;
        private static int _replans;
        private static Vector2 _replanPos;
        private static int _saidIndex = -1;
        private static bool _waitSaid;
        private static string _stopWhy;

        public static bool Active { get { return Guide || Walk; } }

        public static void OnSceneLoaded()
        {
            StopWalk(null);
            _target = null;
            _world = null;
            _path.Clear();
            _tight.Clear();
            _paused = false;
            _job = null;
            _wantPlan = _wantSpeak = false;
            _sceneAt = Time.realtimeSinceStartup;
            _roomLogged = false;
            World.OnSceneLoaded();
            Guide = Settings.NavAutoStart;
            _wantPlan = Guide;
        }

        // ================= keys =================

        public static void ToggleGuide()
        {
            if (!GameInfo.InLevel) { Speech.Say(Loc.T("no_player"), true); return; }
            if (Missions.NoWay()) return;
            Guide = !Guide;
            if (!Guide) { Speech.Say(Loc.T("nav_off"), true); if (!Walk) _path.Clear(); return; }
            if (Walk) StopWalk(null);
            Reset();
            _planAt = 0f;
            Speech.Say(Loc.T("nav_on"), true);
        }

        public static void ToggleWalk()
        {
            if (!GameInfo.InLevel) { Speech.Say(Loc.T("no_player"), true); return; }
            if (Walk) { StopWalk("walk_off"); return; }
            if (Missions.NoWay()) return;
            if (!AutoInput.Ready) { Speech.Say(Loc.T("walk_unavailable"), true); return; }
            if (FightZone.current != null) { Speech.Say(Loc.T("nav_in_fight"), true); return; }
            float now = Time.realtimeSinceStartup;
            _ignoreEnemy = false;
            if (Combat.Nearest != null && Combat.NearestDist < 450f)
            {
                // a second press goes on in spite of the enemy (it may be out of reach)
                if (now - _enemyNoAt > 5f) { _enemyNoAt = now; Speech.Say(Loc.T("walk_enemy_no"), true); return; }
                _ignoreEnemy = true;
            }
            Walk = true;
            _planAt = 0f;
            _neutral = false;
            _enemyHold = false;
            _replans = 0;
            Reset();
            Speech.Say(Loc.T("walk_on"), true);
            Log.Write("Hinfuehren an");
        }

        private static void Reset()
        {
            _path.Clear();
            _walker.Clear();
            _target = null;
            _saidWp = _actSaidWp = _saidIndex = -1;
            _arrivedAt = -1f;
            _wantPlan = true;
        }

        private static void StopWalk(string key)
        {
            if (Walk) Log.Write("Hinfuehren aus" + (key != null ? " (" + key + ")" : ""));
            Walk = false;
            _walker.Clear();
            _arrivedAt = -1f;
            AutoInput.Release();
            if (key != null) Speech.Say(Loc.T(key), true);
        }

        /// <summary>Shift+F8 / right stick up: the next goal with the way, spoken when it is planned.</summary>
        public static void SayWhere()
        {
            if (!GameInfo.InLevel) { Speech.Say(Loc.T("no_player"), true); return; }
            if (Missions.NoWay()) return;
            if (FightZone.current != null) { Speech.Say(Combat.WhereText(), true); return; }
            _wantSpeak = true;
        }

        private static string WayText(Job j)
        {
            Wayfinder.Result r = j.Result;
            Vector2 pp = GameInfo.Player.Position;
            if (r == null || r.Tag < 0 || r.Path.Count < 2) return Loc.T("nav_noway");
            Target t = j.Targets[r.Tag];
            string s = GoalText(t, pp, r);
            if (t.Object == null) s += " " + Loc.T("nav_waylen", GameInfo.Meters(r.Length));
            int jumps = 0, ladders = 0, smash = 0;
            foreach (Step st in r.Path) { if (st.Act == Act.Jump) jumps++; if (st.Act == Act.LadderUp || st.Act == Act.LadderDown) ladders++; if (st.Act == Act.Smash) smash++; }
            if (t.Object != null) smash--;
            if (ladders > 0) s += " " + Loc.T(ladders == 1 ? "nav_has_ladder1" : "nav_has_ladder", ladders);
            if (jumps > 0) s += " " + Loc.T(jumps == 1 ? "nav_has_jump1" : "nav_has_jump", jumps);
            if (smash > 0) s += " " + Loc.T(smash == 1 ? "nav_has_smash1" : "nav_has_smash", smash);
            if (r.Partial) s += " " + Loc.T("nav_partial_short");
            return s;
        }

        private static string GoalText(Target t, Vector2 pp, Wayfinder.Result r)
        {
            string dir = GameInfo.Direction(pp, r.Path[r.Path.Count - 1].Pos);
            return t.Object != null ? Loc.T("nav_target_obj", World.Name(t.Object.transform), dir) : Loc.T("nav_target", dir);
        }

        // ================= targets =================

        private static List<Target> Targets()
        {
            List<Target> l = new List<Target>();
            foreach (DecoratorObject d in Missions.ToDestroy()) l.Add(new Target { Object = d });
            if (l.Count > 0) return l;
            foreach (TriggerZoneFightZone z in UnityEngine.Object.FindObjectsOfType<TriggerZoneFightZone>())
                if (z != null && z.isActiveAndEnabled && z.initialBounds != null) l.Add(new Target { Zone = z });
            return l;
        }

        private static bool Same(Target a, Target b)
        {
            return a != null && b != null && a.Zone == b.Zone && a.Object == b.Object;
        }

        /// <summary>Box the hero has to reach. A camera zone starts as soon as the camera touches it: the box is the zone
        /// widened by half the screen, minus where the camera is relative to the hero.</summary>
        private static Wayfinder.Goal ZoneGoal(TriggerZoneFightZone z, Main p, int tag)
        {
            Bounds2D b = z.initialBounds;
            Vector2 min = b.min, max = b.max;
            int tight;
            _tight.TryGetValue(z.GetInstanceID(), out tight);
            if (z.triggerMode != TriggerZoneBTU.TriggerMode.Player && Game.gameCamera != null && tight < 2)
            {
                Vector2 half = Game.gameCamera.currentHalfSize;
                Vector2 off = (Vector2)Game.gameCamera.transform.position - p.Position;
                off.x = Mathf.Clamp(off.x, -200f, 200f);
                off.y = Mathf.Clamp(off.y, 0f, 450f);
                Vector2 inset = tight == 0 ? new Vector2(120f, 30f) : new Vector2(500f, 200f);
                min = b.min - half - off + inset;
                max = b.max + half - off - inset;
                if (min.x > max.x) min.x = max.x = (min.x + max.x) * 0.5f;
                if (min.y > max.y) min.y = max.y = (min.y + max.y) * 0.5f;
            }
            return new Wayfinder.Goal { Min = min, Max = max, Tag = tag };
        }

        // ================= planning =================

        private static bool StartJob(Main p, bool speak)
        {
            Job j = new Job { Id = ++_jobId, Speak = speak };
            List<Target> all = Targets();
            if (!speak && _target != null && _target.Open)
            {
                // keep the goal once chosen
                foreach (Target t in all) if (Same(t, _target)) { all.Clear(); all.Add(t); break; }
            }
            if (all.Count == 0) return false;
            j.World = World.Build(p);
            Vector2 feet = World.Feet(p);
            List<Wayfinder.Goal> goals = new List<Wayfinder.Goal>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Zone != null) { goals.Add(ZoneGoal(all[i].Zone, p, i)); continue; }
                foreach (Wayfinder.Obstacle o in j.World.Obstacles)
                {
                    if (!ReferenceEquals(o.Owner, all[i].Object)) continue;
                    // next to it, on its line
                    float hx = feet.x * 0.5f;
                    goals.Add(new Wayfinder.Goal { Min = new Vector2(o.Min.x - hx - 70f, o.Center.y - 60f), Max = new Vector2(o.Min.x - hx - 3f, o.Center.y + 60f), Tag = i });
                    goals.Add(new Wayfinder.Goal { Min = new Vector2(o.Max.x + hx + 3f, o.Center.y - 60f), Max = new Vector2(o.Max.x + hx + 70f, o.Center.y + 60f), Tag = i });
                }
            }
            if (goals.Count == 0) return false;
            j.Targets = all.ToArray();
            j.Goals = goals.ToArray();
            j.Start = p.Position;
            GroundCollider cg = null;
            try { cg = p.groundedObject.currentGround; } catch { }
            j.Ground = World.GroundOf(cg);
            _job = j;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                    j.Result = j.World.Plan(j.Start, j.Ground, j.Goals, 60000);
                    j.Ms = (int)sw.ElapsedMilliseconds;
                }
                catch (Exception e) { j.Error = e; }
                j.Done = true;
            });
            return true;
        }

        private static void FinishJob(Main p, float now)
        {
            Job j = _job;
            _job = null;
            if (j.Error != null) { Log.Error("Wegfinder", j.Error); if (Walk) StopWalk("nav_noway"); return; }
            Wayfinder.Result r = j.Result;
            string name = r.Tag >= 0 ? j.Targets[r.Tag].Name : "?";
            Log.Write("Wegfinder: " + r.Expanded + " Knoten in " + j.Ms + " ms, Start " + Wayfinder.F(j.Start) + " Boden " + j.Ground + ", Ziel " + name + (r.Partial ? ", NUR TEILWEG " : ", ") + r.Info + " Weg " + r.Length.ToString("F0") + ": " + Wayfinder.Text(r.Raw));
            if (j.Speak) { Speech.Say(WayText(j), true); return; }
            if (!Active) return;
            Vector2 pp = p.Position;
            if (r.Tag < 0 || r.Raw.Count == 0) { _path.Clear(); if (Walk) StopWalk("nav_noway"); else SayOnce(Loc.T("nav_noway"), now); return; }
            Target t = j.Targets[r.Tag];
            bool newTarget = !Same(t, _target);
            bool changed = newTarget || _path.Count < 2 || r.Partial != _partial || Differs(r.Path) || OffPath(pp);
            _target = t;
            _partial = r.Partial;
            if (changed) { _world = j.World; _path.Clear(); _path.AddRange(r.Path); _wp = 1; _saidWp = _actSaidWp = -1; }
            if (Walk)
            {
                List<Step> raw = new List<Step>(r.Raw);
                _walker.Obstacles = j.World.Obstacles;
                _walker.Alive = delegate (int i) { return World.Standing(j.World.Obstacles[i]); };
                _walker.HalfWidth = World.Feet(p).x * 0.5f;
                _walker.AutoSmash = Settings.WalkSmash;
                if (t.Object != null && !r.Partial)
                    for (int i = 0; i < j.World.Obstacles.Count; i++)
                        if (ReferenceEquals(j.World.Obstacles[i].Owner, t.Object))
                        {
                            Wayfinder.Obstacle o = j.World.Obstacles[i];
                            raw.Add(new Step { Pos = new Vector2((o.Min.x + o.Max.x) * 0.5f, o.Center.y), Act = Act.Smash, Obj = i, Ground = raw[raw.Count - 1].Ground });
                            break;
                        }
                _walker.Set(raw, pp, now);
                _saidIndex = -1;
                _arrivedAt = -1f;
                _waitSaid = false;
            }
            if (newTarget) Speech.Say(WayText(j), false);
            else if (r.Partial && changed && !Walk) SayOnce(Loc.T("nav_partial_short"), now);
        }

        private static void SayOnce(string text, float now)
        {
            if (now - _noTargetSaid < 20f) return;
            _noTargetSaid = now;
            Speech.Say(text, false);
        }

        // ================= every frame =================

        public static void Update()
        {
            Main p = GameInfo.InLevel ? GameInfo.Player : null;
            if (p == null) { if (Walk) StopWalk(null); return; }
            float now = Time.realtimeSinceStartup;
            if (!_roomLogged && now - _sceneAt > 3f) { _roomLogged = true; LogRoom("Levelstart"); }
            float h = p.motion.coords.height;
            if (h > _maxHeight + 5f) { _maxHeight = h; if (h > 100f) Log.Write("Groesste Sprunghoehe bisher: " + h.ToString("F0")); }
            if (now >= _nextLog)
            {
                _nextLog = now + 2f;
                string ground = "";
                try { ground = p.groundedObject.currentGround != null ? " Boden " + p.groundedObject.currentGround.name : ""; } catch { }
                Log.Proto("bewegung", "Spieler " + Fmt(p.Position) + " h " + h.ToString("F0") + ground + " Zustand " + StateName(p) + (FightZone.current != null ? " Kampf " + FightZone.current.name : "") + (Walk ? " Hinfuehren Schritt " + _walker.Index + "/" + _walker.Count : Guide ? " Fuehrung Wegpunkt " + _wp + "/" + _path.Count : ""));
            }
            if (_stopWhy != null) { string w = _stopWhy; _stopWhy = null; StopWalk(w); }
            if (_job != null && _job.Done) FinishJob(p, now);
            if (!GameInfo.Quiet) CheckBlocked(p, now);
            if (GameInfo.Quiet) return;
            if (_wantSpeak && _job == null) { _wantSpeak = false; if (!StartJob(p, true)) Speech.Say(Loc.T("nav_no_target"), true); }
            if (!Active) return;
            if (FightZone.current != null)
            {
                _paused = true;
                if (Walk) StopWalk(null);
                return;
            }
            if (_paused) { _paused = false; Reset(); }
            bool grounded = h <= 5f && IsState(p, p.states.grounded);
            if (_target != null && !_target.Open) { Reset(); }
            if (!Walk && (now >= _fullPlanAt || (_path.Count >= 2 && now >= _planAt && OffPath(p.Position)))) _wantPlan = true;
            if (_wantPlan && _job == null && grounded && now >= _planAt)
            {
                _wantPlan = false;
                _planAt = now + 1f;
                _fullPlanAt = now + 6f;
                if (!StartJob(p, false))
                {
                    _path.Clear();
                    _target = null;
                    if (Missions.Destroying) { if (Walk) StopWalk(null); }
                    else if (Walk) StopWalk("nav_no_target");
                    else SayOnce(Loc.T("nav_no_target"), now);
                    return;
                }
            }
            if (Walk) UpdateWalk(p, now);
            else UpdateGuide(p, now, h > 5f);
        }

        private static bool IsState(Main p, IPlayerState s)
        {
            try { return ReferenceEquals(p.states.currentState, s); } catch { return false; }
        }

        // ================= automatic walking =================

        private static void UpdateWalk(Main p, float now)
        {
            Vector2 pp = p.Position;
            // stray enemies: stand still and let the player fight
            bool enemy = !_ignoreEnemy && Combat.Nearest != null && Combat.NearestDist < 450f;
            if (enemy)
            {
                _enemyAt = now;
                if (!_enemyHold) { _enemyHold = true; Speech.Say(Loc.T("walk_enemy"), true); Log.Write("Hinfuehren wartet, Gegner in " + Combat.NearestDist.ToString("F0")); }
                return;
            }
            if (_enemyHold)
            {
                if (now - _enemyAt < 1.2f || AutoInput.OwnMove(p.controller)) return;
                _enemyHold = false;
                _neutral = false;
                Speech.Say(Loc.T("walk_again"), false);
                Reset();
                return;
            }
            if (_walker.Count == 0) return;
            if (_walker.Done)
            {
                if (_arrivedAt < 0f) { _arrivedAt = now; return; }
                if (now - _arrivedAt < 1.3f) return;
                _arrivedAt = -1f;
                if (_partial) { StopWalk("nav_partial"); return; }
                if (_target != null && _target.Zone != null)
                {
                    int id = _target.Zone.GetInstanceID(), tight;
                    _tight.TryGetValue(id, out tight);
                    Log.Write("Am Ziel, aber der Kampfbereich beginnt nicht: " + _target.Name + ", Stufe " + tight + ", Spieler " + Fmt(pp) + ", Kamera " + (Game.gameCamera != null ? Fmt(Game.gameCamera.transform.position) : "?"));
                    if (tight >= 2) { _tight.Remove(id); StopWalk("walk_nothing"); return; }
                    _tight[id] = tight + 1;
                }
                _path.Clear();
                _walker.Clear();
                _wantPlan = true;
                return;
            }
            // what he is about to do
            if (_saidIndex != _walker.Index)
            {
                _saidIndex = _walker.Index;
                Step s = _walker.Current;
                string t = null;
                if (s.Act == Act.LadderUp) t = Loc.T("walk_ladder_up");
                else if (s.Act == Act.LadderDown) t = Loc.T("walk_ladder_down");
                else if (s.Act == Act.Jump) t = Loc.T("walk_jump");
                else if (s.Act == Act.Smash && _walker.AutoSmash && s.Obj >= 0) t = Loc.T("walk_smash", _walker.Obstacles[s.Obj].Name);
                if (t != null && Settings.NavSpeech) Speech.Say(t, false);
            }
            if (_walker.Waiting && !_waitSaid)
            {
                _waitSaid = true;
                Step s = _walker.Current;
                Samples.Obstacle(s.Pos.x >= pp.x ? 0.7f : -0.7f, 0);
                Speech.Say(Loc.T("nav_now_smash", GameInfo.SideWord(s.Pos.x - pp.x), _walker.Obstacles[s.Obj].Name), true);
            }
            if (!_walker.Waiting && _walker.CurrentAct != Act.Smash) _waitSaid = false;
            if (_walker.AutoSmash && _walker.CurrentAct == Act.Smash && _walker.SmashFor > 9f)
            {
                Log.Write("Hindernis nicht zerschlagen bei " + Fmt(pp) + " Ziel " + Fmt(_walker.Current.Pos));
                StopWalk("walk_smash_fail");
                return;
            }
            if (_walker.StuckFor > 1.2f && _job == null)
            {
                Log.Write("Hinfuehren haengt bei " + Fmt(pp) + ", Schritt " + _walker.Index + "/" + _walker.Count + " " + _walker.Current.Act + Fmt(_walker.Current.Pos) + ", Zustand " + StateName(p));
                if (Vector2.Distance(pp, _replanPos) > 200f) _replans = 0;
                _replanPos = pp;
                if (++_replans > 3) { StopWalk("walk_stuck"); return; }
                _walker.StuckFor = 0f;
                _walker.Clear();
                _planAt = 0f;
                _wantPlan = true;
                return;
            }
            // quiet tone: he is walking, and where to
            if (now >= _nextBeep && !_walker.Waiting && Settings.WalkTone)
            {
                _nextBeep = now + 1.1f;
                Vector2 d = _walker.Current.Pos - pp;
                float pitch = 520f * Mathf.Clamp(1f + d.y / 400f, 0.5f, 1.9f);
                Speech.Tone(Snd.Nav, pitch, 45, GameInfo.StrongPan(d.x), 0.3f, 0, pitch, 0);
            }
        }

        /// <summary>Called by the game's controller of the hero in every game frame: false = the player steers.</summary>
        public static bool Drive(Main p, out Walker.Cmd cmd)
        {
            cmd = new Walker.Cmd();
            if (!Walk || GameInfo.Quiet || FightZone.current != null) return false;
            Controller c = p.controller;
            float rt = Time.realtimeSinceStartup;
            bool own = AutoInput.OwnMove(c);
            // pressing the stick down moves it a little: only a real, lasting movement counts
            if (own) { _ownFree = -1f; if (_ownSince < 0f) _ownSince = rt; }
            else { _ownSince = -1f; if (_ownFree < 0f) _ownFree = rt; }
            bool ownNow = own && rt - _ownSince > 0.12f;
            if (_enemyHold) return false;
            bool wasWaiting = _walker.Waiting;
            if (!wasWaiting)
            {
                if (_neutral && (ownNow || AutoInput.OwnButton(c))) { _stopWhy = "walk_own"; return false; }
                if (!own && rt - _ownFree > 0.3f && !AutoInput.OwnButton(c)) _neutral = true;
            }
            if (_walker.Count == 0 || _walker.Done) return true;   // planning or arrived: stand still
            Vector2 pp = p.Position;
            bool ladder = IsState(p, p.states.ladder), air = IsState(p, p.states.inAir) || p.motion.coords.height > 5f;
            if (!ladder && !air && !IsState(p, p.states.grounded)) { _walker.Hold(pp, Time.time); return !wasWaiting; }
            cmd = _walker.Next(pp, ladder, air, Time.time);
            if (_walker.Waiting) { cmd = new Walker.Cmd(); return false; }   // the player hits
            if (wasWaiting) _neutral = false;
            return true;
        }

        // ================= guidance by ear =================

        private static string StepText(Vector2 from, Step s, bool last)
        {
            string dir = GameInfo.Direction(from, s.Pos);
            switch (s.Act)
            {
                case Act.Jump: return Loc.T("nav_jump", dir);
                case Act.Drop: return Loc.T("nav_drop", dir);
                case Act.LadderUp: return Loc.T("nav_ladder_up", dir);
                case Act.LadderDown: return Loc.T("nav_ladder_down", dir);
                case Act.Smash: return Loc.T("nav_smash", dir, ObstacleName(s));
            }
            return Loc.T(last ? "nav_step_last" : "nav_step", dir);
        }

        private static string ObstacleName(Step s)
        {
            return _world != null && s.Obj >= 0 && s.Obj < _world.Obstacles.Count ? _world.Obstacles[s.Obj].Name : Loc.T("obj_any");
        }

        private static void UpdateGuide(Main p, float now, bool inAir)
        {
            if (_path.Count < 2) return;
            Vector2 pp = p.Position;
            bool onLadder = IsState(p, p.states.ladder);
            // progress: a waypoint counts as reached when close, or when the hero is already nearer to the next one
            while (_wp < _path.Count - 1)
            {
                Step w = _path[_wp], n = _path[_wp + 1];
                bool gone = w.Act == Act.Smash && _world != null && w.Obj >= 0 && !World.Standing(_world.Obstacles[w.Obj]);
                bool passed = n.Act == Act.Walk && (w.Act == Act.Walk || gone) && Vector2.Distance(pp, n.Pos) < Vector2.Distance(w.Pos, n.Pos) - 30f;
                if (Vector2.Distance(pp, w.Pos) < 60f || passed || gone) _wp++; else break;
            }
            Step wp = _path[_wp];
            float dist = Vector2.Distance(pp, wp.Pos);
            if (_wp == _path.Count - 1 && dist < 60f)
            {
                if (_target != null && _target.Object != null && _saidWp != 998)
                {
                    _saidWp = 998;
                    Vector2 o = _target.Object.transform.position;
                    Samples.Obstacle(o.x >= pp.x ? 0.7f : -0.7f, 0);
                    Speech.Say(Loc.T("nav_now_smash", GameInfo.SideWord(o.x - pp.x), World.Name(_target.Object.transform)), true);
                }
                else if (_partial && _saidWp != 999) { _saidWp = 999; Speech.Say(Loc.T("nav_partial"), true); }
                else if (!_partial && _target != null && _target.Zone != null)
                {
                    if (_arrivedAt < 0f) _arrivedAt = now;
                    else if (now - _arrivedAt > 1.5f)
                    {
                        _arrivedAt = -1f;
                        int id = _target.Zone.GetInstanceID(), tight;
                        _tight.TryGetValue(id, out tight);
                        if (tight < 2) { _tight[id] = tight + 1; _path.Clear(); _wantPlan = true; Log.Write("Am Ziel, aber der Kampfbereich beginnt nicht: " + _target.Name + ", Stufe " + tight + ", Spieler " + Fmt(pp)); }
                    }
                }
                return;
            }
            _arrivedAt = -1f;
            if (onLadder)
            {
                if (_actSaidWp != -2) { _actSaidWp = -2; Speech.Say(Loc.T(wp.Act == Act.LadderDown ? "nav_on_ladder_down" : "nav_on_ladder_up"), true); }
                return;
            }
            if (_saidWp != _wp && Settings.NavSpeech && !Speech.IsSpeaking)
            {
                _saidWp = _wp;
                Speech.Say(StepText(pp, wp, _wp == _path.Count - 1), false);
            }
            // just before a jump, a ladder or an obstacle: say what to do now
            Vector2 before = _path[_wp - 1].Pos;
            bool special = wp.Act != Act.Walk && wp.Act != Act.Drop;
            if (special && _actSaidWp != _wp && Vector2.Distance(pp, before) < (wp.Act == Act.Smash ? 120f : 70f))
            {
                _actSaidWp = _wp;
                string key = wp.Act == Act.Jump ? "nav_now_jump" : wp.Act == Act.LadderUp ? "nav_now_ladder_up" : wp.Act == Act.LadderDown ? "nav_now_ladder_down" : "nav_now_smash";
                Speech.Say(Loc.T(key, GameInfo.SideWord(wp.Pos.x - pp.x), wp.Act == Act.Smash ? ObstacleName(wp) : ""), true);
            }
            if (Combat.Nearest != null && Combat.NearestDist < 450f) return;
            if (now >= _nextBeep)
            {
                _nextBeep = now + (dist < 250f ? 0.25f : 0.45f);
                // before a jump or a ladder: lead to the take-off point first
                Vector2 aim = special && Vector2.Distance(pp, before) > 70f ? before : wp.Pos;
                float dy = aim.y - pp.y;
                float pitch = 520f * Mathf.Clamp(1f + dy / 400f, 0.5f, 1.9f);
                Speech.Tone(Snd.Nav, pitch, 70, GameInfo.StrongPan(aim.x - pp.x), 0.6f, wp.Act == Act.Jump ? 2 : 0, pitch, 0);
            }
        }

        // ================= walking into a border =================
        private static Vector2 _blockPos;
        private static float _blockSince = -1f, _blockSaidAt = -100f;
        private static Vector2 _blockSaidPos;
        private static int _blockCount, _obstCount;

        /// <summary>The stick is held but the hero does not move: a border (dull noise) or something that can be smashed
        /// (double knock and its name).</summary>
        private static void CheckBlocked(Main p, float now)
        {
            Controller c = p.controller;
            bool held = !Walk && c != null && (c.left || c.right || c.up || c.down);
            bool grounded = IsState(p, p.states.grounded) && p.motion.coords.height <= 1f;
            Vector2 pp = p.Position;
            if (!held || !grounded || (Combat.Nearest != null && Combat.NearestDist < 300f)) { _blockSince = -1f; return; }
            if (_blockSince < 0f || Vector2.Distance(pp, _blockPos) > 6f) { _blockSince = now; _blockPos = pp; return; }
            if (now - _blockSince < 0.7f) return;
            if (Vector2.Distance(pp, _blockSaidPos) < 80f && now - _blockSaidAt < 8f) return;
            _blockSaidAt = now;
            _blockSaidPos = pp;
            _blockSince = now;
            float pan = c.right ? 0.7f : c.left ? -0.7f : 0f;
            string dir = c.right ? Loc.T("dir_right") : c.left ? Loc.T("dir_left") : c.up ? Loc.T("btn_up") : Loc.T("btn_down");
            string obj = ObstacleAhead(p, c);
            if (obj != null)
            {
                Samples.Obstacle(pan, 0);
                Speech.Say(Loc.T(_obstCount++ == 0 ? "blocked_obj_long" : "blocked_obj", obj, dir), false);
            }
            else
            {
                Speech.Tone(Snd.Nav, 90, 160, pan, 0.7f, 3, 80, 0);
                Speech.Say(Loc.T(_blockCount++ == 0 ? "blocked_long" : "blocked", dir), false);
            }
            Log.Write("Blockiert bei " + Fmt(pp) + " Richtung " + dir + (obj != null ? " durch " + obj : ""));
        }

        private static string ObstacleAhead(Main p, Controller c)
        {
            Vector2 f = World.Feet(p), pp = p.Position;
            float x0 = pp.x - f.x * 0.5f - (c.left ? 25f : 0f), x1 = pp.x + f.x * 0.5f + (c.right ? 25f : 0f);
            float y0 = pp.y - f.y * 0.5f - (c.down ? 25f : 0f), y1 = pp.y + f.y * 0.5f + (c.up ? 25f : 0f);
            foreach (BorderCollider b in UnityEngine.Object.FindObjectsOfType<BorderCollider>())
            {
                if (!b.simpleBorder || b.points == null) continue;
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
                foreach (Vector2 v in b.points) { min = Vector2.Min(min, v); max = Vector2.Max(max, v); }
                if (max.x < x0 || min.x > x1 || max.y < y0 || min.y > y1) continue;
                DecoratorObject d = b.GetComponentInParent<DecoratorObject>();
                if (d != null) return World.Name(d.transform);
            }
            return null;
        }

        private static string StateName(Main p)
        {
            try { return p.states.currentState != null ? p.states.currentState.GetType().Name.Replace("PlayerState", "") : "?"; } catch { return "?"; }
        }

        private static bool Differs(List<Step> np)
        {
            if (np.Count != _path.Count - _wp + 1 && np.Count != _path.Count) return true;
            int o = _path.Count - np.Count;
            for (int i = 1; i < np.Count; i++)
                if (np[i].Act != _path[i + o].Act || Vector2.Distance(np[i].Pos, _path[i + o].Pos) > 120f) return true;
            return false;
        }

        private static bool OffPath(Vector2 pp)
        {
            if (_path.Count < 2) return true;
            float best = float.MaxValue;
            for (int i = 1; i < _path.Count; i++) best = Mathf.Min(best, DistSeg(pp, _path[i - 1].Pos, _path[i].Pos));
            return best > 150f;
        }

        private static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 0.01f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        public static void OnZoneBegin()
        {
            if (Walk) Log.Write("Hinfuehren hat den Kampfbereich erreicht.");
            StopWalk(null);
            _target = null;
            _path.Clear();
            _paused = true;
        }

        public static void OnZoneEnd() { LogRoom("nach Kampfbereich"); }

        /// <summary>The first zones: remind how to go on.</summary>
        public static bool Hint()
        {
            return !Guide && _hints++ < 2 && Settings.PadKeys && ModInput.PadConnected && Settings.PadL3 == 1;
        }
        private static int _hints;

        private static string Fmt(Vector2 v) { return "(" + v.x.ToString("F0") + "; " + v.y.ToString("F0") + ")"; }

        // ================= room protocol =================

        /// <summary>Grounds, borders, fight areas, GO zones and ladders of the level, for the next version.</summary>
        public static void LogRoom(string why)
        {
            try
            {
                Main p = GameInfo.Player;
                Log.Proto("raum", "=== Raum " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " (" + why + "), Spieler " + (p != null ? Fmt(p.Position) : "?"));
                bool full = why == "Levelstart";
                if (full)
                {
                    foreach (GroundCollider g in UnityEngine.Object.FindObjectsOfType<GroundCollider>())
                    {
                        PolygonCollider2D c = g.surface;
                        if (c == null) continue;
                        StringBuilder sb = new StringBuilder();
                        sb.Append("Boden ").Append(GameInfo.Path(g.transform)).Append(" Typ ").Append(g.type).Append(" Hoehe ").Append(g.heightValue.ToString("F0"))
                          .Append(" Links ").Append(g.links.Count).Append(" Bounds ").Append(Fmt(c.bounds.min)).Append("-").Append(Fmt(c.bounds.max)).Append(":");
                        for (int pi = 0; pi < c.pathCount; pi++)
                        {
                            Vector2[] pts = c.GetPath(pi);
                            sb.Append(" [");
                            for (int i = 0; i < pts.Length && i < 120; i++) sb.Append(Fmt(c.transform.TransformPoint(pts[i] + c.offset))).Append(' ');
                            sb.Append("]");
                        }
                        Log.Proto("raum", sb.ToString());
                    }
                    foreach (BorderCollider b in UnityEngine.Object.FindObjectsOfType<BorderCollider>())
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.Append("Rand ").Append(GameInfo.Path(b.transform)).Append(" Art ").Append(b.platformBorderType).Append(" Seite ").Append(b.sideMode).Append(b.simpleBorder ? " einfach" : "").Append(":");
                        if (b.points != null) for (int i = 0; i < b.pointsCount && i < 120; i++) sb.Append(' ').Append(Fmt(b.points[i]));
                        Log.Proto("raum", sb.ToString());
                    }
                }
                foreach (TriggerZoneFightZone z in UnityEngine.Object.FindObjectsOfType<TriggerZoneFightZone>())
                    if (z.initialBounds != null) Log.Proto("raum", "Kampfbereich-Ausloeser " + GameInfo.Path(z.transform) + " Modus " + z.triggerMode + " " + Fmt(z.initialBounds.min) + "-" + Fmt(z.initialBounds.max));
                foreach (TriggerZoneGoMessageDirection d in UnityEngine.Object.FindObjectsOfType<TriggerZoneGoMessageDirection>())
                {
                    TriggerZoneBTU t = d.GetComponent<TriggerZoneBTU>();
                    Log.Proto("raum", "GO-Zone " + GameInfo.Path(d.transform) + " Richtung " + (_fDir != null ? _fDir.GetValue(d).ToString() : "?") + (t != null && t.initialBounds != null ? " " + Fmt(t.initialBounds.min) + "-" + Fmt(t.initialBounds.max) + " Modus " + t.triggerMode : ""));
                }
                foreach (LadderCollider l in UnityEngine.Object.FindObjectsOfType<LadderCollider>())
                    Log.Proto("raum", "Leiter " + GameInfo.Path(l.transform) + " " + Fmt(l.bounds.min) + "-" + Fmt(l.bounds.max));
                if (Game.gameCamera != null && p != null)
                    Log.Proto("raum", "Kamera " + Fmt(Game.gameCamera.transform.position) + " Halbgroesse " + Fmt(Game.gameCamera.currentHalfSize) + ", Abstand zum Spieler " + Fmt((Vector2)Game.gameCamera.transform.position - p.Position));
            }
            catch (Exception e) { Log.Error("LogRoom", e); }
        }

        private static readonly System.Reflection.FieldInfo _fDir = typeof(TriggerZoneGoMessageDirection).GetField("direction", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
    }
}
