using System;
using System.Collections.Generic;
using System.Reflection;
using Gameplay;
using Gameplay.Actor;
using Gameplay.Player;
using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Missions with their own rules: races (2-1, 3-10, 4-10), hunts (1-7, 4-8), destruction (3-4, 6-5).</summary>
    public static class Missions
    {
        private const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly FieldInfo _objects = typeof(DestructionGameMechanic).GetField("objectsToDestroy", F);
        private static readonly FieldInfo _duration = typeof(DestructionGameMechanic).GetField("gameModeDuration", F);
        private static readonly FieldInfo _huntTime = typeof(HuntingGameMechanic).GetField("gameModeDuration", F);

        private static bool _explained, _started;
        private static int _left = -1, _lead, _huntSaid;
        private static float _nextGap, _nextScan, _gapSaidAt;
        private static readonly List<BorderCollider> _obstacles = new List<BorderCollider>();
        private static readonly HashSet<int> _warned = new HashSet<int>();
        private static int _warnCount;

        private static RacingGameMechanic Race { get { return SingletonBaseObject<RacingGameMechanic>.IsCreated() ? SingletonBaseObject<RacingGameMechanic>.Current : null; } }
        private static HuntingGameMechanic Hunt { get { return SingletonBaseObject<HuntingGameMechanic>.IsCreated() ? SingletonBaseObject<HuntingGameMechanic>.Current : null; } }
        private static DestructionGameMechanic Destruction { get { return SingletonBaseObject<DestructionGameMechanic>.IsCreated() ? SingletonBaseObject<DestructionGameMechanic>.Current : null; } }

        public static bool Racing { get { return Race != null; } }

        public static void OnSceneLoaded()
        {
            _explained = _started = false;
            _left = -1;
            _lead = 0;
            _huntSaid = int.MaxValue;
            _nextGap = 0f;
            _obstacles.Clear();
            _warned.Clear();
        }

        public static bool Destroying { get { return Destruction != null; } }

        /// <summary>In races and hunts the hero runs by himself: says so and returns true.</summary>
        public static bool NoWay()
        {
            if (Race != null) { Speech.Say(RaceText(), true); return true; }
            if (Hunt != null) { Speech.Say(Loc.T("hunt_explain"), true); return true; }
            return false;
        }

        public static List<DecoratorObject> ToDestroy()
        {
            List<DecoratorObject> l = new List<DecoratorObject>();
            DestructionGameMechanic d = Destruction;
            DecoratorObject[] all = d != null && _objects != null ? _objects.GetValue(d) as DecoratorObject[] : null;
            if (all != null) foreach (DecoratorObject o in all) if (o != null && o.state != null && !o.state.KO) l.Add(o);
            return l;
        }

        public static void Update()
        {
            Main p = GameInfo.InLevel ? GameInfo.Player : null;
            if (p == null) return;
            if (!Settings.MissionInfo) return;
            float now = Time.realtimeSinceStartup;
            RacingGameMechanic race = Race;
            if (race != null) { UpdateRace(race, p, now); return; }
            if (GameInfo.Quiet) return;
            HuntingGameMechanic hunt = Hunt;
            if (hunt != null) { UpdateHunt(hunt, p, now); return; }
            DestructionGameMechanic d = Destruction;
            if (d != null) UpdateDestruction(d);
        }

        // ---------------- destruction ----------------

        private static void UpdateDestruction(DestructionGameMechanic d)
        {
            List<DecoratorObject> l = ToDestroy();
            if (!_explained)
            {
                if (l.Count == 0) return;
                _explained = true;
                _left = l.Count;
                int sec = 0;
                try { sec = Mathf.RoundToInt((float)_duration.GetValue(d)); } catch { }
                Speech.Say(Loc.T("destroy_explain", l.Count, sec), false);
                return;
            }
            if (l.Count < _left)
            {
                _left = l.Count;
                Speech.Say(_left == 0 ? Loc.T("destroy_done") : Loc.T("destroy_left", _left), true);
            }
        }

        // ---------------- race ----------------

        private static float X(GameObject g) { return g != null ? g.transform.position.x : float.MinValue; }

        /// <summary>Distance to the best opponent in pixels, positive = the player leads.</summary>
        private static float Gap(RacingGameMechanic r, Main p, out string name)
        {
            float best = float.MinValue;
            name = "";
            GameObject own = p.gameObject;
            if (r.pursuitMode && r.cornedurusRunning)
            {
                name = GameText("Cornedurus", "Cornedurus");
                return p.Position.x - X(r.cornedurus);
            }
            GameObject[] g = { r.asterix, r.obelix, r.cornedurus };
            string[] n = { "Asterix", "Obelix", GameText("Cornedurus", "Cornedurus") };
            for (int i = 0; i < 3; i++)
            {
                if (g[i] == null || g[i] == own) continue;
                float x = X(g[i]);
                if (x > best) { best = x; name = n[i]; }
            }
            return best == float.MinValue ? 0f : p.Position.x - best;
        }

        private static string RaceText()
        {
            RacingGameMechanic r = Race;
            Main p = GameInfo.Player;
            if (r == null || p == null) return "";
            if (!r.boostActive) return Loc.T(r.pursuitMode && r.cornedurusRunning ? "race_pursuit" : "race_explain");
            string name;
            float gap = Gap(r, p, out name);
            string s = Loc.T(gap >= 0f ? "race_ahead" : "race_behind", GameInfo.Meters(gap), name);
            if (!(r.pursuitMode && r.cornedurusRunning)) s += " " + Loc.T("race_left", GameInfo.Meters(Mathf.Max(0f, r.DistanceLeft(p.Position.x))));
            return s;
        }

        public static string StatusText()
        {
            if (Race != null) return RaceText();
            HuntingGameMechanic h = Hunt;
            if (h != null) return Loc.T("st_time", HuntLeft(h));
            if (Destruction != null) return Loc.T("destroy_left", ToDestroy().Count);
            return "";
        }

        private static void UpdateRace(RacingGameMechanic r, Main p, float now)
        {
            bool pursuit = r.pursuitMode && r.cornedurusRunning;
            if (Game.state == null || Game.state.paused || ModMenu.IsOpen || GameInfo.VideoPlaying) return;
            if (!_explained)
            {
                if (Speech.IsSpeaking) return;
                _explained = true;
                Speech.Say(Loc.T(pursuit ? "race_pursuit" : "race_explain"), false);
                Log.Write("Rennen, Verfolgung " + pursuit);
                return;
            }
            if (!r.boostActive || r.finishing || r.playerRank > 0) return;
            if (!_started)
            {
                _started = true;
                _nextGap = now + 3f;
                Samples.Go(0f, 0);
                Speech.Say(Loc.T("race_go"), true);
                return;
            }
            string name;
            float gap = Gap(r, p, out name);
            int lead = gap > 60f ? 1 : gap < -60f ? -1 : _lead;
            // a tone tells the position all the time: high = in front, low = behind, faster = closer together
            if (now >= _nextGap)
            {
                float a = Mathf.Clamp01(Mathf.Abs(gap) / 1500f);
                _nextGap = now + Mathf.Lerp(0.35f, 1.4f, a);
                float f = lead >= 0 ? 740f : 220f;
                Speech.Tone(Snd.Go, f, 60, gap >= 0f ? -0.6f : 0.6f, 0.6f, 0, f, 0);
            }
            if (lead != _lead)
            {
                bool first = _lead == 0;
                _lead = lead;
                if (!first || now - _gapSaidAt > 3f) { _gapSaidAt = now; Speech.Say(Loc.T(lead > 0 ? "race_now_ahead" : "race_now_behind", name), true); }
            }
            else if (now - _gapSaidAt > 8f && !Speech.IsSpeaking)
            {
                _gapSaidAt = now;
                Speech.Say(RaceText(), false);
            }
        }

        // ---------------- hunt ----------------

        private static int HuntLeft(HuntingGameMechanic h)
        {
            float d = 100f;
            try { d = (float)_huntTime.GetValue(h); } catch { }
            return Mathf.Max(0, Mathf.CeilToInt(d - h.localTime));
        }

        private static void UpdateHunt(HuntingGameMechanic h, Main p, float now)
        {
            if (!_explained)
            {
                _explained = true;
                Speech.Say(Loc.T("hunt_explain"), false);
                return;
            }
            int s = HuntLeft(h);
            foreach (int m in new[] { 60, 30, 10 })
                if (s <= m && _huntSaid > m) { _huntSaid = m; if (s > m - 3) Speech.Say(Loc.T("time_left", m), false); }
            // barrels and barricades on the way
            if (now >= _nextScan)
            {
                _nextScan = now + 0.4f;
                _obstacles.Clear();
                foreach (BorderCollider b in UnityEngine.Object.FindObjectsOfType<BorderCollider>()) if (b.simpleBorder && b.points != null) _obstacles.Add(b);
            }
            Vector2 pp = p.Position;
            Vector2 feet = World.Feet(p);
            foreach (BorderCollider b in _obstacles)
            {
                if (b == null) continue;
                // hunt levels repeat: the pieces are moved, so take the place from the collider
                EdgeCollider2D e = b.edgeCollider2D;
                if (e == null || !e.enabled) continue;
                Bounds bo = e.bounds;
                float dx = bo.min.x - feet.x * 0.5f - pp.x;
                if (dx < 0f || dx > 1000f) { if (dx < -400f) _warned.Remove(b.GetInstanceID()); continue; }
                if (pp.y + feet.y < bo.min.y || pp.y - feet.y > bo.max.y) continue;
                if (!_warned.Add(b.GetInstanceID())) continue;
                Samples.Obstacle(0.7f, 0);
                string name = World.Name(b.transform);
                Speech.Say(Loc.T(_warnCount++ < 2 ? "hunt_obstacle_long" : "hunt_obstacle", name), true);
                break;
            }
        }

        /// <summary>A text of the game in the game's language.</summary>
        public static string GameText(string key, string fallback)
        {
            try
            {
                string s = GameInfo.Clean(Localization.Text(key));
                return s.Length > 0 && s != key ? s : fallback;
            }
            catch { return fallback; }
        }
    }
}
