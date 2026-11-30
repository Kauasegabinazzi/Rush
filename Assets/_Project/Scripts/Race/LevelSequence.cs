namespace Rush.Race
{
    public static class LevelSequence
    {
        public const string TitleScene = "TitleScreen";
        public static readonly string[] Levels = { "Level1_Meadow", "Level2_Volcano", "Level3_Alien" };
        public static int IndexOf(string sceneName) => System.Array.IndexOf(Levels, sceneName);
    }
}
