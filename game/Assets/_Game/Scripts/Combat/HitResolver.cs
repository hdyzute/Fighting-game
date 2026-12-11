using System.Collections.Generic;

namespace GamePK.Combat
{
    public static class HitResolver
    {
        public static BlockStance GetGuardStance(FighterState fighter, FrameInput input)
        {
            return GetGuardStance(fighter, input, fighter.X + (fighter.FacingRight ? 1 : -1));
        }

        public static BlockStance GetGuardStance(FighterState fighter, FrameInput input, int opponentX)
        {
            if (fighter.Action == FighterAction.Blockstun)
            {
                return fighter.IsCrouchBlocking ? BlockStance.Crouching : BlockStance.Standing;
            }

            if (fighter.Action != FighterAction.Standing && fighter.Action != FighterAction.Crouching)
            {
                return BlockStance.None;
            }

            int backDir = ComputeBackDirection(fighter, opponentX);
            if (input.HorizontalDirection != backDir)
            {
                return BlockStance.None;
            }

            return input.VerticalDirection < 0 ? BlockStance.Crouching : BlockStance.Standing;
        }

        public static Box? GetHurtbox(FighterState fighter)
        {
            if (fighter.Action == FighterAction.KnockedDown ||
                fighter.Action == FighterAction.AirHitstun ||
                fighter.Action == FighterAction.KoLaunched ||
                fighter.Action == FighterAction.Throwing ||
                fighter.Action == FighterAction.Thrown ||
                SpecialSystem.IsInvulnerable(fighter))
            {
                return null;
            }

            int height;
            switch (fighter.Action)
            {
                case FighterAction.Crouching:
                case FighterAction.JumpSquat:
                    height = CombatConfig.CrouchingHurtboxHeight;
                    break;
                case FighterAction.Attacking:
                    height = fighter.CurrentAttackStance == AttackStance.Crouching
                        ? CombatConfig.CrouchingHurtboxHeight
                        : fighter.CurrentAttackStance == AttackStance.Airborne
                            ? CombatConfig.AirborneHurtboxHeight
                            : CombatConfig.StandingHurtboxHeight;
                    break;
                case FighterAction.Blockstun:
                    height = fighter.IsCrouchBlocking
                        ? CombatConfig.CrouchingHurtboxHeight
                        : CombatConfig.StandingHurtboxHeight;
                    break;
                case FighterAction.Airborne:
                    height = CombatConfig.AirborneHurtboxHeight;
                    break;
                default:
                    height = CombatConfig.StandingHurtboxHeight;
                    break;
            }

            return new Box(fighter.X, fighter.Y, CombatConfig.HurtboxWidth, height);
        }

        public static Box GetPushbox(FighterState fighter)
        {
            return new Box(fighter.X, fighter.Y, MoveConfig.PushboxWidth, MoveConfig.PushMaxHeight);
        }

        public static Box? GetAttackHitboxWorld(FighterState fighter)
        {
            if (fighter.Action != FighterAction.Attacking || fighter.CurrentMove == null)
            {
                return null;
            }

            return fighter.CurrentMove.Hitbox.ToWorld(fighter.X, fighter.Y, fighter.FacingRight);
        }

        public static Box? GetActiveHitbox(FighterState fighter)
        {
            if (fighter.HasHitCurrentMove ||
                (fighter.CurrentMove != null && fighter.CurrentMove.IsProjectileMove) ||
                AttackSystem.GetPhase(fighter) != AttackPhase.Active)
            {
                return null;
            }

            return fighter.CurrentMove.Hitbox.ToWorld(fighter.X, fighter.Y, fighter.FacingRight);
        }

