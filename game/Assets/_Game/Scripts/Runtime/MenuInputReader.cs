using GamePK.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace GamePK.Runtime
{
    public sealed class MenuInputReader
    {
        private const float StickThreshold = 0.5f;
        private const float InitialRepeatDelay = 0.4f;
        private const float RepeatInterval = 0.1f;

        private FlowCommand _heldDirection = FlowCommand.None;
        private float _holdTimer;
        private bool _repeating;

        public void Reset()
        {
            _heldDirection = FlowCommand.None;
            _holdTimer = 0f;
            _repeating = false;
        }

        public bool WasPauseJustPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                return true;
            }

            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                if (pads[i].startButton.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        public FlowCommand Poll(float unscaledDeltaTime, bool acceptAnyKey)
        {
            if (WasPauseJustPressed())
            {
                return FlowCommand.Pause;
            }

            if (WasConfirmJustPressed())
            {
                return FlowCommand.Confirm;
            }

            if (WasBackJustPressed())
            {
                return FlowCommand.Back;
            }

            FlowCommand dir = PollDirection(unscaledDeltaTime);
            if (dir != FlowCommand.None)
            {
                return dir;
            }

            if (acceptAnyKey && WasAnyKeyOrButtonJustPressed())
            {
                return FlowCommand.AnyKey;
            }

            return FlowCommand.None;
        }

        private FlowCommand PollDirection(float dt)
        {
            FlowCommand current = ReadHeldDirection();
            if (current == FlowCommand.None)
            {
                _heldDirection = FlowCommand.None;
                _holdTimer = 0f;
                _repeating = false;
                return FlowCommand.None;
            }

            if (current != _heldDirection)
            {
                _heldDirection = current;
                _holdTimer = 0f;
                _repeating = false;
                return current;
            }

            _holdTimer += dt;
            float threshold = _repeating ? RepeatInterval : InitialRepeatDelay;
            if (_holdTimer >= threshold)
            {
                _holdTimer -= threshold;
                _repeating = true;
                return current;
            }

            return FlowCommand.None;
        }

        private static FlowCommand ReadHeldDirection()
        {
            bool up = false;
            bool down = false;
            bool left = false;
            bool right = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                up |= kb.wKey.isPressed || kb.upArrowKey.isPressed;
                down |= kb.sKey.isPressed || kb.downArrowKey.isPressed;
                left |= kb.aKey.isPressed || kb.leftArrowKey.isPressed;
                right |= kb.dKey.isPressed || kb.rightArrowKey.isPressed;
            }

            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                Gamepad pad = pads[i];
                Vector2 stick = pad.leftStick.ReadValue();
                up |= pad.dpad.up.isPressed || stick.y >= StickThreshold;
                down |= pad.dpad.down.isPressed || stick.y <= -StickThreshold;
                left |= pad.dpad.left.isPressed || stick.x <= -StickThreshold;
                right |= pad.dpad.right.isPressed || stick.x >= StickThreshold;
            }

            if (up && !down)
            {
                return FlowCommand.Up;
            }

            if (down && !up)
            {
                return FlowCommand.Down;
            }

            if (left && !right)
            {
                return FlowCommand.Left;
            }

            if (right && !left)
            {
                return FlowCommand.Right;
            }

            return FlowCommand.None;
        }

        private static bool WasConfirmJustPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null &&
                (kb.jKey.wasPressedThisFrame ||
                 kb.enterKey.wasPressedThisFrame ||
                 kb.numpadEnterKey.wasPressedThisFrame))
            {
                return true;
            }

            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                if (pads[i].buttonSouth.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool WasBackJustPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.kKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame))
            {
                return true;
            }

            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                if (pads[i].buttonEast.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool WasAnyKeyOrButtonJustPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                Gamepad pad = pads[i];
                var controls = pad.allControls;
                for (int c = 0; c < controls.Count; c++)
                {
                    if (controls[c] is ButtonControl button && !button.synthetic && button.wasPressedThisFrame)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
