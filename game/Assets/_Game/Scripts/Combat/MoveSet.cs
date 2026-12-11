namespace GamePK.Combat
{
    public sealed class MoveSet
    {
        public static readonly MoveSet Empty = new MoveSet(null, null, null);

        public MoveData Light { get; }
        public MoveData Medium { get; }
        public MoveData Heavy { get; }

        public MoveSet(MoveData light, MoveData medium, MoveData heavy)
        {
            Light = light;
            Medium = medium;
            Heavy = heavy;
        }
    }
}
