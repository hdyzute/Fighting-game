using System.Collections.Generic;

namespace GamePK.Combat
{
    public sealed class Match
    {
        private readonly MoveSet _p1Moves;
        private readonly MoveSet _p2Moves;
        private readonly List<CombatEvent> _events = new List<CombatEvent>(8);

        public MatchRules Rules { get; }
        public MatchState State { get; }
        public IReadOnlyList<CombatEvent> Events => _events;

        public Match() : this(MoveSet.Empty, MoveSet.Empty, MatchRules.Training)
        {
        }

        public Match(MoveSet p1Moves, MoveSet p2Moves) : this(p1Moves, p2Moves, MatchRules.Training)
        {
        }

        public Match(MoveSet p1Moves, MoveSet p2Moves, MatchRules rules)
        {
            _p1Moves = p1Moves ?? MoveSet.Empty;
            _p2Moves = p2Moves ?? MoveSet.Empty;
            Rules = rules ?? MatchRules.Training;
            State = new MatchState();
            RoundFlow.InitializeRound(State, Rules, 1, resetWins: true, eventTick: 0, events: _events);
        }

        public void Tick(FrameInput p1Input, FrameInput p2Input)
        {
            _events.Clear();

            // 1. Ghi lịch sử phím (luôn ghi ở mọi giai đoạn).
            State.P1InputHistory.Record(p1Input);
            State.P2InputHistory.Record(p2Input);

            // 2. Đang dừng tuyệt kỹ hoặc hitstop: giảm bộ đếm, tăng Tick, dừng mọi thứ.
            if (State.SuperFreezeTicks > 0)
            {
                State.SuperFreezeTicks--;
                if (State.SuperFreezeTicks == 0) State.SuperFreezeCaster = 0;
                State.Tick++;
                return;
            }

            if (State.HitstopTicks > 0)
            {
                State.HitstopTicks--;
                State.Tick++;
                return;
            }

            int currentTick = State.Tick;
            int eventTick = currentTick + 1;

            // 3. Xử lý theo giai đoạn trận đấu.
            if (State.Phase == MatchPhase.Intro)
            {
                RoundFlow.TickIntro(State, Rules, currentTick, eventTick, _events);
                State.Tick++;
                return;
            }

            if (State.Phase == MatchPhase.MatchEnd)
            {
                if (!RoundFlow.TickMatchEnd(State, Rules, eventTick, _events))
                {
                    StepSimulation(default, default, allowInputAndHits: false, currentTick, eventTick);
                }

                State.Tick++;
                return;
            }

            if (State.Phase == MatchPhase.RoundEnd || State.IsRoundOver)
            {
                bool wasStillLaunching = State.P1.Action == FighterAction.KoLaunched ||
                                         State.P2.Action == FighterAction.KoLaunched;
                StepSimulation(default, default, allowInputAndHits: false, currentTick, eventTick);
                RoundFlow.AdvanceRoundEnd(State, Rules, wasStillLaunching, eventTick, _events);
                State.Tick++;
                return;
            }

            // 4..9. Giai đoạn Fighting: chạy logic chiến đấu và đồng hồ.
            bool bothFreeBefore = RoundFlow.AreBothFreeForTrainingRegen(State);
            StepSimulation(p1Input, p2Input, allowInputAndHits: true, currentTick, eventTick);
            if (State.SuperFreezeTicks <= 0)
            {
                RoundFlow.AdvanceFightingTimer(State, Rules, eventTick, _events);
                RoundFlow.AdvanceTrainingHealthRegen(State, Rules, bothFreeBefore);
            }

            // 10. Tăng Tick.
            State.Tick++;
        }

