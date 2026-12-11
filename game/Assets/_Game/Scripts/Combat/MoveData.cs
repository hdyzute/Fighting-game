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
        {
            Startup = startup;
            Active = active;
            Recovery = recovery;
            Damage = damage;
            Hitstun = hitstun;
            Hitstop = hitstop;
            Pushback = pushback;
            Hitbox = hitbox;
        }
    }
}
