using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public class TableRow
    {
        public string TeamId;
        public int Played, Won, Drawn, Lost, GoalsFor, GoalsAgainst;
        public int Points;
        public int GoalDiff;
    }

    public class LeagueTable
    {
        const int PointsForWin = 3, PointsForDraw = 1;

        // Uma linha por time, na ordem em que os times foram dados. Lista pública para ir no save.
        public List<TableRow> Rows = new List<TableRow>();

        // Construtor vazio: usado ao carregar o save (as linhas vêm do JSON).
        public LeagueTable() { }

        public LeagueTable(IEnumerable<string> teamIds)
        {
            foreach (var id in teamIds)
            {
                if (Find(id) != null) throw new ArgumentException("Time repetido na tabela: " + id);
                Rows.Add(new TableRow { TeamId = id });
            }
        }

        TableRow Find(string id) => Rows.FirstOrDefault(r => r.TeamId == id);

        public void Record(string homeId, string awayId, int homeGoals, int awayGoals)
        {
            var home = Find(homeId);
            var away = Find(awayId);
            if (home == null || away == null)
                throw new ArgumentException("Time desconhecido na tabela.");
            Apply(home, homeGoals, awayGoals);
            Apply(away, awayGoals, homeGoals);
        }

        static void Apply(TableRow r, int goalsFor, int goalsAgainst)
        {
            r.Played++;
            r.GoalsFor += goalsFor;
            r.GoalsAgainst += goalsAgainst;
            r.GoalDiff = r.GoalsFor - r.GoalsAgainst;
            if (goalsFor > goalsAgainst) { r.Won++; r.Points += PointsForWin; }
            else if (goalsFor == goalsAgainst) { r.Drawn++; r.Points += PointsForDraw; }
            else r.Lost++;
        }

        // Ordem: pontos, saldo de gols, gols pró, id (para o resultado ser sempre o mesmo).
        public List<TableRow> Standings()
        {
            return Rows
                .OrderByDescending(r => r.Points)
                .ThenByDescending(r => r.GoalDiff)
                .ThenByDescending(r => r.GoalsFor)
                .ThenBy(r => r.TeamId, StringComparer.Ordinal)
                .ToList();
        }
    }
}
