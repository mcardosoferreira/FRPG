using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Tabela do campeonato, na ordem do Core. Só lê o estado.
    public class TableViewModel
    {
        // P = pontos, J = jogos, V/E/D = vitórias/empates/derrotas, GP/GC = gols pró/contra, SG = saldo.
        public class Row
        {
            public int Pos;
            public string TeamName;
            public int P, J, V, E, D, GP, GC, SG;
            public bool IsUser;
        }

        public List<Row> Rows = new List<Row>();

        public static TableViewModel From(GameSession g)
        {
            var vm = new TableViewModel();
            int pos = 0;
            foreach (var r in g.State.Table.Standings())
            {
                pos++;
                vm.Rows.Add(new Row
                {
                    Pos = pos,
                    TeamName = g.State.Teams.First(t => t.Id == r.TeamId).Name,
                    P = r.Points, J = r.Played, V = r.Won, E = r.Drawn, D = r.Lost,
                    GP = r.GoalsFor, GC = r.GoalsAgainst, SG = r.GoalDiff,
                    IsUser = r.TeamId == g.State.UserTeamId,
                });
            }
            return vm;
        }
    }
}
