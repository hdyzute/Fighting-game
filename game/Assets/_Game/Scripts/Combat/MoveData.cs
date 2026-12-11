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
        public int InvulnerableTicks { get; }
        public int ForwardSpeed { get; }
        public int ForwardStartTick { get; }
        public int ForwardEndTick { get; }
        public int ProjectileSpawnTick { get; }
        public int ProjectileSpawnOffsetX { get; }
        public int ProjectileSpawnY { get; }
        public int ProjectileWidth { get; }
        public int ProjectileHeight { get; }
        public int ProjectileSpeed { get; }

        public bool IsProjectileMove => ProjectileSpawnTick > 0;
        public int ActiveStartTick => Startup;
        public int ActiveEndTick => Startup + Active - 1;
        public int TotalTicks => IsProjectileMove && Active <= 0
            ? Startup + Recovery
            : Startup - 1 + Active + Recovery;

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
            bool knockdown = false,
            int invulnerableTicks = 0,
            int forwardSpeed = 0,
            int forwardStartTick = 0,
            int forwardEndTick = 0,
            int projectileSpawnTick = 0,
            int projectileSpawnOffsetX = 0,
            int projectileSpawnY = 0,
            int projectileWidth = 0,
            int projectileHeight = 0,
            int projectileSpeed = 0)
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
            InvulnerableTicks = invulnerableTicks;
            ForwardSpeed = forwardSpeed;
            ForwardStartTick = forwardStartTick;
            ForwardEndTick = forwardEndTick;
            ProjectileSpawnTick = projectileSpawnTick;
            ProjectileSpawnOffsetX = projectileSpawnOffsetX;
            ProjectileSpawnY = projectileSpawnY;
            ProjectileWidth = projectileWidth;
            ProjectileHeight = projectileHeight;
            ProjectileSpeed = projectileSpeed;
        }
    }
}
