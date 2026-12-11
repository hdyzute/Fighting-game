using System;
using GamePK.Combat;
using NUnit.Framework;

namespace GamePK.Tests.EditMode
{
    public sealed class SpecialAndMeterTests
    {
        private static MoveSet CreateFull13MoveSet()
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
                hitLevel: HitLevel.Mid, blockstun: 17, blockHitstop: 9, blockPushback: 1000);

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
                hitLevel: HitLevel.Low, blockstun: 18, blockHitstop: 9, blockPushback: 1000,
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
                hitLevel: HitLevel.Mid, blockstun: 16, blockHitstop: 9, blockPushback: 800,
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

        private static Match CreateTrainingMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? CreateFull13MoveSet();
            return new Match(m, m, MatchRules.Training);
        }

        private static Match CreateVersusMatch(MoveSet moves = null)
        {
            MoveSet m = moves ?? CreateFull13MoveSet();
            return new Match(m, m, MatchRules.Versus);
        }

        private static void AdvanceThroughIntro(Match match)
        {
            for (int i = 0; i < match.Rules.IntroTicks; i++)
            {
                match.Tick(default, default);
            }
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

        // Test 1
        [Test]
        public void Projectile_SpawnsTick12AtXPlus500_Moves90PerTick_HitsAt3000Deals600AndDisappears()
        {
            MoveSet moves = CreateFull13MoveSet();
            Match match = CreateTrainingMatch(moves);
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
                if (HasEvent(match, CombatEventType.Hit))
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
            MoveSet moves = CreateFull13MoveSet();
            Match match = CreateTrainingMatch(moves);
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
            MoveSet moves = CreateFull13MoveSet();

            // 1. Hai quả chạm nhau -> cùng mất, không ai mất máu.
            Match clashMatch = CreateTrainingMatch(moves);
            clashMatch.State.P1 = new FighterState(-2000, 0, true);
            clashMatch.State.P2 = new FighterState(2000, 0, false);

            FrameInput sp = new FrameInput(InputButtons.Special);
            clashMatch.Tick(sp, sp);
            bool clashed = false;
            for (int i = 0; i < 60; i++)
            {
                clashMatch.Tick(default, default);
                if (HasEvent(clashMatch, CombatEventType.ProjectileClash))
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
            Match edgeMatch = CreateTrainingMatch(moves);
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
            MoveSet moves = CreateFull13MoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(2000, 0, false);

            FrameInput p2Guard = new FrameInput(InputButtons.Right | InputButtons.Down);
            match.Tick(new FrameInput(InputButtons.Special), p2Guard);
            Assert.That(match.State.P1.Meter, Is.EqualTo(20));

            bool blocked = false;
            for (int i = 0; i < 40; i++)
            {
                match.Tick(default, p2Guard);
                if (HasEvent(match, CombatEventType.Blocked))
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
            MoveSet moves = CreateFull13MoveSet();
            Match match = CreateTrainingMatch(moves);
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
                if (HasEvent(match, CombatEventType.Hit))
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
            MoveSet moves = CreateFull13MoveSet();

            // 1. Đánh trượt: lướt đúng 1500 (từ tick 3 đến tick 17 = 15 tick * 100).
            Match whiffMatch = CreateTrainingMatch(moves);
            whiffMatch.State.P1 = new FighterState(-2000, 0, true);
            whiffMatch.State.P2 = new FighterState(3000, 0, false);
            int startX = whiffMatch.State.P1.X;

            whiffMatch.Tick(new FrameInput(InputButtons.Right | InputButtons.Special), default);
            Assert.That(whiffMatch.State.P1.CurrentMove, Is.SameAs(moves.Rush));
            for (int i = 0; i < 45; i++) whiffMatch.Tick(default, default);

            Assert.That(whiffMatch.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(whiffMatch.State.P1.X - startX, Is.EqualTo(1500));

            // 2. Bị đỡ: lợi thế đúng -9.
            Match blockMatch = CreateTrainingMatch(moves);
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
            Match hitMatch = CreateTrainingMatch(moves);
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
            MoveSet moves = CreateFull13MoveSet();

            // 1. Đòn Nhẹ đè lên ở tick 1..6 không trúng; tick 7 trúng.
            Match invulnMatch = CreateTrainingMatch(moves);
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
            Match vulnMatch = CreateTrainingMatch(moves);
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
            Match throwMatch = CreateTrainingMatch(moves);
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
                Assert.That(HasEvent(throwMatch, CombatEventType.ThrowGrab), Is.False, $"Tick {tick}");
            }

            Assert.That(throwMatch.State.P1.Action, Is.EqualTo(FighterAction.Attacking));

            // 3. Trúng đối thủ trên không -> AirHitstun.
            Match airHitMatch = CreateTrainingMatch(moves);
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
            MoveSet moves = CreateFull13MoveSet();

            Assert.That(StartSpecialAndGetMove(moves, InputButtons.Down | InputButtons.Left | InputButtons.Special), Is.SameAs(moves.AntiAir));
            Assert.That(StartSpecialAndGetMove(moves, InputButtons.Down | InputButtons.Right | InputButtons.Special), Is.SameAs(moves.AntiAir));
            Assert.That(StartSpecialAndGetMove(moves, InputButtons.Left | InputButtons.Special), Is.SameAs(moves.Projectile));
            Assert.That(StartSpecialAndGetMove(moves, InputButtons.Right | InputButtons.Special), Is.SameAs(moves.Rush));
        }

        // Test 9
        [Test]
        public void FullCombo_At600_LightMediumHeavyRush_All4Hit_ComboCount4_Damage2180_Knockdown()
        {
            MoveSet moves = CreateFull13MoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            // 1. Nhẹ (300).
            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(1));

            // 2. Hủy -> Vừa (600).
            for (int h = 1; h <= 7; h++) match.Tick(h == 2 ? new FrameInput(InputButtons.Medium) : default, default);
            for (int i = 1; i <= 7; i++) match.Tick(default, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(2));

            // 3. Hủy -> Mạnh (720).
            for (int h = 1; h <= 9; h++) match.Tick(h == 2 ? new FrameInput(InputButtons.Heavy) : default, default);
            for (int i = 1; i <= 11; i++) match.Tick(default, default);
            Assert.That(match.State.P2.ComboCount, Is.EqualTo(3));

            // 4. Hủy -> Lao tới (tiến + U, 800 * 70% = 560, ngã).
            FrameInput holdForward = new FrameInput(InputButtons.Right);
            for (int h = 1; h <= 11; h++)
            {
                match.Tick(h == 2 ? new FrameInput(InputButtons.Right | InputButtons.Special) : holdForward, default);
            }

            match.Tick(holdForward, default);
            Assert.That(match.State.P1.CurrentMove, Is.SameAs(moves.Rush));

            for (int i = 2; i <= 14; i++) match.Tick(default, default);

            Assert.That(match.State.P2.ComboCount, Is.EqualTo(4));
            Assert.That(match.State.P2.ComboDamage, Is.EqualTo(2180));
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth - 2180));
            Assert.That(match.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
        }

        // Test 10
        [Test]
        public void NonCancelableMoves_WhiffLight_CrouchHeavy_AirMedium_Rush_AllRejectSpecialCancel()
        {
            MoveSet moves = CreateFull13MoveSet();

            // 1. Nhẹ trượt rồi U -> không hủy.
            Match whiff = CreateTrainingMatch(moves);
            whiff.State.P1 = new FighterState(0, 0, true);
            whiff.State.P2 = new FighterState(3000, 0, false);
            whiff.Tick(new FrameInput(InputButtons.Light), default);
            for (int tick = 2; tick <= 13; tick++)
            {
                whiff.Tick(tick == 7 ? new FrameInput(InputButtons.Special) : default, default);
                Assert.That(whiff.State.P1.CurrentMove, Is.SameAs(moves.Light));
            }

            // 2. Ngồi Mạnh trúng rồi U -> không hủy.
            Match sweep = CreateTrainingMatch(moves);
            sweep.State.P1 = new FighterState(0, 0, true);
            sweep.State.P2 = new FighterState(600, 0, false);
            sweep.Tick(new FrameInput(InputButtons.Down | InputButtons.Heavy), default);
            for (int i = 0; i < 9; i++) sweep.Tick(new FrameInput(InputButtons.Down), default);
            for (int h = 1; h <= 11; h++) sweep.Tick(h == 2 ? new FrameInput(InputButtons.Special) : default, default);
            sweep.Tick(default, default);
            Assert.That(sweep.State.P1.CurrentMove, Is.SameAs(moves.CrouchHeavy));

            // 3. Không Vừa trúng rồi U -> không hủy.
            Match air = CreateTrainingMatch(moves);
            FighterState p1Air = new FighterState(0, 600, true);
            p1Air.Action = FighterAction.Attacking;
            p1Air.ActionTick = moves.AirMedium.ActiveStartTick - 1;
            p1Air.CurrentMove = moves.AirMedium;
            p1Air.CurrentMoveStrength = AttackStrength.Medium;
            p1Air.CurrentAttackStance = AttackStance.Airborne;
            p1Air.CurrentMoveKind = MoveKind.Normal;
            p1Air.HasUsedAirAttack = true;
            p1Air.VelY = 0;
            air.State.P1 = p1Air;
            air.State.P2 = new FighterState(500, 0, false);
            air.Tick(default, default);
            for (int h = 1; h <= 9; h++) air.Tick(h == 2 ? new FrameInput(InputButtons.Special) : default, default);
            air.Tick(default, default);
            Assert.That(air.State.P1.CurrentMove, Is.SameAs(moves.AirMedium));

            // 4. Lao tới trúng rồi U -> không hủy sang đặc biệt khác.
            Match rush = CreateTrainingMatch(moves);
            rush.State.P1 = new FighterState(0, 0, true);
            rush.State.P2 = new FighterState(1800, 0, false);
            rush.Tick(new FrameInput(InputButtons.Right | InputButtons.Special), default);
            for (int i = 0; i < 13; i++) rush.Tick(default, default);
            Assert.That(rush.State.P2.Action, Is.EqualTo(FighterAction.KnockedDown));
            for (int h = 1; h <= 11; h++) rush.Tick(h == 2 ? new FrameInput(InputButtons.Special) : default, default);
            rush.Tick(default, default);
            Assert.That(rush.State.P1.CurrentMove, Is.SameAs(moves.Rush));
        }

        // Test 11
        [Test]
        public void Meter_NormalHit50And25_Block25And12_CapsAt1000_PersistsToRound2_ResetsOnRematch()
        {
            MoveSet moves = CreateFull13MoveSet();

            // 1. Nhẹ trúng: +50 / +25.
            Match hitMatch = CreateTrainingMatch(moves);
            hitMatch.State.P1 = new FighterState(0, 0, true);
            hitMatch.State.P2 = new FighterState(600, 0, false);
            hitMatch.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) hitMatch.Tick(default, default);
            Assert.That(hitMatch.State.P1.Meter, Is.EqualTo(50));
            Assert.That(hitMatch.State.P2.Meter, Is.EqualTo(25));

            // 2. Nhẹ bị đỡ: +25 / +12.
            Match blockMatch = CreateTrainingMatch(moves);
            blockMatch.State.P1 = new FighterState(0, 0, true);
            blockMatch.State.P2 = new FighterState(600, 0, false);
            FrameInput guard = new FrameInput(InputButtons.Right | InputButtons.Down);
            blockMatch.Tick(new FrameInput(InputButtons.Light), guard);
            for (int i = 0; i < 3; i++) blockMatch.Tick(default, guard);
            Assert.That(blockMatch.State.P1.Meter, Is.EqualTo(25));
            Assert.That(blockMatch.State.P2.Meter, Is.EqualTo(12));

            // 3. Không vượt 1000.
            FighterState nearCap = hitMatch.State.P1;
            nearCap.Meter = 980;
            MeterSystem.AddMeter(ref nearCap, 50);
            Assert.That(nearCap.Meter, Is.EqualTo(1000));

            // 4. Giữ sang hiệp 2, về 0 khi đấu lại (rematch).
            Match versus = CreateVersusMatch(moves);
            AdvanceThroughIntro(versus);
            FighterState vp1 = versus.State.P1;
            FighterState vp2 = versus.State.P2;
            vp1.Meter = 450;
            vp2.Meter = 300;
            vp2.Health = 5000;
            versus.State.P1 = vp1;
            versus.State.P2 = vp2;

            // Kết thúc hiệp 1 (P1 thắng).
            versus.State.TimerTicks = 1;
            versus.Tick(default, default);
            for (int i = 0; i < 120; i++) versus.Tick(default, default);

            Assert.That(versus.State.RoundNumber, Is.EqualTo(2));
            Assert.That(versus.State.P1.Meter, Is.EqualTo(450));
            Assert.That(versus.State.P2.Meter, Is.EqualTo(300));

            // Kết thúc hiệp 2 -> MatchEnd -> Rematch -> nộ về 0.
            AdvanceThroughIntro(versus);
            vp2 = versus.State.P2;
            vp2.Health = 4000;
            versus.State.P2 = vp2;
            versus.State.TimerTicks = 1;
            versus.Tick(default, default);
            for (int i = 0; i < 120; i++) versus.Tick(default, default);
            Assert.That(versus.State.Phase, Is.EqualTo(MatchPhase.MatchEnd));

            for (int i = 0; i < 65; i++) versus.Tick(default, default);
            versus.Tick(new FrameInput(InputButtons.Light), default);
            Assert.That(versus.State.Phase, Is.EqualTo(MatchPhase.Intro));
            Assert.That(versus.State.RoundNumber, Is.EqualTo(1));
            Assert.That(versus.State.P1.Meter, Is.EqualTo(0));
            Assert.That(versus.State.P2.Meter, Is.EqualTo(0));
        }

        // Test 12
        [Test]
        public void Super_Requires1000Meter_Freezes40TicksEverythingStatic_HitsAt2500Deals2500AndKnocksDown()
        {
            MoveSet moves = CreateFull13MoveSet();

            // 1. 999 nộ bấm I: không ra.
            Match lowMeter = CreateTrainingMatch(moves);
            FighterState p1Low = new FighterState(0, 0, true);
            p1Low.Meter = 999;
            lowMeter.State.P1 = p1Low;
            lowMeter.Tick(new FrameInput(InputButtons.Super), default);
            Assert.That(lowMeter.State.P1.Action, Is.EqualTo(FighterAction.Standing));
            Assert.That(lowMeter.State.P1.Meter, Is.EqualTo(999));
            Assert.That(lowMeter.State.SuperFreezeTicks, Is.EqualTo(0));

            // 2. 1000 nộ trong Versus với quả chưởng đang bay: dừng 40 tick, mọi thứ đứng yên, rồi tia trúng ở 2500.
            Match match = CreateVersusMatch(moves);
            AdvanceThroughIntro(match);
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
            MoveSet moves = CreateFull13MoveSet();
            Match match = CreateTrainingMatch(moves);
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
            MoveSet moves = CreateFull13MoveSet();

            // 1. Chưởng gần -> hủy sang Tuyệt kỹ: 2 hit, 600 + 2500 = 3100.
            Match match = CreateTrainingMatch(moves);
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
            Match eighthMatch = CreateTrainingMatch(moves);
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

        // Test 15
        [Test]
        public void TrainingRegen_RestoresHealthAndFillsMeterTo1000Together()
        {
            MoveSet moves = CreateFull13MoveSet();
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(600, 0, false);

            match.Tick(new FrameInput(InputButtons.Light), default);
            for (int i = 0; i < 3; i++) match.Tick(default, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(9700));
            Assert.That(match.State.P1.Meter, Is.EqualTo(50));

            for (int i = 0; i < 40 && !(match.State.HitstopTicks == 0 && match.State.P1.Action == FighterAction.Standing && match.State.P2.Action == FighterAction.Standing); i++)
            {
                match.Tick(default, default);
            }

            for (int t = 1; t <= 59; t++) match.Tick(default, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(9700));
            Assert.That(match.State.P1.Meter, Is.LessThan(1000));

            match.Tick(default, default);
            Assert.That(match.State.P2.Health, Is.EqualTo(CombatConfig.MaxHealth));
            Assert.That(match.State.P1.Meter, Is.EqualTo(CombatConfig.MaxMeter));
            Assert.That(match.State.P2.Meter, Is.EqualTo(CombatConfig.MaxMeter));
        }

        // Test 16
        [Test]
        public void Deterministic3000TicksVersusWithSpecialsAndSupers_Seed12345_IdenticalStateAndEvents()
        {
            Random rng = new Random(12345);
            FrameInput[] p1Inputs = new FrameInput[3000];
            FrameInput[] p2Inputs = new FrameInput[3000];
            for (int i = 0; i < 3000; i++)
            {
                p1Inputs[i] = NextRandomFullInput(rng);
                p2Inputs[i] = NextRandomFullInput(rng);
            }

            MoveSet moves = CreateFull13MoveSet();
            Match matchA = CreateVersusMatch(moves);
            Match matchB = CreateVersusMatch(moves);

            // Nộ ban đầu đầy để cả hai dễ kích hoạt Tuyệt kỹ.
            SetFullMeter(matchA);
            SetFullMeter(matchB);

            for (int tick = 0; tick < 3000; tick++)
            {
                matchA.Tick(p1Inputs[tick], p2Inputs[tick]);
                matchB.Tick(p1Inputs[tick], p2Inputs[tick]);

                Assert.That(matchA.Events.Count, Is.EqualTo(matchB.Events.Count), $"Tick {tick + 1} event count");
                for (int e = 0; e < matchA.Events.Count; e++)
                {
                    Assert.That(matchA.Events[e], Is.EqualTo(matchB.Events[e]), $"Tick {tick + 1} event {e}");
                }

                Assert.That(matchA.State.SuperFreezeTicks, Is.EqualTo(matchB.State.SuperFreezeTicks), $"Tick {tick + 1} freeze");
                Assert.That(matchA.State.P1.Meter, Is.EqualTo(matchB.State.P1.Meter), $"Tick {tick + 1} P1 meter");
                Assert.That(matchA.State.P2.Meter, Is.EqualTo(matchB.State.P2.Meter), $"Tick {tick + 1} P2 meter");
                AssertProjectilesEqual(matchA.State.P1Projectile, matchB.State.P1Projectile, $"Tick {tick + 1} P1Proj");
                AssertProjectilesEqual(matchA.State.P2Projectile, matchB.State.P2Projectile, $"Tick {tick + 1} P2Proj");
            }

            Assert.That(matchA.State.Tick, Is.EqualTo(matchB.State.Tick));
            Assert.That(matchA.State.Phase, Is.EqualTo(matchB.State.Phase));
            Assert.That(matchA.State.TimerTicks, Is.EqualTo(matchB.State.TimerTicks));
            Assert.That(matchA.State.P1RoundWins, Is.EqualTo(matchB.State.P1RoundWins));
            Assert.That(matchA.State.P2RoundWins, Is.EqualTo(matchB.State.P2RoundWins));
            Assert.That(matchA.State.P1.X, Is.EqualTo(matchB.State.P1.X));
            Assert.That(matchA.State.P2.X, Is.EqualTo(matchB.State.P2.X));
            Assert.That(matchA.State.P1.Health, Is.EqualTo(matchB.State.P1.Health));
            Assert.That(matchA.State.P2.Health, Is.EqualTo(matchB.State.P2.Health));
        }

        private static MoveData StartSpecialAndGetMove(MoveSet moves, InputButtons buttons)
        {
            Match match = CreateTrainingMatch(moves);
            match.State.P1 = new FighterState(0, 0, true);
            match.State.P2 = new FighterState(2000, 0, false);
            match.Tick(new FrameInput(buttons), default);
            return match.State.P1.CurrentMove;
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

        private static FrameInput NextRandomFullInput(Random rng)
        {
            InputButtons buttons = InputButtons.None;

            int horiz = rng.Next(4);
            if (horiz == 1) buttons |= InputButtons.Left;
            else if (horiz == 2) buttons |= InputButtons.Right;

            int vert = rng.Next(6);
            if (vert == 1) buttons |= InputButtons.Up;
            else if (vert == 2 || vert == 3) buttons |= InputButtons.Down;

            int atk = rng.Next(10);
            if (atk == 1) buttons |= InputButtons.Light;
            else if (atk == 2) buttons |= InputButtons.Medium;
            else if (atk == 3) buttons |= InputButtons.Heavy;
            else if (atk == 4 || atk == 5) buttons |= InputButtons.Special;
            else if (atk == 6) buttons |= InputButtons.Super;
            else if (atk == 7) buttons |= InputButtons.Light | InputButtons.Medium;

            return new FrameInput(buttons);
        }

        private static void AssertProjectilesEqual(ProjectileState a, ProjectileState b, string label)
        {
            Assert.That(a.Active, Is.EqualTo(b.Active), label + ".Active");
            Assert.That(a.X, Is.EqualTo(b.X), label + ".X");
            Assert.That(a.Y, Is.EqualTo(b.Y), label + ".Y");
            Assert.That(a.FacingRight, Is.EqualTo(b.FacingRight), label + ".FacingRight");
        }
    }
}