        internal static void ResolveHitsAndKO(
            MatchState state,
            ref FighterState p1,
            ref FighterState p2,
            FrameInput p1Input,
            FrameInput p2Input,
            int eventTick,
            List<CombatEvent> events)
        {
            // Dò trúng cho cả hai trước để hỗ trợ đổi đòn cùng tick.
            Box? p1Hitbox = GetActiveHitbox(p1);
            Box? p2Hitbox = GetActiveHitbox(p2);

            Box? p1Hurtbox = GetHurtbox(p1);
            Box? p2Hurtbox = GetHurtbox(p2);

            int p1HitX = 0, p1HitY = 0;
            int p2HitX = 0, p2HitY = 0;

            bool p1TouchesP2 = p1Hitbox.HasValue && p2Hurtbox.HasValue &&
                               p1Hitbox.Value.TryGetIntersectionCenter(p2Hurtbox.Value, out p1HitX, out p1HitY);
            bool p2TouchesP1 = p2Hitbox.HasValue && p1Hurtbox.HasValue &&
                               p2Hitbox.Value.TryGetIntersectionCenter(p1Hurtbox.Value, out p2HitX, out p2HitY);

            MoveData p1Move = p1TouchesP2 ? p1.CurrentMove : null;
            MoveData p2Move = p2TouchesP1 ? p2.CurrentMove : null;
            AttackStrength p1Strength = p1TouchesP2 ? p1.CurrentMoveStrength : AttackStrength.None;
            AttackStrength p2Strength = p2TouchesP1 ? p2.CurrentMoveStrength : AttackStrength.None;

            // Lưu trạng thái trước khi áp kết quả để đổi đòn đánh giá độc lập.
            FighterState p1Before = p1;
            FighterState p2Before = p2;

            int maxHitstop = 0;
            int contactTick = eventTick - 1;

            if (p1TouchesP2 && p1Move != null)
            {
                p1.HasHitCurrentMove = true;
                MarkContactForCancel(ref p1, contactTick);
                int awayDir = ComputeAwayDirection(p1Before.X, p2Before.X, p1Before.FacingRight);
                if (TryResolveBlock(p2Before, p2Input, p1Before.X, p1Move.HitLevel, out bool crouchBlock))
                {
                    ApplyBlock(ref p2, p1Move, awayDir, crouchBlock);
                    MeterSystem.OnMeleeBlocked(ref p1, ref p2, p1Before.CurrentMoveKind);
                    events.Add(new CombatEvent(CombatEventType.Blocked, 1, 2, p1Strength, p1HitX, p1HitY, eventTick));
                    if (p1Move.BlockHitstop > maxHitstop) maxHitstop = p1Move.BlockHitstop;
                }
                else
                {
                    int minPct = p1Before.CurrentMoveKind == MoveKind.Super ? CombatConfig.SuperComboMinPercent : CombatConfig.NormalComboMinPercent;
                    ApplyHit(ref p2, p1Move, awayDir, minPct);
                    MeterSystem.OnMeleeHit(ref p1, ref p2, p1Before.CurrentMoveKind);
                    events.Add(new CombatEvent(CombatEventType.Hit, 1, 2, p1Strength, p1HitX, p1HitY, eventTick));
                    if (p1Move.Hitstop > maxHitstop) maxHitstop = p1Move.Hitstop;
                }
            }

            if (p2TouchesP1 && p2Move != null)
            {
                p2.HasHitCurrentMove = true;
                MarkContactForCancel(ref p2, contactTick);
                int awayDir = ComputeAwayDirection(p2Before.X, p1Before.X, p2Before.FacingRight);
                if (TryResolveBlock(p1Before, p1Input, p2Before.X, p2Move.HitLevel, out bool crouchBlock))
                {
                    ApplyBlock(ref p1, p2Move, awayDir, crouchBlock);
                    MeterSystem.OnMeleeBlocked(ref p2, ref p1, p2Before.CurrentMoveKind);
                    events.Add(new CombatEvent(CombatEventType.Blocked, 2, 1, p2Strength, p2HitX, p2HitY, eventTick));
                    if (p2Move.BlockHitstop > maxHitstop) maxHitstop = p2Move.BlockHitstop;
                }
                else
                {
                    int minPct = p2Before.CurrentMoveKind == MoveKind.Super ? CombatConfig.SuperComboMinPercent : CombatConfig.NormalComboMinPercent;
                    ApplyHit(ref p1, p2Move, awayDir, minPct);
                    MeterSystem.OnMeleeHit(ref p2, ref p1, p2Before.CurrentMoveKind);
                    events.Add(new CombatEvent(CombatEventType.Hit, 2, 1, p2Strength, p2HitX, p2HitY, eventTick));
                    if (p2Move.Hitstop > maxHitstop) maxHitstop = p2Move.Hitstop;
                }
            }

            if (FinalizeKoIfAny(state, ref p1, ref p2, p1Before, p2Before, p1TouchesP2, p2TouchesP1, p1Strength, p2Strength, p1HitX, p1HitY, p2HitX, p2HitY, eventTick, events))
            {
                return;
            }

            if (maxHitstop > 0)
            {
                state.HitstopTicks = maxHitstop;
            }
        }

