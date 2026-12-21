namespace Game.Core
{
    public static class MatchRunner
    {
        // Joga a partida inteira, chamando o controlador de cada lado que decide em cada pausa.
        public static MatchResult RunToEnd(MatchSimulation sim, IMatchController home, IMatchController away)
        {
            while (!sim.IsFinished)
            {
                sim.Advance();
                var decision = sim.PendingDecision;
                if (decision == null) continue;
                foreach (var side in decision.Sides)
                    (side == Side.Home ? home : away).Decide(sim, side);
                sim.ContinueAfterDecision();
            }
            return sim.ToResult();
        }
    }
}
