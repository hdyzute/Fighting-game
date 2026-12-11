using System;

namespace GamePK.Combat
{
    internal sealed class CpuNeutral
    {
        private const int FarDistance = 2500;
        private const int MidDistance = 1100;

        private enum NeutralPlan
        {
            Idle,
            Approach,
            Retreat,
            Guard,
            JumpIn
        }

        private NeutralPlan _plan;
        private int _timer;

        public void Reset()
        {
            _plan = NeutralPlan.Idle;
            _timer = 0;
        }

        public CpuNeutral Clone()
        {
            return new CpuNeutral
            {
                _plan = _plan,
                _timer = _timer
            };
        }

        public FrameInput Decide(
            FighterState self,
            ProjectileState selfProj,
            InputButtons forward,
            InputButtons back,
            int dist,
            CpuProfile profile,
            ref CpuRng rng,
            out string status)
        {
            if (_timer > 0)
            {
                _timer--;
                return ExecutePlan(forward, back, out status);
            }

            // Mức Dễ đầy nộ: thỉnh thoảng ra Tuyệt kỹ lung tung.
            if (profile.Difficulty == CpuDifficulty.Easy &&
                self.Meter >= CombatConfig.MaxMeter &&
                dist <= 3000 &&
                rng.RollPercent(12))
            {
                status = "SUPER";
                return new FrameInput(InputButtons.Super);
            }

            int roll = rng.NextRange(100);

            // Xa (> 2500): tiến lại gần, thỉnh thoảng bắn chưởng.
            if (dist > FarDistance)
            {
                if (!selfProj.Active && roll < 22)
                {
                    status = "PROJECTILE";
                    return new FrameInput(InputButtons.Special);
                }

                _plan = NeutralPlan.Approach;
                _timer = 18 + rng.NextRange(14);
                return ExecutePlan(forward, back, out status);
            }

            // Tầm trung (1100..2500): giữ khoảng cách, Ngồi Vừa, quét, chưởng, hoặc nhảy vào.
            if (dist >= MidDistance)
            {
                if (roll < 18 && dist <= 1250)
                {
                    status = "POKE";
                    return new FrameInput(InputButtons.Down | InputButtons.Medium);
                }

                if (roll >= 18 && roll < 28 && dist <= 1300)
                {
                    status = "SWEEP";
                    return new FrameInput(InputButtons.Down | InputButtons.Heavy);
                }

                if (roll >= 28 && roll < 40 && !selfProj.Active && dist >= 1500)
                {
                    status = "PROJECTILE";
                    return new FrameInput(InputButtons.Special);
                }

                if (roll >= 40 && roll < 50 && dist <= 1900)
                {
                    _plan = NeutralPlan.JumpIn;
                    _timer = 2;
                    status = "JUMP-IN";
                    return new FrameInput(InputButtons.Up | forward);
                }

                if (roll >= 50 && roll < 64 && Math.Abs(self.X) < 5500)
                {
                    _plan = NeutralPlan.Retreat;
                    _timer = 10 + rng.NextRange(8);
                    return ExecutePlan(forward, back, out status);
                }

                _plan = NeutralPlan.Approach;
                _timer = 12 + rng.NextRange(12);
                return ExecutePlan(forward, back, out status);
            }

            // Gần (< 1100): chuỗi Nhẹ, ném, áp sát, hoặc đỡ chờ.
            if (dist > 920)
            {
                if (roll < 75)
                {
                    _plan = NeutralPlan.Approach;
                    _timer = 6 + rng.NextRange(6);
                    return ExecutePlan(forward, back, out status);
                }

                _plan = NeutralPlan.Idle;
                _timer = 8 + rng.NextRange(6);
                return ExecutePlan(forward, back, out status);
            }

            if (roll < 48)
            {
                status = "ATTACK";
                return new FrameInput(InputButtons.Light);
            }

            if (dist <= 820 && roll < 68)
            {
                status = "THROW";
                return new FrameInput(InputButtons.Light | InputButtons.Medium);
            }

            if (roll < 84)
            {
                _plan = NeutralPlan.Idle;
                _timer = 8 + rng.NextRange(6);
                return ExecutePlan(forward, back, out status);
            }

            _plan = NeutralPlan.Guard;
            _timer = 10 + rng.NextRange(8);
            return ExecutePlan(forward, back, out status);
        }

        private FrameInput ExecutePlan(InputButtons forward, InputButtons back, out string status)
        {
            switch (_plan)
            {
                case NeutralPlan.Approach:
                    status = "APPROACH";
                    return new FrameInput(forward);

                case NeutralPlan.Retreat:
                    status = "NEUTRAL";
                    return new FrameInput(back);

                case NeutralPlan.Guard:
                    status = "NEUTRAL";
                    return new FrameInput(back | InputButtons.Down);

                case NeutralPlan.JumpIn:
                    status = "JUMP-IN";
                    return new FrameInput(InputButtons.Up | forward);

                case NeutralPlan.Idle:
                default:
                    status = "NEUTRAL";
                    return default;
            }
        }
    }
}
