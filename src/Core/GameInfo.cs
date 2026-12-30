using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Gameplay;
using Gameplay.Player;
using TMPro;
using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Game state the mod needs everywhere: language, player, quiet states, text helpers, distances.</summary>
    public static class GameInfo
    {
        public static bool LanguageKnown;
        public static SystemLanguage Language = SystemLanguage.English;
        private static SystemLanguage _candidate = SystemLanguage.Unknown;
        private static float _candidateSince;
        private static float _startTime = -1f;

        /// <summary>Game pixels per metre for spoken distances (Asterix is about 2 m high on screen).</summary>
        public const float PxPerMeter = 100f;

        private static readonly FieldInfo _locCurrent = typeof(LocalizationServices).GetField("current", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

        public static void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (_startTime < 0) _startTime = now;
            try
            {
                // only read the language once the game's localisation exists (reading Current would create it)
                object cur = _locCurrent != null ? _locCurrent.GetValue(null) : null;
                if (cur == null || (cur is UnityEngine.Object && (UnityEngine.Object)cur == null)) return;
                SystemLanguage l = Localization.CurrentLanguage;
                if (l != _candidate) { _candidate = l; _candidateSince = now; return; }
                if (now - _candidateSince < 1.2f) return;
                if (!LanguageKnown || l != Language)
                {
                    bool announce = LanguageKnown && now - _startTime > 8f;
                    Language = l;
                    LanguageKnown = true;
                    Log.Write("Spielsprache: " + l);
                    Speech.ApplyLanguage(true);
                    if (announce) Speech.Say(Loc.T("lang_changed", LanguageName(l)), false);
                }
            }
            catch (Exception e) { Log.Error("GameInfo.Update", e); }
        }

        public static string LanguageName(SystemLanguage l)
        {
            switch (l)
            {
                case SystemLanguage.German: return Loc.T("lang_de");
                case SystemLanguage.English: return Loc.T("lang_en");
                case SystemLanguage.French: return Loc.T("lang_fr");
                default: return l.ToString();
            }
        }

        // ---------------- player and game state ----------------

        /// <summary>The hero controlled by player 1 (in solo play the active one of Asterix and Obelix).</summary>
        public static Main Player
        {
            get
            {
                try
                {
                    PlayerManager pm = PlayerManager.Current;
                    if (pm == null || pm.ActivePlayers == null || pm.ActivePlayers.Count == 0) return null;
                    Main m = pm.ActivePlayers[0] as Main;
                    if (m == null || !m.isActiveAndEnabled) return null;
                    return m;
                }
                catch { return null; }
            }
        }

        public static bool InLevel
        {
            get
            {
                try { return SingletonBaseObject<LevelSceneStandard>.IsCreated() && Player != null && Game.state != null && Game.gameCamera != null; }
                catch { return false; }
            }
        }

        public static bool Paused { get { try { return Game.state != null && Game.state.paused; } catch { return false; } } }

        /// <summary>Pause menu open (paused by the player, not by a dialog).</summary>
        public static bool PauseMenu { get { try { return Game.state != null && Game.state.paused && !Game.state.disablePauseMenu; } catch { return false; } } }

        private static readonly FieldInfo _videoDisplay = typeof(GameVideoPlayer).GetField("display", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public static bool VideoPlaying
        {
            get
            {
                try
                {
                    GameVideoPlayer v = SingletonBaseObject<GameVideoPlayer>.CurrentOrNull;
                    if (v == null || !v.isActiveAndEnabled) return false;
                    GameObject d = _videoDisplay != null ? _videoDisplay.GetValue(v) as GameObject : null;
                    return d == null || d.activeInHierarchy;
                }
                catch { return false; }
            }
        }

        /// <summary>No orientation sounds now: pause, dialog, video, mission title, cut scene, end of mission.</summary>
        public static bool Quiet
        {
            get
            {
                try
                {
                    if (Game.state == null) return true;
                    if (Game.state.paused || Game.state.gameOver || Game.state.missionCompleted || Game.state.missionOver) return true;
                    if (!Game.state.xplayerControllable) return true;
                    if (MissionTitle.status == MissionTitle.Status.Running) return true;
                    if (VideoPlaying) return true;
                    if (ModMenu.IsOpen || Controls.Active || SceneHelp.Active) return true;
                    return false;
                }
                catch { return true; }
            }
        }

        // ---------------- distances and directions ----------------

        public static string Meters(float px)
        {
            float m = Mathf.Abs(px) / PxPerMeter;
            if (m >= 10f) return Loc.T("meters", Mathf.RoundToInt(m).ToString());
            float r = Mathf.Round(m * 2f) / 2f;
            if (r < 0.5f) r = 0.5f;
            if (r == 1f) return Loc.T("meter1");
            string s = r.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            if (Loc.IsGerman) s = s.Replace('.', ',');
            return Loc.T("meters", s);
        }

        /// <summary>"rechts, 5 Meter, 2 Meter weiter hinten": x = side, y = depth (up on the stick = further back).</summary>
        public static string Direction(Vector2 from, Vector2 to)
        {
            float dx = to.x - from.x, dy = to.y - from.y;
            List<string> parts = new List<string>();
            if (Mathf.Abs(dx) >= 50f) parts.Add(Loc.T(dx > 0 ? "dir_right" : "dir_left") + " " + Meters(dx));
            if (Mathf.Abs(dy) >= Settings.LineDepth) parts.Add(Meters(dy) + " " + Loc.T(dy > 0 ? "dir_back" : "dir_front"));
            if (parts.Count == 0) return Loc.T("dir_here");
            return string.Join(", ", parts.ToArray());
        }

        public static string SideWord(float dx)
        {
            if (Mathf.Abs(dx) < 50f) return Loc.T("side_center");
            return Loc.T(dx > 0 ? "side_right" : "side_left");
        }

        /// <summary>Clear stereo side: anything more than 30 cm to the side is at least half way to that ear.</summary>
        public static float StrongPan(float dxPx)
        {
            float dx = dxPx / PxPerMeter;
            float a = Mathf.Abs(dx);
            if (a < 0.3f) return dx / 0.3f * 0.25f;
            float v = 0.5f + 0.5f * Mathf.Clamp01((a - 0.3f) / 6f);
            return dx > 0 ? v : -v;
        }

        public static bool OnScreen(Vector2 pos, float margin)
        {
            try
            {
                BTUCamera c = Game.gameCamera;
                if (c == null) return true;
                return pos.x >= c.LeftScreen() - margin && pos.x <= c.RightScreen() + margin;
            }
            catch { return true; }
        }

        // ---------------- texts ----------------

        private static readonly Regex _sprite = new Regex("<sprite\\s*(?:name)?\\s*=\\s*\"?([^\"> ]+)\"?[^>]*>", RegexOptions.IgnoreCase);
        private static readonly Regex _tag = new Regex("<[^>]*>");
        private static readonly Regex _space = new Regex("\\s+");

        /// <summary>Spoken name of a button symbol in a text (&lt;sprite name=Y&gt;).</summary>
        public static string ButtonName(string sprite)
        {
            string s = sprite.Trim().Trim('"', '\'');
            string l = s.ToLowerInvariant();
            foreach (string suf in new[] { "black", "white", "_xbox", "_xsx", "_ps", "_ps4", "_ps5", "_switch", "_pc" })
                if (l.EndsWith(suf) && l.Length > suf.Length) { s = s.Substring(0, s.Length - suf.Length); l = l.Substring(0, l.Length - suf.Length); }
            switch (l)
            {
                case "a": case "b": case "x": case "y": return s.ToUpperInvariant();
                case "l": case "lb": case "leftbumper": return "LB";
                case "r": case "rb": case "rightbumper": return "RB";
                case "lt": case "zl": case "lefttrigger": return "LT";
                case "rt": case "zr": case "righttrigger": return "RT";
                case "validate": return "A";
                case "back": return "B";
                case "pause": case "plus": case "start": return "Start";
                case "minus": case "select": return Loc.T("btn_view");
                case "up": case "uparrow": return Loc.T("btn_up");
                case "down": case "downarrow": return Loc.T("btn_down");
                case "left": case "leftarrow": return Loc.T("btn_left");
                case "right": case "rightarrow": return Loc.T("btn_right");
                case "dpad": case "padding": case "stick": case "leftstick": return Loc.T("btn_stick");
                case "space": return Loc.T("key_space");
                case "return": case "enter": return Loc.T("key_enter");
                case "escape": return "Escape";
            }
            if (Regex.IsMatch(s, "^[0-9]+$")) return "";
            return s;
        }

        /// <summary>Text as it should be spoken: button symbols named, markup removed, lines joined.</summary>
        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = _sprite.Replace(s, delegate (Match m) { string n = ButtonName(m.Groups[1].Value); return n.Length > 0 ? " " + n + " " : " "; });
            s = s.Replace("<br>", "\n");
            s = _tag.Replace(s, "");
            s = s.Replace("\u00A0", " ").Replace("\u200B", "");
            // lines: keep a pause between them
            string[] lines = s.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            StringBuilder sb = new StringBuilder();
            foreach (string raw in lines)
            {
                string line = _space.Replace(raw, " ").Trim();
                if (line.Length == 0) continue;
                if (sb.Length > 0)
                {
                    char last = sb[sb.Length - 1];
                    if (".!?:;,".IndexOf(last) < 0) sb.Append('.');
                    sb.Append(' ');
                }
                sb.Append(line);
            }
            return sb.ToString().Trim();
        }

        public static bool HasLetters(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (char.IsLetter(c)) return true;
            return false;
        }

        public static bool HasDigit(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (char.IsDigit(c)) return true;
            return false;
        }

        /// <summary>Share of digits among the visible characters (score counters, timers).</summary>
        public static float DigitShare(string s)
        {
            int d = 0, n = 0;
            foreach (char c in s)
            {
                if (char.IsWhiteSpace(c)) continue;
                n++;
                if (char.IsDigit(c)) d++;
            }
            return n == 0 ? 0 : (float)d / n;
        }

        /// <summary>Visible on screen: active, enabled, not transparent, inside an enabled canvas group chain.</summary>
        public static bool Visible(TMP_Text t)
        {
            try
            {
                if (t == null || !t.isActiveAndEnabled) return false;
                if (t.color.a < 0.05f || t.alpha < 0.05f) return false;
                Transform tr = t.transform;
                while (tr != null)
                {
                    CanvasGroup g = tr.GetComponent<CanvasGroup>();
                    if (g != null && g.alpha < 0.05f) return false;
                    Canvas c = tr.GetComponent<Canvas>();
                    if (c != null && !c.enabled) return false;
                    tr = tr.parent;
                }
                Vector3 s = t.transform.lossyScale;
                if (Mathf.Abs(s.x) < 0.02f || Mathf.Abs(s.y) < 0.02f) return false;
                return true;
            }
            catch { return false; }
        }

        public static string Path(Transform t)
        {
            StringBuilder sb = new StringBuilder();
            int n = 0;
            while (t != null && n < 8)
            {
                if (sb.Length > 0) sb.Insert(0, "/");
                sb.Insert(0, t.name);
                t = t.parent;
                n++;
            }
            return sb.ToString();
        }

        /// <summary>Readable form of an object name: "Legionary_Shield(Clone)" becomes "Legionary Shield".</summary>
        public static string Readable(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("(Clone)", "");
            s = Regex.Replace(s, "\\([0-9]+\\)", "");
            s = s.Replace('_', ' ').Replace('-', ' ');
            s = Regex.Replace(s, "([a-z])([A-Z])", "$1 $2");
            s = Regex.Replace(s, "\\b[0-9]+\\b", "");
            s = _space.Replace(s, " ").Trim();
            if (s.Length > 0) s = char.ToUpperInvariant(s[0]) + s.Substring(1);
            return s;
        }

        public static string Percent(float p)
        {
            return Mathf.RoundToInt(Mathf.Clamp01(p) * 100f).ToString();
        }
    }
}
