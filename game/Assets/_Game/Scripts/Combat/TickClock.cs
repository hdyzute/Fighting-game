namespace GamePK.Combat
{
    public sealed class TickClock
    {
        public const int TicksPerSecond = 60;
        public const double TickDuration = 1.0 / TicksPerSecond;
        public const int MaxTicksPerStep = 5;

        private const double MaxAccumulator = MaxTicksPerStep * TickDuration;

        private double _accumulator;

        public double Remainder => _accumulator;

        public int Advance(double deltaSeconds)
        {
            if (deltaSeconds <= 0.0 || double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds))
            {
                return 0;
            }

            _accumulator += deltaSeconds;

            if (_accumulator > MaxAccumulator)
            {
                _accumulator = 0.0;
                return MaxTicksPerStep;
            }

            int ticks = (int)(_accumulator / TickDuration);
            if (ticks > MaxTicksPerStep)
            {
                _accumulator = 0.0;
                return MaxTicksPerStep;
            }

            if (ticks > 0)
            {
                _accumulator -= ticks * TickDuration;
                if (_accumulator < 0.0)
                {
                    _accumulator = 0.0;
                }
            }

            return ticks;
        }

        public void Reset()
        {
            _accumulator = 0.0;
        }
    }
}
