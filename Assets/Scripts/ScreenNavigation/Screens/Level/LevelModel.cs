namespace Game.ScreenNavigation
{
    public sealed class LevelModel
    {
        // Game time, not the wall clock: it grows only through Tick, so it stops when the game stops.
        private float elapsedSec;

        public bool Active { get; private set; }
        public bool Completed { get; private set; }

        /// <summary>A battle is being played right now: it started, and nobody won, lost or left yet.</summary>
        public bool Running => Active && !Completed;

        public int DurationSec => (int)elapsedSec;

        public bool Begin()
        {
            if (Active) return false;
            Completed = false;
            Active = true;
            elapsedSec = 0f;
            return true;
        }

        /// <summary>Called every frame with Time.deltaTime.</summary>
        public void Tick(float deltaTime)
        {
            if (Running) elapsedSec += deltaTime;
        }

        public bool Complete()
        {
            if (!Running) return false;
            Completed = true; // Set before granting: synchronous observers cannot finish twice.
            return true;
        }

        public void Leave() => Active = false;
    }
}
