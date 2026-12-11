using System.Collections.Generic;

namespace GamePK.Combat
{
    public static class ProjectileSystem
    {
        internal static void SpawnPendingProjectiles(
            MatchState state,
            FighterState p1,
            FighterState p2,
            int currentTick,
            int eventTick,
            List<CombatEvent> events)
        {
            if (TrySpawnForFighter(p1, state.P1Projectile, currentTick, out ProjectileState spawned1))
            {
                state.P1Projectile = spawned1;
                events.Add(new CombatEvent(
                    CombatEventType.ProjectileSpawned,
                    1,
                    0,
                    AttackStrength.Medium,
                    spawned1.X,
                    spawned1.Y + spawned1.Height / 2,
                    eventTick));
            }

            if (TrySpawnForFighter(p2, state.P2Projectile, currentTick, out ProjectileState spawned2))
            {
                state.P2Projectile = spawned2;
                events.Add(new CombatEvent(
                    CombatEventType.ProjectileSpawned,
                    2,
                    0,
                    AttackStrength.Medium,
                    spawned2.X,
                    spawned2.Y + spawned2.Height / 2,
                    eventTick));
            }
        }

        internal static void AdvanceProjectiles(MatchState state, int currentTick)
        {
            ProjectileState p1Proj = state.P1Projectile;
            if (p1Proj.Active && p1Proj.SpawnTick != currentTick)
            {
                p1Proj.X += p1Proj.FacingRight ? p1Proj.Speed : -p1Proj.Speed;
                state.P1Projectile = p1Proj;
            }

            ProjectileState p2Proj = state.P2Projectile;
            if (p2Proj.Active && p2Proj.SpawnTick != currentTick)
            {
                p2Proj.X += p2Proj.FacingRight ? p2Proj.Speed : -p2Proj.Speed;
                state.P2Projectile = p2Proj;
            }
        }

