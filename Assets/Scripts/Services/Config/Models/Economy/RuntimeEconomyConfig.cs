namespace Game.Services.Config
{
    /// <summary>A session's economy values, copied from the asset and any validated overrides.</summary>
    public sealed class RuntimeEconomyConfig : IEconomyConfig
    {
        public RuntimeEconomyConfig(BattleRewards battleRewards, PriceCurve upgrade)
        {
            BattleRewards = battleRewards;
            Upgrade = upgrade;
        }

        public BattleRewards BattleRewards { get; }
        public PriceCurve Upgrade { get; }
    }
}
