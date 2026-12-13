using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class SuperTests
    {

        // Test 12
        [Test]
        public void Super_Requires1000Meter_Freezes40TicksEverythingStatic_HitsAt2500Deals2500AndKnocksDown()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

            // 1. 999 nộ bấm I: không ra.
            Match lowMeter = TestMatchHelpers.CreateTrainingMatch(moves);
            FighterState p1Low = new FighterState(0, 0, true);
            p1Low.Meter = 999;
            lowMeter.State.P1 = p1Low;
            lowMeter.Tick(new FrameInput(InputButtons.Super), default);
            Assert.That(lowMeter.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(lowMeter.State.P1.Meter, Is.EqualTo(999));
            Assert.That(lowMeter.State.SuperFreezeTicks, Is.EqualTo(0));

            // 2. 1000 nộ trong Versus với quả chưởng đang bay: dừng 40 tick, mọi thứ đứng yên, rồi tia trúng ở 2500.
            Match match = TestMatchHelpers.CreateVersusMatch(moves);
            TestMatchHelpers.AdvanceThroughIntro(match);
            FighterState p1 = new FighterState(0, 0, true);
            p1.Meter = 1000;
            match.State.P1 = p1;
            match.State.P2 = new FighterState(2500, 0, false);

            // Đặt sẵn 1 quả chưởng của P2 đang bay để kiểm tra quả chưởng đứng yên trong 40 tick freeze.
            match.State.P2Projectile = new ProjectileState
            {
                Active = true,
                X = 1800,
                Y = 900,
                Width = 400,
                Height = 400,
                Speed = 90,
                FacingRight = false,
                Move = moves.Projectile,
                SpawnTick = -1
            };

            int timerBefore = match.State.TimerTicks;
            match.Tick(new FrameInput(InputButtons.Super), new FrameInput(InputButtons.Left));

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Super));
            Assert.That(match.State.P1.ActionTick, Is.EqualTo(1));
            Assert.That(match.State.P1.Meter, Is.EqualTo(0));
            Assert.That(match.State.SuperFreezeTicks, Is.EqualTo(40));

            int frozenP1X = match.State.P1.X;
            int frozenP2X = match.State.P2.X;
            int frozenProjX = match.State.P2Projectile.X;
            int frozenTimer = match.State.TimerTicks;
            Assert.That(frozenTimer, Is.EqualTo(timerBefore));

            // 40 tick dừng: vị trí, đồng hồ, quả chưởng hoàn toàn không đổi.
            for (int f = 1; f <= 40; f++)
            {
                match.Tick(new FrameInput(InputButtons.Right), new FrameInput(InputButtons.Left));
                Assert.That(match.State.P1.X, Is.EqualTo(frozenP1X), $"Freeze tick {f}");
                Assert.That(match.State.P2.X, Is.EqualTo(frozenP2X), $"Freeze tick {f}");
                Assert.That(match.State.P2Projectile.X, Is.EqualTo(frozenProjX), $"Freeze tick {f}");
                Assert.That(match.State.TimerTicks, Is.EqualTo(frozenTimer), $"Freeze tick {f}");
            }

            Assert.That(match.State.SuperFreezeTicks, Is.EqualTo(0));

            // Hết dừng: chạy tiếp tick 2, 3, 4 -> tia [300..3000] trúng P2 ở 2500.
            match.Tick(default, default);
            Assert.That(match.State.P1.ActionTick, Is.EqualTo(2));
            match.Tick(default, default);
            Assert.That(match.State.P1.ActionTick, Is.EqualTo(3));
            match.Tick(default, default);
            Assert.That(match.State.P1.ActionTick, Is.EqualTo(4));

            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 2500));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
        }

        // Test 13
        [Test]
        public void Super_InvulnerableTicks1To8_OpponentAttackOverlappingDoesNotHit()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match match = TestMatchHelpers.CreateTrainingMatch(moves);
            FighterState p1 = new FighterState(0, 0, true);
            p1.Meter = 1000;
            match.State.P1 = p1;
            match.State.P2 = new FighterState(600, 0, false);

            match.Tick(new FrameInput(InputButtons.Super), default);
            for (int f = 0; f < 40; f++) match.Tick(default, default);

            // Chạy tick 2..8 của Super; P2 ra Nhẹ ở tick 2 (active tick 5..7) và tick 5 (active tick 8).
            for (int superTick = 2; superTick <= 8; superTick++)
            {
                FighterState curP1 = match.State.P1;
                curP1.HasHitCurrentMove = true; // không đánh P2 để kiểm tra riêng bất tử
                match.State.P1 = curP1;

                FrameInput p2In = superTick == 2 ? new FrameInput(InputButtons.Light) : default;
                match.Tick(default, p2In);
                Assert.That(HitResolver.GetHurtbox(match.State.P1), Is.Null, $"Super tick {superTick}");
                Assert.That(match.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth), $"Super tick {superTick}");
            }

            // Tick 9 trở đi: hết bất tử -> có hurtbox trở lại.
            match.Tick(default, default);
            Assert.That(HitResolver.GetHurtbox(match.State.P1).HasValue, Is.True);
        }

        // Test 14
        [Test]
        public void ProjectileToSuperCancel_CloseRange_Combo2Damage3100_AndSuperAs8thHitDeals1250Floor50Percent()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

            // 1. Chưởng gần -> hủy sang Tuyệt kỹ: 2 hit, 600 + 2500 = 3100.
            Match match = TestMatchHelpers.CreateTrainingMatch(moves);
            FighterState p1 = new FighterState(0, 0, true);
            p1.Meter = 1000;
            match.State.P1 = p1;
            match.State.P2 = new FighterState(600, 0, false);

            match.Tick(new FrameInput(InputButtons.Special), default);
            for (int i = 0; i < 11; i++) match.Tick(default, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(600));
            Assert.That(match.State.HitstopTicks, Is.EqualTo(8));

            // Bấm I trong hitstop để hủy Chưởng sang Tuyệt kỹ.
            for (int h = 1; h <= 8; h++)
            {
                match.Tick(h == 3 ? new FrameInput(InputButtons.Super) : default, default);
            }

            // Tick đầu sau hitstop: hủy sang Super và vào 40 tick SuperFreeze.
            match.Tick(default, default);
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Super));
            Assert.That(match.State.SuperFreezeTicks, Is.EqualTo(40));

            for (int f = 0; f < 40; f++) match.Tick(default, default);
            for (int t = 2; t <= 4; t++) match.Tick(default, default);

            Assert.That(match.State.P2.ComboCount, Is.EqualTo(2));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(3100));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 3100));

            // 2. Tuyệt kỹ là đòn thứ 8 trong combo -> sàn 50% = 1250.
            Match eighthMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            FighterState ep1 = new FighterState(0, 0, true);
            ep1.Meter = 1000;
            eighthMatch.State.P1 = ep1;

            FighterState ep2 = new FighterState(600, 0, false);
            ep2.Action = FighterAction.Hitstun;
            ep2.ActionTick = 1;
            ep2.HitstunDuration = 30;
            ep2.ComboCount = 7;
            ep2.ComboDamage = 2000;
            eighthMatch.State.P2 = ep2;

            eighthMatch.Tick(new FrameInput(InputButtons.Super), default);
            for (int f = 0; f < 40; f++) eighthMatch.Tick(default, default);
            for (int t = 2; t <= 4; t++) eighthMatch.Tick(default, default);

            Assert.That(eighthMatch.State.P2.ComboCount, Is.EqualTo(8));
            Assert.That(eighthMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 1250));
            Assert.That(eighthMatch.State.P2.ComboDamage, Is.EqualTo(2000 + 1250));
        }

        private static void SetFullMeter(Match match)
        {
            FighterState p1 = match.State.P1;
            FighterState p2 = match.State.P2;
            p1.Meter = CombatConfig.MaxMeter;
            p2.Meter = CombatConfig.MaxMeter;
            match.State.P1 = p1;
            match.State.P2 = p2;
        }

    }
}
