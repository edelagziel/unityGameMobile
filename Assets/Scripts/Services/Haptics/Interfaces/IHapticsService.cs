namespace Game.Services.Haptics
{
    /// <summary>
    /// Short vibrations. Screens say which moment happened, never how to vibrate.
    /// Does nothing when the Vibration setting is off.
    /// </summary>
    public interface IHapticsService
    {
        void Play(Haptic haptic);
    }
}
