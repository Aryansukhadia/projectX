namespace ProjectX.Core
{
    /// <summary>Physics layers. Kept in sync with ProjectSettings/TagManager by the project bootstrap.</summary>
    public static class Layers
    {
        public const int Default = 0;
        public const int Player = 6;
        public const int Enemy = 7;

        public const int EnvironmentMask = 1 << Default;
        public const int PlayerMask = 1 << Player;
        public const int EnemyMask = 1 << Enemy;
    }
}
