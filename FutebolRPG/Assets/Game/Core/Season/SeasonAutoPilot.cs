using System;
using System.Linq;

namespace Game.Core
{
    // Joga a semana do usuário no automático (testes, relatório da temporada e simulação de balanceamento).
    // Usa só a API pública de GameSession, como a interface faria.
    public static class SeasonAutoPilot
    {
        // Eventos: escolha 0. Traços: primeira opção válida de cada oferta (ou deixa pendente).
        // Habilidades: a mais barata disponível. Treino e escalação: as mesmas regras da IA.
        // Partida: SmartController nos dois lados.
        public static PostMatchReport PlayWeek(GameSession g, bool keepTraitOffersPending = false)
        {
            if (g.IsSeasonOver) throw new InvalidOperationException("A temporada já acabou.");
            var data = g.Data;
            var user = g.UserTeam;

            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            if (!keepTraitOffersPending) PickFirstTraits(g);
            SpendSkillPoints(g);

            g.SetTraining(AiManager.UserAutoTrainingPlan(user, CoachService.TrainingSlotsFor(g.State.Coach, data), data.Tuning));
            // Treina (e recupera a fadiga) antes de escalar, como os times do computador.
            g.ApplyTraining();
            var (formationId, ids) = AiManager.ChooseLineup(user, data);
            g.SetLineup(formationId, ids);

            var sim = g.StartUserMatch();
            var ai = g.CreateAiController();
            MatchRunner.RunToEnd(sim, ai, ai);
            return g.FinishRound(sim);
        }

        static void PickFirstTraits(GameSession g)
        {
            foreach (var p in g.UserTeam.Squad)
            {
                int i = 0;
                while (i < p.PendingTraitOffers.Count)
                {
                    var eligible = TraitOffers.Eligible(p, g.Data);
                    var pick = p.PendingTraitOffers[i].FirstOrDefault(eligible.Contains);
                    if (pick == null) { i++; continue; } // nenhuma opção válida: fica pendente
                    g.ChooseTrait(p.Id, i, pick);      // a oferta sai da lista; o índice i agora é a próxima
                }
            }
        }

        // Compra a habilidade mais barata (empate: id) enquanto der.
        static void SpendSkillPoints(GameSession g)
        {
            var skills = g.Data.Skills.Values.OrderBy(s => s.Cost).ThenBy(s => s.Id, StringComparer.Ordinal).ToList();
            bool bought = true;
            while (bought)
            {
                bought = false;
                foreach (var s in skills)
                    if (g.UnlockSkill(s.Id) == UnlockResult.Ok) { bought = true; break; }
            }
        }
    }
}
