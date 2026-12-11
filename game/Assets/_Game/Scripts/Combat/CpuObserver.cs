using System;

namespace GamePK.Combat
{
    internal sealed class CpuObserver
    {
        // Quan sát đòn đánh của đối thủ
        public bool OppAttackActive { get; private set; }
        public int PrevOppAttackTick { get; private set; }
        public MoveData PrevOppMove { get; private set; }
        public bool OppAttackDecided { get; private set; }
        public bool OppAttackWillBlock { get; private set; }
        public bool OppAttackBlockCrouch { get; private set; }

        // Quan sát chưởng của đối thủ
        public bool ProjActive { get; private set; }
        public int ProjTicks { get; private set; }
        public bool ProjDecided { get; private set; }
        public bool ProjWillBlock { get; private set; }

        // Quan sát đối thủ nhảy
        public bool OppJumpActive { get; private set; }
        public int OppJumpTicks { get; private set; }
        public bool OppJumpDecided { get; private set; }
        public bool OppJumpWillAntiAir { get; private set; }
        public bool OppJumpWillStandGuard { get; private set; }

        // Quan sát ném và gỡ ném
        public int OppThrowTicks { get; private set; }
        public bool ThrowTechDecided { get; private set; }
        public bool ThrowTechWillPress { get; private set; }
        public bool ThrowTechPressed { get; private set; }

        // Quan sát đòn hở bị đỡ để phạt
        public bool PunishPending { get; private set; }
        public int PunishAdvantage { get; private set; }
        public int PunishSeenTicks { get; private set; }
        public bool PunishDecided { get; private set; }
        public bool PunishWillExecute { get; private set; }

        public void Reset()
        {
            OppAttackActive = false;
            PrevOppAttackTick = 0;
            PrevOppMove = null;
            OppAttackDecided = false;
            OppAttackWillBlock = false;
            OppAttackBlockCrouch = false;

            ProjActive = false;
            ProjTicks = 0;
            ProjDecided = false;
            ProjWillBlock = false;

            OppJumpActive = false;
            OppJumpTicks = 0;
            OppJumpDecided = false;
            OppJumpWillAntiAir = false;
            OppJumpWillStandGuard = false;

            OppThrowTicks = 0;
            ThrowTechDecided = false;
            ThrowTechWillPress = false;
            ThrowTechPressed = false;

            PunishPending = false;
            PunishAdvantage = 0;
            PunishSeenTicks = 0;
            PunishDecided = false;
            PunishWillExecute = false;
        }

        public CpuObserver Clone()
        {
            return new CpuObserver
            {
                OppAttackActive = OppAttackActive,
                PrevOppAttackTick = PrevOppAttackTick,
                PrevOppMove = PrevOppMove,
                OppAttackDecided = OppAttackDecided,
                OppAttackWillBlock = OppAttackWillBlock,
                OppAttackBlockCrouch = OppAttackBlockCrouch,
                ProjActive = ProjActive,
                ProjTicks = ProjTicks,
                ProjDecided = ProjDecided,
                ProjWillBlock = ProjWillBlock,
                OppJumpActive = OppJumpActive,
                OppJumpTicks = OppJumpTicks,
                OppJumpDecided = OppJumpDecided,
                OppJumpWillAntiAir = OppJumpWillAntiAir,
                OppJumpWillStandGuard = OppJumpWillStandGuard,
                OppThrowTicks = OppThrowTicks,
                ThrowTechDecided = ThrowTechDecided,
                ThrowTechWillPress = ThrowTechWillPress,
                ThrowTechPressed = ThrowTechPressed,
                PunishPending = PunishPending,
                PunishAdvantage = PunishAdvantage,
                PunishSeenTicks = PunishSeenTicks,
                PunishDecided = PunishDecided,
                PunishWillExecute = PunishWillExecute
            };
        }

        public void ClearPunish()
        {
            PunishPending = false;
        }

        public void MarkThrowTechPressed()
        {
            ThrowTechPressed = true;
        }

        public void ConsumeAntiAirDecision()
        {
            OppJumpWillAntiAir = false;
        }

        public void Update(
            MatchState state,
            FighterState self,
            FighterState opp,
            ProjectileState oppProj,
            CpuProfile profile,
            ref CpuRng rng)
        {
            bool inHitstop = state.HitstopTicks > 0;
            bool oppAttacking = opp.Action == FighterAction.Attacking && opp.CurrentMove != null;

            UpdateAttackObservation(opp, oppAttacking, inHitstop, profile, ref rng);
            UpdateProjectileObservation(oppProj, inHitstop, profile, ref rng);
            UpdateJumpObservation(opp, inHitstop, profile, ref rng);
            UpdateThrowObservation(self, opp, inHitstop, profile, ref rng);
            UpdatePunishObservation(self, opp, oppAttacking, profile, ref rng);
        }

