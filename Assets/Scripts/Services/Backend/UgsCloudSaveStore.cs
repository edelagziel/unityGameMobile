using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Services.Save;
using UnityCloudSave = Unity.Services.CloudSave.CloudSaveService;

namespace Game.Services.Backend
{
    /// <summary>
    /// Unity Cloud Save for <see cref="CloudSaveService"/>: the whole save under one key, "progress",
    /// in the signed-in player's data (development environment).
    /// </summary>
    public sealed class UgsCloudSaveStore : ICloudSaveStore
    {
        private const string CloudKey = "progress";
        private readonly UgsService ugs;

        public UgsCloudSaveStore(UgsService ugs) => this.ugs = ugs ?? throw new System.ArgumentNullException(nameof(ugs));

        public string PlayerId => ugs.PlayerId;

        public Task<bool> TryConnectAsync() => ugs.TrySignInAsync();

        public async Task<SaveSnapshot> LoadAsync()
        {
            var items = await UnityCloudSave.Instance.Data.Player.LoadAsync(new HashSet<string> { CloudKey });
            // A key that was never saved is simply missing: this player has no cloud save yet.
            return items.TryGetValue(CloudKey, out var item) ? item.Value.GetAs<SaveSnapshot>() : null;
        }

        public Task SaveAsync(SaveSnapshot snapshot) =>
            UnityCloudSave.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { CloudKey, snapshot } });
    }
}
