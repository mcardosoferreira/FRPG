using System;
using System.Collections.Generic;

namespace Game.Core
{
    public class Fixture
    {
        public string HomeId;
        public string AwayId;
    }

    public static class Schedule
    {
        // Turno e returno pelo "método do círculo": o primeiro time fica parado e os outros giram.
        // O returno repete as rodadas do turno com o mando invertido.
        public static List<List<Fixture>> DoubleRoundRobin(IReadOnlyList<string> teamIds)
        {
            int n = teamIds.Count;
            if (n < 2 || n % 2 != 0) throw new ArgumentException("Precisa de um número par de times (>= 2).");

            var circle = new List<string>(teamIds);
            var firstLeg = new List<List<Fixture>>();
            for (int round = 0; round < n - 1; round++)
            {
                var games = new List<Fixture>();
                for (int i = 0; i < n / 2; i++)
                {
                    string a = circle[i], b = circle[n - 1 - i];
                    // O time fixo (posição 0) alterna o mando a cada rodada; os demais alternam pela posição.
                    bool aHome = (i == 0) ? round % 2 == 0 : i % 2 == 0;
                    games.Add(aHome ? new Fixture { HomeId = a, AwayId = b } : new Fixture { HomeId = b, AwayId = a });
                }
                firstLeg.Add(games);

                // Gira: o último vai para a posição 1, mantendo o primeiro fixo.
                var last = circle[n - 1];
                circle.RemoveAt(n - 1);
                circle.Insert(1, last);
            }

            var all = new List<List<Fixture>>(firstLeg);
            foreach (var round in firstLeg)
            {
                var back = new List<Fixture>();
                foreach (var f in round) back.Add(new Fixture { HomeId = f.AwayId, AwayId = f.HomeId });
                all.Add(back);
            }
            return all;
        }
    }
}
