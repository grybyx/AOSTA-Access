using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Rewired;
using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Controls announcement: at the first level start the game waits while the mod tells directions, buttons
    /// of the game (read from the running input mapping) and buttons of the mod. Any key continues.</summary>
    internal static class Controls
    {
        /// <summary>Goes up when the text changes much: then it is announced once more.</summary>
        public const int TextVersion = 1;

        private static bool _active, _shownThisSession, _releasing;
        private static float _since, _readySince = -1f;

        public static bool Active { get { return _active; } }

        private static float Now { get { return Time.realtimeSinceStartup; } }

        /// <summary>Button or key that the game uses for an action now ("" = none).</summary>
        private static string Bound(string action, ControllerType type)
        {
            try
            {
                if (!ReInput.isReady) return "";
                Player p = ReInput.players.GetPlayer(0);
                List<string> names = new List<string>();
                foreach (ControllerMap m in p.controllers.maps.GetAllMaps(type))
                    foreach (ActionElementMap e in m.AllMaps)
                    {
                        InputAction a = ReInput.mapping.GetAction(e.actionId);
                        if (a == null || a.name != action) continue;
                        string n = type == ControllerType.Keyboard ? KeyName(e) : PadName(e.elementIdentifierName);
                        if (n.Length > 0 && !names.Contains(n)) names.Add(n);
                    }
                return string.Join(L.T(" oder ", " or "), names.ToArray());
            }
            catch (Exception e) { Log.Error("Controls.Bound " + action, e); return ""; }
        }

        private static string PadName(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            string l = n.ToLowerInvariant();
            if (l.Contains("left") && (l.Contains("shoulder") || l.Contains("bumper"))) return "LB";
            if (l.Contains("right") && (l.Contains("shoulder") || l.Contains("bumper"))) return "RB";
            if (l.Contains("left") && l.Contains("trigger")) return "LT";
            if (l.Contains("right") && l.Contains("trigger")) return "RT";
            return Regex.Replace(n, " Button$", "");
        }

        private static string KeyName(ActionElementMap e)
        {
            KeyCode k = e.keyCode;
            switch (k)
            {
                case KeyCode.None: return "";
                case KeyCode.Space: return Loc.T("key_space");
                case KeyCode.Return: return Loc.T("key_enter");
                case KeyCode.LeftArrow: return L.T("Pfeil links", "left arrow");
                case KeyCode.RightArrow: return L.T("Pfeil rechts", "right arrow");
                case KeyCode.UpArrow: return L.T("Pfeil hoch", "up arrow");
                case KeyCode.DownArrow: return L.T("Pfeil runter", "down arrow");
            }
            string n = e.elementIdentifierName;
            return Regex.Replace(string.IsNullOrEmpty(n) ? k.ToString() : n, "^Alpha", "");
        }

        public static string Text(bool withModKeys)
        {
            bool pad = ModInput.PadConnected;
            ControllerType t = pad ? ControllerType.Joystick : ControllerType.Keyboard;
            // the names of the game's actions are those of the buttons on an Xbox controller
            string slap = Bound("Y", t), special = Bound("X", t), grab = Bound("A", t), jump = Bound("B", t), block = Bound("RightBumper", t), swap = Bound("LeftBumper", t), pause = Bound("Pause", t);
            string note = "";
            if (pad && slap.Length == 0 && jump.Length == 0)
            {
                slap = "Y"; special = "X"; grab = "A"; jump = "B"; block = "RB"; swap = "LB"; pause = "Start";
                note = L.T(" (Standardbelegung)", " (default layout)");
            }
            string s = L.T("Steuerung. Du läufst meistens nach rechts. ", "Controls. You mostly walk to the right. ");
            s += pad ? L.T("Bewegen: linker Stick oder Steuerkreuz, hoch und runter geht nach hinten und vorne. ", "Move: left stick or d-pad; up and down walks to the back and to the front. ")
                : L.F("Bewegen: {0}, {1}, {2}, {3}. ", "Move: {0}, {1}, {2}, {3}. ", Bound("Left", t), Bound("Right", t), Bound("Up", t), Bound("Down", t));
            s += L.T("Tasten des Spiels", "Game buttons") + note + ": ";
            s += Part(L.T("Schlagen, mehrmals drücken: ", "Slap, press repeatedly: "), slap);
            s += Part(L.T("Spezialangriff, kostet Energie: ", "Special attack, costs energy: "), special);
            s += Part(L.T("Gegner packen und Gegenstände aufheben: ", "Grab enemies and pick up items: "), grab);
            s += Part(L.T("Springen: ", "Jump: "), jump);
            s += Part(L.T("Blocken: ", "Block: "), block);
            s += Part(L.T("Zwischen Asterix und Obelix wechseln: ", "Switch between Asterix and Obelix: "), swap);
            s += Part(L.T("Pause: ", "Pause: "), pause);
            s += L.T("Zweimal schnell links oder rechts: Sturmangriff. ", "Left or right twice quickly: charge. ");
            if (withModKeys)
            {
                s += L.T("Tasten des Mods: ", "Mod keys: ");
                if (pad && Settings.PadKeys)
                {
                    s += Part(L.T("Linken Stick drücken: ", "Press the left stick: "), Act(Settings.PadL3));
                    s += Part(L.T("Rechten Stick drücken: ", "Press the right stick: "), Act(Settings.PadR3));
                    s += Part(L.T("Rechten Stick nach oben: ", "Right stick up: "), Act(Settings.PadUp));
                    s += Part(L.T("nach unten: ", "down: "), Act(Settings.PadDown));
                    s += Part(L.T("nach links: ", "left: "), Act(Settings.PadLeft));
                    s += Part(L.T("nach rechts: ", "right: "), Act(Settings.PadRight));
                    s += L.T("Ansicht-Taste: Mod-Menü. ", "View button: mod menu. ");
                }
                else s += L.T("F8: automatisch hinlaufen. Strg F8: Führung mit Ton. F5: Status. F11: Mod-Menü. ", "F8: walk there automatically. Control F8: guidance with a tone. F5: status. F11: mod menu. ");
                s += L.T("F1 sagt alle Tasten. ", "F1 tells all keys. ");
                if (Settings.SceneEnabled) s += SceneHelp.KeyText();
            }
            return s;
        }

        private static string Act(int a) { return a <= 0 || a >= Hotkeys.Actions.Length ? "" : Loc.T(Hotkeys.Actions[a]); }
        private static string Part(string what, string key) { return key.Length == 0 ? "" : what + key + ". "; }

        private static bool Due()
        {
            if (Settings.ControlsAnnounce == 0 || _shownThisSession) return false;
            return Settings.ControlsAnnounce == 2 || Settings.ControlsShown < TextVersion;
        }

        public static void Update()
        {
            if (_active) { UpdateActive(); return; }
            if (!Due() || !GameInfo.InLevel || GameInfo.Quiet) { _readySince = -1f; return; }
            if (_readySince < 0f) { _readySince = Now; return; }
            if (Now - _readySince < 0.8f) return;
            _active = true;
            _shownThisSession = true;
            _releasing = false;
            _since = Now;
            ModMenu.SuspendGame();
            Log.Write("Steuerungsansage (Fassung " + TextVersion + ")");
            Speech.Say(Text(true) + L.T("Weiter mit einer beliebigen Taste. R3 oder F9 wiederholt.", "Continue with any key. R3 or F9 repeats."), true);
        }

        private static void UpdateActive()
        {
            ModMenu.KeepSuspended();
            if (_releasing)
            {
                if (!ModInput.AnyPadButton() && !Input.anyKey) End();
                return;
            }
            if (Now - _since < 0.5f) return;
            if (ModInput.PadDown(Pad.RS) || ModInput.KeyPlain(KeyCode.F9))
            {
                Speech.Say(Text(true) + L.T("Weiter mit einer beliebigen Taste.", "Continue with any key."), true);
                return;
            }
            if (ModInput.Alt()) return;
            if ((Input.anyKeyDown && !ModInput.CtrlNow()) || ModInput.AnyNewPress()) _releasing = true;
        }

        private static void End()
        {
            _active = false;
            ModMenu.ResumeGame();
            if (Settings.ControlsShown < TextVersion) { Settings.ControlsShown = TextVersion; Settings.Save(); }
            Speech.Say(L.T("Los geht's.", "Here we go."), true);
        }
    }
}