        internal static bool FinalizeKoIfAny(
            MatchState state,
            ref FighterState p1,
            ref FighterState p2,
            FighterState p1Before,
            FighterState p2Before,
            bool p1TouchesP2,
            bool p2TouchesP1,
            AttackStrength p1Strength,
            AttackStrength p2Strength,
            int p1HitX,
            int p1HitY,
            int p2HitX,
            int p2HitY,
            int eventTick,
            List<CombatEvent> events)
        {
            bool p1Dead = p1.Health <= 0;
            bool p2Dead = p2.Health <= 0;
            if (!p1Dead && !p2Dead) return false;

            state.IsRoundOver = true;
            state.HitstopTicks = CombatConfig.KoHitstop;
            if (p1Dead) LaunchForKO(ref p1, ComputeAwayDirection(p2Before.X, p1Before.X, p2Before.FacingRight));
            if (p2Dead) LaunchForKO(ref p2, ComputeAwayDirection(p1Before.X, p2Before.X, p1Before.FacingRight));

            if (p1Dead && p2Dead)
            {
                state.RoundWinner = MatchWinner.None;
                int koX = p1TouchesP2 && p2TouchesP1 ? (p1HitX + p2HitX) / 2 : (p1.X + p2.X) / 2;
                int koY = p1TouchesP2 && p2TouchesP1 ? (p1HitY + p2HitY) / 2 : (p1.Y + p2.Y) / 2;
                events.Add(new CombatEvent(CombatEventType.KO, 0, 0, p1Strength >= p2Strength ? p1Strength : p2Strength, koX, koY, eventTick));
            }
            else if (p2Dead)
            {
                state.RoundWinner = MatchWinner.Player1;
                events.Add(new CombatEvent(CombatEventType.KO, 1, 2, p1Strength, p1TouchesP2 ? p1HitX : p2.X, p1TouchesP2 ? p1HitY : p2.Y, eventTick));
            }
            else
            {
                state.RoundWinner = MatchWinner.Player2;
                events.Add(new CombatEvent(CombatEventType.KO, 2, 1, p2Strength, p2TouchesP1 ? p2HitX : p1.X, p2TouchesP1 ? p2HitY : p1.Y, eventTick));
            }

            return true;
        }

        internal static bool TryResolveBlock(
            FighterState defender,
            FrameInput defenderInput,
            int attackerX,
            HitLevel hitLevel,
            out bool isCrouchBlock)
        {
            isCrouchBlock = false;

            bool canBlock;
            if (defender.Action == FighterAction.Blockstun)
            {
                // Trong Blockstun tự động đỡ tiếp, không cần giữ lùi.
                canBlock = true;
            }
            else if (defender.Action == FighterAction.Standing || defender.Action == FighterAction.Crouching)
            {
                int backDir = ComputeBackDirection(defender, attackerX);
                canBlock = defenderInput.HorizontalDirection == backDir;
            }
            else
            {
                canBlock = false;
            }

            if (!canBlock)
            {
                return false;
            }

            isCrouchBlock = defenderInput.VerticalDirection < 0;

            if (hitLevel == HitLevel.Low)
            {
                return isCrouchBlock;
            }

            if (hitLevel == HitLevel.High)
            {
                return !isCrouchBlock;
            }

            return true;
        }

        private static int ComputeBackDirection(FighterState defender, int attackerX)
        {
            if (defender.X < attackerX)
            {
                return -1;
            }

            if (defender.X > attackerX)
            {
                return 1;
            }

            return defender.FacingRight ? -1 : 1;
        }

        internal static void MarkContactForCancel(ref FighterState attacker, int contactTick)
        {
            attacker.LastContactTick = contactTick;
            attacker.ChainCancelTicksRemaining = SpecialSystem.CanBeCanceledToSuper(attacker)
                ? CombatConfig.ChainCancelWindowTicks
                : 0;
        }

        internal static void ApplyBlock(ref FighterState defender, MoveData move, int awayDir, bool isCrouchBlock)
        {
            defender.Action = FighterAction.Blockstun;
            defender.ActionTick = 0;
            defender.BlockstunDuration = move.Blockstun;
            defender.IsCrouchBlocking = isCrouchBlock;
            defender.ComboCount = 0;
            defender.ComboDamage = 0;
            defender.HitstunDuration = 0;
            defender.KnockdownDuration = 0;
            defender.CurrentMove = null;
            defender.CurrentMoveStrength = AttackStrength.None;
            defender.CurrentAttackStance = AttackStance.Standing;
            defender.CurrentMoveKind = MoveKind.None;
            defender.HasHitCurrentMove = false;
            defender.LastContactTick = -1;
            defender.ChainCancelTicksRemaining = 0;
            defender.WasHitInCurrentHitstop = false;
            defender.WasBlockedInCurrentHitstop = true;
            defender.PendingJumpVelX = 0;
            defender.VelX = 0;
            defender.VelY = 0;

            SetupPushback(ref defender, move.BlockPushback, awayDir);
        }

