namespace GamePK.Combat
{
    public sealed class MoveSet
    {
        public static readonly MoveSet Empty = new MoveSet(null, null, null);

        public MoveData Light { get; }
        public MoveData Medium { get; }
        public MoveData Heavy { get; }
        public MoveData CrouchLight { get; }
        public MoveData CrouchMedium { get; }
        public MoveData CrouchHeavy { get; }
        public MoveData AirLight { get; }
        public MoveData AirMedium { get; }
        public MoveData AirHeavy { get; }

        public MoveSet(MoveData light, MoveData medium, MoveData heavy)
            : this(light, medium, heavy, null, null, null, null, null, null)
        {
        }

        public MoveSet(
            MoveData light,
            MoveData medium,
            MoveData heavy,
            MoveData crouchLight,
            MoveData crouchMedium,
            MoveData crouchHeavy,
            MoveData airLight,
            MoveData airMedium,
            MoveData airHeavy)
        {
            Light = light;
            Medium = medium;
            Heavy = heavy;
            CrouchLight = crouchLight;
            CrouchMedium = crouchMedium;
            CrouchHeavy = crouchHeavy;
            AirLight = airLight;
            AirMedium = airMedium;
            AirHeavy = airHeavy;
        }
    }
}
