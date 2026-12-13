using System.Collections.Generic;

namespace GamePK.Combat
{
    public static partial class HitResolver
    {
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

        internal static void MarkContactForCancel(ref FighterState attacker, int contactTick)
        {
            attacker.LastContactTick = contactTick;
            attacker.ChainCancelTicksRemaining = SpecialSystem.CanBeCanceledToSuper(attacker)
                ? CombatConfig.ChainCancelWindowTicks
                : 0;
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
