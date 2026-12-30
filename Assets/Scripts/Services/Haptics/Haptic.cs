namespace Game.Services.Haptics
{
    /// <summary>The moments the player can feel. Each platform decides how a moment feels.</summary>
    public enum Haptic
    {
        /// <summary>A tiny tick: a small confirmation, or a lost battle.</summary>
        Tap,

        /// <summary>A click: the battle starts.</summary>
        BattleStart,

        /// <summary>A strong click: the battle is won.</summary>
        Win
    }
}
