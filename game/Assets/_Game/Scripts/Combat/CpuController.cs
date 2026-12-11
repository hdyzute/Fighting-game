using System;

namespace GamePK.Combat
{
    public sealed class CpuController
    {
        private const uint DefaultSeed = 0x6D2B79F5u;
        private const int FarDistance = 2500;
        private const int MidDistance = 1100;

        private enum NeutralPlan
        {
            Idle,
            Approach,
            Retreat,
            Guard,
            JumpIn
        }

        private readonly int _playerNumber;
        private CpuProfile _profile;
        private uint _rngState;

        // Quan sát đòn đánh của đối thủ
        private bool _obsOppAttackActive;
        private int _prevOppAttackTick;
        private MoveData _prevOppMove;
        private bool _obsOppAttackDecided;
        private bool _obsOppAttackWillBlock;
        private bool _obsOppAttackBlockCrouch;

        // Quan sát chưởng của đối thủ
        private bool _obsProjActive;
        private int _obsProjTicks;
        private bool _obsProjDecided;
        private bool _obsProjWillBlock;

        // Quan sát đối thủ nhảy
        private bool _obsOppJumpActive;
        private int _obsOppJumpTicks;
        private bool _obsOppJumpDecided;
        private bool _obsOppJumpWillAntiAir;

        // Quan sát ném và gỡ ném
        private int _obsOppThrowTicks;
        private bool _throwTechDecided;
        private bool _throwTechWillPress;
        private bool _throwTechPressed;

        // Quan sát đòn hở bị đỡ để phạt
        private bool _punishPending;
        private int _punishAdvantage;
        private int _punishSeenTicks;
        private bool _punishDecided;
        private bool _punishWillExecute;

        // Trạng thái đứng dậy sau khi ngã
        private bool _pendingWakeup;
        private int _wakeupGuardTicks;

        // Kế hoạch di chuyển trung lập
        private NeutralPlan _neutralPlan;
        private int _neutralTimer;
        private int _pendingCancelStep;

        public int PlayerNumber => _playerNumber;
        public CpuProfile Profile => _profile;
        public uint RngState => _rngState;
        public string CurrentStatus { get; private set; }

        public CpuController(int playerNumber, CpuProfile profile, uint seed = 1u)
        {
            _playerNumber = playerNumber == 1 ? 1 : 2;
            _profile = profile ?? CpuProfile.Normal;
            _rngState = seed == 0u ? DefaultSeed : seed;
            CurrentStatus = "IDLE";
        }

        public void SetProfile(CpuProfile profile)
        {
            _profile = profile ?? CpuProfile.Normal;
            ResetTransientState();
        }

        public void ResetTransientState()
        {
            _obsOppAttackActive = false;
            _prevOppAttackTick = 0;
            _prevOppMove = null;
            _obsOppAttackDecided = false;
            _obsOppAttackWillBlock = false;
            _obsOppAttackBlockCrouch = false;

            _obsProjActive = false;
            _obsProjTicks = 0;
            _obsProjDecided = false;
            _obsProjWillBlock = false;

            _obsOppJumpActive = false;
            _obsOppJumpTicks = 0;
            _obsOppJumpDecided = false;
            _obsOppJumpWillAntiAir = false;

            _obsOppThrowTicks = 0;
            _throwTechDecided = false;
            _throwTechWillPress = false;
            _throwTechPressed = false;

            _punishPending = false;
            _punishAdvantage = 0;
            _punishSeenTicks = 0;
            _punishDecided = false;
            _punishWillExecute = false;

            _pendingWakeup = false;
            _wakeupGuardTicks = 0;

            _neutralPlan = NeutralPlan.Idle;
            _neutralTimer = 0;
            _pendingCancelStep = 0;
            CurrentStatus = "IDLE";
        }

