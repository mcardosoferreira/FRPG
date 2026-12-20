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
        readonly Dictionary<string, TableRow> rows = new Dictionary<string, TableRow>();

        public LeagueTable(IEnumerable<string> teamIds)
        {
            foreach (var id in teamIds) rows[id] = new TableRow { TeamId = id };
        }

        public void Record(string homeId, string awayId, int homeGoals, int awayGoals)
        {
            if (!rows.ContainsKey(homeId) || !rows.ContainsKey(awayId))
                throw new ArgumentException("Time desconhecido na tabela.");
            Apply(rows[homeId], homeGoals, awayGoals);
            Apply(rows[awayId], awayGoals, homeGoals);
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
            return rows.Values
                .OrderByDescending(r => r.Points)
                .ThenByDescending(r => r.GoalDiff)
                .ThenByDescending(r => r.GoalsFor)
                .ThenBy(r => r.TeamId, StringComparer.Ordinal)
                .ToList();
        }
    }
}
