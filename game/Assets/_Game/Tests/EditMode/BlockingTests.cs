using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed partial class BlockingTests
    {

        private static MoveData CreateLightMove(HitLevel hitLevel = HitLevel.Mid)
        {
            return new MoveData(
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 400,
                hitbox: new Box(350, 1000, 500, 300),
                hitLevel: hitLevel, blockstun: 10, blockHitstop: 5, blockPushback: 500);
        }

        private static MoveData CreateMediumMove()
        {
            return new MoveData(
                startup: 7, active: 3, recovery: 14,
                damage: 600, hitstun: 21, hitstop: 9, pushback: 600,
                hitbox: new Box(450, 800, 600, 400),
                hitLevel: HitLevel.Mid, blockstun: 14, blockHitstop: 7, blockPushback: 700);
        }

        private static MoveData CreateHeavyMove()
        {
            return new MoveData(
                startup: 11, active: 4, recovery: 20,
                damage: 900, hitstun: 25, hitstop: 11, pushback: 900,
                hitbox: new Box(550, 900, 700, 400),
                hitLevel: HitLevel.Mid, blockstun: 17, blockHitstop: 9, blockPushback: 1000);
        }

        private static MoveSet CreateStandardMoveSet()
        {
            return new MoveSet(CreateLightMove(), CreateMediumMove(), CreateHeavyMove());
        }

        private static Match CreateStandardMatch()
        {
            MoveSet moves = CreateStandardMoveSet();
            return new Match(moves, moves);
        }

        private static int MeasureBlockAdvantage(InputButtons attackButton)
        {
            Match match = CreateStandardMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            int p1ActionableTick = -1;
            int p2ActionableTick = -1;
            bool blocked = false;
            FrameInput p2Guard = new FrameInput(InputButtons.Right | InputButtons.Down);

            for (int tick = 1; tick <= 120; tick++)
            {
                FrameInput p1 = tick == 1 ? new FrameInput(attackButton) : default;
                FrameInput p2 = !blocked ? p2Guard : default;
                match.Tick(p1, p2);

                if (!blocked && match.State.P2.Action == FighterAction.Blockstun)
                {
                    blocked = true;
                }

                if (blocked && match.State.HitstopTicks == 0)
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

            Assert.That(blocked, Is.True);
            Assert.That(p1ActionableTick, Is.GreaterThan(0));
            Assert.That(p2ActionableTick, Is.GreaterThan(0));
            return p2ActionableTick - p1ActionableTick;
        }

        private static FrameInput NextRandomBlockInput(Random rng)
        {
            InputButtons buttons = InputButtons.None;

            int horiz = rng.Next(4);
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;
            else if (horiz == 3) buttons |= InputButtons.Left | InputButtons.Right;

            int vert = rng.Next(5);
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2 || vert == 3) buttons |= InputButtons.Down;

            int atk = rng.Next(8);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;

            return new FrameInput(buttons);
        }

        [Test]
        public void HoldBackAgainstLightMid_NoDamage_Blockstun_EmitsBlockedNotHit()
        {
            Match match = CreateStandardMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            FrameInput p2Back = new FrameInput(InputButtons.Right);
            match.Tick(new FrameInput(InputButtons.Light), p2Back);
            for (int i = 0; i < 3; i++)
            {
                match.Tick(default, p2Back);
            }

            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.Blocked), Is.True);
            Assert.That(TestMatchHelpers.HasEvent(match, CombatEventType.Hit), Is.False);
        }

        [Test]
        public void NeutralOrHoldForwardAgainstLightMid_GetsHit()
        {
            // Không bấm gì -> trúng
            Match neutralMatch = CreateStandardMatch();
            neutralMatch.State.P1 = new FighterState(0, 0, true);
            neutralMatch.State.P2 = new FighterState(700, 0, false);
            neutralMatch.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) neutralMatch.Tick(default, default);
            Assert.That(neutralMatch.State.P2.Health, Is.EqualTo(9700));
            Assert.That(neutralMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            // Giữ tiến (Left cho P2 quay trái) -> trúng
            Match forwardMatch = CreateStandardMatch();
            forwardMatch.State.P1 = new FighterState(0, 0, true);
            forwardMatch.State.P2 = new FighterState(700, 0, false);
            FrameInput p2Forward = new FrameInput(InputButtons.Left);
            forwardMatch.Tick(new FrameInput(InputButtons.Light), p2Forward);
            for (int i = 0; i < 3; i++) forwardMatch.Tick(default, p2Forward);
            Assert.That(forwardMatch.State.P2.Health, Is.EqualTo(9700));
            Assert.That(forwardMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
        }

        [Test]
        public void HoldDownOnlyGetsHitByMid_HoldBackDownBlocksMid()
        {
            // Chỉ giữ xuống -> trúng Mid
            Match downOnly = CreateStandardMatch();
            downOnly.State.P1 = new FighterState(0, 0, true);
            downOnly.State.P2 = new FighterState(700, 0, false);
            FrameInput p2Down = new FrameInput(InputButtons.Down);
            downOnly.Tick(new FrameInput(InputButtons.Light), p2Down);
            for (int i = 0; i < 3; i++) downOnly.Tick(default, p2Down);
            Assert.That(downOnly.State.P2.Health, Is.EqualTo(9700));
            Assert.That(downOnly.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            // Giữ lùi-xuống -> đỡ được Mid
            Match backDown = CreateStandardMatch();
            backDown.State.P1 = new FighterState(0, 0, true);
            backDown.State.P2 = new FighterState(700, 0, false);
            FrameInput p2BackDown = new FrameInput(InputButtons.Right | InputButtons.Down);
            backDown.Tick(new FrameInput(InputButtons.Light), p2BackDown);
            for (int i = 0; i < 3; i++) backDown.Tick(default, p2BackDown);
            Assert.That(backDown.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(backDown.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(backDown.State.P2.IsCrouchBlocking, Is.True);
        }

        [Test]
        public void LowMove_StandingBlockGetsHit_CrouchingBlockBlocks()
        {
            MoveSet lowSet = new MoveSet(CreateLightMove(HitLevel.Low), null, null);

            // Đỡ đứng -> trúng Low
            Match standBlock = new Match(lowSet, MoveSet.Empty);
            standBlock.State.P1 = new FighterState(0, 0, true);
            standBlock.State.P2 = new FighterState(700, 0, false);
            FrameInput p2Back = new FrameInput(InputButtons.Right);
            standBlock.Tick(new FrameInput(InputButtons.Light), p2Back);
            for (int i = 0; i < 3; i++) standBlock.Tick(default, p2Back);
            Assert.That(standBlock.State.P2.Health, Is.EqualTo(9700));
            Assert.That(standBlock.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            // Đỡ ngồi -> đỡ được Low
            Match crouchBlock = new Match(lowSet, MoveSet.Empty);
            crouchBlock.State.P1 = new FighterState(0, 0, true);
            crouchBlock.State.P2 = new FighterState(700, 0, false);
            FrameInput p2BackDown = new FrameInput(InputButtons.Right | InputButtons.Down);
            crouchBlock.Tick(new FrameInput(InputButtons.Light), p2BackDown);
            for (int i = 0; i < 3; i++) crouchBlock.Tick(default, p2BackDown);
            Assert.That(crouchBlock.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(crouchBlock.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
        }

        [Test]
        public void HighMove_CrouchingBlockGetsHit_StandingBlockBlocks()
        {
            MoveSet highSet = new MoveSet(CreateLightMove(HitLevel.High), null, null);

            // Đỡ ngồi -> trúng High
            Match crouchBlock = new Match(highSet, MoveSet.Empty);
            crouchBlock.State.P1 = new FighterState(0, 0, true);
            crouchBlock.State.P2 = new FighterState(700, 0, false);
            FrameInput p2BackDown = new FrameInput(InputButtons.Right | InputButtons.Down);
            crouchBlock.Tick(new FrameInput(InputButtons.Light), p2BackDown);
            for (int i = 0; i < 3; i++) crouchBlock.Tick(default, p2BackDown);
            Assert.That(crouchBlock.State.P2.Health, Is.EqualTo(9700));
            Assert.That(crouchBlock.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            // Đỡ đứng -> đỡ được High
            Match standBlock = new Match(highSet, MoveSet.Empty);
            standBlock.State.P1 = new FighterState(0, 0, true);
            standBlock.State.P2 = new FighterState(700, 0, false);
            FrameInput p2Back = new FrameInput(InputButtons.Right);
            standBlock.Tick(new FrameInput(InputButtons.Light), p2Back);
            for (int i = 0; i < 3; i++) standBlock.Tick(default, p2Back);
            Assert.That(standBlock.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(standBlock.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
        }

        [Test]
        public void FrameAdvantageOnBlock_LightPlus1_MediumMinus2_HeavyMinus6()
        {
            Assert.That(MeasureBlockAdvantage(InputButtons.Light), Is.EqualTo(1));
            Assert.That(MeasureBlockAdvantage(InputButtons.Medium), Is.EqualTo(-2));
            Assert.That(MeasureBlockAdvantage(InputButtons.Heavy), Is.EqualTo(-6));
        }

        [Test]
        public void BlockPushbackMidStage_LightPushesDefender500_AttackerUnmoved()
        {
            Match match = CreateStandardMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // Giữ lùi-xuống để P2 đứng yên ở 700 trước khi đòn chạm.
            FrameInput p2BackDown = new FrameInput(InputButtons.Right | InputButtons.Down);
            for (int tick = 1; tick <= 4; tick++)
            {
                match.Tick(tick == 1 ? new FrameInput(InputButtons.Light) : default, p2BackDown);
            }

            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));

            for (int i = 0; i < 30; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.X, Is.EqualTo(0));
            Assert.That(match.State.P2.X, Is.EqualTo(1200));
        }

    }
}
