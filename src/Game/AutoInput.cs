using System;
using System.Reflection;
using Gameplay;
using Gameplay.Player;

namespace AOSTAccess
{
    /// <summary>Puts the directions and button presses of the automatic walking into the game's own controller object,
    /// right after the game has read the real controller. The hero moves with the normal rules of the game.</summary>
    public static class AutoInput
    {
        private const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly FieldInfo _cur = typeof(PadControllerReader).GetField("currentPadController", F);
        private static readonly FieldInfo _up = typeof(PadControllerReader).GetField("isPaddingUpPressed", F);
        private static readonly FieldInfo _down = typeof(PadControllerReader).GetField("isPaddingDownPressed", F);
        private static readonly FieldInfo _left = typeof(PadControllerReader).GetField("isPaddingLeftPressed", F);
        private static readonly FieldInfo _right = typeof(PadControllerReader).GetField("isPaddingRightPressed", F);
        private static readonly FieldInfo _slapC = typeof(PadControllerReader).GetField("isSlapButtonClicked", F);
        private static readonly FieldInfo _slapP = typeof(PadControllerReader).GetField("isSlapButtonPressed", F);
        private static readonly FieldInfo _jumpC = typeof(PadControllerReader).GetField("isJumpButtonClicked", F);
        private static readonly FieldInfo _jumpP = typeof(PadControllerReader).GetField("isJumpButtonPressed", F);

        private static PadControllerReader _taken;

        public static bool Ready { get { return _cur != null && _up != null && _down != null && _left != null && _right != null && _slapC != null && _jumpC != null; } }

        /// <summary>The player's own stick or buttons, also while the automatic holds the controller.</summary>
        public static bool OwnMove(Controller c)
        {
            PadController p = c != null && c.padControllerReader != null ? c.padControllerReader.padController : null;
            if (p == null) return false;
            // the game reacts to the slightest touch of the stick; a real movement is needed to take over
            return Big(p, ButtonId.LeftStickX) || Big(p, ButtonId.LeftStickY) || Big(p, ButtonId.DPadX) || Big(p, ButtonId.DPadY)
                || p.button(ButtonId.Left).IsPressed() || p.button(ButtonId.Right).IsPressed() || p.button(ButtonId.Up).IsPressed() || p.button(ButtonId.Down).IsPressed();
        }

        private static bool Big(PadController p, ButtonId b)
        {
            return UnityEngine.Mathf.Abs(p.button(b).Value()) > 0.4f;
        }

        public static bool OwnButton(Controller c)
        {
            PadController p = c != null && c.padControllerReader != null ? c.padControllerReader.padController : null;
            if (p == null) return false;
            return p.slapButton.IsPressed() || p.punchButton.IsPressed() || p.jumpButton.IsPressed() || p.catchButton.IsPressed()
                || p.leftBumperButton.IsPressed() || p.rightBumperButton.IsPressed();
        }

        /// <summary>Called after Controller.Process of every hero.</summary>
        public static void After(Controller c)
        {
            Main p = GameInfo.Player;
            if (p == null || p.controller != c) return;
            Walker.Cmd cmd = new Walker.Cmd();
            if (!SceneHelp.HidePad && !Navigator.Drive(p, out cmd)) { Release(); return; }
            PadControllerReader r = c.padControllerReader;
            if (r == null) return;
            if (_taken != r) Release();
            _taken = r;
            _cur.SetValue(r, null);
            _up.SetValue(r, cmd.Y > 0); _down.SetValue(r, cmd.Y < 0);
            _left.SetValue(r, cmd.X < 0); _right.SetValue(r, cmd.X > 0);
            _slapC.SetValue(r, cmd.Hit); _slapP.SetValue(r, cmd.Hit);
            _jumpC.SetValue(r, cmd.Jump); _jumpP.SetValue(r, cmd.Jump);
            c.up = cmd.Y > 0; c.down = cmd.Y < 0; c.left = cmd.X < 0; c.right = cmd.X > 0;
            c.slapRequested = cmd.Hit;
            c.jumpRequested = cmd.Jump;
            c.punchRequested = false;
            c.catchRequested = false;
        }

        public static void Release()
        {
            if (_taken == null) return;
            try { _cur.SetValue(_taken, _taken.padController); } catch (Exception e) { Log.Error("AutoInput", e); }
            _taken = null;
        }
    }
}
