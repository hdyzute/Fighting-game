namespace GamePK.Combat
{
    public sealed class DummyController
    {
        private const uint DefaultSeed = 0x6D2B79F5u;
        private const int ModeCount = 9;

        private bool _blockAfterHitActive;
        private int _freeTicksSinceTouch;
        private bool _p1WasAttacking;
        private int _prevP1AttackTick;
        private int _prevP1ConsumedAttackTick;
        private bool _randomBlockDecision;

        public DummyMode Mode { get; private set; }
        public DummyTech Tech { get; private set; }
        public uint RngState { get; private set; }

        public DummyController(
            DummyMode mode = DummyMode.Stand,
            DummyTech tech = DummyTech.Off,
            uint seed = 1u)
        {
            Mode = mode;
            Tech = tech;
            RngState = seed == 0u ? DefaultSeed : seed;
            _prevP1ConsumedAttackTick = -1;
        }

        public void SetMode(DummyMode mode)
        {
            Mode = mode;
            ResetTransientState();
        }

        public void SetTech(DummyTech tech)
        {
            Tech = tech;
        }

        public DummyMode CycleMode()
        {
            DummyMode next = (DummyMode)(((int)Mode + 1) % ModeCount);
            SetMode(next);
            return next;
        }

        public DummyTech ToggleTech()
        {
            Tech = Tech == DummyTech.Off ? DummyTech.On : DummyTech.Off;
            return Tech;
        }

        public void ResetTransientState()
        {
            _blockAfterHitActive = false;
            _freeTicksSinceTouch = 0;
            _p1WasAttacking = false;
            _prevP1AttackTick = 0;
            _prevP1ConsumedAttackTick = -1;
            _randomBlockDecision = false;
        }

        public bool IsControllingP2(MatchRules rules)
        {
            return rules != null && rules.IsTraining && Mode != DummyMode.Off;
        }

        public FrameInput ComputeInput(MatchState state, MatchRules rules)
        {
            if (state == null || !IsControllingP2(rules))
            {
                return default;
            }

            if (state.Phase != MatchPhase.Fighting || state.IsRoundOver)
            {
                ResetTransientState();
                return default;
            }

            FighterState p1 = state.P1;
            FighterState p2 = state.P2;

            // Gỡ ném: đang bị bắt ném thì bấm Nhẹ + Vừa đúng tick thứ 3 của hoạt cảnh (ActionTick == 2 trước khi tăng lên 3).
            if (Tech == DummyTech.On && p2.Action == FighterAction.Thrown)
            {
                if (p2.ActionTick == CombatConfig.DummyThrowTechAnimTick - 1)
                {
                    return new FrameInput(InputButtons.Light | InputButtons.Medium);
                }

                return default;
            }

            if (Mode == DummyMode.BlockAfterFirstHit)
            {
                UpdateBlockAfterHitState(state);
            }
            else if (Mode == DummyMode.RandomBlock)
            {
                UpdateRandomBlockState(state);
            }

            switch (Mode)
            {
                case DummyMode.Stand:
                    return default;

                case DummyMode.Crouch:
                    return new FrameInput(InputButtons.Down);

                case DummyMode.Jump:
                    return new FrameInput(InputButtons.Up);

                case DummyMode.StandBlock:
                    return new FrameInput(ComputeBackButton(p1, p2));

                case DummyMode.CrouchBlock:
                    return new FrameInput(ComputeBackButton(p1, p2) | InputButtons.Down);

                case DummyMode.BlockAll:
                    return ComputeBlockAllInput(state);

                case DummyMode.BlockAfterFirstHit:
                    return _blockAfterHitActive ? ComputeBlockAllInput(state) : default;

                case DummyMode.RandomBlock:
                    return _randomBlockDecision ? ComputeBlockAllInput(state) : default;

                case DummyMode.Off:
                default:
                    return default;
            }
        }

        public DummyController Clone()
        {
            return new DummyController(Mode, Tech, RngState)
            {
                _blockAfterHitActive = _blockAfterHitActive,
                _freeTicksSinceTouch = _freeTicksSinceTouch,
                _p1WasAttacking = _p1WasAttacking,
                _prevP1AttackTick = _prevP1AttackTick,
                _prevP1ConsumedAttackTick = _prevP1ConsumedAttackTick,
                _randomBlockDecision = _randomBlockDecision
            };
        }

        private void UpdateBlockAfterHitState(MatchState state)
        {
            FighterAction p2Action = state.P2.Action;

            if (IsHitAction(p2Action))
            {
                _blockAfterHitActive = true;
                _freeTicksSinceTouch = 0;
                return;
            }

            if (!_blockAfterHitActive || state.HitstopTicks > 0)
            {
                return;
            }

            if (IsTouchedOrLockedAction(p2Action))
            {
                _freeTicksSinceTouch = 0;
                return;
            }

            _freeTicksSinceTouch++;
            if (_freeTicksSinceTouch >= CombatConfig.DummyBlockAfterHitResetTicks)
            {
                _blockAfterHitActive = false;
                _freeTicksSinceTouch = 0;
            }
        }

        private void UpdateRandomBlockState(MatchState state)
        {
            if (state.HitstopTicks > 0)
            {
                return;
            }

            FighterState p1 = state.P1;
            bool p1Attacking = p1.Action == FighterAction.Attacking && p1.CurrentMove != null;

            if (!p1Attacking)
            {
                _p1WasAttacking = false;
                _prevP1AttackTick = 0;
                return;
            }

            bool isNewAttack = !_p1WasAttacking ||
                               p1.ActionTick < _prevP1AttackTick ||
                               p1.LastConsumedAttackTick != _prevP1ConsumedAttackTick;

            if (isNewAttack)
            {
                _randomBlockDecision = ((NextRandom() >> 16) & 1u) != 0;
            }

            _p1WasAttacking = true;
            _prevP1AttackTick = p1.ActionTick;
            _prevP1ConsumedAttackTick = p1.LastConsumedAttackTick;
        }

        private uint NextRandom()
        {
            uint x = RngState == 0u ? DefaultSeed : RngState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            RngState = x;
            return x;
        }

        private static FrameInput ComputeBlockAllInput(MatchState state)
        {
            FighterState p1 = state.P1;
            FighterState p2 = state.P2;
            bool p1Attacking = p1.Action == FighterAction.Attacking && p1.CurrentMove != null;
            bool p2InBlockstun = p2.Action == FighterAction.Blockstun;
            bool projectileNear = state.P1Projectile.Active &&
                                  System.Math.Abs(state.P1Projectile.X - p2.X) <= 850;

            if (!p1Attacking && !p2InBlockstun && !projectileNear)
            {
                return default;
            }

            if (projectileNear && !p1Attacking && !p2InBlockstun)
            {
                return new FrameInput(state.P1Projectile.FacingRight ? InputButtons.Left : InputButtons.Right);
            }

            InputButtons back = ComputeBackButton(p1, p2);

            if (p1Attacking)
            {
                if (p1.CurrentMove.HitLevel == HitLevel.Low)
                {
                    return new FrameInput(back | InputButtons.Down);
                }

                return new FrameInput(back);
            }

            return p2.IsCrouchBlocking
                ? new FrameInput(back | InputButtons.Down)
                : new FrameInput(back);
        }

        private static InputButtons ComputeBackButton(FighterState p1, FighterState p2)
        {
            // Luật cross-up TASK-008: hướng lùi tính theo vị trí X của đối thủ (người 1).
            if (p2.X < p1.X)
            {
                return InputButtons.Left;
            }

            if (p2.X > p1.X)
            {
                return InputButtons.Right;
            }

            return p2.FacingRight ? InputButtons.Left : InputButtons.Right;
        }

        private static bool IsHitAction(FighterAction action)
        {
            return action == FighterAction.Hitstun ||
                   action == FighterAction.AirHitstun ||
                   action == FighterAction.KnockedDown ||
                   action == FighterAction.Thrown;
        }

        private static bool IsTouchedOrLockedAction(FighterAction action)
        {
            return action == FighterAction.Hitstun ||
                   action == FighterAction.AirHitstun ||
                   action == FighterAction.Blockstun ||
                   action == FighterAction.KnockedDown ||
                   action == FighterAction.Thrown ||
                   action == FighterAction.Throwing ||
                   action == FighterAction.KoLaunched;
        }
    }
}
