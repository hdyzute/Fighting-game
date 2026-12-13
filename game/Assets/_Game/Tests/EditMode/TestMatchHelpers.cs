using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    internal static class TestMatchHelpers
    {
        public static MoveSet CreateFull13MoveSet(
            int heavyBlockPushback = 1000,
            int crouchHeavyBlockPushback = 1000,
            int rushBlockPushback = 800)
        {
            MoveData light = new MoveData(
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 250,
                hitbox: new Box(350, 1000, 500, 300),
                hitLevel: HitLevel.Mid, blockstun: 10, blockHitstop: 5, blockPushback: 500);

            MoveData medium = new MoveData(
                startup: 7, active: 3, recovery: 14,
                damage: 600, hitstun: 21, hitstop: 9, pushback: 350,
                hitbox: new Box(450, 800, 600, 400),
                hitLevel: HitLevel.Mid, blockstun: 14, blockHitstop: 7, blockPushback: 700);

            MoveData heavy = new MoveData(
                startup: 11, active: 4, recovery: 20,
                damage: 900, hitstun: 25, hitstop: 11, pushback: 900,
                hitbox: new Box(550, 900, 700, 400),
                hitLevel: HitLevel.Mid, blockstun: 17, blockHitstop: 9, blockPushback: heavyBlockPushback);

            MoveData crouchLight = new MoveData(
                startup: 4, active: 2, recovery: 8,
                damage: 250, hitstun: 13, hitstop: 7, pushback: 250,
                hitbox: new Box(400, 100, 500, 300),
                hitLevel: HitLevel.Low, blockstun: 10, blockHitstop: 5, blockPushback: 450);

            MoveData crouchMedium = new MoveData(
                startup: 7, active: 3, recovery: 15,
                damage: 550, hitstun: 20, hitstop: 9, pushback: 350,
                hitbox: new Box(500, 50, 700, 250),
                hitLevel: HitLevel.Low, blockstun: 14, blockHitstop: 7, blockPushback: 650);

            MoveData crouchHeavy = new MoveData(
                startup: 10, active: 3, recovery: 24,
                damage: 900, hitstun: 0, hitstop: 11, pushback: 600,
                hitbox: new Box(550, 0, 800, 250),
                hitLevel: HitLevel.Low, blockstun: 18, blockHitstop: 9, blockPushback: crouchHeavyBlockPushback,
                knockdown: true);

            MoveData airLight = new MoveData(
                startup: 4, active: 6, recovery: 8,
                damage: 300, hitstun: 14, hitstop: 7, pushback: 300,
                hitbox: new Box(300, -100, 500, 400),
                hitLevel: HitLevel.High, blockstun: 12, blockHitstop: 5, blockPushback: 400);

            MoveData airMedium = new MoveData(
                startup: 6, active: 5, recovery: 12,
                damage: 550, hitstun: 18, hitstop: 9, pushback: 350,
                hitbox: new Box(150, -300, 700, 450),
                hitLevel: HitLevel.High, blockstun: 15, blockHitstop: 7, blockPushback: 500);

            MoveData airHeavy = new MoveData(
                startup: 9, active: 5, recovery: 14,
                damage: 850, hitstun: 21, hitstop: 11, pushback: 400,
                hitbox: new Box(450, -350, 700, 500),
                hitLevel: HitLevel.High, blockstun: 18, blockHitstop: 9, blockPushback: 600);

            MoveData projectile = new MoveData(
                startup: 12, active: 1, recovery: 32,
                damage: 600, hitstun: 20, hitstop: 8, pushback: 400,
                hitbox: new Box(500, 900, 400, 400),
                hitLevel: HitLevel.Mid, blockstun: 18, blockHitstop: 6, blockPushback: 500,
                knockdown: false,
                projectileSpawnTick: 12,
                projectileSpawnOffsetX: 500,
                projectileSpawnY: 900,
                projectileWidth: 400,
                projectileHeight: 400,
                projectileSpeed: 90);

            MoveData rush = new MoveData(
                startup: 14, active: 4, recovery: 22,
                damage: 800, hitstun: 0, hitstop: 11, pushback: 700,
                hitbox: new Box(400, 700, 600, 500),
                hitLevel: HitLevel.Mid, blockstun: 16, blockHitstop: 9, blockPushback: rushBlockPushback,
                knockdown: true,
                forwardSpeed: 100,
                forwardStartTick: 3,
                forwardEndTick: 17);

            MoveData antiAir = new MoveData(
                startup: 4, active: 8, recovery: 30,
                damage: 1000, hitstun: 0, hitstop: 12, pushback: 500,
                hitbox: new Box(300, 600, 500, 1400),
                hitLevel: HitLevel.Mid, blockstun: 15, blockHitstop: 8, blockPushback: 600,
                knockdown: true,
                invulnerableTicks: 6);

            MoveData super = new MoveData(
                startup: 4, active: 12, recovery: 40,
                damage: 2500, hitstun: 0, hitstop: 20, pushback: 1000,
                hitbox: new Box(1650, 500, 2700, 900),
                hitLevel: HitLevel.Mid, blockstun: 30, blockHitstop: 12, blockPushback: 1200,
                knockdown: true,
                invulnerableTicks: 8);

            return new MoveSet(
                light, medium, heavy,
                crouchLight, crouchMedium, crouchHeavy,
                airLight, airMedium, airHeavy,
                projectile, rush, antiAir, super);
        }

        public static MoveSet CreateNineMoveSet(int lightPushback = 250, int mediumPushback = 350)
        {
            MoveSet full = CreateFull13MoveSet();
            MoveData light = lightPushback == 250
                ? full.Light
                : new MoveData(4, 3, 7, 300, 13, 7, lightPushback, new Box(350, 1000, 500, 300), HitLevel.Mid, 10, 5, 500);
            MoveData medium = mediumPushback == 350
                ? full.Medium
                : new MoveData(7, 3, 14, 600, 21, 9, mediumPushback, new Box(450, 800, 600, 400), HitLevel.Mid, 14, 7, 700);
            return new MoveSet(
                light, medium, full.Heavy,
                full.CrouchLight, full.CrouchMedium, full.CrouchHeavy,
                full.AirLight, full.AirMedium, full.AirHeavy);
        }

        public static Match CreateTrainingMatch(MoveSet moves)
        {
            return new Match(moves, moves, MatchRules.Training);
        }

        public static Match CreateVersusMatch(MoveSet moves)
        {
            return new Match(moves, moves, MatchRules.Versus);
        }

        public static void SetFullMeter(Match match)
        {
            FighterState p1 = match.State.P1;
            FighterState p2 = match.State.P2;
            p1.Meter = CombatConfig.MaxMeter;
            p2.Meter = CombatConfig.MaxMeter;
            match.State.P1 = p1;
            match.State.P2 = p2;
        }

        public static void AdvanceThroughIntro(Match match)
        {
            for (int i = 0; i < match.Rules.IntroTicks; i++)
            {
                match.Tick(default, default);
            }
        }

        public static bool HasEvent(Match match, CombatEventType type)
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

        public static void AssertFightersEqual(FighterState a, FighterState b)
        {
            Assert.That(b.X, Is.EqualTo(a.X));
            Assert.That(b.Y, Is.EqualTo(a.Y));
            Assert.That(b.FacingRight, Is.EqualTo(a.FacingRight));
            Assert.That(b.Action, Is.EqualTo(a.Action));
            Assert.That(b.ActionTick, Is.EqualTo(a.ActionTick));
            Assert.That(b.VelX, Is.EqualTo(a.VelX));
            Assert.That(b.VelY, Is.EqualTo(a.VelY));
            Assert.That(b.Health, Is.EqualTo(a.Health));
            Assert.That(b.Meter, Is.EqualTo(a.Meter));
            Assert.That(b.CurrentMoveStrength, Is.EqualTo(a.CurrentMoveStrength));
            Assert.That(b.CurrentAttackStance, Is.EqualTo(a.CurrentAttackStance));
            Assert.That(b.CurrentMoveKind, Is.EqualTo(a.CurrentMoveKind));
            Assert.That(b.HasHitCurrentMove, Is.EqualTo(a.HasHitCurrentMove));
            Assert.That(b.HasUsedAirAttack, Is.EqualTo(a.HasUsedAirAttack));
            Assert.That(b.IsCrouchBlocking, Is.EqualTo(a.IsCrouchBlocking));
            Assert.That(b.ComboCount, Is.EqualTo(a.ComboCount));
            Assert.That(b.ComboDamage, Is.EqualTo(a.ComboDamage));
        }

        public static void AssertProjectilesEqual(ProjectileState a, ProjectileState b, string label)
        {
            Assert.That(b.Active, Is.EqualTo(a.Active), label);
            Assert.That(b.X, Is.EqualTo(a.X), label);
            Assert.That(b.Y, Is.EqualTo(a.Y), label);
            Assert.That(b.FacingRight, Is.EqualTo(a.FacingRight), label);
        }

        public static void AssertMatchStatesEqual(MatchState a, MatchState b)
        {
            Assert.That(b.Tick, Is.EqualTo(a.Tick));
            Assert.That(b.Phase, Is.EqualTo(a.Phase));
            Assert.That(b.RoundNumber, Is.EqualTo(a.RoundNumber));
            Assert.That(b.P1RoundWins, Is.EqualTo(a.P1RoundWins));
            Assert.That(b.P2RoundWins, Is.EqualTo(a.P2RoundWins));
            Assert.That(b.TimerTicks, Is.EqualTo(a.TimerTicks));
            Assert.That(b.HitstopTicks, Is.EqualTo(a.HitstopTicks));
            Assert.That(b.SuperFreezeTicks, Is.EqualTo(a.SuperFreezeTicks));
            Assert.That(b.TrainingFreeTicks, Is.EqualTo(a.TrainingFreeTicks));
            AssertFightersEqual(a.P1, b.P1);
            AssertFightersEqual(a.P2, b.P2);
            AssertProjectilesEqual(a.P1Projectile, b.P1Projectile, "P1Proj");
            AssertProjectilesEqual(a.P2Projectile, b.P2Projectile, "P2Proj");
        }

        public static void CopyMatchState(MatchState src, MatchState dst)
        {
            dst.Tick = src.Tick;
            dst.P1 = src.P1;
            dst.P2 = src.P2;
            dst.P1InputHistory = src.P1InputHistory.Clone();
            dst.P2InputHistory = src.P2InputHistory.Clone();
            dst.HitstopTicks = src.HitstopTicks;
            dst.SuperFreezeTicks = src.SuperFreezeTicks;
            dst.SuperFreezeCaster = src.SuperFreezeCaster;
            dst.P1Projectile = src.P1Projectile;
            dst.P2Projectile = src.P2Projectile;
            dst.Phase = src.Phase;
            dst.RoundNumber = src.RoundNumber;
            dst.P1RoundWins = src.P1RoundWins;
            dst.P2RoundWins = src.P2RoundWins;
            dst.TimerTicks = src.TimerTicks;
            dst.PhaseTick = src.PhaseTick;
            dst.IsRoundOver = src.IsRoundOver;
            dst.RoundWinner = src.RoundWinner;
            dst.MatchWinner = src.MatchWinner;
            dst.TrainingFreeTicks = src.TrainingFreeTicks;
        }
    }
}
