using System;

namespace GamePK.Combat
{
    internal sealed class CpuNeutral
    {
        private const int FarDistance = 2500;
        private const int MidDistance = 1100;
        private const int CloseGuardDistance = 1300;
        private const int GuardWaitMinTicks = 10;
        private const int GuardWaitMaxTicks = 30;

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

        public bool IsGuardWaiting => _plan == NeutralPlan.Guard && _timer > 0;

        public void Reset()
        {
            _plan = NeutralPlan.Idle;
            _timer = 0;
        }

        public void ForceGuardWait(int ticks)
        {
            _plan = NeutralPlan.Guard;
            _timer = ticks > 0 ? ticks : 1;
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
            bool standGuardOverride,
            CpuProfile profile,
            ref CpuRng rng,
            out string status)
        {
            if (_timer > 0)
            {
                _timer--;
                return ExecutePlan(forward, back, standGuardOverride, out status);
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

            // Đỡ chờ khi đối thủ ở gần (< 1300): rút một lần theo GuardChance, giữ 10..30 tick.
            if (dist < CloseGuardDistance && rng.RollPercent(profile.GuardChance))
            {
                _plan = NeutralPlan.Guard;
                _timer = GuardWaitMinTicks + rng.NextRange(GuardWaitMaxTicks - GuardWaitMinTicks + 1) - 1;
                return ExecutePlan(forward, back, standGuardOverride, out status);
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
                return ExecutePlan(forward, back, standGuardOverride, out status);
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
                    return ExecutePlan(forward, back, standGuardOverride, out status);
                }

                _plan = NeutralPlan.Approach;
                _timer = 12 + rng.NextRange(12);
                return ExecutePlan(forward, back, standGuardOverride, out status);
            }

            // Gần (< 1100) khi không chọn đỡ chờ: áp sát, chuỗi Nhẹ hoặc ném.
            if (dist > 920)
            {
                if (roll < 80)
                {
                    _plan = NeutralPlan.Approach;
                    _timer = 6 + rng.NextRange(6);
                    return ExecutePlan(forward, back, standGuardOverride, out status);
                }

                _plan = NeutralPlan.Idle;
                _timer = 6 + rng.NextRange(6);
                return ExecutePlan(forward, back, standGuardOverride, out status);
            }

            if (roll < 55)
            {
                status = "ATTACK";
                return new FrameInput(InputButtons.Light);
            }

            if (dist <= 820 && roll < 80)
            {
                status = "THROW";
                return new FrameInput(InputButtons.Light | InputButtons.Medium);
            }

            _plan = NeutralPlan.Idle;
            _timer = 6 + rng.NextRange(6);
            return ExecutePlan(forward, back, standGuardOverride, out status);
        }

        private FrameInput ExecutePlan(
            InputButtons forward,
            InputButtons back,
            bool standGuardOverride,
            out string status)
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
                    status = "GUARD";
                    return new FrameInput(standGuardOverride ? back : (back | InputButtons.Down));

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