        private void StepSimulation(
            FrameInput p1Input,
            FrameInput p2Input,
            bool allowInputAndHits,
            int currentTick,
            int eventTick)
        {
            FighterState p1 = State.P1;
            FighterState p2 = State.P2;
            p1.WasHitInCurrentHitstop = false;
            p2.WasHitInCurrentHitstop = false;
            p1.WasBlockedInCurrentHitstop = false;
            p2.WasBlockedInCurrentHitstop = false;

            int p1StartX = p1.X;
            int p2StartX = p2.X;
            InputHistory p1History = allowInputAndHits ? State.P1InputHistory : null;
            InputHistory p2History = allowInputAndHits ? State.P2InputHistory : null;

            // Đang trong hoạt cảnh ném (Throwing/Thrown): không đẩy nhau, không xét đòn thường.
            if (ThrowSystem.AdvanceThrowPair(State, ref p1, ref p2, allowInputAndHits, currentTick, eventTick, _events))
            {
                State.P1 = p1;
                State.P2 = p2;
                return;
            }

            // 4. Cập nhật Action (đòn đánh, chiêu đặc biệt, tuyệt kỹ, ném, hitstun, blockstun, ngã, di chuyển).
            FighterUpdate.UpdateActionAndVelocity(State, ref p1, 1, p2StartX, p1Input, p1History, _p1Moves, currentTick, eventTick, _events);
            FighterUpdate.UpdateActionAndVelocity(State, ref p2, 2, p1StartX, p2Input, p2History, _p2Moves, currentTick, eventTick, _events);

            // Vừa kích hoạt tuyệt kỹ trên tick này: dừng ngay chuyển động, quả chưởng và va chạm.
            if (State.SuperFreezeTicks > 0)
            {
                State.P1 = p1;
                State.P2 = p2;
                return;
            }

            ProjectileSystem.SpawnPendingProjectiles(State, p1, p2, currentTick, eventTick, _events);

            int p1PushbackDelta = AttackSystem.ConsumePushbackDelta(ref p1);
            int p2PushbackDelta = AttackSystem.ConsumePushbackDelta(ref p2);

            int p1MoveX = p1.VelX + p1PushbackDelta;
            int p2MoveX = p2.VelX + p2PushbackDelta;

            // 5. Di chuyển (vận tốc, đẩy lùi, quả chưởng).
            FighterUpdate.IntegrateMovement(ref p1, 1, eventTick, _events);
            FighterUpdate.IntegrateMovement(ref p2, 2, eventTick, _events);
            ProjectileSystem.AdvanceProjectiles(State, currentTick);

            int p1X = p1.X;
            int p2X = p2.X;
            AttackSystem.ApplyPushbackWithCornerTransfer(ref p1X, ref p2X, p1PushbackDelta, p2PushbackDelta);

            // 6. Khoảng cách tối đa, đẩy nhau, giới hạn sàn.
            StageBounds.ApplyMaxDistanceConstraint(ref p1X, ref p2X, p1MoveX, p2MoveX);

            if (p1.Y < MoveConfig.PushMaxHeight && p2.Y < MoveConfig.PushMaxHeight)
            {
                StageBounds.ResolvePushboxOverlap(ref p1X, ref p2X, p1.FacingRight);
            }

            p1X = StageBounds.ClampToStage(p1X);
            p2X = StageBounds.ClampToStage(p2X);

            p1.X = p1X;
            p2.X = p2X;

            // 7 & 8. Dò trúng/đỡ, ném và quả chưởng.
            if (allowInputAndHits)
            {
                HitResolver.ResolveHitsAndKO(State, ref p1, ref p2, p1Input, p2Input, eventTick, _events);
                ThrowSystem.ResolveThrows(State, ref p1, ref p2, p1Input, p2Input, currentTick, eventTick, _events);
            }

            ProjectileSystem.ResolveProjectiles(State, ref p1, ref p2, p1Input, p2Input, allowInputAndHits, eventTick, _events);

            // 9. Quay mặt: chỉ khi Standing, Crouching, JumpSquat, Landing.
            if (p1X != p2X)
            {
                bool p1IsLeft = p1X < p2X;
                if (StageBounds.CanUpdateFacing(p1.Action))
                {
                    p1.FacingRight = p1IsLeft;
                }

                if (StageBounds.CanUpdateFacing(p2.Action))
                {
                    p2.FacingRight = !p1IsLeft;
                }
            }

            State.P1 = p1;
            State.P2 = p2;
        }
    }
}
