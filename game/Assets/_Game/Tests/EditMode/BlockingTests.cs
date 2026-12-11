using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class BlockingTests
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
            Assert.That(HasEvent(match, CombatEventType.Blocked), Is.True);
            Assert.That(HasEvent(match, CombatEventType.Hit), Is.False);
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

        [Test]
        public void BlockPushbackCorner_DefenderAt7500Unmoved_AttackerPushedBack500()
        {
            Match match = CreateStandardMatch();
            match.State.P1 = new FighterState(6900, 0, true);
            match.State.P2 = new FighterState(7500, 0, false);

            FrameInput p2Back = new FrameInput(InputButtons.Right);
            for (int tick = 1; tick <= 4; tick++)
            {
                match.Tick(tick == 1 ? new FrameInput(InputButtons.Light) : default, p2Back);
            }

            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));

            for (int i = 0; i < 30; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P2.X, Is.EqualTo(7500));
            Assert.That(match.State.P1.X, Is.EqualTo(6400));
        }

        [Test]
        public void BlockHitstop_LightBlockedFreezesExactly5Ticks()
        {
            Match match = CreateStandardMatch();
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            FrameInput p2BackDown = new FrameInput(InputButtons.Right | InputButtons.Down);
            for (int tick = 1; tick <= 4; tick++)
            {
                match.Tick(tick == 1 ? new FrameInput(InputButtons.Light) : default, p2BackDown);
            }

            Assert.That(match.State.HitstopTicks, Is.EqualTo(5));

            int frozenP2X = match.State.P2.X;
            int frozenP1ActionTick = match.State.P1.ActionTick;

            for (int i = 1; i <= 5; i++)
            {
                match.Tick(default, p2BackDown);
                Assert.That(match.State.P2.X, Is.EqualTo(frozenP2X), $"Block hitstop tick {i}");
                Assert.That(match.State.P1.ActionTick, Is.EqualTo(frozenP1ActionTick), $"Block hitstop tick {i}");
                Assert.That(match.Events.Count, Is.EqualTo(0));
            }

            // Tick thứ 6 sau khi đỡ: hết đứng hình, bắt đầu đẩy lùi và tăng ActionTick.
            match.Tick(default, default);
            Assert.That(match.State.P1.ActionTick, Is.EqualTo(frozenP1ActionTick + 1));
            Assert.That(match.State.P2.ActionTick, Is.EqualTo(1));
        }

        [Test]
        public void HoldBackWhileAttackingLandingJumpSquatOrAirborne_CannotBlock()
        {
            FrameInput p2Back = new FrameInput(InputButtons.Right);

            // 1. Attacking (P2 bấm Mạnh ở tick 1 -> còn đang Startup khi Light của P1 chạm ở tick 4)
            Match attackingMatch = CreateStandardMatch();
            attackingMatch.State.P1 = new FighterState(0, 0, true);
            attackingMatch.State.P2 = new FighterState(700, 0, false);
            attackingMatch.Tick(new FrameInput(InputButtons.Light), new FrameInput(InputButtons.Heavy | InputButtons.Right));
            for (int i = 0; i < 3; i++) attackingMatch.Tick(default, p2Back);
            Assert.That(attackingMatch.State.P2.Health, Is.EqualTo(9700));
            Assert.That(attackingMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            // 2. JumpSquat (P2 giữ Up+Right từ tick 2 -> đang JumpSquat ở tick 4)
            Match jumpSquatMatch = CreateStandardMatch();
            jumpSquatMatch.State.P1 = new FighterState(0, 0, true);
            jumpSquatMatch.State.P2 = new FighterState(700, 0, false);
            jumpSquatMatch.Tick(new FrameInput(InputButtons.Light), default);
            jumpSquatMatch.Tick(default, new FrameInput(InputButtons.Up | InputButtons.Right));
            jumpSquatMatch.Tick(default, p2Back);
            jumpSquatMatch.Tick(default, p2Back);
            Assert.That(jumpSquatMatch.State.P2.Health, Is.EqualTo(9700));
            Assert.That(jumpSquatMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));

            // 3. Airborne (P2 nhảy thẳng ở tick 1 -> Airborne từ tick 5; P1 bấm Light ở tick 2 -> active tick 5)
            Match airborneMatch = CreateStandardMatch();
            airborneMatch.State.P1 = new FighterState(0, 0, true);
            airborneMatch.State.P2 = new FighterState(700, 0, false);
            airborneMatch.Tick(default, new FrameInput(InputButtons.Up));
            airborneMatch.Tick(new FrameInput(InputButtons.Light), p2Back);
            for (int i = 0; i < 3; i++) airborneMatch.Tick(default, p2Back);
            Assert.That(airborneMatch.State.P2.Health, Is.EqualTo(9700));
            Assert.That(airborneMatch.State.P2.Action, Is.EqualTo(FighterAction.AirHitstun));

            // 4. Landing (P2 nhảy ở tick 1 -> chạm đất ở tick 45, Landing ticks 46..48; P1 bấm Light ở tick 43 -> active tick 46)
            Match landingMatch = CreateStandardMatch();
            landingMatch.State.P1 = new FighterState(0, 0, true);
            landingMatch.State.P2 = new FighterState(700, 0, false);
            for (int tick = 1; tick <= 46; tick++)
            {
                FrameInput p1 = tick == 43 ? new FrameInput(InputButtons.Light) : default;
                FrameInput p2 = tick == 1 ? new FrameInput(InputButtons.Up) : (tick >= 45 ? p2Back : default);
                landingMatch.Tick(p1, p2);
            }
            Assert.That(landingMatch.State.P2.Health, Is.EqualTo(9700));
            Assert.That(landingMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
        }

        [Test]
        public void AutoBlockDuringBlockstun_ReleaseAllInputs_StillBlocksSecondHit()
        {
            MoveData longBlockMove = new MoveData(
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 0,
                hitbox: new Box(350, 1000, 500, 300),
                hitLevel: HitLevel.Mid, blockstun: 30, blockHitstop: 5, blockPushback: 0);

            MoveSet moves = new MoveSet(longBlockMove, longBlockMove, null);
            Match match = new Match(moves, MoveSet.Empty);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // Đòn đầu tiên (tick 1..4): P2 đỡ bằng giữ lùi-xuống.
            FrameInput p2BackDown = new FrameInput(InputButtons.Right | InputButtons.Down);
            for (int tick = 1; tick <= 4; tick++)
            {
                match.Tick(tick == 1 ? new FrameInput(InputButtons.Light) : default, p2BackDown);
            }

            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));

            // Thả hết phím của P2. Sau 5 tick hitstop (5..9) + 9 tick hồi (10..18), tick 19 P1 đánh tiếp đòn 2 (active tick 22).
            for (int tick = 5; tick <= 22; tick++)
            {
                FrameInput p1 = tick == 19 ? new FrameInput(InputButtons.Medium) : default;
                match.Tick(p1, default);
            }

            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(HasEvent(match, CombatEventType.Blocked), Is.True);
        }

        [Test]
        public void SwitchGuardStanceInBlockstun_LowSecondHitBlockedWhenHoldingDown_HitsOtherwise()
        {
            MoveData firstMid = new MoveData(
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 0,
                hitbox: new Box(350, 1000, 500, 300),
                hitLevel: HitLevel.Mid, blockstun: 30, blockHitstop: 5, blockPushback: 0);

            MoveData secondLow = new MoveData(
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 0,
                hitbox: new Box(350, 1000, 500, 300),
                hitLevel: HitLevel.Low, blockstun: 10, blockHitstop: 5, blockPushback: 0);

            MoveSet moves = new MoveSet(firstMid, secondLow, null);

            // Trường hợp 1: đỡ đứng đòn đầu, sau đó chỉ giữ xuống (không giữ lùi) trong Blockstun -> đỡ được Low.
            Match holdDownMatch = new Match(moves, MoveSet.Empty);
            holdDownMatch.State.P1 = new FighterState(0, 0, true);
            holdDownMatch.State.P2 = new FighterState(700, 0, false);
            for (int tick = 1; tick <= 4; tick++)
            {
                holdDownMatch.Tick(tick == 1 ? new FrameInput(InputButtons.Light) : default, new FrameInput(InputButtons.Right));
            }
            for (int tick = 5; tick <= 22; tick++)
            {
                FrameInput p1 = tick == 19 ? new FrameInput(InputButtons.Medium) : default;
                holdDownMatch.Tick(p1, new FrameInput(InputButtons.Down));
            }
            Assert.That(holdDownMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(holdDownMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(HasEvent(holdDownMatch, CombatEventType.Blocked), Is.True);

            // Trường hợp 2: không giữ xuống trong Blockstun -> dính Low.
            Match standMatch = new Match(moves, MoveSet.Empty);
            standMatch.State.P1 = new FighterState(0, 0, true);
            standMatch.State.P2 = new FighterState(700, 0, false);
            for (int tick = 1; tick <= 4; tick++)
            {
                standMatch.Tick(tick == 1 ? new FrameInput(InputButtons.Light) : default, new FrameInput(InputButtons.Right));
            }
            for (int tick = 5; tick <= 22; tick++)
            {
                FrameInput p1 = tick == 19 ? new FrameInput(InputButtons.Medium) : default;
                standMatch.Tick(p1, default);
            }
            Assert.That(standMatch.State.P2.Health, Is.EqualTo(9700));
            Assert.That(standMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(HasEvent(standMatch, CombatEventType.Hit), Is.True);
        }

        [Test]
        public void SwappedSides_P2OnLeftOfP1_HoldLeftBlocks_HoldRightGetsHit()
        {
            // P2 bên trái P1 (P2 X=0 facingRight=true, P1 X=700 facingRight=false).
            // P2 giữ Trái -> đỡ được.
            Match blockMatch = CreateStandardMatch();
            blockMatch.State.P2 = new FighterState(0, 0, true);
            blockMatch.State.P1 = new FighterState(700, 0, false);
            FrameInput p2Left = new FrameInput(InputButtons.Left);
            for (int tick = 1; tick <= 4; tick++)
            {
                blockMatch.Tick(tick == 1 ? new FrameInput(InputButtons.Light) : default, p2Left);
            }
            Assert.That(blockMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(blockMatch.State.P2.Action, Is.EqualTo(FighterAction.Blockstun));

            // P2 giữ Phải -> trúng đòn.
            Match hitMatch = CreateStandardMatch();
            hitMatch.State.P2 = new FighterState(0, 0, true);
            hitMatch.State.P1 = new FighterState(700, 0, false);
            FrameInput p2Right = new FrameInput(InputButtons.Right);
            for (int tick = 1; tick <= 4; tick++)
            {
                hitMatch.Tick(tick == 1 ? new FrameInput(InputButtons.Light) : default, p2Right);
            }
            Assert.That(hitMatch.State.P2.Health, Is.EqualTo(9700));
            Assert.That(hitMatch.State.P2.Action, Is.EqualTo(FighterAction.Hitstun));
        }

        [Test]
        public void EndOfBlockstun_BufferedLight2TicksBeforeEnd_FiresOnFirstActionableTick()
        {
            MoveSet moves = CreateStandardMoveSet();
            Match match = new Match(moves, moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(700, 0, false);

            // Light bị đỡ ở tick 4; BlockHitstop 5 tick (5..9); Blockstun 10 tick (10..19) -> tick 20 P2 được hành động.
            FrameInput p2BackDown = new FrameInput(InputButtons.Right | InputButtons.Down);
            for (int tick = 1; tick <= 20; tick++)
            {
                FrameInput p1 = tick == 1 ? new FrameInput(InputButtons.Light) : default;
                FrameInput p2;
                if (tick <= 4) p2 = p2BackDown;
                else if (tick == 18) p2 = new FrameInput(InputButtons.Light); // Bấm sớm 2 tick trước tick 20
                else p2 = default;

                match.Tick(p1, p2);
            }

            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(match.State.P2.ActionTick, Is.EqualTo(1));
            Assert.That(match.State.P2.CurrentMove, Is.SameAs(moves.Light));
        }

        [Test]
        public void Deterministic600TicksWithBlocking_Seed12345_ProducesIdenticalStateAndEventsEveryTick()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[600];
            FrameInput[] p2Inputs = new FrameInput[600];

            for (int i = 0; i < 600; i++)
            {
                p1Inputs[i] = NextRandomBlockInput(rng);
                p2Inputs[i] = NextRandomBlockInput(rng);
            }

            Match matchA = CreateStandardMatch();
            Match matchB = CreateStandardMatch();

            for (int tick = 0; tick < 600; tick++)
            {
                matchA.Tick(p1Inputs[tick], p2Inputs[tick]);
                matchB.Tick(p1Inputs[tick], p2Inputs[tick]);

                Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count), $"Tick {tick + 1} event count");
                for (int e = 0; e < matchA.Events.Count; e++)
                {
                    Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]), $"Tick {tick + 1} event {e}");
                }
            }

            Assert.That(matchA.State.Tick, Is.EqualTo(matchB.State.Tick));
            Assert.That(matchA.State.HitstopTicks, Is.EqualTo(matchB.State.HitstopTicks));
            Assert.That(matchA.State.IsRoundOver, Is.EqualTo(matchB.State.IsRoundOver));
            Assert.That(matchA.State.RoundWinner, Is.EqualTo(matchB.State.RoundWinner));
            AssertFightersEqual(matchA.State.P1, matchB.State.P1);
            AssertFightersEqual(matchA.State.P2, matchB.State.P2);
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

        private static bool HasEvent(Match match, CombatEventType type)
        {
            for (int i = 0; i < match.Events.Count; i++)
            {
                if (match.Events[i].Type == type)
                {
                    return true;
                }
            }

            return false;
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

        private static void AssertFightersEqual(FighterState a, FighterState b)
        {
            Assert.That(a.X, Is.EqualTo(b.X));
            Assert.That(a.Y, Is.EqualTo(b.Y));
            Assert.That(a.FacingRight, Is.EqualTo(b.FacingRight));
            Assert.That(a.Action, Is.EqualTo(b.Action));
            Assert.That(a.ActionTick, Is.EqualTo(b.ActionTick));
            Assert.That(a.VelX, Is.EqualTo(b.VelX));
            Assert.That(a.VelY, Is.EqualTo(b.VelY));
            Assert.That(a.Health, Is.EqualTo(b.Health));
            Assert.That(a.IsCrouchBlocking, Is.EqualTo(b.IsCrouchBlocking));
        }
    }
}
