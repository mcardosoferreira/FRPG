namespace Game.Core
{
    public class Range
    {
        public float Min;
        public float Max;
        public bool Contains(float v) => v >= Min && v <= Max;
    }

    // Metas do balanceamento (balance-targets.json).
    public class BalanceTargets
    {
        public Range YouthLevelUps;
        public Range VeteranLevelUps;
        public Range GoalsPerMatch;
        public Range PaWinRateGainPoints;
        public Range StrongestTeamTitleRate;
        public float MaxTraitPickRateWhenOffered;
    }
}
