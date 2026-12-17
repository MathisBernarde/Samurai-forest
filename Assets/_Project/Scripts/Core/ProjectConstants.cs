namespace SamuraiForest
{
    /// <summary>
    /// Noms exacts des tags Unity requis par les conventions du projet.
    /// À créer impérativement dans Project Settings > Tags and Layers.
    /// </summary>
    public static class GameTags
    {
        public const string Fruit = "Fruit";
        public const string Ring = "Ring";
        public const string Bomb = "Bomb";
        public const string Blade = "Blade";
        public const string Shield = "Shield";
    }

    /// <summary>
    /// États principaux de la boucle de jeu Samurai Forest.
    /// </summary>
    public enum GameState
    {
        WaitingToStart,
        Playing,
        GameOver
    }
}
