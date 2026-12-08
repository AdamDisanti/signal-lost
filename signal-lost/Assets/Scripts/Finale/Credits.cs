namespace SignalLost.Finale
{
    /// <summary>
    /// The end-of-game credits (Adam, 12-07), shown as cards after the ending (<see cref="FinaleFlight"/>): the title,
    /// "Developed by" with the team's names (no roles), then the school and course. Names as in docs/team.md.
    /// </summary>
    public static class Credits
    {
        public static readonly string[] Names = { "Adam Disanti", "Amanda Go", "Christian Reyes", "Lawson Gober", "Nicole Langel" };

        /// <summary>The names on one line, for the "Developed by" card.</summary>
        public static string Team => string.Join("   ·   ", Names);

        public const string School = "University of Central Florida";
        public const string Course = "AI For Game Programming";
    }
}
