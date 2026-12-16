using UnityEngine;
using UnityEngine.InputSystem;

namespace SoTheySay.Player
{
    /// <summary>
    /// Every control in one place, keyboard and gamepad side by side (controller first).
    /// Read directly from the new Input System; moves to an Input Actions asset when
    /// rebinding matters.
    /// </summary>
    public static class PipInput
    {
        static Keyboard Kb => Keyboard.current;
        static Gamepad Pad => Gamepad.current;

        /// <summary>Left stick or WASD/arrows, clamped to length 1.</summary>
        public static Vector2 Move()
        {
            Vector2 v = Vector2.zero;
            if (Kb != null)
            {
                if (Kb.wKey.isPressed || Kb.upArrowKey.isPressed) v.y += 1;
                if (Kb.sKey.isPressed || Kb.downArrowKey.isPressed) v.y -= 1;
                if (Kb.dKey.isPressed || Kb.rightArrowKey.isPressed) v.x += 1;
                if (Kb.aKey.isPressed || Kb.leftArrowKey.isPressed) v.x -= 1;
            }
            if (Pad != null)
            {
                Vector2 stick = Pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > v.sqrMagnitude) v = stick;
            }
            return Vector2.ClampMagnitude(v, 1f);
        }

        /// <summary>Shift / left stick click.</summary>
        public static bool Run => (Kb != null && (Kb.leftShiftKey.isPressed || Kb.rightShiftKey.isPressed)) ||
                                  (Pad != null && Pad.leftStickButton.isPressed);

        /// <summary>Ctrl or C / right shoulder.</summary>
        public static bool Sneak => (Kb != null && (Kb.leftCtrlKey.isPressed || Kb.cKey.isPressed)) ||
                                    (Pad != null && Pad.rightShoulder.isPressed);

        /// <summary>Space / south button (A, Cross). Also climbs when facing a ledge.</summary>
        public static bool JumpPressed => (Kb != null && Kb.spaceKey.wasPressedThisFrame) ||
                                          (Pad != null && Pad.buttonSouth.wasPressedThisFrame);

        /// <summary>E / west button (X, Square): whisper, plant, pick up.</summary>
        public static bool InteractPressed => (Kb != null && Kb.eKey.wasPressedThisFrame) ||
                                              (Pad != null && Pad.buttonWest.wasPressedThisFrame);

        public static bool InteractHeld => (Kb != null && Kb.eKey.isPressed) || (Pad != null && Pad.buttonWest.isPressed);

        /// <summary>T / north button (Y, Triangle), held: sit and let time fly.</summary>
        public static bool WaitHeld => (Kb != null && Kb.tKey.isPressed) || (Pad != null && Pad.buttonNorth.isPressed);

        public static bool MenuLeftPressed => (Kb != null && (Kb.aKey.wasPressedThisFrame || Kb.leftArrowKey.wasPressedThisFrame)) ||
                                              (Pad != null && Pad.dpad.left.wasPressedThisFrame);

        public static bool MenuRightPressed => (Kb != null && (Kb.dKey.wasPressedThisFrame || Kb.rightArrowKey.wasPressedThisFrame)) ||
                                               (Pad != null && Pad.dpad.right.wasPressedThisFrame);

        /// <summary>E, Enter or Space / south button.</summary>
        public static bool ConfirmPressed => (Kb != null && (Kb.eKey.wasPressedThisFrame || Kb.enterKey.wasPressedThisFrame || Kb.spaceKey.wasPressedThisFrame)) ||
                                             (Pad != null && Pad.buttonSouth.wasPressedThisFrame);

        /// <summary>Q or Backspace / east button (B, Circle).</summary>
        public static bool CancelPressed => (Kb != null && (Kb.qKey.wasPressedThisFrame || Kb.backspaceKey.wasPressedThisFrame)) ||
                                            (Pad != null && Pad.buttonEast.wasPressedThisFrame);

        /// <summary>True when the last input came from a gamepad, for showing the right button glyphs.</summary>
        public static bool UsingGamepad
        {
            get
            {
                if (Pad == null) return false;
                if (Kb == null) return true;
                return Pad.lastUpdateTime > Kb.lastUpdateTime;
            }
        }
    }
}