        public CpuController Clone()
        {
            return new CpuController(_playerNumber, _profile, _rngState)
            {
                _obsOppAttackActive = _obsOppAttackActive,
                _prevOppAttackTick = _prevOppAttackTick,
                _prevOppMove = _prevOppMove,
                _obsOppAttackDecided = _obsOppAttackDecided,
                _obsOppAttackWillBlock = _obsOppAttackWillBlock,
                _obsOppAttackBlockCrouch = _obsOppAttackBlockCrouch,
                _obsProjActive = _obsProjActive,
                _obsProjTicks = _obsProjTicks,
                _obsProjDecided = _obsProjDecided,
                _obsProjWillBlock = _obsProjWillBlock,
                _obsOppJumpActive = _obsOppJumpActive,
                _obsOppJumpTicks = _obsOppJumpTicks,
                _obsOppJumpDecided = _obsOppJumpDecided,
                _obsOppJumpWillAntiAir = _obsOppJumpWillAntiAir,
                _obsOppThrowTicks = _obsOppThrowTicks,
                _throwTechDecided = _throwTechDecided,
                _throwTechWillPress = _throwTechWillPress,
                _throwTechPressed = _throwTechPressed,
                _punishPending = _punishPending,
                _punishAdvantage = _punishAdvantage,
                _punishSeenTicks = _punishSeenTicks,
                _punishDecided = _punishDecided,
                _punishWillExecute = _punishWillExecute,
                _pendingWakeup = _pendingWakeup,
                _wakeupGuardTicks = _wakeupGuardTicks,
                _neutralPlan = _neutralPlan,
                _neutralTimer = _neutralTimer,
                _pendingCancelStep = _pendingCancelStep,
                CurrentStatus = CurrentStatus
            };
        }

        public FrameInput ComputeInput(MatchState state)
        {
            if (state == null || state.Phase != MatchPhase.Fighting || state.IsRoundOver)
            {
                ResetTransientState();
                return default;
            }

            if (state.SuperFreezeTicks > 0)
            {
                CurrentStatus = "FREEZE";
                return default;
            }

            FighterState self = _playerNumber == 1 ? state.P1 : state.P2;
            FighterState opp = _playerNumber == 1 ? state.P2 : state.P1;
            ProjectileState selfProj = _playerNumber == 1 ? state.P1Projectile : state.P2Projectile;
            ProjectileState oppProj = _playerNumber == 1 ? state.P2Projectile : state.P1Projectile;

            InputButtons back = ComputeBackButton(self, opp);
            InputButtons forward = ComputeForwardButton(self, opp);
            int dist = Math.Abs(opp.X - self.X);

            UpdateObservations(state, self, opp, oppProj);

            // 1. Đang bị ném: xét gỡ ném theo thời gian phản ứng và TechChance.
            if (self.Action == FighterAction.Thrown)
            {
                return DecideThrowTech(self);
            }

            // 2. Đang bị hất văng, ngã, choáng hoặc ném: không bấm đòn.
            if (self.Action == FighterAction.KoLaunched ||
                self.Action == FighterAction.KnockedDown)
            {
                _pendingWakeup = true;
                _wakeupGuardTicks = 0;
                CurrentStatus = "DOWN";
                return default;
            }

            if (self.Action == FighterAction.Hitstun ||
                self.Action == FighterAction.AirHitstun ||
                self.Action == FighterAction.Throwing ||
                self.Action == FighterAction.ThrowAttempt ||
                self.Action == FighterAction.ThrowRecovering ||
                self.Action == FighterAction.JumpSquat ||
                self.Action == FighterAction.Landing)
            {
                CurrentStatus = "BUSY";
                return default;
            }

            // 3. Đang ra đòn: xử lý nối combo nếu đòn vừa trúng.
            if (self.Action == FighterAction.Attacking)
            {
                return DecideComboCancel(state, self, opp, forward, dist);
            }

            // 4. Đang trên không: bấm Không Vừa khi rơi gần đối thủ.
            if (self.Action == FighterAction.Airborne)
            {
                if (!self.HasUsedAirAttack && self.VelY < 0 && self.Y <= 1350 && dist <= 900)
                {
                    CurrentStatus = "JUMP-IN";
                    return new FrameInput(InputButtons.Medium);
                }

                CurrentStatus = "AIR";
                return default;
            }

            // 5. Đang Blockstun: giữ hướng đỡ.
            if (self.Action == FighterAction.Blockstun)
            {
                CurrentStatus = "BLOCK";
                if (_obsOppAttackActive && _obsOppAttackDecided && _obsOppAttackWillBlock)
                {
                    return new FrameInput(_obsOppAttackBlockCrouch ? (back | InputButtons.Down) : back);
                }

                return new FrameInput(self.IsCrouchBlocking ? (back | InputButtons.Down) : back);
            }

            // 6. Vừa đứng dậy sau khi ngã.
            if (_pendingWakeup)
            {
                _pendingWakeup = false;
                if (_profile.Difficulty == CpuDifficulty.Hard && dist <= 950 && RollPercent(25))
                {
                    CurrentStatus = "WAKEUP";
                    return new FrameInput(InputButtons.Down | InputButtons.Special);
                }

                _wakeupGuardTicks = 12;
            }

            if (_wakeupGuardTicks > 0)
            {
                _wakeupGuardTicks--;
                CurrentStatus = "WAKEUP";
                return new FrameInput(back | InputButtons.Down);
            }

            // 7. Phạt đòn hở vừa đỡ được (lợi thế đối thủ <= -6).
            if (_punishPending)
            {
                if (TryDecidePunish(self, opp, forward, dist, out FrameInput punishInput))
                {
                    return punishInput;
                }
            }

            // 8. Chống nhảy khi đối thủ nhảy về phía mình và đã đủ ReactionTicks.
            if (TryDecideAntiAir(self, opp, back, dist, out FrameInput antiAirInput))
            {
                return antiAirInput;
            }

            // 9. Đỡ đòn đánh của đối thủ (chỉ sau khi đòn đã chạy đủ ReactionTicks).
            if (TryDecideBlockAttack(opp, back, dist, out FrameInput blockInput))
            {
                return blockInput;
            }

            // 10. Đỡ quả chưởng của đối thủ (sau khi quả đã bay đủ ReactionTicks).
            if (TryDecideBlockProjectile(self, oppProj, out FrameInput projBlockInput))
            {
                return projBlockInput;
            }

            // 11. Đứng trung lập theo khoảng cách.
            return DecideNeutral(state, self, selfProj, forward, back, dist);
        }

