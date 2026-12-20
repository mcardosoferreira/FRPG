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

        // Como as métricas são medidas (não são metas).
        // Veterano = jogador com pelo menos esta idade...
        public int VeteranMinAge;
        // ... que entrou em campo em pelo menos estas partidas na temporada.
        public int VeteranMinMatches;
        // Partidas espelhadas (com PA x sem PA) por temporada simulada.
        public int PaMatchesPerSeason;
        // Partidas espelhadas por traço para estimar o impacto de cada traço.
        public int ImpactMatchesPerTrait;
    }
}
