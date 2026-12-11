using System;

namespace GamePK.Combat
{
    public sealed class CpuController
    {
        private const int PostBlockGuardDuration = 12;

        private readonly int _playerNumber;
        private CpuProfile _profile;
        private CpuRng _rng;
        private readonly CpuObserver _observer;
        private readonly CpuOffense _offense;
        private readonly CpuNeutral _neutral;

        private bool _pendingWakeup;
        private int _wakeupGuardTicks;
        private bool _wasInBlockstun;
        private bool _lastBlockWasCrouch;
        private int _postBlockGuardTicks;
        private bool _postBlockGuardCrouch;

        public int PlayerNumber => _playerNumber;
        public CpuProfile Profile => _profile;
        public uint RngState => _rng.State;
        public string CurrentStatus { get; private set; }
        public bool IsGuardWaiting => _neutral.IsGuardWaiting;

        public CpuController(int playerNumber, CpuProfile profile, uint seed = 1u)
            : this(playerNumber, profile, new CpuRng(seed), new CpuObserver(), new CpuOffense(), new CpuNeutral())
        {
        }

        private CpuController(
            int playerNumber,
            CpuProfile profile,
            CpuRng rng,
            CpuObserver observer,
            CpuOffense offense,
            CpuNeutral neutral)
        {
            _playerNumber = playerNumber == 1 ? 1 : 2;
            _profile = profile ?? CpuProfile.Normal;
            _rng = rng;
            _observer = observer;
            _offense = offense;
            _neutral = neutral;
            CurrentStatus = "IDLE";
        }

        public void SetProfile(CpuProfile profile)
        {
            _profile = profile ?? CpuProfile.Normal;
            ResetTransientState();
        }

        public void ResetTransientState()
        {
            _observer.Reset();
            _offense.Reset();
            _neutral.Reset();
            _pendingWakeup = false;
            _wakeupGuardTicks = 0;
            _wasInBlockstun = false;
            _lastBlockWasCrouch = false;
            _postBlockGuardTicks = 0;
            _postBlockGuardCrouch = false;
            CurrentStatus = "IDLE";
        }

        internal void ForceGuardWait(int ticks)
        {
            _neutral.ForceGuardWait(ticks);
        }

        public CpuController Clone()
        {
            return new CpuController(
                _playerNumber,
                _profile,
                _rng,
                _observer.Clone(),
                _offense.Clone(),
                _neutral.Clone())
            {
                _pendingWakeup = _pendingWakeup,
                _wakeupGuardTicks = _wakeupGuardTicks,
                _wasInBlockstun = _wasInBlockstun,
                _lastBlockWasCrouch = _lastBlockWasCrouch,
                _postBlockGuardTicks = _postBlockGuardTicks,
                _postBlockGuardCrouch = _postBlockGuardCrouch,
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

            _observer.Update(state, self, opp, oppProj, _profile, ref _rng);

            if (self.Action == FighterAction.Thrown)
            {
                FrameInput techInput = CpuDefense.DecideThrowTech(_observer, self, _profile, out string techStatus);
                CurrentStatus = techStatus;
                return techInput;
            }

            if (self.Action == FighterAction.KoLaunched || self.Action == FighterAction.KnockedDown)
            {
                _pendingWakeup = true;
                _wakeupGuardTicks = 0;
                CurrentStatus = "DOWN";
                return default;
            }

            if (IsBusyNonAttackAction(self.Action))
            {
                CurrentStatus = "BUSY";
                return default;
            }

            if (self.Action == FighterAction.Attacking)
            {
                FrameInput comboInput = _offense.DecideComboCancel(state, self, opp, forward, dist, _profile, out string comboStatus);
                CurrentStatus = comboStatus;
                return comboInput;
            }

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

            if (self.Action == FighterAction.Blockstun)
            {
                _wasInBlockstun = true;
                _lastBlockWasCrouch = self.IsCrouchBlocking;
                _postBlockGuardTicks = 0;
                CurrentStatus = "BLOCK";
                if (_observer.OppAttackActive && _observer.OppAttackDecided && _observer.OppAttackWillBlock)
                {
                    return new FrameInput(_observer.OppAttackBlockCrouch ? (back | InputButtons.Down) : back);
                }

                return new FrameInput(self.IsCrouchBlocking ? (back | InputButtons.Down) : back);
            }

            if (_pendingWakeup)
            {
                _pendingWakeup = false;
                if (_profile.Difficulty == CpuDifficulty.Hard && dist <= 950 && _rng.RollPercent(25))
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

            if (_observer.PunishPending &&
                _offense.TryDecidePunish(_observer, self, opp, forward, dist, out FrameInput punishInput, out string punishStatus))
            {
                _wasInBlockstun = false;
                _postBlockGuardTicks = 0;
                CurrentStatus = punishStatus;
                return punishInput;
            }

            // Vừa hết Blockstun: rút một lần theo GuardAfterBlockChance để giữ đỡ thêm 12 tick.
            if (_wasInBlockstun)
            {
                _wasInBlockstun = false;
                if (_rng.RollPercent(_profile.GuardAfterBlockChance))
                {
                    _postBlockGuardTicks = PostBlockGuardDuration;
                    _postBlockGuardCrouch = _lastBlockWasCrouch;
                }
            }

            if (CpuDefense.TryDecideAntiAir(_observer, self, opp, back, dist, out FrameInput antiAirInput, out string antiAirStatus))
            {
                _postBlockGuardTicks = 0;
                CurrentStatus = antiAirStatus;
                return antiAirInput;
            }

            bool standGuardOverride = CpuDefense.ShouldSwitchGuardToStanding(_observer, self, opp, dist);

            if (_postBlockGuardTicks > 0)
            {
                _postBlockGuardTicks--;
                CurrentStatus = "GUARD";
                bool crouch = _postBlockGuardCrouch && !standGuardOverride;
                return new FrameInput(crouch ? (back | InputButtons.Down) : back);
            }

            if (CpuDefense.TryDecideBlockAttack(_observer, opp, back, dist, out FrameInput blockInput, out string blockStatus))
            {
                CurrentStatus = blockStatus;
                return blockInput;
            }

            if (CpuDefense.TryDecideBlockProjectile(_observer, self, oppProj, out FrameInput projBlockInput, out string projStatus))
            {
                CurrentStatus = projStatus;
                return projBlockInput;
            }

            _offense.Reset();
            FrameInput neutralInput = _neutral.Decide(self, selfProj, forward, back, dist, standGuardOverride, _profile, ref _rng, out string neutralStatus);
            CurrentStatus = neutralStatus;
            return neutralInput;
        }

        private static bool IsBusyNonAttackAction(FighterAction action)
        {
            return action == FighterAction.Hitstun ||
                   action == FighterAction.AirHitstun ||
                   action == FighterAction.Throwing ||
                   action == FighterAction.ThrowAttempt ||
                   action == FighterAction.ThrowRecovering ||
                   action == FighterAction.JumpSquat ||
                   action == FighterAction.Landing;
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
