using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Fim da temporada: campeão, posição final, objetivo e "a história do seu elenco". Só lê o estado.
    // Não olha a partida da rodada (CurrentFixture é null nesse momento): usa o Summary e a tabela.
    public class SeasonEndViewModel
    {
        public class PlayerRow
        {
            public string PlayerId, Name;
            public int LevelsGained;
            // Traços novos da temporada, com o nome em pt-BR.
            public List<string> TraitNames = new List<string>();
        }

        public string ChampionName = "";
        public bool UserIsChampion;
        public int UserFinalPosition;
        public bool ObjectiveMet;
        // O texto da diretoria ("Objetivo cumprido: ...").
        public string BoardText = "";
        public TableViewModel Table;
        // Escolhas de traço que o elenco ainda não fez (a tela mostra o aviso e um atalho).
        public int PendingTraitOffers;
        public bool HasPendingOffers => PendingTraitOffers > 0;
        // Do jogador que mais subiu para o que menos subiu (empate: ordem do elenco).
        public List<PlayerRow> Players = new List<PlayerRow>();

        public static SeasonEndViewModel From(GameSession g)
        {
            var resumo = g.Summary();
            var vm = new SeasonEndViewModel
            {
                ChampionName = resumo.ChampionId == null ? "" : g.State.Teams.First(t => t.Id == resumo.ChampionId).Name,
                UserIsChampion = resumo.ChampionId == g.State.UserTeamId,
                UserFinalPosition = resumo.FinalTable.FindIndex(r => r.TeamId == g.State.UserTeamId) + 1,
                ObjectiveMet = resumo.ObjectiveMet,
                Table = TableViewModel.From(g),
                PendingTraitOffers = TraitChoiceViewModel.LiveOfferCount(g),
            };
            vm.BoardText = ScreenTexts.BoardObjective(g.State.ObjectiveTopN, vm.ObjectiveMet);

            foreach (var (playerId, levels, traits) in resumo.UserPlayers)
            {
                vm.Players.Add(new PlayerRow
                {
                    PlayerId = playerId,
                    Name = g.UserTeam.Find(playerId)?.Name ?? "Jogador",
                    LevelsGained = levels,
                    TraitNames = traits.Select(id => g.Data.Traits.TryGetValue(id, out var t) ? t.Name : id).ToList(),
                });
            }
            vm.Players = vm.Players.OrderByDescending(p => p.LevelsGained).ToList(); // OrderBy é estável
            return vm;
        }
    }
}
