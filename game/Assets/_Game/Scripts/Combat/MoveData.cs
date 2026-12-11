namespace GamePK.Combat
{
    public sealed class MoveData
    {
        public int Startup { get; }
        public int Active { get; }
        public int Recovery { get; }
        public int Damage { get; }
        public int Hitstun { get; }
        public int Hitstop { get; }
        public int Pushback { get; }
        public Box Hitbox { get; }
        public HitLevel HitLevel { get; }
        public int Blockstun { get; }
        public int BlockHitstop { get; }
        public int BlockPushback { get; }
        public bool Knockdown { get; }

        public int ActiveStartTick => Startup;
        public int ActiveEndTick => Startup + Active - 1;
        public int TotalTicks => Startup - 1 + Active + Recovery;

        public MoveData(
            int startup,
            int active,
            int recovery,
            int damage,
            int hitstun,
            int hitstop,
            int pushback,
            Box hitbox)
            : this(startup, active, recovery, damage, hitstun, hitstop, pushback, hitbox, HitLevel.Mid, hitstun, hitstop, pushback, false)
        {
        }

        public MoveData(
            int startup,
            int active,
            int recovery,
            int damage,
            int hitstun,
            int hitstop,
            int pushback,
            Box hitbox,
            HitLevel hitLevel,
            int blockstun,
            int blockHitstop,
            int blockPushback,
            bool knockdown = false)
        {
            Startup = startup;
            Active = active;
            Recovery = recovery;
            Damage = damage;
            Hitstun = hitstun;
            Hitstop = hitstop;
            Pushback = pushback;
            Hitbox = hitbox;
            HitLevel = hitLevel;
            Blockstun = blockstun;
            BlockHitstop = blockHitstop;
            BlockPushback = blockPushback;
            Knockdown = knockdown;
        }
    }
}
