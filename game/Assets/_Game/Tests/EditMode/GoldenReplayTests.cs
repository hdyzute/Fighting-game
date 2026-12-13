using GamePK.Combat;
using GamePK.Flow;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class GoldenReplayTests
    {
        // ghi từ commit f3ab15c trước khi tách file
        private const ulong ExpectedHashA = 0x6F338A6092AE0C1EUL;
        // ghi từ commit f3ab15c trước khi tách file
        private const ulong ExpectedHashB = 0x2E38999DB3D7A260UL;
        // ghi từ commit f3ab15c trước khi tách file
        private const ulong ExpectedHashC = 0x3D5F744420A334BDUL;
        // ghi từ commit f3ab15c trước khi tách file
        private const ulong ExpectedHashD = 0x63B36851DD04136FUL;
        // ghi từ commit f3ab15c trước khi tách file
        private const ulong ExpectedHashFlow = 0x131EA8891524F98CUL;

        [Test]
        public void GoldenReplay_A_RandomAllButtons_3000Ticks()
        {
            MoveSet moves = CreateGoldenMoveSet();
            Match match = new Match(moves, moves, MatchRules.Versus);
            uint rng = 12345u;
            ulong hash = MatchChecksum.FnvOffsetBasis;

            for (int tick = 0; tick < 3000; tick++)
            {
                FrameInput p1 = NextRandomInput(ref rng);
                FrameInput p2 = NextRandomInput(ref rng);
                match.Tick(p1, p2);
                hash = MatchChecksum.Combine(hash, MatchChecksum.Compute(match));
            }

            Assert.That(hash, Is.EqualTo(ExpectedHashA), $"ComputedHashA=0x{hash:X16}UL");
        }

        [Test]
        public void GoldenReplay_B_CpuNormalVsCpuHard_3000Ticks()
        {
            MoveSet moves = CreateGoldenMoveSet();
            Match match = new Match(moves, moves, MatchRules.Versus);
            CpuController cpu1 = new CpuController(1, CpuProfile.Normal, 777u);
            CpuController cpu2 = new CpuController(2, CpuProfile.Hard, 777u ^ 0x9E3779B9u);
            ulong hash = MatchChecksum.FnvOffsetBasis;

            for (int tick = 0; tick < 3000; tick++)
            {
                FrameInput p1 = cpu1.ComputeInput(match.State);
                FrameInput p2 = cpu2.ComputeInput(match.State);
                match.Tick(p1, p2);
                hash = MatchChecksum.Combine(hash, MatchChecksum.Compute(match));
            }

            Assert.That(hash, Is.EqualTo(ExpectedHashB), $"ComputedHashB=0x{hash:X16}UL");
        }

        [Test]
        public void GoldenReplay_C_ThrowsAndTechs_1200Ticks()
        {
            MoveSet moves = CreateGoldenMoveSet();
            Match match = new Match(moves, moves, MatchRules.Training);
            ulong hash = MatchChecksum.FnvOffsetBasis;
            int throwLands = 0;
            int throwTechs = 0;

            for (int tick = 0; tick < 1200; tick++)
            {
                int phase = tick % 250;
                bool p1Left = match.State.P1.X <= match.State.P2.X;
                InputButtons p1Toward = p1Left ? InputButtons.Right : InputButtons.Left;
                InputButtons p2Toward = p1Left ? InputButtons.Left : InputButtons.Right;
                InputButtons p2Away = p1Left ? InputButtons.Right : InputButtons.Left;

                FrameInput p1 = default;
                FrameInput p2 = default;

                if (phase < 45)
                {
                    p1 = new FrameInput(p1Toward);
                    p2 = new FrameInput(p2Toward);
                }
                else if (phase == 45)
                {
                    p1 = new FrameInput(InputButtons.Light | InputButtons.Medium);
                }
                else if (phase >= 145 && phase < 180)
                {
                    p1 = new FrameInput(p1Toward);
                    p2 = new FrameInput(p2Toward);
                }
                else if (phase == 180)
                {
                    p1 = new FrameInput(InputButtons.Light | InputButtons.Medium);
                }
                else if (phase == 187)
                {
                    p2 = new FrameInput(InputButtons.Light | InputButtons.Medium);
                }
                else if (phase >= 210 && phase < 238)
                {
                    p1 = new FrameInput(p1Toward);
                    p2 = new FrameInput(p2Toward);
                }
                else if (phase == 238)
                {
                    p2 = new FrameInput(p2Away | InputButtons.Light | InputButtons.Medium);
                }

                match.Tick(p1, p2);
                for (int e = 0; e < match.Events.Count; e++)
                {
                    if (match.Events[e].Type == CombatEventType.ThrowLand) throwLands++;
                    if (match.Events[e].Type == CombatEventType.ThrowTech) throwTechs++;
                }

                hash = MatchChecksum.Combine(hash, MatchChecksum.Compute(match));
            }

            Assert.That(throwLands, Is.GreaterThan(0), "Scenario C must trigger throws");
            Assert.That(throwTechs, Is.GreaterThan(0), "Scenario C must trigger throw techs");
            Assert.That(hash, Is.EqualTo(ExpectedHashC), $"ComputedHashC=0x{hash:X16}UL");
        }

        [Test]
        public void GoldenReplay_D_SpecialsProjectilesAndSuper_1800Ticks()
        {
            MoveSet moves = CreateGoldenMoveSet();
            Match match = new Match(moves, moves, MatchRules.Training);
            ulong hash = MatchChecksum.FnvOffsetBasis;
            int projectiles = 0;
            int supers = 0;

            for (int tick = 0; tick < 1800; tick++)
            {
                int phase = tick % 300;
                FrameInput p1 = default;
                FrameInput p2 = default;

                if (phase == 2)
                {
                    p1 = new FrameInput(InputButtons.Special);
                    p2 = new FrameInput(InputButtons.Special);
                }
                else if (phase == 55)
                {
                    p1 = new FrameInput(InputButtons.Right | InputButtons.Special);
                    p2 = new FrameInput(InputButtons.Right);
                }
                else if (phase >= 56 && phase < 85)
                {
                    p2 = new FrameInput(InputButtons.Right);
                }
                else if (phase == 120)
                {
                    p1 = new FrameInput(InputButtons.Up | InputButtons.Special);
                    p2 = new FrameInput(InputButtons.Up | InputButtons.Left);
                }
                else if (phase >= 170 && phase < 200)
                {
                    p1 = new FrameInput(InputButtons.Right);
                }
                else if (phase == 200)
                {
                    p1 = new FrameInput(InputButtons.Super);
                }
                else if (phase == 255)
                {
                    p2 = new FrameInput(InputButtons.Special);
                }

                match.Tick(p1, p2);
                for (int e = 0; e < match.Events.Count; e++)
                {
                    if (match.Events[e].Type == CombatEventType.ProjectileSpawned) projectiles++;
                    if (match.Events[e].Type == CombatEventType.SuperActivated) supers++;
                }

                hash = MatchChecksum.Combine(hash, MatchChecksum.Compute(match));
            }

            Assert.That(projectiles, Is.GreaterThan(0), "Scenario D must trigger projectiles");
            Assert.That(supers, Is.GreaterThan(0), "Scenario D must trigger supers");
            Assert.That(hash, Is.EqualTo(ExpectedHashD), $"ComputedHashD=0x{hash:X16}UL");
        }

        [Test]
        public void GoldenReplay_GameFlow_MenuToMatchEndAndRematch()
        {
            InMemoryStorage storage = new InMemoryStorage();
            GameFlow flow = new GameFlow(storage, FlowScreen.Title);
            ulong hash = MatchChecksum.FnvOffsetBasis;

            FlowCommand[] seq1 =
            {
                FlowCommand.Confirm,
                FlowCommand.Down,
                FlowCommand.Down,
                FlowCommand.Down,
                FlowCommand.Down,
                FlowCommand.Confirm,
                FlowCommand.Left,
                FlowCommand.Left,
                FlowCommand.Down,
                FlowCommand.Left,
                FlowCommand.Down,
                FlowCommand.Down,
                FlowCommand.Right,
                FlowCommand.Back,
                FlowCommand.Up,
                FlowCommand.Confirm,
                FlowCommand.Back,
                FlowCommand.Up,
                FlowCommand.Up,
                FlowCommand.Up,
                FlowCommand.Confirm,
                FlowCommand.Down,
                FlowCommand.Confirm,
                FlowCommand.Pause,
                FlowCommand.Down,
                FlowCommand.Down,
                FlowCommand.Confirm,
                FlowCommand.Back,
                FlowCommand.Pause
            };

            for (int i = 0; i < seq1.Length; i++)
            {
                FlowAction act = flow.HandleCommand(seq1[i]);
                hash = MatchChecksum.HashFlowStep(hash, flow, act);
            }

            flow.NotifyMatchEnded(FlowMatchWinner.Player1, p1Rounds: 2, p2Rounds: 1);
            hash = MatchChecksum.HashFlowStep(hash, flow, default);

            FlowAction rematchAct = flow.HandleCommand(FlowCommand.Confirm);
            hash = MatchChecksum.HashFlowStep(hash, flow, rematchAct);

            flow.NotifyMatchEnded(FlowMatchWinner.Player2, p1Rounds: 1, p2Rounds: 2);
            hash = MatchChecksum.HashFlowStep(hash, flow, default);

            FlowAction downAct = flow.HandleCommand(FlowCommand.Down);
            hash = MatchChecksum.HashFlowStep(hash, flow, downAct);
            FlowAction menuAct = flow.HandleCommand(FlowCommand.Confirm);
            hash = MatchChecksum.HashFlowStep(hash, flow, menuAct);

            Assert.That(hash, Is.EqualTo(ExpectedHashFlow), $"ComputedHashFlow=0x{hash:X16}UL");
        }

        private static FrameInput NextRandomInput(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            uint r = state;

            InputButtons buttons = InputButtons.None;
            uint dir = r % 9u;
            if (dir == 1u || dir == 5u || dir == 6u) buttons |= InputButtons.Left;
            if (dir == 2u || dir == 7u || dir == 8u) buttons |= InputButtons.Right;
            if (dir == 3u || dir == 5u || dir == 7u) buttons |= InputButtons.Up;
            if (dir == 4u || dir == 6u || dir == 8u) buttons |= InputButtons.Down;

            uint atk = (r >> 8) % 16u;
            if (atk == 1u) buttons |= InputButtons.Light;
            else if (atk == 2u) buttons |= InputButtons.Medium;
            else if (atk == 3u) buttons |= InputButtons.Heavy;
            else if (atk == 4u) buttons |= InputButtons.Special;
            else if (atk == 5u) buttons |= InputButtons.Super;
            else if (atk == 6u) buttons |= InputButtons.Light | InputButtons.Medium;
            else if (atk == 7u) buttons |= InputButtons.Light | InputButtons.Heavy;

            return new FrameInput(buttons);
        }

        private static MoveSet CreateGoldenMoveSet()
        {
            MoveData light = new MoveData(4, 3, 7, 300, 13, 7, 250, new Box(350, 1000, 500, 300), HitLevel.Mid, 10, 5, 500);
            MoveData medium = new MoveData(7, 3, 14, 600, 21, 9, 350, new Box(450, 800, 600, 400), HitLevel.Mid, 14, 7, 700);
            MoveData heavy = new MoveData(11, 4, 20, 900, 25, 11, 900, new Box(550, 900, 700, 400), HitLevel.Mid, 17, 9, 1000);
            MoveData cLight = new MoveData(4, 2, 8, 250, 13, 7, 250, new Box(400, 100, 500, 300), HitLevel.Low, 10, 5, 450);
            MoveData cMed = new MoveData(7, 3, 15, 550, 20, 9, 350, new Box(500, 50, 700, 250), HitLevel.Low, 14, 7, 650);
            MoveData cHeavy = new MoveData(10, 3, 24, 900, 0, 11, 600, new Box(550, 0, 800, 250), HitLevel.Low, 18, 9, 1000, knockdown: true);
            MoveData aLight = new MoveData(4, 6, 8, 300, 14, 7, 300, new Box(300, -100, 500, 400), HitLevel.High, 12, 5, 400);
            MoveData aMed = new MoveData(6, 5, 12, 550, 18, 9, 350, new Box(150, -300, 700, 450), HitLevel.High, 15, 7, 500);
            MoveData aHeavy = new MoveData(9, 5, 14, 850, 21, 11, 400, new Box(450, -350, 700, 500), HitLevel.High, 18, 9, 600);
            MoveData proj = new MoveData(
                12, 1, 32, 600, 20, 8, 400, new Box(500, 900, 400, 400), HitLevel.Mid, 18, 6, 500,
                knockdown: false, projectileSpawnTick: 12, projectileSpawnOffsetX: 500, projectileSpawnY: 900,
                projectileWidth: 400, projectileHeight: 400, projectileSpeed: 90);
            MoveData rush = new MoveData(
                14, 4, 22, 800, 0, 11, 700, new Box(400, 700, 600, 500), HitLevel.Mid, 16, 9, 800,
                knockdown: true, forwardSpeed: 100, forwardStartTick: 3, forwardEndTick: 17);
            MoveData antiAir = new MoveData(
                4, 8, 30, 1000, 0, 12, 500, new Box(300, 600, 500, 1400), HitLevel.Mid, 15, 8, 600,
                knockdown: true, invulnerableTicks: 6);
            MoveData super = new MoveData(
                4, 12, 40, 2500, 0, 20, 1000, new Box(1650, 500, 2700, 900), HitLevel.Mid, 30, 12, 1200,
                knockdown: true, invulnerableTicks: 8);
            return new MoveSet(light, medium, heavy, cLight, cMed, cHeavy, aLight, aMed, aHeavy, proj, rush, antiAir, super);
        }

        private sealed class InMemoryStorage : ISettingsStorage
        {
            private GameSettingsData _saved;
            public GameSettingsData Load() => _saved != null ? _saved.Clone() : new GameSettingsData();
            public void Save(GameSettingsData settings) => _saved = settings != null ? settings.Clone() : null;
        }
    }
}
