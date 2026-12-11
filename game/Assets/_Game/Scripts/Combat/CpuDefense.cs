using System;

namespace GamePK.Combat
{
    internal static class CpuDefense
    {
        public static bool ShouldSwitchGuardToStanding(
            CpuObserver observer,
            FighterState self,
            FighterState opp,
            int dist)
        {
            if (observer.OppJumpActive && observer.OppJumpDecided && observer.OppJumpWillStandGuard)
            {
                bool movingToward = (opp.X < self.X && opp.VelX > 0) || (opp.X > self.X && opp.VelX < 0);
                if (movingToward || dist <= 900)
                {
                    return true;
                }
            }

            if (observer.OppAttackActive &&
                observer.OppAttackDecided &&
                observer.OppAttackWillBlock &&
                opp.CurrentMove != null &&
                opp.CurrentMove.HitLevel == HitLevel.High)
            {
                return true;
            }

            return false;
        }

        public static FrameInput DecideThrowTech(
            CpuObserver observer,
            FighterState self,
            CpuProfile profile,
            out string status)
        {
            if (observer.ThrowTechWillPress &&
                !observer.ThrowTechPressed &&
                observer.OppThrowTicks >= profile.ReactionTicks &&
                self.ActionTick < CombatConfig.ThrowTechWindow)
            {
                observer.MarkThrowTechPressed();
                status = "TECH";
                return new FrameInput(InputButtons.Light | InputButtons.Medium);
            }

            status = "THROWN";
            return default;
        }

        public static bool TryDecideAntiAir(
            CpuObserver observer,
            FighterState self,
            FighterState opp,
            InputButtons back,
            int dist,
            out FrameInput input,
            out string status)
        {
            input = default;
            status = null;

            if (!observer.OppJumpActive || !observer.OppJumpDecided || !observer.OppJumpWillAntiAir)
            {
                return false;
            }

            if (opp.Action == FighterAction.JumpSquat)
            {
                return false;
            }

            bool movingToward = (opp.X < self.X && opp.VelX > 0) || (opp.X > self.X && opp.VelX < 0);
            if (!movingToward && dist > 800)
            {
                return false;
            }

            // Chém khi đối thủ ở tầm thấp lúc mới nhảy hoặc đang rơi vào tầm hitbox (Y: 600..2000).
            bool inHeightWindow = opp.Y <= 1300 || (opp.VelY <= 0 && opp.Y <= 2200);
            if (dist <= 900 && opp.Y >= 200 && inHeightWindow)
            {
                observer.ConsumeAntiAirDecision();
                status = "ANTI-AIR";
                input = new FrameInput(InputButtons.Down | InputButtons.Special);
                return true;
            }

            // Đã quyết định chống nhảy: lùi nhẹ nếu đối thủ bay sát đầu để tránh bị vượt qua, rồi đợi nhịp chém.
            if (dist <= 1600)
            {
                status = "ANTI-AIR";
                input = dist < 700 ? new FrameInput(back) : default;
                return true;
            }

            return false;
        }

        public static bool TryDecideBlockAttack(
            CpuObserver observer,
            FighterState opp,
            InputButtons back,
            int dist,
            out FrameInput input,
            out string status)
        {
            input = default;
            status = null;

            if (!observer.OppAttackActive || !observer.OppAttackDecided || !observer.OppAttackWillBlock)
            {
                return false;
            }

            bool inThreatRange = dist <= 1600 ||
                                 opp.CurrentMoveKind == MoveKind.SpecialRush ||
                                 opp.CurrentMoveKind == MoveKind.Super;
            if (!inThreatRange)
            {
                return false;
            }

            status = "BLOCK";
            input = new FrameInput(observer.OppAttackBlockCrouch ? (back | InputButtons.Down) : back);
            return true;
        }

        public static bool TryDecideBlockProjectile(
            CpuObserver observer,
            FighterState self,
            ProjectileState oppProj,
            out FrameInput input,
            out string status)
        {
            input = default;
            status = null;

            if (!observer.ProjActive || !observer.ProjDecided || !observer.ProjWillBlock || !oppProj.Active)
            {
                return false;
            }

            bool approaching = (oppProj.FacingRight && oppProj.X <= self.X) ||
                               (!oppProj.FacingRight && oppProj.X >= self.X);
            if (!approaching || Math.Abs(oppProj.X - self.X) > 850)
            {
                return false;
            }

            InputButtons projBack = oppProj.FacingRight ? InputButtons.Left : InputButtons.Right;
            status = "BLOCK";
            input = new FrameInput(projBack);
            return true;
        }
    }
}
