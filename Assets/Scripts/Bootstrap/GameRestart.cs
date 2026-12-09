using Game.Services;

namespace Game.Bootstrap
{
    /// <summary>Lets screens restart the game without knowing about the Bootstrap scope.</summary>
    public sealed class GameRestart : IGameRestart
    {
        public void Restart() => BootstrapLifetimeScope.Restart();
    }
}
