using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class CrouchAirAndKnockdownTests
    {

        private static MoveSet CreateStandingOnlyMoveSet()
        {
            MoveSet full = TestMatchHelpers.CreateNineMoveSet(400, 600);
            return new MoveSet(full.Light, full.Medium, full.Heavy);
        }

        private static Match CreateTrainingMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? TestMatchHelpers.CreateNineMoveSet(400, 600);
            return new Match(m, m, MatchRules.Training);
        }

        private static Match CreateVersusMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? TestMatchHelpers.CreateNineMoveSet(400, 600);
            return new Match(m, m, MatchRules.Versus);
        }

        private static void SetupMidAirAttackAboutToActivate(
            Match match,
            MoveData airMove,
            AttackStrength strength,
            int p1X,
            int p1Y,
            int p2X)
        {
            FighterState p1 = new FighterState(p1X, p1Y, true);
            p1.Action = FighterAction.Attacking;
            p1.ActionTick = airMove.ActiveStartTick - 1;
            p1.CurrentMove = airMove;
            p1.CurrentMoveStrength = strength;
            p1.CurrentAttackStance = AttackStance.Airborne;
            p1.HasUsedAirAttack = true;
            p1.VelX = 0;
            p1.VelY = -10;
            match.State.P1 = p1;
            match.State.P2 = new FighterState(p2X, 0, false);
        }

        private static void SetupCrossUpScenario(Match match, MoveData airMedium)
        {
            // Người 2 ở X = 0 quay trái; người 1 trên không tại X = +300, Y = 900 (> PushMaxHeight = 800) quay phải,
            // tick tiếp theo là tick active đầu tiên của Không Vừa (tại X = +300, Y = 900).
            FighterState p1 = new FighterState(300, 900, true);
            p1.Action = FighterAction.Attacking;
            p1.ActionTick = airMedium.ActiveStartTick - 1;
            p1.CurrentMove = airMedium;
            p1.CurrentMoveStrength = AttackStrength.Medium;
            p1.CurrentAttackStance = AttackStance.Airborne;
            p1.HasUsedAirAttack = true;
            p1.VelX = 0;
            p1.VelY = 0;
            match.State.P1 = p1;

            FighterState p2 = new FighterState(0, 0, false);
            match.State.P2 = p2;
        }

        private static int MeasureCrouchAdvantage(InputButtons attackButton, bool onBlock)
        {
            Match match = CreateTrainingMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            int p1ActionableTick = -1;
            int p2ActionableTick = -1;
            bool connected = false;
            FrameInput p2Guard = new FrameInput(InputButtons.Right | InputButtons.Down);

            for (int tick = 1; tick <= 120; tick++)
            {
                FrameInput p1 = tick == 1 ? new FrameInput(InputButtons.Down | attackButton) : default;
                FrameInput p2 = onBlock && !connected ? p2Guard : default;
                match.Tick(p1, p2);

                FighterAction expectedStun = onBlock ? FighterAction.Blockstun : FighterAction.Hitstun;
                if (!connected && match.State.P2.Action == expectedStun)
                {
                    connected = true;
                }

                if (connected && match.State.HitstopTicks == 0)
                {
                    if (p1ActionableTick < 0 && match.State.P1.Action == FighterAction.Standing)
                    {
                        p1ActionableTick = tick;
                    }

                    if (p2ActionableTick < 0 && match.State.P2.Action == FighterAction.Standing)
                    {
                        p2ActionableTick = tick;
                    }
                }

                if (p1ActionableTick >= 0 && p2ActionableTick >= 0)
                {
                    break;
                }
            }

            Assert.That(connected, Is.True);
            Assert.That(p1ActionableTick, Is.GreaterThan(0));
            Assert.That(p2ActionableTick, Is.GreaterThan(0));
            return p2ActionableTick - p1ActionableTick;
        }

        private static FrameInput NextRandomNineMoveInput(Random rng)
        {
            InputButtons buttons = InputButtons.None;

            int horiz = rng.Next(4);
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;
            else if (horiz == 3) buttons |= InputButtons.Left | InputButtons.Right;

            int vert = rng.Next(5);
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2 || vert == 3) buttons |= InputButtons.Down;

            int atk = rng.Next(6);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;

            return new FrameInput(buttons);
        }

        // Test 1
        [Test]
        public void CrouchLight_StartsImmediatelyFromStandingWithDownOrDownForward_HurtboxHeight1100Throughout()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet(400, 600);

            // Giữ xuống + Nhẹ cùng tick từ Standing.
            Match matchDown = CreateTrainingMatch(moves);
            matchDown.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), default);

            Assert.That(matchDown.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(matchDown.State.P1.ActionTick, Is.EqualTo(1));
            Assert.That(matchDown.State.P1.CurrentMove, Is.SameAs(moves.CrouchLight));
            Assert.That(matchDown.State.P1.CurrentAttackStance, Is.EqualTo(AttackStance.Crouching));

            // Suốt đòn (tổng 13 tick), hurtbox luôn cao 1100.
            for (int tick = 1; tick <= moves.CrouchLight.TotalTicks; tick++)
            {
                if (tick > 1)
                {
                    matchDown.Tick(new FrameInput(InputButtons.Down), default);
                }

                Assert.That(matchDown.State.P1.Action, Is.EqualTo(FighterAction.Attacking), $"Tick {tick}");
                Box? hurtbox = HitResolver.GetHurtbox(matchDown.State.P1);
                Assert.That(hurtbox.HasValue, Is.True, $"Tick {tick}");
                Assert.That(hurtbox.Value.Height, Is.EqualTo(CombatConfig.CrouchingHurtboxHeight), $"Tick {tick}");
            }

            // Hết đòn vẫn giữ xuống -> về Crouching.
            matchDown.Tick(new FrameInput(InputButtons.Down), default);
            Assert.That(matchDown.State.P1.Action, Is.EqualTo(FighterAction.Crouching));

            // Giữ xuống-tiến + Nhẹ cùng tick từ Standing -> cũng ra Ngồi Nhẹ ngay.
            Match matchDownForward = CreateTrainingMatch(moves);
            matchDownForward.Tick(new FrameInput(InputButtons.Down | InputButtons.Right | InputButtons.Light), default);
            Assert.That(matchDownForward.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(matchDownForward.State.P1.CurrentMove, Is.SameAs(moves.CrouchLight));
            Assert.That(matchDownForward.State.P1.ActionTick, Is.EqualTo(1));
        }

        // Test 2
        [Test]
        public void NullCrouchSlot_ThreeMoveSet_DownPlusLightDoesNotAttack()
        {
            Match match = CreateTrainingMatch(CreateStandingOnlyMoveSet());
            match.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), default);

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Crouching));
            Assert.That(match.State.P1.CurrentMove, Is.Null);
        }

        // Test 3
        [Test]
        public void CrouchAttackIsLow_StandingBackGetsHit_CrouchingBackBlocks()
        {
            // Giữ lùi đứng -> bị trúng.
            Match hitMatch = CreateTrainingMatch();
            hitMatch.State.P1 = new FighterState(0, 0, true);
            hitMatch.State.P2 = new FighterState(700, 0, false);

            FrameInput p2StandBack = new FrameInput(InputButtons.Right);
            hitMatch.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), p2StandBack);
            for (int i = 0; i < 3; i++)
            {
                hitMatch.Tick(new FrameInput(InputButtons.Down), p2StandBack);
            }

            Assert.That(hitMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 250));
            Assert.That(hitMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            // Giữ xuống-lùi -> đỡ được.
            Match blockMatch = CreateTrainingMatch();
            blockMatch.State.P1 = new FighterState(0, 0, true);
            blockMatch.State.P2 = new FighterState(700, 0, false);

            FrameInput p2CrouchBack = new FrameInput(InputButtons.Right | InputButtons.Down);
            blockMatch.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), p2CrouchBack);
            for (int i = 0; i < 3; i++)
            {
                blockMatch.Tick(new FrameInput(InputButtons.Down), p2CrouchBack);
            }

            Assert.That(blockMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(blockMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(blockMatch.State.P2.IsCrouchBlocking, Is.True);
        }

        // Test 4
        [Test]
        public void CrouchFrameAdvantage_OnBlockAndOnHitMatchSpecTable()
        {
            Assert.That(MeasureCrouchAdvantage(InputButtons.Light, onBlock: true), Is.EqualTo(1));
            Assert.That(MeasureCrouchAdvantage(InputButtons.Medium, onBlock: true), Is.EqualTo(-3));
            Assert.That(MeasureCrouchAdvantage(InputButtons.Heavy, onBlock: true), Is.EqualTo(-8));

            Assert.That(MeasureCrouchAdvantage(InputButtons.Light, onBlock: false), Is.EqualTo(4));
            Assert.That(MeasureCrouchAdvantage(InputButtons.Medium, onBlock: false), Is.EqualTo(3));
        }

        // Test 5
        [Test]
        public void SweepKnockdown_Deals900_InvulnerableWhileDown_WakesUp50TicksAfterHitstopFacingOpponentAndCanBlock()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet(400, 600);
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // P1 ra Ngồi Mạnh (startup 10 -> trúng ở tick 10).
            match.Tick(new FrameInput(InputButtons.Down | InputButtons.Heavy), default);
            for (int tick = 2; tick <= 10; tick++)
            {
                match.Tick(new FrameInput(InputButtons.Down), default);
            }

            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 900));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
            Assert.That(match.State.HitstopTicks, Is.EqualTo(11));
            Assert.That(HitResolver.GetHurtbox(match.State.P2), Is.Null);

            // 11 tick hitstop.
            for (int i = 0; i < 11; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.HitstopTicks, Is.EqualTo(0));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
            Assert.That(match.State.P2.ActionTick, Is.EqualTo(0));

            // Đưa P1 vòng sang phía bên phải của P2 để kiểm tra lúc P2 đứng dậy phải quay mặt sang phải,
            // đồng thời kiểm tra đòn Nhẹ chồng lên lúc nằm KHÔNG trúng được.
            for (int kdTick = 1; kdTick <= 50; kdTick++)
            {
                if (kdTick == 35)
                {
                    // Đặt P1 ở bên phải P2 (X = P2.X + 700, quay trái), bấm Ngồi Nhẹ (hitbox đè lên chỗ nằm).
                    FighterState p1Moved = new FighterState(match.State.P2.X + 700, 0, false);
                    match.State.P1 = p1Moved;
                    match.Tick(new FrameInput(InputButtons.Down | InputButtons.Light), default);
                }
                else if (kdTick == 48)
                {
                    // Đặt P1 bấm Light ở tick 48 (active ở tick 51 = đúng tick P2 đứng dậy!).
                    match.Tick(new FrameInput(InputButtons.Light), default);
                }
                else
                {
                    match.Tick(default, default);
                }

                Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown), $"KD tick {kdTick}");
                Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 900), $"No damage while knocked down at tick {kdTick}");
            }

            // Tick 51 sau hitstop (đứng dậy đúng sau 50 tick nằm):
            // P1 đang ở bên phải P2 -> P2 quay mặt sang phải, giữ trái (lùi ra xa P1) -> đỡ được ngay tick đứng dậy!
            match.Tick(default, new FrameInput(InputButtons.Left));
            Assert.That(match.State.P2.FacingRight, Is.True);
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 900));
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.Blocked), Is.True);
        }

        // Test 6
        [Test]
        public void AirAttack_StartsAirLight_CannotExecuteSecondAirAttackInSameJump()
        {
            MoveSet moves = TestMatchHelpers.CreateNineMoveSet(400, 600);
            Match match = CreateTrainingMatch(moves);

            // Nhảy (JumpSquat 4 tick -> tick 5 là Airborne).
            match.Tick(new FrameInput(InputButtons.Up), default);
            for (int i = 0; i < 4; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));

            // Bấm Nhẹ trên không -> ra Không Nhẹ (tổng 4-1+6+8 = 17 tick).
            match.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.AirLight));
            Assert.That(match.State.P1.CurrentAttackStance, Is.EqualTo(AttackStance.Airborne));
            Assert.That(match.State.P1.HasUsedAirAttack, Is.True);

            // Chạy hết đòn Không Nhẹ khi vẫn còn trên không.
            for (int i = 0; i < moves.AirLight.TotalTicks; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));
            Assert.That(match.State.P1.Y, Is.GreaterThan(0));

            // Bấm Nhẹ lần nữa trong cùng cú nhảy -> không ra đòn.
            match.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Airborne));
            Assert.That(match.State.P1.CurrentMove, Is.Null);
        }

    }
}
