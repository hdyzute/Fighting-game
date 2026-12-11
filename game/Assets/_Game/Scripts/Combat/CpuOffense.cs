namespace GamePK.Combat
{
    internal sealed class CpuOffense
    {
        private int _pendingCancelStep;

        public void Reset()
        {
            _pendingCancelStep = 0;
        }

        public CpuOffense Clone()
        {
            return new CpuOffense
            {
                _pendingCancelStep = _pendingCancelStep
            };
        }

        public FrameInput DecideComboCancel(
            MatchState state,
            FighterState self,
            FighterState opp,
            InputButtons forward,
            int dist,
            CpuProfile profile,
            out string status)
        {
            if (self.CurrentAttackStance == AttackStance.Airborne || !self.HasHitCurrentMove)
            {
                _pendingCancelStep = 0;
                status = "ATTACK";
                return default;
            }

            bool hitConfirmed = opp.Action == FighterAction.Hitstun ||
                                opp.Action == FighterAction.AirHitstun;
            if (!hitConfirmed)
            {
                _pendingCancelStep = 0;
                status = "ATTACK";
                return default;
            }

            int comboCount = opp.ComboCount;
            if (comboCount >= profile.ComboDepth)
            {
                _pendingCancelStep = 0;
                status = $"COMBO {comboCount}";
                return default;
            }

            // Đòn thường đất nối tiếp theo cấp: Nhẹ -> Vừa -> Mạnh -> Lao tới / Tuyệt kỹ.
            if (self.CurrentMoveKind == MoveKind.Normal)
            {
                bool isCrouchHeavy = self.CurrentAttackStance == AttackStance.Crouching &&
                                     self.CurrentMoveStrength == AttackStrength.Heavy;
                if (isCrouchHeavy)
                {
                    status = "ATTACK";
                    return default;
                }

                if (self.CurrentMoveStrength == AttackStrength.Light && profile.ComboDepth >= 2)
                {
                    status = "COMBO 2";
                    if (ShouldPressCancelButton(state, 2))
                    {
                        return new FrameInput(InputButtons.Medium);
                    }

                    return default;
                }

                if (self.CurrentMoveStrength == AttackStrength.Medium && profile.ComboDepth >= 3)
                {
                    if (profile.ComboDepth == 3 &&
                        profile.Difficulty != CpuDifficulty.Easy &&
                        self.Meter >= CombatConfig.MaxMeter)
                    {
                        status = "SUPER";
                        if (ShouldPressCancelButton(state, 3))
                        {
                            return new FrameInput(InputButtons.Super);
                        }

                        return default;
                    }

                    status = "COMBO 3";
                    if (ShouldPressCancelButton(state, 3))
                    {
                        return new FrameInput(InputButtons.Heavy);
                    }

                    return default;
                }

                if (self.CurrentMoveStrength == AttackStrength.Heavy && profile.ComboDepth >= 4)
                {
                    if (self.Meter >= CombatConfig.MaxMeter && profile.Difficulty != CpuDifficulty.Easy)
                    {
                        status = "SUPER";
                        if (ShouldPressCancelButton(state, 4))
                        {
                            return new FrameInput(InputButtons.Super);
                        }

                        return default;
                    }

                    status = "COMBO 4";
                    if (ShouldPressCancelButton(state, 4))
                    {
                        return new FrameInput(forward | InputButtons.Special);
                    }

                    return new FrameInput(forward);
                }
            }

            if (self.CurrentMoveKind == MoveKind.SpecialProjectile &&
                profile.Difficulty != CpuDifficulty.Easy &&
                self.Meter >= CombatConfig.MaxMeter &&
                dist <= 2600)
            {
                status = "SUPER";
                if (ShouldPressCancelButton(state, 5))
                {
                    return new FrameInput(InputButtons.Super);
                }
            }

            status = "ATTACK";
            return default;
        }

        public bool TryDecidePunish(
            CpuObserver observer,
            FighterState self,
            FighterState opp,
            InputButtons forward,
            int dist,
            out FrameInput input,
            out string status)
        {
            input = default;
            status = null;

            if (!observer.PunishDecided || !observer.PunishWillExecute || opp.Action != FighterAction.Attacking)
            {
                observer.ClearPunish();
                return false;
            }

            int advantage = observer.PunishAdvantage;
            observer.ClearPunish();
            _pendingCancelStep = 0;

            if (dist <= 940 && advantage >= 4)
            {
                status = "PUNISH";
                input = new FrameInput(InputButtons.Light);
                return true;
            }

            if (dist <= 990 && advantage >= 4)
            {
                status = "PUNISH";
                input = new FrameInput(InputButtons.Down | InputButtons.Light);
                return true;
            }

            if (dist <= 1190 && advantage >= 7)
            {
                status = "PUNISH";
                input = new FrameInput(InputButtons.Down | InputButtons.Medium);
                return true;
            }

            if (dist <= 2200 && advantage >= 14)
            {
                status = "PUNISH";
                input = new FrameInput(forward | InputButtons.Special);
                return true;
            }

            if (self.Meter >= CombatConfig.MaxMeter && dist <= 3000 && advantage >= 4)
            {
                status = "PUNISH";
                input = new FrameInput(InputButtons.Super);
                return true;
            }

            return false;
        }

        private bool ShouldPressCancelButton(MatchState state, int stepId)
        {
            if (state.HitstopTicks > 0)
            {
                if (state.HitstopTicks <= 2 && _pendingCancelStep != stepId)
                {
                    _pendingCancelStep = stepId;
                    return true;
                }

                return false;
            }

            if (_pendingCancelStep != stepId)
            {
                _pendingCancelStep = stepId;
                return true;
            }

            return false;
        }
    }
}
