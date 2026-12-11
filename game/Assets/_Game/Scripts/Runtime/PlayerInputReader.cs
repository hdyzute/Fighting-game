using GamePK.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GamePK.Runtime
{
    public sealed class PlayerInputReader
    {
        private const float StickDeadzone = 0.4f;

        public FrameInput ReadPlayer1()
        {
            InputButtons buttons = ReadPlayer1Keyboard();
            Gamepad pad = GetGamepadAt(1);
            if (pad != null)
            {
                buttons |= ReadGamepad(pad);
            }

            return new FrameInput(buttons);
        }

        public FrameInput ReadPlayer2()
        {
            InputButtons buttons = ReadPlayer2Keyboard();
            Gamepad pad = GetGamepadAt(0);
            if (pad != null)
            {
                buttons |= ReadGamepad(pad);
            }

            return new FrameInput(buttons);
        }

        private static InputButtons ReadPlayer1Keyboard()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return InputButtons.None;
            }

            InputButtons buttons = InputButtons.None;
            if (kb.wKey.isPressed) buttons |= InputButtons.Up;
            if (kb.sKey.isPressed) buttons |= InputButtons.Down;
            if (kb.aKey.isPressed) buttons |= InputButtons.Left;
            if (kb.dKey.isPressed) buttons |= InputButtons.Right;
            if (kb.jKey.isPressed) buttons |= InputButtons.Light;
            if (kb.kKey.isPressed) buttons |= InputButtons.Medium;
            if (kb.lKey.isPressed) buttons |= InputButtons.Heavy;
            if (kb.uKey.isPressed) buttons |= InputButtons.Special;
            if (kb.iKey.isPressed) buttons |= InputButtons.Super;

            return buttons;
        }

        private static InputButtons ReadPlayer2Keyboard()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return InputButtons.None;
            }

            InputButtons buttons = InputButtons.None;
            if (kb.upArrowKey.isPressed) buttons |= InputButtons.Up;
            if (kb.downArrowKey.isPressed) buttons |= InputButtons.Down;
            if (kb.leftArrowKey.isPressed) buttons |= InputButtons.Left;
            if (kb.rightArrowKey.isPressed) buttons |= InputButtons.Right;
            if (kb.digit1Key.isPressed) buttons |= InputButtons.Light;
            if (kb.digit2Key.isPressed) buttons |= InputButtons.Medium;
            if (kb.digit3Key.isPressed) buttons |= InputButtons.Heavy;
            if (kb.digit4Key.isPressed) buttons |= InputButtons.Special;
            if (kb.digit5Key.isPressed) buttons |= InputButtons.Super;

            return buttons;
        }

        private static InputButtons ReadGamepad(Gamepad pad)
        {
            InputButtons buttons = InputButtons.None;

            Vector2 stick = pad.leftStick.ReadValue();
            if (stick.y >= StickDeadzone || pad.dpad.up.isPressed) buttons |= InputButtons.Up;
            if (stick.y <= -StickDeadzone || pad.dpad.down.isPressed) buttons |= InputButtons.Down;
            if (stick.x <= -StickDeadzone || pad.dpad.left.isPressed) buttons |= InputButtons.Left;
            if (stick.x >= StickDeadzone || pad.dpad.right.isPressed) buttons |= InputButtons.Right;

            // Xbox layout: X = Light, Y = Medium, RB = Heavy, A = Special, B = Super.
            if (pad.buttonWest.isPressed) buttons |= InputButtons.Light;
            if (pad.buttonNorth.isPressed) buttons |= InputButtons.Medium;
            if (pad.rightShoulder.isPressed) buttons |= InputButtons.Heavy;
            if (pad.buttonSouth.isPressed) buttons |= InputButtons.Special;
            if (pad.buttonEast.isPressed) buttons |= InputButtons.Super;

            return buttons;
        }

        private static Gamepad GetGamepadAt(int index)
        {
            var all = Gamepad.all;
            if (index < 0 || index >= all.Count)
            {
                return null;
            }

            return all[index];
        }
    }
}
