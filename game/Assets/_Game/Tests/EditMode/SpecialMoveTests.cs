using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class SpecialMoveTests
    {

        // Test 1
        [Test]
        public void Projectile_SpawnsTick12AtXPlus500_Moves90PerTick_HitsAt3000Deals600AndDisappears()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match match = TestMatchHelpers.CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(3000, 0, false);

            match.Tick(new FrameInput(InputButtons.Special), default);
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Projectile));

            for (int tick = 2; tick <= 11; tick++)
            {
                match.Tick(default, default);
                Assert.That(match.State.P1Projectile.Active, Is.False, $"Tick {tick}");
            }

            // Tick 12: xuất hiện đúng tại X + 500.
            match.Tick(default, default);
            Assert.That(match.State.P1Projectile.Active, Is.True);
            Assert.That(match.State.P1Projectile.X, Is.EqualTo(500));

            // Tick 13..15: bay đúng 90/tick.
            match.Tick(default, default);
            Assert.That(match.State.P1Projectile.X, Is.EqualTo(590));
            match.Tick(default, default);
            Assert.That(match.State.P1Projectile.X, Is.EqualTo(680));

            // Tiếp tục cho đến khi trúng đối thủ ở X = 3000.
            bool hit = false;
            for (int i = 0; i < 40; i++)
            {
                match.Tick(default, default);
                if (TestMatchHelpers.HasEvent(match, CombatEventType.Hit))
                {
                    hit = true;
                    break;
                }
            }

            Assert.That(hit, Is.True);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 600));
            Assert.That(match.State.P1Projectile.Active, Is.False);
        }

        // Test 2
        [Test]
        public void Projectile_OnePerFighter_BlockedWhileOldActive_AllowedAfterDisappears()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match match = TestMatchHelpers.CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(-5000, 0, true);
            match.State.P2 = new FighterState(5000, 0, false);

            match.Tick(new FrameInput(InputButtons.Special), default);
            // Chạy hết 44 tick của chiêu Chưởng -> P1 về Standing, quả vẫn còn bay trên sàn!
            for (int tick = 2; tick <= 45; tick++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(match.State.P1Projectile.Active, Is.True);

            // Bấm U khi quả cũ còn bay: không ra chiêu nào!
            match.Tick(new FrameInput(InputButtons.Special), default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(match.State.P1.CurrentMove, Is.Null);

            // Chờ quả cũ chạm P2 hoặc biến mất.
            for (int i = 0; i < 120 && match.State.P1Projectile.Active; i++)
            {
                match.Tick(default, default);
            }

            Assert.That(match.State.P1Projectile.Active, Is.False);
            for (int i = 0; i < 15; i++) match.Tick(default, default); // hết hitstop nếu trúng

            // Quả cũ mất rồi thì bấm U lại ra Chưởng bình thường.
            match.Tick(new FrameInput(InputButtons.Special), default);
            Assert.That(match.State.P1.Action, Is.EqualTo(FighterAction.Attacking));
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Projectile));
        }

        // Test 3
        [Test]
        public void Projectile_ClashCancelsBothZeroDamage_LeavesStagePast7500Disappears()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

            // 1. Hai quả chạm nhau -> cùng mất, không ai mất máu.
            Match clashMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            clashMatch.State.P1 = new FighterState(-2000, 0, true);
            clashMatch.State.P2 = new FighterState(2000, 0, false);

            FrameInput sp = new FrameInput(InputButtons.Special);
            clashMatch.Tick(sp, sp);
            bool clashed = false;
            for (int i = 0; i < 60; i++)
            {
                clashMatch.Tick(default, default);
                if (TestMatchHelpers.HasEvent(clashMatch, CombatEventType.ProjectileClash))
                {
                    clashed = true;
                    break;
                }
            }

            Assert.That(clashed, Is.True);
            Assert.That(clashMatch.State.P1Projectile.Active, Is.False);
            Assert.That(clashMatch.State.P2Projectile.Active, Is.False);
            Assert.That(clashMatch.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(clashMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));

            // 2. Quả bay qua +7500 thì biến mất.
            Match edgeMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            edgeMatch.State.P1 = new FighterState(5000, 0, true);
            edgeMatch.State.P2 = new FighterState(-2000, 0, false);

            edgeMatch.Tick(sp, default);
            for (int i = 0; i < 11; i++) edgeMatch.Tick(default, default);
            Assert.That(edgeMatch.State.P1Projectile.Active, Is.True);
            Assert.That(edgeMatch.State.P1Projectile.X, Is.EqualTo(5500));

            bool vanished = false;
            for (int i = 0; i < 40; i++)
            {
                edgeMatch.Tick(default, default);
                if (!edgeMatch.State.P1Projectile.Active)
                {
                    vanished = true;
                    break;
                }
            }

            Assert.That(vanished, Is.True);
            Assert.That(edgeMatch.State.P1Projectile.X, Is.GreaterThan(MoveConfig.StageMaxX));
        }

        // Test 4
        [Test]
        public void ProjectileBlocked_EmitsBlockedZeroDamage_AwardsMeterPlus20Plus40ToShooterAndPlus20ToDefender()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match match = TestMatchHelpers.CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(2000, 0, false);

            FrameInput p2Guard = new FrameInput(InputButtons.Right | InputButtons.Down);
            match.Tick(new FrameInput(InputButtons.Special), p2Guard);
            Assert.That(match.State.P1.Meter, Is.EqualTo(20));

            bool blocked = false;
            for (int i = 0; i < 40; i++)
            {
                match.Tick(default, p2Guard);
                if (TestMatchHelpers.HasEvent(match, CombatEventType.Blocked))
                {
                    blocked = true;
                    break;
                }
            }

            Assert.That(blocked, Is.True);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P1.Meter, Is.EqualTo(60)); // +20 ra chiêu + 40 bị đỡ
            Assert.That(match.State.P2.Meter, Is.EqualTo(20));
        }

        // Test 5
        [Test]
        public void Projectile_CasterHitAfterSpawn_ProjectileKeepsFlyingAndHits()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();
            Match match = TestMatchHelpers.CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(2500, 0, false);

            match.Tick(new FrameInput(InputButtons.Special), default);
            for (int i = 0; i < 11; i++) match.Tick(default, default);
            Assert.That(match.State.P1Projectile.Active, Is.True);

            // Cho P1 bị đánh (đang ở trạng thái Hitstun sau khi quả đã xuất hiện).
            FighterState p1Hit = match.State.P1;
            p1Hit.Action = FighterAction.Hitstun;
            p1Hit.ActionTick = 1;
            p1Hit.HitstunDuration = 20;
            p1Hit.CurrentMove = null;
            p1Hit.CurrentMoveKind = MoveKind.None;
            match.State.P1 = p1Hit;

            bool projectileHit = false;
            for (int i = 0; i < 40; i++)
            {
                match.Tick(default, default);
                if (TestMatchHelpers.HasEvent(match, CombatEventType.Hit))
                {
                    projectileHit = true;
                    break;
                }
            }

            Assert.That(projectileHit, Is.True);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 600));
            Assert.That(match.State.P1Projectile.Active, Is.False);
        }

        // Test 6
        [Test]
        public void Rush_WhiffTravelsExact1500_OnBlockMinus9_OnHitKnocksDown()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

            // 1. Đánh trượt: lướt đúng 1500 (từ tick 3 đến tick 17 = 15 tick * 100).
            Match whiffMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            whiffMatch.State.P1 = new FighterState(-2000, 0, true);
            whiffMatch.State.P2 = new FighterState(3000, 0, false);
            int startX = whiffMatch.State.P1.X;

            whiffMatch.Tick(new FrameInput(InputButtons.Right | InputButtons.Special), default);
            Assert.That(whiffMatch.State.P1.CurrentMove, Is.SameAs(moves.Rush));
            for (int i = 0; i < 45; i++) whiffMatch.Tick(default, default);

            Assert.That(whiffMatch.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(whiffMatch.State.P1.X - startX, Is.EqualTo(1500));

            // 2. Bị đỡ: lợi thế đúng -9.
            Match blockMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            blockMatch.State.P1 = new FighterState(0, 0, true);
            blockMatch.State.P2 = new FighterState(1800, 0, false);
            FrameAdvantageTracker tracker = new FrameAdvantageTracker();
            FrameInput p2Guard = new FrameInput(InputButtons.Right | InputButtons.Down);

            for (int tick = 1; tick <= 80; tick++)
            {
                FrameInput p1In = tick == 1 ? new FrameInput(InputButtons.Right | InputButtons.Special) : default;
                blockMatch.Tick(p1In, p2Guard);
                tracker.Observe(blockMatch.State, blockMatch.Events);
                if (tracker.Latest.HasValue) break;
            }

            Assert.That(tracker.Latest.HasValue, Is.True);
            Assert.That(tracker.Latest.Kind, Is.EqualTo(ContactKind.Block));
            Assert.That(tracker.Latest.Advantage, Is.EqualTo(-9));

            // 3. Trúng: đối thủ ngã và mất 800.
            Match hitMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            hitMatch.State.P1 = new FighterState(0, 0, true);
            hitMatch.State.P2 = new FighterState(1800, 0, false);

            hitMatch.Tick(new FrameInput(InputButtons.Right | InputButtons.Special), default);
            for (int i = 0; i < 15; i++) hitMatch.Tick(default, default);

            Assert.That(hitMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 800));
            Assert.That(hitMatch.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
        }

        // Test 7
        [Test]
        public void AntiAir_InvulnerableTicks1To6AgainstStrikeAndThrow_VulnerableTick7_AirTargetEntersAirHitstun()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

            // 1. Đòn Nhẹ đè lên ở tick 1..6 không trúng; tick 7 trúng.
            Match invulnMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            invulnMatch.State.P1 = new FighterState(0, 0, true);
            invulnMatch.State.P2 = new FighterState(600, 0, false);

            // P1 bắt đầu Chống nhảy ở tick 1 (bất tử tick 1..6), P2 bắt đầu Nhẹ ở tick 1 (active tick 4..6).
            invulnMatch.Tick(new FrameInput(InputButtons.Down | InputButtons.Special), new FrameInput(InputButtons.Light));
            Assert.That(invulnMatch.State.P1.CurrentMove, Is.SameAs(moves.AntiAir));

            for (int tick = 2; tick <= 6; tick++)
            {
                Assert.That(HitResolver.GetHurtbox(invulnMatch.State.P1), Is.Null, $"Before tick {tick}");
                // Cho P2 có hitbox đè lên P1 ở tick 4..6, không cho P1 đánh ngược lại để kiểm tra riêng bất tử.
                FighterState p1 = invulnMatch.State.P1;
                p1.HasHitCurrentMove = true;
                invulnMatch.State.P1 = p1;

                invulnMatch.Tick(default, default);
                Assert.That(invulnMatch.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth), $"Invuln tick {tick}");
            }

            // Tick 7 trở đi: có hurtbox trở lại -> đòn Nhẹ của P2 trúng được.
            Match vulnMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            vulnMatch.State.P1 = new FighterState(0, 0, true);
            vulnMatch.State.P2 = new FighterState(600, 0, false);

            vulnMatch.Tick(new FrameInput(InputButtons.Down | InputButtons.Special), default);
            for (int tick = 2; tick <= 7; tick++)
            {
                FighterState p1 = vulnMatch.State.P1;
                p1.HasHitCurrentMove = true;
                vulnMatch.State.P1 = p1;

                // P2 bấm Nhẹ ở tick 4 -> active đúng tick 7!
                FrameInput p2In = tick == 4 ? new FrameInput(InputButtons.Light) : default;
                vulnMatch.Tick(default, p2In);
            }

            Assert.That(vulnMatch.State.P1.Health, Is.EqualTo(CombatConfig.MaxHealth - 300));
            Assert.That(vulnMatch.State.P1.Action, Is.EqualTo(FighterAction.Hitstun));

            // 2. Ném ở tick 1..6 không bắt được.
            Match throwMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            throwMatch.State.P1 = new FighterState(0, 0, true);
            throwMatch.State.P2 = new FighterState(600, 0, false);

            throwMatch.Tick(default, new FrameInput(InputButtons.Light | InputButtons.Medium)); // Throw tick 1 (active tick 5)
            throwMatch.Tick(new FrameInput(InputButtons.Down | InputButtons.Special), default); // AntiAir tick 1 at tick 2 -> tick 4 at throw tick 5
            for (int tick = 3; tick <= 6; tick++)
            {
                FighterState p1 = throwMatch.State.P1;
                p1.HasHitCurrentMove = true;
                throwMatch.State.P1 = p1;
                throwMatch.Tick(default, default);
                Assert.That(TestMatchHelpers.HasEvent(throwMatch, CombatEventType.ThrowGrab), Is.False, $"Tick {tick}");
            }

            Assert.That(throwMatch.State.P1.Action, Is.EqualTo(FighterAction.Attacking));

            // 3. Trúng đối thủ trên không -> AirHitstun.
            Match airHitMatch = TestMatchHelpers.CreateTrainingMatch(moves);
            airHitMatch.State.P1 = new FighterState(0, 0, true);
            FighterState p2Air = new FighterState(400, 900, false);
            p2Air.Action = FighterAction.Airborne;
            p2Air.ActionTick = 10;
            p2Air.VelY = 0;
            airHitMatch.State.P2 = p2Air;

            airHitMatch.Tick(new FrameInput(InputButtons.Down | InputButtons.Special), default);
            for (int i = 0; i < 3; i++) airHitMatch.Tick(default, default);

            Assert.That(airHitMatch.State.P2.Action, Is.EqualTo(FighterAction.AirHitstun));
            Assert.That(airHitMatch.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 1000));
        }

        // Test 8
        [Test]
        public void SpecialDirections_DownBackAndDownForwardGiveAntiAir_BackGivesProjectile_ForwardGivesRush()
        {
            MoveSet moves = TestMatchHelpers.CreateFull13MoveSet();

            Assert.That(StartSpecialAndGetMove(moves, InputButtons.Down | InputButtons.Left | InputButtons.Special), Is.SameAs(moves.AntiAir));
            Assert.That(StartSpecialAndGetMove(moves, InputButtons.Down | InputButtons.Right | InputButtons.Special), Is.SameAs(moves.AntiAir));
            Assert.That(StartSpecialAndGetMove(moves, InputButtons.Left | InputButtons.Special), Is.SameAs(moves.Projectile));
            Assert.That(StartSpecialAndGetMove(moves, InputButtons.Right | InputButtons.Special), Is.SameAs(moves.Rush));
        }

        private static MoveData StartSpecialAndGetMove(MoveSet moves, InputButtons buttons)
        {
            Match match = TestMatchHelpers.CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(2000, 0, false);
            match.Tick(new FrameInput(buttons), default);
            return match.State.P1.CurrentMove;
        }

    }
}
