namespace GamePK.Combat
{
    public struct FrameInput
    {
        public InputButtons Buttons;

        public FrameInput(InputButtons buttons)
        {
            Buttons = buttons;
        }

        public bool Has(InputButtons button)
        {
            return (Buttons & button) != 0;
        }

        public int HorizontalDirection
        {
            get
            {
                bool left = (Buttons & InputButtons.Left) != 0;
                bool right = (Buttons & InputButtons.Right) != 0;
                if (left == right)
                {
                    return 0;
                }

                return right ? 1 : -1;
            }
        }

        public int VerticalDirection
        {
            get
            {
                bool up = (Buttons & InputButtons.Up) != 0;
                bool down = (Buttons & InputButtons.Down) != 0;
                if (up == down)
                {
                    return 0;
                }

                return up ? 1 : -1;
            }
        }
    }
}