        private void UpdateAttackObservation(
            FighterState opp,
            bool oppAttacking,
            bool inHitstop,
            CpuProfile profile,
            ref CpuRng rng)
        {
            if (oppAttacking)
            {
                bool isNewAttack = !OppAttackActive ||
                                   opp.ActionTick < PrevOppAttackTick ||
                                   !ReferenceEquals(opp.CurrentMove, PrevOppMove);
                if (isNewAttack)
                {
                    OppAttackActive = true;
                    OppAttackDecided = false;
                    OppAttackWillBlock = false;
                    OppAttackBlockCrouch = false;
                }

                PrevOppAttackTick = opp.ActionTick;
                PrevOppMove = opp.CurrentMove;

                if (!inHitstop && !OppAttackDecided && opp.ActionTick >= profile.ReactionTicks)
                {
                    OppAttackDecided = true;
                    OppAttackWillBlock = rng.RollPercent(profile.BlockChance);
                    if (OppAttackWillBlock)
                    {
                        bool needsCrouch = opp.CurrentMove.HitLevel == HitLevel.Low;
                        bool guessRight = rng.RollPercent(profile.GuessChance);
                        OppAttackBlockCrouch = guessRight ? needsCrouch : !needsCrouch;
                    }
                }
            }
            else
            {
                OppAttackActive = false;
                PrevOppAttackTick = 0;
                PrevOppMove = null;
                OppAttackDecided = false;
                OppAttackWillBlock = false;
                OppAttackBlockCrouch = false;
            }
        }

        private void UpdateProjectileObservation(
            ProjectileState oppProj,
            bool inHitstop,
            CpuProfile profile,
            ref CpuRng rng)
        {
            if (oppProj.Active)
            {
                if (!ProjActive)
                {
                    ProjActive = true;
                    ProjTicks = 0;
                    ProjDecided = false;
                    ProjWillBlock = false;
                }

                if (!inHitstop)
                {
                    ProjTicks++;
                    if (!ProjDecided && ProjTicks >= profile.ReactionTicks)
                    {
                        ProjDecided = true;
                        ProjWillBlock = rng.RollPercent(profile.BlockChance);
                    }
                }
            }
            else
            {
                ProjActive = false;
                ProjTicks = 0;
                ProjDecided = false;
                ProjWillBlock = false;
            }
        }

        private void UpdateJumpObservation(
            FighterState opp,
            bool inHitstop,
            CpuProfile profile,
            ref CpuRng rng)
        {
            bool oppJumping = opp.Action == FighterAction.JumpSquat ||
                              opp.Action == FighterAction.Airborne ||
                              (opp.Action == FighterAction.Attacking && opp.CurrentAttackStance == AttackStance.Airborne);
            if (oppJumping)
            {
                if (!OppJumpActive)
                {
                    OppJumpActive = true;
                    OppJumpTicks = 0;
                    OppJumpDecided = false;
                    OppJumpWillAntiAir = false;
                    OppJumpWillStandGuard = false;
                }

                if (!inHitstop)
                {
                    OppJumpTicks++;
                    if (!OppJumpDecided && OppJumpTicks >= profile.ReactionTicks)
                    {
                        OppJumpDecided = true;
                        OppJumpWillAntiAir = rng.RollPercent(profile.AntiAirChance);
                        OppJumpWillStandGuard = rng.RollPercent(profile.BlockChance);
                    }
                }
            }
            else
            {
                OppJumpActive = false;
                OppJumpTicks = 0;
                OppJumpDecided = false;
                OppJumpWillAntiAir = false;
                OppJumpWillStandGuard = false;
            }
        }

        private void UpdateThrowObservation(
            FighterState self,
            FighterState opp,
            bool inHitstop,
            CpuProfile profile,
            ref CpuRng rng)
        {
            if (opp.Action == FighterAction.ThrowAttempt)
            {
                if (!inHitstop)
                {
                    OppThrowTicks++;
                }

                ThrowTechDecided = false;
                ThrowTechWillPress = false;
                ThrowTechPressed = false;
            }
            else if (self.Action == FighterAction.Thrown)
            {
                if (!inHitstop)
                {
                    OppThrowTicks++;
                }

                if (!ThrowTechDecided)
                {
                    ThrowTechDecided = true;
                    ThrowTechWillPress = rng.RollPercent(profile.TechChance);
                    ThrowTechPressed = false;
                }
            }
            else
            {
                OppThrowTicks = 0;
                ThrowTechDecided = false;
                ThrowTechWillPress = false;
                ThrowTechPressed = false;
            }
        }

        private void UpdatePunishObservation(
            FighterState self,
            FighterState opp,
            bool oppAttacking,
            CpuProfile profile,
            ref CpuRng rng)
        {
            if (self.Action == FighterAction.Blockstun)
            {
                if (oppAttacking && !PunishPending)
                {
                    int oppAdv = opp.CurrentMove.Blockstun - (opp.CurrentMove.Active - 1 + opp.CurrentMove.Recovery);
                    if (oppAdv <= -6)
                    {
                        PunishPending = true;
                        PunishAdvantage = -oppAdv;
                        PunishSeenTicks = 0;
                        PunishDecided = false;
                        PunishWillExecute = false;
                    }
                }

                if (PunishPending)
                {
                    PunishSeenTicks++;
                    if (!PunishDecided && PunishSeenTicks >= profile.ReactionTicks)
                    {
                        PunishDecided = true;
                        PunishWillExecute = rng.RollPercent(profile.PunishChance);
                    }
                }
            }
            else if (PunishPending && !oppAttacking)
            {
                PunishPending = false;
            }
        }
    }
}
