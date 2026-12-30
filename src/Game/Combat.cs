using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Gameplay;
using Gameplay.Actor;
using Gameplay.Fight;
using Gameplay.Hud;
using Gameplay.Player;
using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Echo sounder, enemies, bosses, fight areas, health, dizziness, hero switch, items, the GO arrow.</summary>
    public static class Combat
    {
        // player
        private static int _heroId;
        private static float _lastHp = -1f;
        private static bool _wasKO;
        private static bool _wasDazed;
        private static int _dazeCount;
        private static float _nextPulse;
        private static float _hitToneAt;

        // enemies
        private class Tracked
        {
            public BaseActor Actor;
            public Vector2 Pos;
            public bool KO;
            public bool Known;   // was announced/seen on screen
            public int BossStep = -1;
        }
        private static readonly Dictionary<int, Tracked> _tracked = new Dictionary<int, Tracked>();
        private static readonly Dictionary<int, string> _bossNames = new Dictionary<int, string>();
        private static readonly HashSet<string> _loggedNames = new HashSet<string>();
        private static float _nextKnock;
        private static float _lastEnemySpeech;
        private static int _visible;
        public static BaseActor Nearest;
        public static float NearestDist = 99999f;

        // pending enemy announcement (spoken when speech is quiet, side taken at that moment)
        private static BaseActor _pend;
        private static bool _pendBoss;
        private static int _pendCount;
        private static float _pendAt;

        // fight areas
        private static bool _zoneExplained;
        private static float _zoneStartAt = -10f;
        private static int _waveNo;

        // GO arrow
        private static readonly FieldInfo _goPlaying = typeof(GoMessage).GetField("playing", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo _goDirection = typeof(GoMessage).GetField("direction", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static bool _goWas;
        private static GoMessage.Direction _goLastDir = GoMessage.Direction.None;
        private static float _goSaidAt = -100f;
        private static GoMessage.Direction _goLogged = GoMessage.Direction.None;

        // items
        private static readonly HashSet<int> _lootSaid = new HashSet<int>();
        private static float _nextLootScan;

        // timer of timed missions
        private static int _timeWarned = int.MaxValue;

        private static float _sceneAt;

        public static void OnSceneLoaded()
        {
            _sceneAt = Time.realtimeSinceStartup;
            _tracked.Clear();
            _bossNames.Clear();
            _lootSaid.Clear();
            _heroId = 0;
            _lastHp = -1f;
            _wasKO = false;
            _wasDazed = false;
            _pend = null;
            Nearest = null;
            NearestDist = 99999f;
            _goWas = false;
            _goLastDir = GoMessage.Direction.None;
            _waveNo = 0;
            _timeWarned = int.MaxValue;
        }

        public static void Update()
        {
            Main p = GameInfo.InLevel ? GameInfo.Player : null;
            if (p == null) { _lastHp = -1f; return; }
            float now = Time.realtimeSinceStartup;
            try { UpdateHero(p, now); } catch (Exception e) { Log.Error("UpdateHero", e); }
            if (GameInfo.Quiet) return;
            try { UpdateEnemies(p, now); } catch (Exception e) { Log.Error("UpdateEnemies", e); }
            try { UpdateGo(now); } catch (Exception e) { Log.Error("UpdateGo", e); }
            try { UpdateLoot(p, now); } catch (Exception e) { Log.Error("UpdateLoot", e); }
            try { UpdateTimer(now); } catch (Exception e) { Log.Error("UpdateTimer", e); }
        }

        // ================= hero =================

        public static string HeroName(Main p)
        {
            if (p == null) return "";
            string n = p.name ?? "";
            if (n.IndexOf("obelix", StringComparison.OrdinalIgnoreCase) >= 0) return "Obelix";
            if (n.IndexOf("asterix", StringComparison.OrdinalIgnoreCase) >= 0) return "Asterix";
            try { if (p.type.IsSame(Tags.Obelix)) return "Obelix"; if (p.type.IsSame(Tags.Asterix)) return "Asterix"; } catch { }
            return GameInfo.Readable(n);
        }

        private static void UpdateHero(Main p, float now)
        {
            int id = p.GetInstanceID();
            if (id != _heroId)
            {
                bool swap = _heroId != 0 && now - _sceneAt > 4f;
                _heroId = id;
                _lastHp = -1f;
                _wasKO = false;
                _wasDazed = false;
                Log.Write("Held: " + p.name + " (" + HeroName(p) + ")");
                if (swap && Settings.HeroSwap) Speech.Say(HeroName(p), true);
            }
            Resource hp = p.settings.hitPoints;
            float cur = hp.Current;
            bool quiet = GameInfo.Quiet;
            if (_lastHp >= 0f && !quiet && Settings.HealthTones)
            {
                if (cur < _lastHp - 0.01f && now - _hitToneAt > 0.15f) { _hitToneAt = now; Samples.Damage(0); }
                else if (cur > _lastHp + 0.01f && _lastHp > 0f) Samples.Heal(0);
            }
            bool ko = p.state.KO || cur <= 0f;
            if (ko && !_wasKO && _lastHp > 0f)
            {
                Samples.KO(0);
                Speech.Say(Loc.T("hero_ko", HeroName(p)), true);
            }
            if (Settings.HelpEnergy && !p.settings.energy.IsFull()) p.settings.energy.Add(100000f);
            _wasKO = ko;
            _lastHp = cur;
            float pct = hp.ProgressLevel;
            if (Settings.HealthTones && !ko && pct < 0.3f && !quiet && now >= _nextPulse)
            {
                _nextPulse = now + 2.5f;
                Samples.LowHealth(0);
            }
            bool dazed = false;
            try { dazed = p.states != null && p.states.currentState == p.states.dazed; } catch { }
            if (dazed && !_wasDazed && Settings.DazeHint && !quiet)
            {
                Samples.Daze(0);
                Speech.Say(Loc.T(_dazeCount++ == 0 ? "dazed_long" : "dazed"), true);
            }
            _wasDazed = dazed;
        }

        /// <summary>Called for every hit on a hero, also when the damage help blocks it, so the hit stays audible.</summary>
        public static void OnHeroDamage(float damage)
        {
            if (!Settings.HealthTones || !Settings.HelpInvulnerable) return;
            float now = Time.realtimeSinceStartup;
            if (now - _hitToneAt < 0.15f) return;
            _hitToneAt = now;
            Speech.Tone(Snd.Health, 180, 90, 0, 0.6f, 1, 150, 0);   // blocked hit: softer
        }

        // ================= enemies =================

        public static bool IsEnemy(BaseActor a)
        {
            if (a == null || !a.isActiveAndEnabled) return false;
            if (a.settings == null || a.settings.isFriendly) return false;
            if (a.state == null || a.state.KO) return false;
            if (a.actorType == ActorType.Asterix || a.actorType == ActorType.Obelix || a.actorType == ActorType.Danger) return false;
            return true;
        }

        private static Vector2 Pos(BaseActor a) { return a.motion.coords.position; }

        private static readonly Dictionary<string, string[]> _words = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "legionary", new[] { "Legionär", "legionary" } }, { "legionnaire", new[] { "Legionär", "legionary" } },
            { "roman", new[] { "Römer", "Roman" } }, { "romain", new[] { "Römer", "Roman" } },
            { "centurion", new[] { "Zenturio", "centurion" } }, { "archer", new[] { "Bogenschütze", "archer" } },
            { "pirate", new[] { "Pirat", "pirate" } }, { "boar", new[] { "Wildschwein", "boar" } }, { "sanglier", new[] { "Wildschwein", "boar" } },
            { "wildboar", new[] { "Wildschwein", "boar" } }, { "soldier", new[] { "Soldat", "soldier" } }, { "soldat", new[] { "Soldat", "soldier" } },
            { "shield", new[] { "mit Schild", "with shield" } }, { "bouclier", new[] { "mit Schild", "with shield" } },
            { "spear", new[] { "mit Speer", "with spear" } }, { "lance", new[] { "mit Lanze", "with lance" } },
            { "gladiator", new[] { "Gladiator", "gladiator" } }, { "chief", new[] { "Anführer", "chief" } }, { "chef", new[] { "Anführer", "chief" } },
            { "barbarian", new[] { "Barbar", "barbarian" } }, { "goth", new[] { "Gote", "Goth" } }, { "viking", new[] { "Wikinger", "Viking" } },
            { "egyptian", new[] { "Ägypter", "Egyptian" } }, { "briton", new[] { "Brite", "Briton" } }, { "tribune", new[] { "Tribun", "tribune" } },
            { "big", new[] { "großer", "big" } }, { "fat", new[] { "dicker", "fat" } }, { "small", new[] { "kleiner", "small" } },
            { "large", new[] { "dicker", "fat" } }, { "medium", new[] { "mittlerer", "medium" } }, { "tall", new[] { "großer", "tall" } },
            { "bandit", new[] { "Bandit", "bandit" } }, { "guard", new[] { "Wache", "guard" } }, { "garde", new[] { "Wache", "guard" } },
            { "eagle", new[] { "Adler", "eagle" } }, { "wolf", new[] { "Wolf", "wolf" } }, { "bear", new[] { "Bär", "bear" } },
            { "brigand", new[] { "Räuber", "brigand" } }, { "normand", new[] { "Normanne", "Norman" } }, { "chauffard", new[] { "Wagenlenker", "chariot driver" } },
            { "gladiateur", new[] { "Gladiator", "gladiator" } }, { "auroch", new[] { "Auerochse", "aurochs" } }, { "aurochs", new[] { "Auerochse", "aurochs" } },
            { "petit", new[] { "kleiner", "small" } }, { "gros", new[] { "dicker", "fat" } }, { "balaise", new[] { "kräftiger", "strong" } }, { "chinois", new[] { "chinesischer", "Chinese" } },
            { "buisson", new[] { "im Busch", "in a bush" } }, { "tronc", new[] { "im Baumstamm", "in a tree trunk" } }, { "cheval", new[] { "zu Pferd", "on horseback" } },
            { "lion", new[] { "Löwe", "lion" } }, { "crocodile", new[] { "Krokodil", "crocodile" } },
        };

        private static readonly HashSet<string> _junk = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "enemy", "ennemi", "ennemy", "actor", "prefab", "variant", "var", "v", "spawn", "clone", "npc", "ai", "base", "new", "test", "lvl", "level", "a", "b", "c", "d", "hunting", "mode", "game", "course", "corps", "running", "vs", "coop" };

        private static readonly HashSet<string> _adjectives = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "big", "fat", "small", "large", "medium", "tall", "petit", "gros", "balaise", "chinois" };

        // figures with a name of their own in the game's texts
        private static readonly string[] _named = { "BarbeRouge", "Cornedurus", "Chaussetrus", "Briseradius", "Grossebaf", "Centurion" };

        private static string GameName(string raw)
        {
            foreach (string n in _named)
                if (raw.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    string t = Missions.GameText(n == "Grossebaf" ? "OlafGrossebaf" : n, "");
                    if (t.Length > 0) return t;
                }
            return null;
        }

        public static string EnemyName(BaseActor a)
        {
            if (a == null) return Loc.T("enemy");
            string boss;
            if (_bossNames.TryGetValue(a.GetInstanceID(), out boss) && boss.Length > 0) return boss;
            string raw = a.name ?? "";
            if (_loggedNames.Add(raw)) Log.Proto("gegner", "Gegnertyp: '" + raw + "' Typ " + a.actorType + (a.settings.isBoss ? " Boss " + a.settings.bossIdentifier : "") + " HP " + a.settings.hitPoints.Current);
            string known1 = GameName(raw);
            if (known1 != null) return known1;
            string readable = GameInfo.Readable(raw);
            List<string> outW = new List<string>();
            List<string> adj = new List<string>();
            bool known = false;
            foreach (string w in readable.Split(' '))
            {
                if (w.Length == 0 || _junk.Contains(w)) continue;
                if (Regex.IsMatch(w, "^[0-9]+$")) continue;
                string[] tr;
                if (_words.TryGetValue(w, out tr))
                {
                    known = true;
                    if (_adjectives.Contains(w)) adj.Add(Loc.IsGerman ? tr[0] : tr[1]);
                    else outW.Add(Loc.IsGerman ? tr[0] : tr[1]);
                }
                else outW.Add(w);
            }
            outW.InsertRange(0, adj);
            if (outW.Count == 0) return a.settings.isBoss ? Loc.T("boss") : Loc.T("enemy");
            string s = string.Join(" ", outW.ToArray());
            if (!known && s.Length > 30) return a.settings.isBoss ? Loc.T("boss") : Loc.T("enemy");
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        public static void OnBossLinked(BaseActor a, string name)
        {
            if (a == null) return;
            string n = GameInfo.Clean(name);
            _bossNames[a.GetInstanceID()] = n;
            Log.Write("Boss: " + a.name + " = " + n);
            if (!Settings.EnemyAnnounce) return;
            Samples.Boss(0);
            Main p = GameInfo.Player;
            string where = p != null ? ", " + GameInfo.Direction(p.Position, Pos(a)) : "";
            Speech.Say(Loc.T("boss_appears", n.Length > 0 ? n : Loc.T("boss"), where), false);
        }

        public static List<BaseActor> Enemies(bool onScreenOnly)
        {
            List<BaseActor> list = new List<BaseActor>();
            List<BaseActor> all = BaseActor.register.list;
            for (int i = 0; i < all.Count; i++)
            {
                BaseActor a = all[i];
                if (!IsEnemy(a)) continue;
                if (onScreenOnly && !GameInfo.OnScreen(Pos(a), 60f)) continue;
                list.Add(a);
            }
            return list;
        }

        private static void UpdateEnemies(Main p, float now)
        {
            Vector2 pp = p.Position;
            List<BaseActor> all = BaseActor.register.list;
            HashSet<int> alive = new HashSet<int>();
            List<BaseActor> newOnes = new List<BaseActor>();
            BaseActor nearest = null, echo = null, boss = null;
            float best = float.MaxValue, echoD = float.MaxValue, bossD = float.MaxValue;
            int visible = 0;
            for (int i = 0; i < all.Count; i++)
            {
                BaseActor a = all[i];
                if (a == null || !a.isActiveAndEnabled || a.settings == null || a.settings.isFriendly) continue;
                if (a.actorType == ActorType.Asterix || a.actorType == ActorType.Obelix || a.actorType == ActorType.Danger) continue;
                int id = a.GetInstanceID();
                Vector2 ep = Pos(a);
                Tracked t;
                if (!_tracked.TryGetValue(id, out t)) { t = new Tracked { Actor = a, KO = a.state.KO }; _tracked[id] = t; }
                bool ko = a.state.KO;
                if (ko && !t.KO && t.Known) OnDefeated(a, t, pp);
                t.KO = ko;
                t.Pos = ep;
                if (ko) continue;
                alive.Add(id);
                if (!GameInfo.OnScreen(ep, 60f)) continue;
                visible++;
                if (!t.Known) { t.Known = true; newOnes.Add(a); }
                float d = Dist(pp, ep);
                if (d < best) { best = d; nearest = a; }
                if (a.settings.isBoss && Settings.BossBeacon) { if (d < bossD) { bossD = d; boss = a; } }
                else if (d < echoD) { echoD = d; echo = a; }
                CheckBoss(a, t);
            }
            // gone without KO (left the screen, deleted): forget silently
            List<int> gone = new List<int>();
            foreach (KeyValuePair<int, Tracked> kv in _tracked) if (!alive.Contains(kv.Key) && (kv.Value.Actor == null || !kv.Value.Actor.isActiveAndEnabled)) gone.Add(kv.Key);
            foreach (int g in gone) _tracked.Remove(g);

            int prevVisible = _visible;
            _visible = visible;
            Nearest = nearest;
            NearestDist = best;

            // announce new enemies
            if (Settings.EnemyAnnounce && newOnes.Count > 0)
            {
                BaseActor first = newOnes[0];
                foreach (BaseActor a in newOnes) if (a.settings.isBoss) first = a;
                bool bossNew = first.settings.isBoss;
                if (bossNew || prevVisible == 0 || now - _lastEnemySpeech > 6f)
                {
                    _lastEnemySpeech = now;
                    _pend = first; _pendBoss = bossNew; _pendCount = visible; _pendAt = now;
                }
            }
            SayPending(pp, now);

            if (Missions.Racing) return;
            float range = Mathf.Max(2f, Settings.RadarRange) * GameInfo.PxPerMeter;
            // echo sounder
            if (Settings.Radar && echo != null && now >= _nextKnock && echoD <= range)
            {
                Vector2 ep = Pos(echo);
                _nextKnock = now + Interval(echoD, range, 0.12f, 1.4f);
                float dy = ep.y - pp.y;
                bool line = Mathf.Abs(dy) <= Settings.LineDepth;
                int hdir = line ? 0 : dy > 0 ? 1 : -1;
                float pan = GameInfo.StrongPan(ep.x - pp.x);
                if (Settings.HitTone && Reachable(p, echo)) Samples.Hit(pan, false, 0);
                else Samples.Knock(pan, line && Settings.LineTone, hdir, echo.actorType == ActorType.Large, echo.settings.isBoss, 0);
            }
            // the boss, wherever he is
            if (Settings.Radar && boss != null && now >= _nextBoss)
            {
                Vector2 ep = Pos(boss);
                _nextBoss = now + Interval(bossD, 1900f, 0.25f, 1.3f);
                Samples.BossPulse(GameInfo.StrongPan(ep.x - pp.x), Mathf.Abs(ep.y - pp.y) <= Settings.LineDepth, Reachable(p, boss), 0);
            }
        }

        private static float _nextBoss;

        /// <summary>Slow far away, fast up close.</summary>
        private static float Interval(float dist, float range, float min, float max)
        {
            float t = Mathf.Clamp01((dist - 60f) / (range - 60f));
            return Mathf.Lerp(min, max, t * t * 0.4f + t * 0.6f);
        }

        /// <summary>On the line, within the reach learned from earlier hits, and the hero looks at him.</summary>
        private static bool Reachable(Main p, BaseActor a)
        {
            Vector2 d = Pos(a) - p.Position;
            if (Mathf.Abs(d.y) > Settings.LineDepth) return false;
            int reach = HeroName(p) == "Obelix" ? Settings.ReachObelix : Settings.ReachAsterix;
            if (Mathf.Abs(d.x) > reach) return false;
            try { if (Mathf.Abs(d.x) > 40f && p.display.rightSide != d.x > 0f) return false; } catch { }
            return a.motion.coords.height < 250f;
        }

        private static float Dist(Vector2 a, Vector2 b)
        {
            // depth counts a little more: the screen is foreshortened
            float dx = b.x - a.x, dy = (b.y - a.y) * 1.5f;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static void OnDefeated(BaseActor a, Tracked t, Vector2 pp)
        {
            float pan = GameInfo.StrongPan(t.Pos.x - pp.x);
            if (Settings.DefeatTone) Samples.Defeat(pan, 0);
            if (a.settings.isBoss && Settings.EnemyAnnounce) Speech.Say(Loc.T("boss_defeated", EnemyName(a)), true);
            Log.Verbose("Besiegt: " + a.name);
        }

        private static void SayPending(Vector2 pp, float now)
        {
            if (_pend == null) return;
            if (now - _pendAt > 4f || !IsEnemy(_pend)) { _pend = null; return; }
            if (Speech.IsSpeaking && !_pendBoss) return;
            Vector2 ep = Pos(_pend);
            string where = GameInfo.Direction(pp, ep);
            string s;
            if (_pendBoss) s = _bossNames.ContainsKey(_pend.GetInstanceID()) ? null : Loc.T("boss_appears", EnemyName(_pend), ", " + where);
            else if (_pendCount > 1) s = Loc.T("enemies_n", _pendCount, EnemyName(_pend), where);
            else s = Loc.T("enemy_new", EnemyName(_pend), where);
            _pend = null;
            if (s != null) Speech.Say(s, false);
        }

        private static void CheckBoss(BaseActor a, Tracked t)
        {
            if (!a.settings.isBoss || !Settings.BossHealth) return;
            float pct = a.settings.hitPoints.ProgressLevel;
            int step = pct > 0.75f ? 4 : pct > 0.5f ? 3 : pct > 0.25f ? 2 : pct > 0.1f ? 1 : 0;
            if (t.BossStep < 0) { t.BossStep = step; return; }
            if (step < t.BossStep)
            {
                t.BossStep = step;
                Speech.Say(Loc.T("boss_hp", EnemyName(a), Mathf.RoundToInt(pct * 100)), false);
            }
        }

        // ================= fight areas =================

        public static void OnZoneBegin(FightZone z)
        {
            _zoneStartAt = Time.realtimeSinceStartup;
            _waveNo = 0;
            int waves = 0;
            try { if (z.waves != null && z.waves.waves != null) waves = z.waves.waves.Count; } catch { }
            Log.Write("Kampfbereich beginnt: " + z.name + ", Wellen " + waves);
            Navigator.OnZoneBegin();
            if (!Settings.EnemyAnnounce) return;
            Samples.ZoneStart(0);
            string s = Loc.T("zone_start");
            if (waves > 1) s += " " + Loc.T("zone_waves", waves);
            if (!_zoneExplained) { _zoneExplained = true; s += " " + Loc.T("zone_explain"); }
            Speech.Say(s, false);
        }

        public static void OnZoneEnd(FightZone z)
        {
            Log.Write("Kampfbereich geschafft: " + z.name + (z.triggerMissionCompleted ? " (Missionsende)" : ""));
            Navigator.OnZoneEnd();
            if (!Settings.EnemyAnnounce) return;
            Samples.ZoneEnd(0);
            if (!z.triggerMissionCompleted) Speech.Say(Loc.T(Navigator.Guide ? "zone_end_nav" : Navigator.Hint() ? "zone_end_hint" : "zone_end"), false);
        }

        public static void OnWaveBegin(FightWave w)
        {
            _waveNo++;
            int left = 0;
            try { if (w.fightWaves != null && w.fightWaves.waves != null) left = w.fightWaves.waves.Count; } catch { }
            Log.Write("Welle " + _waveNo + " beginnt, noch " + left + " Wellen inklusive dieser");
            if (_waveNo <= 1 || !Settings.EnemyAnnounce) return;
            Speech.Say(left <= 1 ? Loc.T("wave_last") : Loc.T("wave_new", left - 1), false);
        }

        public static string ZoneText()
        {
            try
            {
                FightWaves fw = FightWaves.Current;
                if (fw == null || FightZone.current == null) return "";
                int waves = fw.waves != null ? fw.waves.Count : 0;
                return Loc.T("st_zone", Mathf.Max(0, waves - 1));
            }
            catch { return ""; }
        }

        // ================= GO arrow =================

        private static void UpdateGo(float now)
        {
            if (!Settings.GoHint || !SingletonBaseObject<GoMessage>.IsCreated()) { _goWas = false; return; }
            GoMessage g = SingletonBaseObject<GoMessage>.Current;
            if (g == null || _goPlaying == null) return;
            bool playing = (bool)_goPlaying.GetValue(g) && g.Active;
            GoMessage.Direction dir = (GoMessage.Direction)_goDirection.GetValue(g);
            if (dir != _goLogged) { _goLogged = dir; Main p0 = GameInfo.Player; Log.Proto("bewegung", "GO-Richtung " + dir + (p0 != null ? " bei Spieler " + p0.Position : "")); }
            if (playing && !_goWas && dir != GoMessage.Direction.None && !Navigator.Active)
            {
                bool newDir = dir != _goLastDir;
                if (newDir || now - _goSaidAt > 15f)
                {
                    _goSaidAt = now;
                    _goLastDir = dir;
                    float pan = dir == GoMessage.Direction.Right ? 0.8f : dir == GoMessage.Direction.Left ? -0.8f : 0f;
                    Samples.Go(pan, 0);
                    if (!Speech.IsSpeaking || newDir) Speech.Say(GoText(dir), false);
                }
            }
            _goWas = playing;
        }

        public static string GoText(GoMessage.Direction d)
        {
            switch (d)
            {
                case GoMessage.Direction.Right: return Loc.T("go_right");
                case GoMessage.Direction.Left: return Loc.T("go_left");
                case GoMessage.Direction.Up: return Loc.T("go_up");
                case GoMessage.Direction.Down: return Loc.T("go_down");
            }
            return "";
        }

        /// <summary>F6: where to go now.</summary>
        public static string WhereText()
        {
            List<string> parts = new List<string>();
            if (FightZone.current != null)
            {
                parts.Add(Loc.T("where_fight"));
                string z = ZoneText();
                if (z.Length > 0) parts.Add(z);
            }
            return string.Join(". ", parts.ToArray());
        }

        // ================= items =================

        public static void OnCollect(BaseLootCollector c, ILootCollector who)
        {
            try
            {
                if (c == null || c.collected) return;
                Main p = GameInfo.Player;
                if (p == null || !ReferenceEquals(who, p)) return;
                Loot loot = c.GetComponent<Loot>();
                string type = loot != null ? loot.lootType : "?";
                Log.Proto("items", "Eingesammelt: " + c.GetType().Name + " lootType '" + type + "' " + c.name);
                Samples.Pickup(0);
                if (!Settings.PickupSpeak) return;
                string s = null;
                if (c is LootMeetCollector) s = p.settings.hitPoints.IsFull() ? Loc.T("pick_food_full") : Loc.T("pick_food");
                else if (c is LootEnergyCollector) s = Loc.T("pick_energy");
                else if (c is LootPowerCollector) s = Loc.T("pick_power");
                if (s != null) Speech.Say(s, false);
            }
            catch (Exception e) { Log.Error("OnCollect", e); }
        }

        private static void UpdateLoot(Main p, float now)
        {
            if (!Settings.LootNav || now < _nextLootScan) return;
            _nextLootScan = now + 0.3f;
            Vector2 pp = p.Position;
            List<Loot> all = Loot.register.list;
            for (int i = 0; i < all.Count; i++)
            {
                Loot l = all[i];
                if (l == null || !l.isActiveAndEnabled || l.lootMethod != Loot.LootMethod.Manual || !l.xcollectable) continue;
                int id = l.GetInstanceID();
                if (_lootSaid.Contains(id)) continue;
                Vector2 lp = l.projectile != null ? l.projectile.motion.Position : (Vector2)l.transform.position;
                if (!GameInfo.OnScreen(lp, 0f) || Dist(pp, lp) > 600f) continue;
                _lootSaid.Add(id);
                Samples.ItemNear(GameInfo.StrongPan(lp.x - pp.x), 0);
                Speech.Say(Loc.T("loot_near", GameInfo.Direction(pp, lp)), false);
                Log.Proto("items", "Manuell aufhebbar: '" + l.lootType + "' " + l.name);
            }
        }

        public static void OnNoEnergy()
        {
            Speech.Say(Loc.T("no_energy"), true);
        }

        // ================= timer =================

        private static readonly FieldInfo _tlDisplay = typeof(HudTimeLeft).GetField("display", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo _tlChrono = typeof(HudTimeLeft).GetField("chronoMode", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        /// <summary>The game shows a count down (not the hidden default timer of every level, not a stopwatch).</summary>
        private static HudTimeLeft Timer()
        {
            if (!SingletonBaseObject<HudTimeLeft>.IsCreated()) return null;
            HudTimeLeft h = SingletonBaseObject<HudTimeLeft>.Current;
            if (h == null || !h.isActiveAndEnabled) return null;
            GameObject d = _tlDisplay != null ? _tlDisplay.GetValue(h) as GameObject : null;
            if (d == null || !d.activeInHierarchy) return null;
            if (_tlChrono != null && (bool)_tlChrono.GetValue(h)) return null;
            return h;
        }

        private static void UpdateTimer(float now)
        {
            HudTimeLeft h = Timer();
            if (h == null) { _timeWarned = int.MaxValue; return; }
            int s = Mathf.CeilToInt(h.TimeLeft);
            if (s <= 0 || s > 100000) return;
            int[] marks = { 60, 30, 10 };
            foreach (int m in marks)
            {
                if (s <= m && _timeWarned > m)
                {
                    _timeWarned = m;
                    if (s > m - 3) Speech.Say(Loc.T("time_left", m), false);
                }
            }
            if (s > _timeWarned + 5) _timeWarned = int.MaxValue;
        }

        public static string TimeText()
        {
            try
            {
                HudTimeLeft h = Timer();
                if (h == null) return "";
                int s = Mathf.CeilToInt(h.TimeLeft);
                if (s <= 0 || s > 100000) return "";
                return Loc.T("st_time", s);
            }
            catch { return ""; }
        }

        // ================= hits (calibration of "on your line") =================

        private static readonly List<float> _reachA = new List<float>(), _reachO = new List<float>();

        /// <summary>Reach = distance within which 80 percent of the last hits landed.</summary>
        private static void Learn(Main p, float dx)
        {
            try { if (!ReferenceEquals(p.states.currentState, p.states.grounded)) return; } catch { return; }
            bool ob = HeroName(p) == "Obelix";
            List<float> l = ob ? _reachO : _reachA;
            l.Add(dx);
            if (l.Count > 80) l.RemoveAt(0);
            if (l.Count < 40 || l.Count % 10 != 0) return;
            List<float> c = new List<float>(l);
            c.Sort();
            int v = Mathf.Clamp(Mathf.RoundToInt(c[(int)(c.Count * 0.8f)]), 200, 420);
            if (ob) { if (v == Settings.ReachObelix) return; Settings.ReachObelix = v; }
            else { if (v == Settings.ReachAsterix) return; Settings.ReachAsterix = v; }
            Log.Write("Reichweite " + (ob ? "Obelix" : "Asterix") + " gelernt: " + v);
        }

        private static float _maxHitDy;
        private static int _hits, _hitsOver;

        public static void OnHeroHitsActor(Main p, BaseActor a)
        {
            if (p == null || a == null || p != GameInfo.Player) return;
            float dy = Mathf.Abs(Pos(a).y - p.Position.y);
            float dx = Pos(a).x - p.Position.x;
            _hits++;
            Learn(p, Mathf.Abs(dx));
            if (dy > Settings.LineDepth) _hitsOver++;
            Log.Proto("kampf", "Treffer auf " + a.name + " dx " + dx.ToString("F0") + " dy " + dy.ToString("F0") + " (Treffer " + _hits + ", ueber Toleranz " + _hitsOver + ")");
            if (dy > _maxHitDy) { _maxHitDy = dy; Log.Write("Groesster Tiefenabstand bei Treffer bisher: " + dy.ToString("F0")); }
        }

        // ================= status =================

        public static string StatusText()
        {
            Main p = GameInfo.Player;
            if (p == null) return Loc.T("no_player");
            List<string> parts = new List<string>();
            parts.Add(Loc.T("st_hero", HeroName(p), GameInfo.Percent(p.settings.hitPoints.ProgressLevel)));
            try { parts.Add(Loc.T("st_energy", GameInfo.Percent(p.settings.energy.ProgressLevel))); } catch { }
            try { if (p.score != null) parts.Add(Loc.T("st_score", p.score.GetCurrent())); } catch { }
            string t = TimeText();
            if (t.Length > 0) parts.Add(t);
            string ms = Missions.StatusText();
            if (ms.Length > 0) parts.Add(ms);
            if (Missions.Racing) return string.Join(". ", parts.ToArray());
            List<BaseActor> en = Enemies(true);
            if (en.Count == 0) parts.Add(Loc.T("st_noenemies"));
            else if (Nearest != null && IsEnemy(Nearest)) parts.Add(Loc.T("st_enemies", en.Count, EnemyName(Nearest), GameInfo.Direction(p.Position, Pos(Nearest))));
            string z = ZoneText();
            if (z.Length > 0) parts.Add(z);
            return string.Join(". ", parts.ToArray());
        }

        public static string EnemyList()
        {
            Main p = GameInfo.Player;
            if (p == null) return Loc.T("no_player");
            Vector2 pp = p.Position;
            List<BaseActor> en = Enemies(true);
            if (en.Count == 0) return Loc.T("st_noenemies");
            en.Sort((a, b) => Dist(pp, Pos(a)).CompareTo(Dist(pp, Pos(b))));
            List<string> parts = new List<string>();
            parts.Add(Loc.T("enemies_count", en.Count));
            for (int i = 0; i < en.Count && i < 6; i++)
            {
                BaseActor a = en[i];
                string s = EnemyName(a) + " " + GameInfo.Direction(pp, Pos(a));
                if (a.settings.isBoss) s += ", " + Loc.T("energy", GameInfo.Percent(a.settings.hitPoints.ProgressLevel));
                parts.Add(s);
            }
            return string.Join(". ", parts.ToArray());
        }

        /// <summary>F12: marker in the log with all actors (for the next version).</summary>
        public static void Mark()
        {
            Main p = GameInfo.Player;
            Log.Write("=== Markierung ===");
            Log.Proto("gegner", "=== Markierung, Spieler " + (p != null ? p.name + " " + p.Position + " h " + p.motion.coords.height : "keiner"));
            foreach (BaseActor a in BaseActor.register.list)
            {
                if (a == null) continue;
                try
                {
                    Log.Proto("gegner", a.name + " Typ " + a.actorType + " freundlich " + a.settings.isFriendly + " Boss " + a.settings.isBoss + " KO " + a.state.KO + " HP " + a.settings.hitPoints.Current.ToString("F0")
                        + " Pos " + Pos(a) + " h " + a.motion.coords.height.ToString("F0") + " aktiv " + a.isActiveAndEnabled + " Modus " + a.state.mode + " Bildschirm " + GameInfo.OnScreen(Pos(a), 0f));
                }
                catch { }
            }
            foreach (Loot l in Loot.register.list)
            {
                if (l == null) continue;
                try { Log.Proto("items", "Markierung Loot '" + l.lootType + "' " + l.name + " Methode " + l.lootMethod + " Pos " + (l.projectile != null ? l.projectile.motion.Position.ToString() : "?")); } catch { }
            }
            Speech.Say(Loc.T("marked"), true);
        }
    }
}
