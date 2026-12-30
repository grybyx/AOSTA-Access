using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace AOSTAccess
{
    /// <summary>Groups of sounds with their own volume in the mod menu.</summary>
    public enum Snd { Radar, Line, Boss, Health, Fight, Pickup, Go, Item, Nav }

    /// <summary>All switches and values of the mod (AOSTAccess\AOSTAccess.ini).</summary>
    public static class Settings
    {
        public const int CurrentMenuVersion = 3;
        public const int CurrentSettingsVersion = 3;

        // Vorlesen
        public static bool Menus = true;          // menu entries, values, positions
        public static bool ScreenTexts = true;    // titles, descriptions, pop-ups, results
        public static bool Dialogs = true;        // comic dialogs between the scenes
        public static bool Subtitles = true;      // video subtitles (only shown when text and voice language differ)

        // Gegner und Kampf
        public static bool Radar = true;          // echo sounder to the nearest enemy
        public static bool LineTone = true;       // high tone when the enemy is on your line
        public static bool HitTone = true;        // third, very high tone: the enemy is within reach, hit now
        public static bool BossBeacon = true;     // the boss has his own tone, the echo sounder follows the others
        public static bool RadarHeight = false;   // low tone a little higher/lower for enemies further back/front
        public static int RadarRange = 12;        // metres
        public static bool EnemyAnnounce = true;  // new enemies, fight areas, enemies left
        public static bool DefeatTone = true;     // falling triad when an enemy is defeated
        public static bool BossHealth = true;     // boss health in steps of 25 percent
        public static bool HealthTones = true;    // damage, healing, low health pulse
        public static bool DazeHint = true;       // "dizzy, press buttons"

        // Erleichterungen (each on its own, all off by default)
        public static bool HelpInvulnerable = false;
        public static bool HelpHalfDamage = false;
        public static bool HelpEnergy = false;
        public static bool HelpNoDaze = false;
        public static bool HelpStrong = false;
        public static bool HelpNoTime = false;
        public static bool HelpRace = false;
        private static int _oldDamageHelp;        // up to 0.1.3: 0 aus, 1 halber Schaden, 2 unverwundbar

        // Orientierung
        public static bool GoHint = true;         // the game's GO arrow: direction to continue
        public static bool PickupSpeak = true;    // what was picked up
        public static bool LootNav = true;        // items lying nearby that must be picked up with a button
        public static bool HeroSwap = true;       // name of the hero after switching (LB)
        public static bool NavAutoStart = false;  // guidance to the next fight area switched on at every level start
        public static bool NavSpeech = true;      // short announcement per waypoint
        public static bool WalkSmash = true;      // automatic walking smashes obstacles in the way itself
        public static bool WalkTone = true;       // quiet tone while walking automatically
        public static bool MissionInfo = true;    // races, hunts, destruction missions

        // Töne
        public static int ToneVolume = 70;
        public static int KnockVolume = 100;      // echo sounder, 0 to 200 percent
        public static int LineVolume = 100, BossVolume = 100, HealthVolume = 100, FightVolume = 100,
            PickupVolume = 100, GoVolume = 100, ItemVolume = 100, NavVolume = 100;
        public static bool DuckSpeech = true;
        public static bool DuckTones = false;
        public static int DuckLevel = 60;
        public static bool MenuSamples = true;    // mod menu plays the sound an entry is about

        // Sprache und Stimme
        public static int ModLang = 0;            // 0 automatisch, 1 Deutsch, 2 English
        public static int SpeechEngine = 0;       // 0 OneCore (Prism), 1 SAPI, 2 Screenreader (Prism)
        // chosen voice per language (primary language id in hex): "7:Microsoft Katja;9:Microsoft Zira"
        public static string VoicesSapi = "";
        public static string VoicesOneCore = "";
        public static int Rate = 2;
        public static int SpeechVolume = 100;

        // Controller
        public static bool PadKeys = true;        // mod functions on L3, R3 and View
        // action per button, see Hotkeys.Actions
        public static int PadL3 = 1, PadL3Hold = 5, PadR3 = 2, PadR3Hold = 4;
        public static int PadUp = 6, PadDown = 3, PadLeft = 5, PadRight = 4;
        public static int ControlsAnnounce = 1;   // 0 aus, 1 beim ersten Level, 2 bei jedem Spielstart
        public static int ControlsShown = 0;
        // learned from the hits: reach of the slaps in game pixels
        public static int ReachAsterix = 320, ReachObelix = 340;

        // Szenenbeschreibung
        public static bool SceneEnabled = false;
        public static bool SceneAutoUpdate = true;
        public static int ScenePad = 1;           // 0 aus, 1 beide Sticks + LB + RB, 2 beide Sticks + LT + RT
        public static int SceneKey = 0;           // 0 Umschalt+F11, 1 Strg+Umschalt+F5, 2 aus
        public static bool SceneNoteShown = false;
        public static int SceneCount = 0;

        // Erweitert
        public static int LineDepth = 100;        // depth difference (game pixels) that still counts as "on your line"
        public static int SettingsVersion = 0;
        public static bool VerboseLog = false;
        public static bool MenuEveryStart = false;
        public static int MenuVersion = 0;

        /// <summary>First start after an update that moved keys (not saved).</summary>
        [NonSerialized] public static bool MovedKeys;

        public static int GroupVolume(Snd g)
        {
            switch (g)
            {
                case Snd.Radar: return KnockVolume;
                case Snd.Line: return LineVolume;
                case Snd.Boss: return BossVolume;
                case Snd.Health: return HealthVolume;
                case Snd.Fight: return FightVolume;
                case Snd.Pickup: return PickupVolume;
                case Snd.Go: return GoVolume;
                case Snd.Item: return ItemVolume;
                case Snd.Nav: return NavVolume;
            }
            return 100;
        }

        private static string FilePath { get { return Path.Combine(Mod.SettingsDir, "AOSTAccess.ini"); } }

        public static bool FirstStartPending()
        {
            return MenuVersion < CurrentMenuVersion || MenuEveryStart || !File.Exists(FilePath);
        }

        private static IEnumerable<FieldInfo> Fields()
        {
            foreach (FieldInfo f in typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (f.IsLiteral || f.IsNotSerialized) continue;
                yield return f;
            }
        }

        public static Dictionary<string, object> Snapshot()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            foreach (FieldInfo f in Fields()) d[f.Name] = f.GetValue(null);
            return d;
        }

        public static void Restore(Dictionary<string, object> d)
        {
            foreach (FieldInfo f in Fields())
            {
                object v;
                if (d.TryGetValue(f.Name, out v)) f.SetValue(null, v);
            }
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) { Log.Write("Keine Einstellungen gefunden, Standardwerte."); return; }
                Dictionary<string, FieldInfo> map = new Dictionary<string, FieldInfo>(StringComparer.OrdinalIgnoreCase);
                foreach (FieldInfo f in Fields()) map[f.Name] = f;
                foreach (string raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    string line = raw.Trim().TrimStart('﻿');
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#") || line.StartsWith("[")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    FieldInfo fi;
                    if (k == "DamageHelp") int.TryParse(v, out _oldDamageHelp);
                    if (!map.TryGetValue(k, out fi)) continue;
                    try
                    {
                        if (fi.FieldType == typeof(bool)) fi.SetValue(null, v == "1" || v.ToLower() == "true" || v.ToLower() == "an");
                        else if (fi.FieldType == typeof(int)) fi.SetValue(null, int.Parse(v, CultureInfo.InvariantCulture));
                        else if (fi.FieldType == typeof(string)) fi.SetValue(null, v);
                    }
                    catch { }
                }
                // 0.1.1: line tolerance measured (game accepts up to 130 px, 86 percent of 632 hits within 100)
                if (SettingsVersion < 2)
                {
                    if (LineDepth == 60) LineDepth = 100;
                }
                // 0.2.0: single switches instead of one choice
                if (SettingsVersion < 3)
                {
                    if (_oldDamageHelp == 2) HelpInvulnerable = true;
                    else if (_oldDamageHelp == 1) HelpHalfDamage = true;
                    if (MenuVersion > 0) MovedKeys = true;
                }
                SettingsVersion = CurrentSettingsVersion;
                Log.Write("Einstellungen geladen.");
            }
            catch (Exception e) { Log.Error("Settings.Load", e); }
        }

        /// <summary>Voice stored for a primary language in a list "7:Name;9:Name" ("" = automatic).</summary>
        public static string GetVoice(string list, int prim)
        {
            if (string.IsNullOrEmpty(list)) return "";
            string key = prim.ToString("X") + ":";
            foreach (string part in list.Split(';'))
                if (part.StartsWith(key, StringComparison.OrdinalIgnoreCase)) return part.Substring(key.Length);
            return "";
        }

        public static string SetVoice(string list, int prim, string name)
        {
            string key = prim.ToString("X") + ":";
            List<string> parts = new List<string>();
            if (!string.IsNullOrEmpty(list))
                foreach (string part in list.Split(';'))
                    if (part.Length > 0 && !part.StartsWith(key, StringComparison.OrdinalIgnoreCase)) parts.Add(part);
            if (!string.IsNullOrEmpty(name)) parts.Add(key + name.Replace(";", ","));
            return string.Join(";", parts.ToArray());
        }

        public static void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("; AOSTAccess Einstellungen (werden vom Mod-Menue geschrieben, F11)\r\n[AOSTAccess]\r\n");
                foreach (FieldInfo f in Fields())
                {
                    object v = f.GetValue(null);
                    string s;
                    if (v is bool) s = ((bool)v) ? "1" : "0";
                    else if (v is int) s = ((int)v).ToString(CultureInfo.InvariantCulture);
                    else s = v == null ? "" : v.ToString();
                    sb.Append(f.Name).Append('=').Append(s).Append("\r\n");
                }
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
                Log.Write("Einstellungen gespeichert.");
            }
            catch (Exception e) { Log.Error("Settings.Save", e); }
        }
    }
}
