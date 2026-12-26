namespace LightSnack
{
    /// <summary>Clip names for one size of fish, shared by the player, followers and predators.</summary>
    public sealed class EatingSounds
    {
        public static readonly EatingSounds Small = new("Small");
        public static readonly EatingSounds Medium = new("Medium");
        public static readonly EatingSounds Large = new("Large");

        public readonly string Gulp;
        public readonly string Swallow;
        public readonly string Spit;
        readonly string[] chews;

        EatingSounds(string size)
        {
            Gulp = size + "_Gulp";
            Swallow = size + "_Swallow";
            Spit = size + "_Spit";
            chews = new[] { size + "_Chew_A", size + "_Chew_B", size + "_Chew_C" };
        }

        // Bait is about one world unit long, workers two, and fighters and tanks nearly three or more.
        public static EatingSounds ForLength(float length) =>
            length < 1.5f ? Small : length < 2.5f ? Medium : Large;

        public string Chew(int bite) => chews[bite % chews.Length];
    }
}
