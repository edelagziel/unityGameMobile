using System;
using System.Diagnostics;

namespace Game.ScreenNavigation
{
    public sealed class LevelModel
    {
        private readonly Stopwatch elapsed = new Stopwatch();
        public bool Active { get; private set; }
        public bool Completed { get; private set; }
        public int DurationSec => (int)Math.Min(int.MaxValue, elapsed.Elapsed.TotalSeconds);

        public bool Begin()
        {
            if (Active) return false;
            Completed = false;
            Active = true;
            elapsed.Restart();
            return true;
        }

        public bool Complete()
        {
            if (!Active || Completed) return false;
            Completed = true; // Set before granting: synchronous observers cannot finish twice.
            elapsed.Stop();
            return true;
        }

        public void Leave() { Active = false; elapsed.Stop(); }
    }
}
