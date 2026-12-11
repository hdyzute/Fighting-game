using System;

namespace GamePK.Combat
{
    public sealed class InputHistory
    {
        private readonly FrameInput[] _buffer;
        private int _writeIndex;
        private int _count;

        public int Count => _count;
        public int Capacity => _buffer.Length;

        public InputHistory() : this(MoveConfig.InputHistoryLength)
        {
        }

        private InputHistory(int capacity)
        {
            _buffer = new FrameInput[capacity];
            _writeIndex = 0;
            _count = 0;
        }

        internal void Record(FrameInput input)
        {
            _buffer[_writeIndex] = input;
            _writeIndex = (_writeIndex + 1) % _buffer.Length;
            if (_count < _buffer.Length)
            {
                _count++;
            }
        }

        public FrameInput GetAgo(int ticksAgo)
        {
            if (ticksAgo < 0 || ticksAgo >= _count)
            {
                return default;
            }

            int index = (_writeIndex - 1 - ticksAgo) % _buffer.Length;
            if (index < 0)
            {
                index += _buffer.Length;
            }

            return _buffer[index];
        }

        public bool WasPressed(InputButtons button)
        {
            return WasPressed(button, MoveConfig.InputBufferTicks);
        }

        public bool WasPressed(InputButtons button, int withinTicks)
        {
            if (button == InputButtons.None || withinTicks <= 0 || _count == 0)
            {
                return false;
            }

            int checks = withinTicks < _count ? withinTicks : _count;
            for (int age = 0; age < checks; age++)
            {
                if (GetAgo(age).Has(button) && !GetAgo(age + 1).Has(button))
                {
                    return true;
                }
            }

            return false;
        }

        internal int FindLatestPressTick(InputButtons button, int withinTicks, int currentTick)
        {
            if (button == InputButtons.None || withinTicks <= 0 || _count == 0)
            {
                return -1;
            }

            int checks = withinTicks < _count ? withinTicks : _count;
            for (int age = 0; age < checks; age++)
            {
                if (GetAgo(age).Has(button) && !GetAgo(age + 1).Has(button))
                {
                    return currentTick - age;
                }
            }

            return -1;
        }

        public InputHistory Clone()
        {
            InputHistory copy = new InputHistory(_buffer.Length);
            Array.Copy(_buffer, copy._buffer, _buffer.Length);
            copy._writeIndex = _writeIndex;
            copy._count = _count;
            return copy;
        }
    }
}
