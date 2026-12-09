namespace Game.Services
{
    /// <summary>
    /// Starts the game again from Bootstrap, with a fresh set of services.
    /// Used after signing in to an account: every service then loads that player's data.
    /// </summary>
    public interface IGameRestart
    {
        void Restart();
    }
}
