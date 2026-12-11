namespace GamePK.Combat
{
    public struct FighterState
    {
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public bool FacingRight { get; internal set; }
        public FighterAction Action { get; internal set; }
        public int ActionTick { get; internal set; }
        public int VelX { get; internal set; }
        public int VelY { get; internal set; }
        public int Health { get; internal set; }
        public int Meter { get; internal set; }
        public MoveData CurrentMove { get; internal set; }
        public AttackStrength CurrentMoveStrength { get; internal set; }
        public AttackStance CurrentAttackStance { get; internal set; }
        public MoveKind CurrentMoveKind { get; internal set; }
        public bool HasHitCurrentMove { get; internal set; }
        public bool HasUsedAirAttack { get; internal set; }
        public bool WasHitInCurrentHitstop { get; internal set; }
        public bool WasBlockedInCurrentHitstop { get; internal set; }
        public bool IsCrouchBlocking { get; internal set; }
        public int ComboCount { get; internal set; }
        public int ComboDamage { get; internal set; }
        public bool ThrowBackward { get; internal set; }
        public int ThrowStartX { get; internal set; }
        public int ThrowTargetX { get; internal set; }

        internal int PendingJumpVelX { get; set; }
        internal int HitstunDuration { get; set; }
        internal int BlockstunDuration { get; set; }
        internal int KnockdownDuration { get; set; }
        internal int ThrowRecoveryDuration { get; set; }
        internal int ThrowGrabTick { get; set; }
        internal bool StartedViaChainCancel { get; set; }
        internal int LastConsumedAttackTick { get; set; }
        internal int LastContactTick { get; set; }
        internal int ChainCancelTicksRemaining { get; set; }
        internal int PushbackTicksRemaining { get; set; }
        internal int PushbackPerTick { get; set; }
        internal int PushbackFirstTickExtra { get; set; }
        internal int PushbackDir { get; set; }

        internal FighterState(int x, int y, bool facingRight)
        {
            X = x;
            Y = y;
            FacingRight = facingRight;
            Action = FighterAction.Standing;
            ActionTick = 0;
            VelX = 0;
            VelY = 0;
            Health = CombatConfig.MaxHealth;
            Meter = 0;
            CurrentMove = null;
            CurrentMoveStrength = AttackStrength.None;
            CurrentAttackStance = AttackStance.Standing;
            CurrentMoveKind = MoveKind.None;
            HasHitCurrentMove = false;
            HasUsedAirAttack = false;
            WasHitInCurrentHitstop = false;
            WasBlockedInCurrentHitstop = false;
            IsCrouchBlocking = false;
            ComboCount = 0;
            ComboDamage = 0;
            ThrowBackward = false;
            ThrowStartX = 0;
            ThrowTargetX = 0;
            PendingJumpVelX = 0;
            HitstunDuration = 0;
            BlockstunDuration = 0;
            KnockdownDuration = 0;
            ThrowRecoveryDuration = 0;
            ThrowGrabTick = -1;
            StartedViaChainCancel = false;
            LastConsumedAttackTick = -1;
            LastContactTick = -1;
            ChainCancelTicksRemaining = 0;
            PushbackTicksRemaining = 0;
            PushbackPerTick = 0;
            PushbackFirstTickExtra = 0;
            PushbackDir = 0;
        }
    }
}
