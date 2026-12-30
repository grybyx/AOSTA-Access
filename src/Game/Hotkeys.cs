using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Keys of the mod in the game (F keys) and on the controller (L3, R3, right stick, View).
    /// Short or long press is decided when the button is released.</summary>
    public static class Hotkeys
    {
        private static float _l3Down = -1f, _r3Down = -1f;
        private const float LongPress = 0.65f;
        private static bool _wasChord;

        /// <summary>Actions that can be put on a controller button (index = value in the settings).</summary>
        public static readonly string[] Actions = { "off", "act_walk", "act_guide", "act_stop", "act_status", "act_enemies", "act_where", "act_repeat", "act_controls", "act_screen" };

        public static void Do(int action)
        {
            switch (action)
            {
                case 1: Navigator.ToggleWalk(); break;
                case 2: Navigator.ToggleGuide(); break;
                case 3: Speech.Stop(); break;
                case 4: Speech.Say(Combat.StatusText(), true); break;
                case 5: Speech.Say(Combat.EnemyList(), true); break;
                case 6: Navigator.SayWhere(); break;
                case 7: Speech.Repeat(); break;
                case 8: Speech.Say(Controls.Text(true), true); break;
                case 9: UiReader.ReadScreen(); break;
            }
        }

        public static void Update()
        {
            // ---------- keyboard ----------
            if (ModInput.KeyPlain(KeyCode.F1)) Speech.Say(Controls.Text(false) + Loc.T("help_keys") + (Settings.SceneEnabled ? " " + SceneHelp.KeyText() : ""), true);
            else if (ModInput.KeyPlain(KeyCode.F2)) UiReader.ReadScreen();
            else if (ModInput.KeyPlain(KeyCode.F3)) UiReader.RepeatFocus();
            else if (ModInput.KeyPlain(KeyCode.F5)) Do(4);
            else if (ModInput.KeyShift(KeyCode.F5)) Do(5);
            else if (ModInput.KeyPlain(KeyCode.F6)) Do(6);
            else if (ModInput.KeyShift(KeyCode.F6)) Samples.All();
            else if (ModInput.KeyPlain(KeyCode.F8)) Do(1);
            else if (ModInput.KeyCtrl(KeyCode.F8)) Do(2);
            else if (ModInput.KeyShift(KeyCode.F8)) Do(6);
            else if (ModInput.KeyPlain(KeyCode.F7)) ChangeRate(1);
            else if (ModInput.KeyShift(KeyCode.F7)) ChangeRate(-1);
            else if (ModInput.KeyPlain(KeyCode.F9)) Speech.Repeat();
            else if (ModInput.KeyPlain(KeyCode.F10)) Speech.Stop();
            else if (ModInput.KeyPlain(KeyCode.F12)) Combat.Mark();

            // ---------- controller ----------
            // both sticks together belong to the scene description
            if (SceneHelp.ChordBusy) { _wasChord = true; _l3Down = _r3Down = -1f; return; }
            if (_wasChord)
            {
                if (ModInput.PadHeld(Pad.LS) || ModInput.PadHeld(Pad.RS)) return;
                _wasChord = false;
            }
            if (!Settings.PadKeys) return;
            float now = Time.realtimeSinceStartup;
            Button(Pad.LS, ref _l3Down, now, Settings.PadL3, Settings.PadL3Hold);
            Button(Pad.RS, ref _r3Down, now, Settings.PadR3, Settings.PadR3Hold);
            switch (ModInput.RightStickFlick())
            {
                case StickDir.Up: Do(Settings.PadUp); break;
                case StickDir.Down: Do(Settings.PadDown); break;
                case StickDir.Left: Do(Settings.PadLeft); break;
                case StickDir.Right: Do(Settings.PadRight); break;
            }
        }

        private static void Button(Pad b, ref float down, float now, int shortAct, int longAct)
        {
            if (ModInput.PadDown(b)) down = now;
            if (down < 0 || ModInput.PadHeld(b)) return;
            bool longPress = now - down >= LongPress;
            down = -1f;
            Do(longPress ? longAct : shortAct);
        }

        private static void ChangeRate(int d)
        {
            Settings.Rate = Mathf.Clamp(Settings.Rate + d, -5, 10);
            Speech.Config("rate", Settings.Rate.ToString());
            Speech.Say(Loc.T("rate", Settings.Rate), true);
            Settings.Save();
        }
    }
}
