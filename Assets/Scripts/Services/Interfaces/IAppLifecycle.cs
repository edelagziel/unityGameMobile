using System;

namespace Game.Services
{
    /// <summary>
    /// Tells the screens that the player came back to the game (after a call, Home or another app).
    /// </summary>
    public interface IAppLifecycle
    {
        event Action Returned;
    }
}