        internal static void ResolveProjectiles(
            MatchState state,
            ref FighterState p1,
            ref FighterState p2,
            FrameInput p1Input,
            FrameInput p2Input,
            bool allowHits,
            int eventTick,
            List<CombatEvent> events)
        {
            ProjectileState p1Proj = state.P1Projectile;
            ProjectileState p2Proj = state.P2Projectile;

            if (allowHits && !state.IsRoundOver)
            {
                // Hai quả chạm nhau -> cùng biến mất, không ai mất máu.
                if (p1Proj.Active && p2Proj.Active &&
                    p1Proj.GetHitbox().TryGetIntersectionCenter(p2Proj.GetHitbox(), out int clashX, out int clashY))
                {
                    p1Proj.Active = false;
                    p2Proj.Active = false;
                    state.P1Projectile = p1Proj;
                    state.P2Projectile = p2Proj;
                    events.Add(new CombatEvent(
                        CombatEventType.ProjectileClash,
                        0,
                        0,
                        AttackStrength.Medium,
                        clashX,
                        clashY,
                        eventTick));
                    return;
                }

                Box? p1Hurtbox = HitResolver.GetHurtbox(p1);
                Box? p2Hurtbox = HitResolver.GetHurtbox(p2);

                int p1HitX = 0, p1HitY = 0;
                int p2HitX = 0, p2HitY = 0;

                bool p1ProjHitsP2 = p1Proj.Active && p1Proj.Move != null && p2Hurtbox.HasValue &&
                                    p1Proj.GetHitbox().TryGetIntersectionCenter(p2Hurtbox.Value, out p1HitX, out p1HitY);
                bool p2ProjHitsP1 = p2Proj.Active && p2Proj.Move != null && p1Hurtbox.HasValue &&
                                    p2Proj.GetHitbox().TryGetIntersectionCenter(p1Hurtbox.Value, out p2HitX, out p2HitY);

                FighterState p1Before = p1;
                FighterState p2Before = p2;
                int maxHitstop = state.HitstopTicks;
                int contactTick = eventTick - 1;

                if (p1ProjHitsP2)
                {
                    MoveData move = p1Proj.Move;
                    int awayDir = p1Proj.FacingRight ? 1 : -1;
                    int attackerRefX = p2Before.X - awayDir;
                    p1Proj.Active = false;

                    if (p1.Action == FighterAction.Attacking && p1.CurrentMoveKind == MoveKind.SpecialProjectile)
                    {
                        p1.HasHitCurrentMove = true;
                        HitResolver.MarkContactForCancel(ref p1, contactTick);
                    }

                    if (HitResolver.TryResolveBlock(p2Before, p2Input, attackerRefX, move.HitLevel, out bool crouchBlock))
                    {
                        HitResolver.ApplyBlock(ref p2, move, awayDir, crouchBlock);
                        MeterSystem.OnSpecialBlocked(ref p1, ref p2);
                        events.Add(new CombatEvent(CombatEventType.Blocked, 1, 2, AttackStrength.Medium, p1HitX, p1HitY, eventTick));
                        if (move.BlockHitstop > maxHitstop) maxHitstop = move.BlockHitstop;
                    }
                    else
                    {
                        HitResolver.ApplyHit(ref p2, move, awayDir, CombatConfig.NormalComboMinPercent);
                        MeterSystem.OnSpecialHit(ref p1, ref p2);
                        events.Add(new CombatEvent(CombatEventType.Hit, 1, 2, AttackStrength.Medium, p1HitX, p1HitY, eventTick));
                        if (move.Hitstop > maxHitstop) maxHitstop = move.Hitstop;
                    }
                }

                if (p2ProjHitsP1)
                {
                    MoveData move = p2Proj.Move;
                    int awayDir = p2Proj.FacingRight ? 1 : -1;
                    int attackerRefX = p1Before.X - awayDir;
                    p2Proj.Active = false;

                    if (p2.Action == FighterAction.Attacking && p2.CurrentMoveKind == MoveKind.SpecialProjectile)
                    {
                        p2.HasHitCurrentMove = true;
                        HitResolver.MarkContactForCancel(ref p2, contactTick);
                    }

                    if (HitResolver.TryResolveBlock(p1Before, p1Input, attackerRefX, move.HitLevel, out bool crouchBlock))
                    {
                        HitResolver.ApplyBlock(ref p1, move, awayDir, crouchBlock);
                        MeterSystem.OnSpecialBlocked(ref p2, ref p1);
                        events.Add(new CombatEvent(CombatEventType.Blocked, 2, 1, AttackStrength.Medium, p2HitX, p2HitY, eventTick));
                        if (move.BlockHitstop > maxHitstop) maxHitstop = move.BlockHitstop;
                    }
                    else
                    {
                        HitResolver.ApplyHit(ref p1, move, awayDir, CombatConfig.NormalComboMinPercent);
                        MeterSystem.OnSpecialHit(ref p2, ref p1);
                        events.Add(new CombatEvent(CombatEventType.Hit, 2, 1, AttackStrength.Medium, p2HitX, p2HitY, eventTick));
                        if (move.Hitstop > maxHitstop) maxHitstop = move.Hitstop;
                    }
                }

                if (p1ProjHitsP2 || p2ProjHitsP1)
                {
                    if (!HitResolver.FinalizeKoIfAny(
                        state, ref p1, ref p2, p1Before, p2Before,
                        p1ProjHitsP2, p2ProjHitsP1,
                        AttackStrength.Medium, AttackStrength.Medium,
                        p1HitX, p1HitY, p2HitX, p2HitY,
                        eventTick, events))
                    {
                        if (maxHitstop > state.HitstopTicks)
                        {
                            state.HitstopTicks = maxHitstop;
                        }
                    }
                }
            }

            // Ra khỏi sàn (qua ±7500) thì biến mất.
            if (p1Proj.Active && (p1Proj.X < MoveConfig.StageMinX || p1Proj.X > MoveConfig.StageMaxX))
            {
                p1Proj.Active = false;
            }

            if (p2Proj.Active && (p2Proj.X < MoveConfig.StageMinX || p2Proj.X > MoveConfig.StageMaxX))
            {
                p2Proj.Active = false;
            }

            state.P1Projectile = p1Proj;
            state.P2Projectile = p2Proj;
        }

        private static bool TrySpawnForFighter(
            FighterState fighter,
            ProjectileState existing,
            int currentTick,
            out ProjectileState spawned)
        {
            spawned = default;
            if (existing.Active ||
                fighter.Action != FighterAction.Attacking ||
                fighter.CurrentMoveKind != MoveKind.SpecialProjectile ||
                fighter.CurrentMove == null ||
                fighter.ActionTick != fighter.CurrentMove.ProjectileSpawnTick)
            {
                return false;
            }

            MoveData move = fighter.CurrentMove;
            int offset = fighter.FacingRight ? move.ProjectileSpawnOffsetX : -move.ProjectileSpawnOffsetX;
            spawned = new ProjectileState
            {
                Active = true,
                X = fighter.X + offset,
                Y = fighter.Y + move.ProjectileSpawnY,
                Width = move.ProjectileWidth,
                Height = move.ProjectileHeight,
                Speed = move.ProjectileSpeed,
                FacingRight = fighter.FacingRight,
                Move = move,
                SpawnTick = currentTick
            };
            return true;
        }
    }
}