        internal static void ApplyHit(ref FighterState defender, MoveData move, int awayDir, int minScalingPercent)
        {
            bool continuingCombo = defender.Health > 0 &&
                                   (defender.Action == FighterAction.Hitstun ||
                                    defender.Action == FighterAction.AirHitstun ||
                                    defender.Action == FighterAction.KnockedDown);
            if (continuingCombo)
            {
                defender.ComboCount++;
            }
            else
            {
                defender.ComboCount = 1;
                defender.ComboDamage = 0;
            }

            int finalDamage = ComboScaling.ScaleDamage(move.Damage, defender.ComboCount, minScalingPercent);
            defender.ComboDamage += finalDamage;

            int newHealth = defender.Health - finalDamage;
            defender.Health = newHealth > 0 ? newHealth : 0;
            bool isAirborne = AttackSystem.IsAirborneState(defender) || defender.Y > 0;

            defender.CurrentMove = null;
            defender.CurrentMoveStrength = AttackStrength.None;
            defender.CurrentAttackStance = AttackStance.Standing;
            defender.CurrentMoveKind = MoveKind.None;
            defender.HasHitCurrentMove = false;
            defender.HasUsedAirAttack = false;
            defender.LastContactTick = -1;
            defender.ChainCancelTicksRemaining = 0;
            defender.WasHitInCurrentHitstop = true;
            defender.WasBlockedInCurrentHitstop = false;
            defender.IsCrouchBlocking = false;
            defender.BlockstunDuration = 0;
            defender.PendingJumpVelX = 0;

            if (isAirborne)
            {
                defender.Action = FighterAction.AirHitstun;
                defender.ActionTick = 0;
                defender.HitstunDuration = 0;
                defender.KnockdownDuration = 0;
                defender.VelX = awayDir * CombatConfig.AirHitVelX;
                defender.VelY = 0;
                ClearPushback(ref defender);
                return;
            }

            if (move.Knockdown)
            {
                defender.Action = FighterAction.KnockedDown;
                defender.ActionTick = 0;
                defender.HitstunDuration = 0;
                defender.KnockdownDuration = CombatConfig.KnockdownTicks;
                defender.VelX = 0;
                defender.VelY = 0;
                SetupPushback(ref defender, move.Pushback, awayDir);
                return;
            }

            defender.Action = FighterAction.Hitstun;
            defender.ActionTick = 0;
            defender.HitstunDuration = move.Hitstun;
            defender.KnockdownDuration = 0;
            defender.VelX = 0;
            defender.VelY = 0;

            SetupPushback(ref defender, move.Pushback, awayDir);
        }

        private static void SetupPushback(ref FighterState defender, int pushback, int awayDir)
        {
            if (pushback > 0)
            {
                defender.PushbackTicksRemaining = CombatConfig.PushbackTicks;
                defender.PushbackPerTick = pushback / CombatConfig.PushbackTicks;
                defender.PushbackFirstTickExtra = pushback % CombatConfig.PushbackTicks;
                defender.PushbackDir = awayDir;
            }
            else
            {
                ClearPushback(ref defender);
            }
        }

        private static void ClearPushback(ref FighterState defender)
        {
            defender.PushbackTicksRemaining = 0;
            defender.PushbackPerTick = 0;
            defender.PushbackFirstTickExtra = 0;
            defender.PushbackDir = 0;
        }

        internal static void LaunchForKO(ref FighterState loser, int awayDir)
        {
            loser.Action = FighterAction.KoLaunched;
            loser.ActionTick = 0;
            loser.CurrentMove = null;
            loser.CurrentMoveStrength = AttackStrength.None;
            loser.CurrentAttackStance = AttackStance.Standing;
            loser.CurrentMoveKind = MoveKind.None;
            loser.HasHitCurrentMove = false;
            loser.HasUsedAirAttack = false;
            loser.LastContactTick = -1;
            loser.ChainCancelTicksRemaining = 0;
            loser.ThrowRecoveryDuration = 0;
            loser.HitstunDuration = 0;
            loser.BlockstunDuration = 0;
            loser.KnockdownDuration = 0;
            loser.IsCrouchBlocking = false;
            loser.WasBlockedInCurrentHitstop = false;
            loser.VelX = awayDir * CombatConfig.KoLaunchVelX;
            loser.VelY = CombatConfig.KoLaunchVelY;
            ClearPushback(ref loser);
        }

        internal static int ComputeAwayDirection(int attackerX, int defenderX, bool attackerFacingRight)
        {
            if (defenderX > attackerX)
            {
                return 1;
            }

            if (defenderX < attackerX)
            {
                return -1;
            }

            return attackerFacingRight ? 1 : -1;
        }
    }
}
