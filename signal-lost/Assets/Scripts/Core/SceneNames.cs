namespace SignalLost.Core
{
    /// <summary>Scene names used for loading (they must be in File > Build Profiles > Scene List).</summary>
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        /// <summary>The night before the crash (12-06): "New Game" plays it, and it loads <see cref="FirstLevel"/>.</summary>
        public const string Prologue = "Prologue";
        /// <summary>The first playable level (the Tutorial, which opens on the crash).</summary>
        public const string FirstLevel = "Tutorial Demo";
    }
}