        private void UpdateObservations(
            MatchState state,
            FighterState self,
            FighterState opp,
            ProjectileState oppProj)
        {
            bool inHitstop = state.HitstopTicks > 0;

            // Quan sát đòn đánh đối thủ
            bool oppAttacking = opp.Action == FighterAction.Attacking && opp.CurrentMove != null;
            if (oppAttacking)
            {
                bool isNewAttack = !_obsOppAttackActive ||
                                   opp.ActionTick < _prevOppAttackTick ||
                                   !ReferenceEquals(opp.CurrentMove, _prevOppMove);
                if (isNewAttack)
                {
                    _obsOppAttackActive = true;
                    _obsOppAttackDecided = false;
                    _obsOppAttackWillBlock = false;
                    _obsOppAttackBlockCrouch = false;
                }

                _prevOppAttackTick = opp.ActionTick;
                _prevOppMove = opp.CurrentMove;

                if (!inHitstop && !_obsOppAttackDecided && opp.ActionTick >= _profile.ReactionTicks)
                {
                    _obsOppAttackDecided = true;
                    _obsOppAttackWillBlock = RollPercent(_profile.BlockChance);
                    if (_obsOppAttackWillBlock)
                    {
                        bool needsCrouch = opp.CurrentMove.HitLevel == HitLevel.Low;
                        bool guessRight = RollPercent(_profile.GuessChance);
                        _obsOppAttackBlockCrouch = guessRight ? needsCrouch : !needsCrouch;
                    }
                }
            }
            else
            {
                _obsOppAttackActive = false;
                _prevOppAttackTick = 0;
                _prevOppMove = null;
                _obsOppAttackDecided = false;
                _obsOppAttackWillBlock = false;
                _obsOppAttackBlockCrouch = false;
            }

            // Quan sát chưởng đối thủ
            if (oppProj.Active)
            {
                if (!_obsProjActive)
                {
                    _obsProjActive = true;
                    _obsProjTicks = 0;
                    _obsProjDecided = false;
                    _obsProjWillBlock = false;
                }

                if (!inHitstop)
                {
                    _obsProjTicks++;
                    if (!_obsProjDecided && _obsProjTicks >= _profile.ReactionTicks)
                    {
                        _obsProjDecided = true;
                        _obsProjWillBlock = RollPercent(_profile.BlockChance);
                    }
                }
            }
            else
            {
                _obsProjActive = false;
                _obsProjTicks = 0;
                _obsProjDecided = false;
                _obsProjWillBlock = false;
            }

            // Quan sát đối thủ nhảy
            bool oppJumping = opp.Action == FighterAction.JumpSquat ||
                              opp.Action == FighterAction.Airborne ||
                              (opp.Action == FighterAction.Attacking && opp.CurrentAttackStance == AttackStance.Airborne);
            if (oppJumping)
            {
                if (!_obsOppJumpActive)
                {
                    _obsOppJumpActive = true;
                    _obsOppJumpTicks = 0;
                    _obsOppJumpDecided = false;
                    _obsOppJumpWillAntiAir = false;
                }

                if (!inHitstop)
                {
                    _obsOppJumpTicks++;
                    if (!_obsOppJumpDecided && _obsOppJumpTicks >= _profile.ReactionTicks)
                    {
                        _obsOppJumpDecided = true;
                        _obsOppJumpWillAntiAir = RollPercent(_profile.AntiAirChance);
                    }
                }
            }
            else
            {
                _obsOppJumpActive = false;
                _obsOppJumpTicks = 0;
                _obsOppJumpDecided = false;
                _obsOppJumpWillAntiAir = false;
            }

            // Quan sát ném đối thủ
            if (opp.Action == FighterAction.ThrowAttempt)
            {
                if (!inHitstop)
                {
                    _obsOppThrowTicks++;
                }

                _throwTechDecided = false;
                _throwTechWillPress = false;
                _throwTechPressed = false;
            }
            else if (self.Action == FighterAction.Thrown)
            {
                if (!inHitstop)
                {
                    _obsOppThrowTicks++;
                }

                if (!_throwTechDecided)
                {
                    _throwTechDecided = true;
                    _throwTechWillPress = RollPercent(_profile.TechChance);
                    _throwTechPressed = false;
                }
            }
            else
            {
                _obsOppThrowTicks = 0;
                _throwTechDecided = false;
                _throwTechWillPress = false;
                _throwTechPressed = false;
            }

            // Quan sát đòn hở bị đỡ (lợi thế đối thủ từ -6 trở xuống)
            if (self.Action == FighterAction.Blockstun)
            {
                if (oppAttacking && !_punishPending)
                {
                    int oppAdv = opp.CurrentMove.Blockstun - (opp.CurrentMove.Active - 1 + opp.CurrentMove.Recovery);
                    if (oppAdv <= -6)
                    {
                        _punishPending = true;
                        _punishAdvantage = -oppAdv;
                        _punishSeenTicks = 0;
                        _punishDecided = false;
                        _punishWillExecute = false;
                    }
                }

                if (_punishPending)
                {
                    _punishSeenTicks++;
                    if (!_punishDecided && _punishSeenTicks >= _profile.ReactionTicks)
                    {
                        _punishDecided = true;
                        _punishWillExecute = RollPercent(_profile.PunishChance);
                    }
                }
            }
            else if (_punishPending && !oppAttacking)
            {
                _punishPending = false;
            }
        }

