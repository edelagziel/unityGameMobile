using System.Threading.Tasks;

namespace Game.Services.Save
{
    /// <summary>
    /// Where <see cref="CloudSaveService"/> keeps its cloud copy.
    /// The game uses Unity Cloud Save; the tests use an in-memory store that can be "offline".
    /// </summary>
    public interface ICloudSaveStore
    {
        /// <summary>The signed-in player's ID, or null when not signed in.</summary>
        string PlayerId { get; }

        /// <summary>True when the player is signed in (it tries to sign in again if needed). False when offline.</summary>
        Task<bool> TryConnectAsync();

        /// <summary>The player's cloud save, or null if this player has never saved.</summary>
        Task<SaveSnapshot> LoadAsync();

        Task SaveAsync(SaveSnapshot snapshot);
    }
}
