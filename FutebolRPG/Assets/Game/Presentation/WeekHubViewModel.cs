using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // O que a tela da semana (hub) mostra. Só lê o estado; não muda a sessão.
    public class WeekHubViewModel
    {
        public string TeamName = "";
        // Rodada da semana (1 a TotalRounds). No fim da temporada fica igual a TotalRounds.
        public int Round;
        public int TotalRounds;
        // Adversário da rodada. No fim da temporada: nome vazio, posição 0, sem escalação.
        public string OpponentName = "";
        public bool IsHome;
        // Posições na tabela (1 = líder). 0 = não se aplica.
        public int OpponentPosition;
        // Nomes dos 11 titulares do adversário; vazia se o técnico não tem a habilidade que revela.
        public List<string> OpponentLineup = new List<string>();
        public int UserPosition;
        // A diretoria pede para terminar entre os ObjectiveTopN primeiros.
        public int ObjectiveTopN;
        public string ObjectiveText = "";
        // A formação confirmada e se a escalação dela vale para jogar.
        public string FormationName = "";
        public bool LineupReady;
        public int PendingEvents;
        // Ofertas de traço ainda não escolhidas e com opção válida, somadas no elenco todo.
        public int PendingTraitOffers;
        public bool HasPendingOffers => PendingTraitOffers > 0;
        public int SkillPoints;
        public bool TrainingDone;
        public bool CanPlay;
        // Por que não dá para jogar (null quando CanPlay).
        public string PlayBlockedReason;

        public static WeekHubViewModel From(GameSession g)
        {
            var s = g.State;
            var table = s.Table.Standings();
            var vm = new WeekHubViewModel
            {
                TeamName = g.UserTeam.Name,
                FormationName = g.Data.Formations.TryGetValue(g.UserTeam.FormationId, out var f) ? f.Name : g.UserTeam.FormationId,
                LineupReady = GameSession.LineupError(g.UserTeam, g.UserTeam.LineupIds) == null,
                ObjectiveTopN = s.ObjectiveTopN,
                TotalRounds = s.Schedule.Count,
                // CurrentRound = rodadas já jogadas; no fim da temporada não existe "próxima".
                Round = g.IsSeasonOver ? s.Schedule.Count : s.CurrentRound + 1,
                UserPosition = table.FindIndex(r => r.TeamId == s.UserTeamId) + 1,
                ObjectiveText = "Diretoria: terminar entre os " + s.ObjectiveTopN + " primeiros",
                PendingEvents = s.PendingEvents.Count,
                PendingTraitOffers = TraitChoiceViewModel.LiveOfferCount(g),
                SkillPoints = s.Coach.SkillPoints,
                TrainingDone = s.TrainingDoneThisWeek,
            };

            // Fim da temporada: CurrentFixture é null, então nem olha o adversário.
            var fixture = g.IsSeasonOver ? null : g.CurrentFixture;
            if (fixture != null)
            {
                vm.IsHome = fixture.HomeId == s.UserTeamId;
                string oppId = vm.IsHome ? fixture.AwayId : fixture.HomeId;
                var opp = s.Teams.First(t => t.Id == oppId);
                vm.OpponentName = opp.Name;
                vm.OpponentPosition = table.FindIndex(r => r.TeamId == oppId) + 1;
                if (CoachService.CanSeeOpponentLineup(s.Coach, g.Data))
                    vm.OpponentLineup = opp.LineupIds.Select(id => opp.Find(id)?.Name).Where(n => n != null).ToList();
            }

            vm.PlayBlockedReason = BlockedReason(g);
            vm.CanPlay = vm.PlayBlockedReason == null;
            return vm;
        }

        // O número no bloco do menu: o que espera uma decisão naquela tela (0 = nada).
        public int CountFor(ScreenId id)
        {
            switch (id)
            {
                case ScreenId.Evento: return PendingEvents;
                case ScreenId.Elenco: return PendingTraitOffers;
                case ScreenId.Tecnico: return SkillPoints;
                default: return 0;
            }
        }

        static string BlockedReason(GameSession g)
        {
            if (g.IsSeasonOver) return "A temporada acabou.";
            if (g.State.PendingEvents.Count > 0) return "Resolva os eventos da semana.";
            // A regra da escalação é a do Core; aqui só mostramos a mensagem dele.
            string error = GameSession.LineupError(g.UserTeam, g.UserTeam.LineupIds);
            return error == null ? null : "Escalação inválida: " + error;
        }
    }
}