        private FrameInput DecideThrowTech(FighterState self)
        {
            if (_throwTechWillPress &&
                !_throwTechPressed &&
                _obsOppThrowTicks >= _profile.ReactionTicks &&
                self.ActionTick < CombatConfig.ThrowTechWindow)
            {
                _throwTechPressed = true;
                CurrentStatus = "TECH";
                return new FrameInput(InputButtons.Light | InputButtons.Medium);
            }

            CurrentStatus = "THROWN";
            return default;
        }

        private FrameInput DecideComboCancel(
            MatchState state,
            FighterState self,
            FighterState opp,
            InputButtons forward,
            int dist)
        {
            if (self.CurrentAttackStance == AttackStance.Airborne || !self.HasHitCurrentMove)
            {
                _pendingCancelStep = 0;
                CurrentStatus = "ATTACK";
                return default;
            }

            bool hitConfirmed = opp.Action == FighterAction.Hitstun ||
                                opp.Action == FighterAction.AirHitstun;
            if (!hitConfirmed)
            {
                _pendingCancelStep = 0;
                CurrentStatus = "ATTACK";
                return default;
            }

            int comboCount = opp.ComboCount;
            if (comboCount >= _profile.ComboDepth)
            {
                _pendingCancelStep = 0;
                CurrentStatus = $"COMBO {comboCount}";
                return default;
            }

            // Đòn thường đất nối tiếp theo cấp: Nhẹ -> Vừa -> Mạnh -> Lao tới / Tuyệt kỹ.
            if (self.CurrentMoveKind == MoveKind.Normal)
            {
                bool isCrouchHeavy = self.CurrentAttackStance == AttackStance.Crouching &&
                                     self.CurrentMoveStrength == AttackStrength.Heavy;
                if (isCrouchHeavy)
                {
                    return default;
                }

                if (self.CurrentMoveStrength == AttackStrength.Light && _profile.ComboDepth >= 2)
                {
                    CurrentStatus = "COMBO 2";
                    if (ShouldPressCancelButton(state, 2))
                    {
                        return new FrameInput(InputButtons.Medium);
                    }

                    return default;
                }

                if (self.CurrentMoveStrength == AttackStrength.Medium && _profile.ComboDepth >= 3)
                {
                    // Mức Vừa (ComboDepth == 3) đầy nộ thì kết bằng Tuyệt kỹ ở đòn thứ 3.
                    if (_profile.ComboDepth == 3 &&
                        _profile.Difficulty != CpuDifficulty.Easy &&
                        self.Meter >= CombatConfig.MaxMeter)
                    {
                        CurrentStatus = "SUPER";
                        if (ShouldPressCancelButton(state, 3))
                        {
                            return new FrameInput(InputButtons.Super);
                        }

                        return default;
                    }

                    CurrentStatus = "COMBO 3";
                    if (ShouldPressCancelButton(state, 3))
                    {
                        return new FrameInput(InputButtons.Heavy);
                    }

                    return default;
                }

                if (self.CurrentMoveStrength == AttackStrength.Heavy && _profile.ComboDepth >= 4)
                {
                    // Đầy nộ: thay Lao tới bằng Tuyệt kỹ.
                    if (self.Meter >= CombatConfig.MaxMeter && _profile.Difficulty != CpuDifficulty.Easy)
                    {
                        CurrentStatus = "SUPER";
                        if (ShouldPressCancelButton(state, 4))
                        {
                            return new FrameInput(InputButtons.Super);
                        }

                        return default;
                    }

                    CurrentStatus = "COMBO 4";
                    if (ShouldPressCancelButton(state, 4))
                    {
                        return new FrameInput(forward | InputButtons.Special);
                    }

                    // Giữ hướng tiến để tick đầu sau hitstop nhận đúng Lao tới.
                    return new FrameInput(forward);
                }
            }

            // Chưởng gần trúng và đầy nộ -> nối Tuyệt kỹ (mức Vừa và Khó).
            if (self.CurrentMoveKind == MoveKind.SpecialProjectile &&
                _profile.Difficulty != CpuDifficulty.Easy &&
                self.Meter >= CombatConfig.MaxMeter &&
                dist <= 2600)
            {
                CurrentStatus = "SUPER";
                if (ShouldPressCancelButton(state, 5))
                {
                    return new FrameInput(InputButtons.Super);
                }
            }

            return default;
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

        private bool TryDecidePunish(
            FighterState self,
            FighterState opp,
            InputButtons forward,
            int dist,
            out FrameInput input)
        {
            input = default;
            if (!_punishDecided || !_punishWillExecute || opp.Action != FighterAction.Attacking)
            {
                _punishPending = false;
                return false;
            }

            _punishPending = false;
            _pendingCancelStep = 0;

            if (dist <= 940 && _punishAdvantage >= 4)
            {
                CurrentStatus = "PUNISH";
                input = new FrameInput(InputButtons.Light);
                return true;
            }

            if (dist <= 990 && _punishAdvantage >= 4)
            {
                CurrentStatus = "PUNISH";
                input = new FrameInput(InputButtons.Down | InputButtons.Light);
                return true;
            }

            if (dist <= 1190 && _punishAdvantage >= 7)
            {
                CurrentStatus = "PUNISH";
                input = new FrameInput(InputButtons.Down | InputButtons.Medium);
                return true;
            }

            if (dist <= 2200 && _punishAdvantage >= 14)
            {
                CurrentStatus = "PUNISH";
                input = new FrameInput(forward | InputButtons.Special);
                return true;
            }

            if (self.Meter >= CombatConfig.MaxMeter && dist <= 3000 && _punishAdvantage >= 4)
            {
                CurrentStatus = "PUNISH";
                input = new FrameInput(InputButtons.Super);
                return true;
            }

            return false;
        }

        private bool TryDecideAntiAir(FighterState self, FighterState opp, InputButtons back, int dist, out FrameInput input)
        {
            input = default;
            if (!_obsOppJumpActive || !_obsOppJumpDecided || !_obsOppJumpWillAntiAir)
            {
                return false;
            }

            if (opp.Action == FighterAction.JumpSquat)
            {
                return false;
            }

            bool movingToward = (opp.X < self.X && opp.VelX > 0) || (opp.X > self.X && opp.VelX < 0);
            if (!movingToward && dist > 800)
            {
                return false;
            }

            // Chém khi đối thủ ở tầm thấp lúc mới nhảy hoặc đang rơi vào tầm hitbox (Y: 600..2000).
            bool inHeightWindow = opp.Y <= 1300 || (opp.VelY <= 0 && opp.Y <= 2200);
            if (dist <= 900 && opp.Y >= 200 && inHeightWindow)
            {
                _obsOppJumpWillAntiAir = false;
                CurrentStatus = "ANTI-AIR";
                input = new FrameInput(InputButtons.Down | InputButtons.Special);
                return true;
            }

            // Đã quyết định chống nhảy: lùi nhẹ nếu đối thủ bay sát đầu để tránh bị vượt qua, rồi đợi nhịp chém.
            if (dist <= 1600)
            {
                CurrentStatus = "ANTI-AIR";
                input = dist < 700 ? new FrameInput(back) : default;
                return true;
            }

            return false;
        }

        private bool TryDecideBlockAttack(
            FighterState opp,
            InputButtons back,
            int dist,
            out FrameInput input)
        {
            input = default;
            if (!_obsOppAttackActive || !_obsOppAttackDecided || !_obsOppAttackWillBlock)
            {
                return false;
            }

            bool inThreatRange = dist <= 1600 ||
                                 opp.CurrentMoveKind == MoveKind.SpecialRush ||
                                 opp.CurrentMoveKind == MoveKind.Super;
            if (!inThreatRange)
            {
                return false;
            }

            CurrentStatus = "BLOCK";
            input = new FrameInput(_obsOppAttackBlockCrouch ? (back | InputButtons.Down) : back);
            return true;
        }

        private bool TryDecideBlockProjectile(FighterState self, ProjectileState oppProj, out FrameInput input)
        {
            input = default;
            if (!_obsProjActive || !_obsProjDecided || !_obsProjWillBlock || !oppProj.Active)
            {
                return false;
            }

            bool approaching = (oppProj.FacingRight && oppProj.X <= self.X) ||
                               (!oppProj.FacingRight && oppProj.X >= self.X);
            if (!approaching || Math.Abs(oppProj.X - self.X) > 850)
            {
                return false;
            }

            InputButtons projBack = oppProj.FacingRight ? InputButtons.Left : InputButtons.Right;
            CurrentStatus = "BLOCK";
            input = new FrameInput(projBack);
            return true;
        }

        private FrameInput DecideNeutral(
            MatchState state,
            FighterState self,
            ProjectileState selfProj,
            InputButtons forward,
            InputButtons back,
            int dist)
        {
            _pendingCancelStep = 0;

            if (_neutralTimer > 0)
            {
                _neutralTimer--;
                return ExecuteNeutralPlan(forward, back);
            }

            // Mức Dễ đầy nộ: thỉnh thoảng ra Tuyệt kỹ lung tung.
            if (_profile.Difficulty == CpuDifficulty.Easy &&
                self.Meter >= CombatConfig.MaxMeter &&
                dist <= 3000 &&
                RollPercent(12))
            {
                CurrentStatus = "SUPER";
                return new FrameInput(InputButtons.Super);
            }

            int roll = NextRange(100);

            // Xa (> 2500): tiến lại gần, thỉnh thoảng bắn chưởng.
            if (dist > FarDistance)
            {
                if (!selfProj.Active && roll < 22)
                {
                    CurrentStatus = "PROJECTILE";
                    return new FrameInput(InputButtons.Special);
                }

                _neutralPlan = NeutralPlan.Approach;
                _neutralTimer = 18 + NextRange(14);
                return ExecuteNeutralPlan(forward, back);
            }

            // Tầm trung (1100..2500): giữ khoảng cách, Ngồi Vừa, quét, chưởng, hoặc nhảy vào.
            if (dist >= MidDistance)
            {
                if (roll < 18 && dist <= 1250)
                {
                    CurrentStatus = "POKE";
                    return new FrameInput(InputButtons.Down | InputButtons.Medium);
                }

                if (roll >= 18 && roll < 28 && dist <= 1300)
                {
                    CurrentStatus = "SWEEP";
                    return new FrameInput(InputButtons.Down | InputButtons.Heavy);
                }

                if (roll >= 28 && roll < 40 && !selfProj.Active && dist >= 1500)
                {
                    CurrentStatus = "PROJECTILE";
                    return new FrameInput(InputButtons.Special);
                }

                if (roll >= 40 && roll < 50 && dist <= 1900)
                {
                    _neutralPlan = NeutralPlan.JumpIn;
                    _neutralTimer = 2;
                    CurrentStatus = "JUMP-IN";
                    return new FrameInput(InputButtons.Up | forward);
                }

                if (roll >= 50 && roll < 64 && Math.Abs(self.X) < 5500)
                {
                    _neutralPlan = NeutralPlan.Retreat;
                    _neutralTimer = 10 + NextRange(8);
                    return ExecuteNeutralPlan(forward, back);
                }

                _neutralPlan = NeutralPlan.Approach;
                _neutralTimer = 12 + NextRange(12);
                return ExecuteNeutralPlan(forward, back);
            }

            // Gần (< 1100): chuỗi Nhẹ, ném, áp sát, hoặc đỡ chờ.
            if (dist > 920)
            {
                if (roll < 75)
                {
                    _neutralPlan = NeutralPlan.Approach;
                    _neutralTimer = 6 + NextRange(6);
                    return ExecuteNeutralPlan(forward, back);
                }

                _neutralPlan = NeutralPlan.Idle;
                _neutralTimer = 8 + NextRange(6);
                return ExecuteNeutralPlan(forward, back);
            }

            if (roll < 48)
            {
                CurrentStatus = "ATTACK";
                return new FrameInput(InputButtons.Light);
            }

            if (dist <= 820 && roll < 68)
            {
                CurrentStatus = "THROW";
                return new FrameInput(InputButtons.Light | InputButtons.Medium);
            }

            if (roll < 84)
            {
                _neutralPlan = NeutralPlan.Idle;
                _neutralTimer = 8 + NextRange(6);
                return ExecuteNeutralPlan(forward, back);
            }

            _neutralPlan = NeutralPlan.Guard;
            _neutralTimer = 10 + NextRange(8);
            return ExecuteNeutralPlan(forward, back);
        }

        private FrameInput ExecuteNeutralPlan(InputButtons forward, InputButtons back)
        {
            switch (_neutralPlan)
            {
                case NeutralPlan.Approach:
                    CurrentStatus = "APPROACH";
                    return new FrameInput(forward);

                case NeutralPlan.Retreat:
                    CurrentStatus = "NEUTRAL";
                    return new FrameInput(back);

                case NeutralPlan.Guard:
                    CurrentStatus = "NEUTRAL";
                    return new FrameInput(back | InputButtons.Down);

                case NeutralPlan.JumpIn:
                    CurrentStatus = "JUMP-IN";
                    return new FrameInput(InputButtons.Up | forward);

                case NeutralPlan.Idle:
                default:
                    CurrentStatus = "NEUTRAL";
                    return default;
            }
        }

        private bool RollPercent(int chance)
        {
            if (chance <= 0)
            {
                return false;
            }

            if (chance >= 100)
            {
                return true;
            }

            return NextRange(100) < chance;
        }

        private int NextRange(int exclusiveMax)
        {
            uint val = NextRandom();
            return (int)(val % (uint)exclusiveMax);
        }

        private uint NextRandom()
        {
            uint x = _rngState == 0u ? DefaultSeed : _rngState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rngState = x;
            return x;
        }

        private static InputButtons ComputeBackButton(FighterState self, FighterState opp)
        {
            if (self.X < opp.X)
            {
                return InputButtons.Left;
            }

            if (self.X > opp.X)
            {
                return InputButtons.Right;
            }

            return self.FacingRight ? InputButtons.Left : InputButtons.Right;
        }

        private static InputButtons ComputeForwardButton(FighterState self, FighterState opp)
        {
            return ComputeBackButton(self, opp) == InputButtons.Left
                ? InputButtons.Right
                : InputButtons.Left;
        }
    }
}
