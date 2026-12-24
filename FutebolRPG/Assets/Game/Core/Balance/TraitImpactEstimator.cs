using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Estima quanto cada traço ajuda a ganhar: dois times espelhados, e um titular de nível médio
    // de um deles recebe o traço. As mesmas sementes de partida são usadas com e sem o traço,
    // então a diferença mede o traço e não a sorte.
    public static class TraitImpactEstimator
    {
        // Por traço: ganho de taxa de vitória (pontos percentuais) em relação aos mesmos jogos sem o traço.
        public static Dictionary<string, float> Estimate(GameData data, int matchesPerTrait, ulong seed)
        {
            var rng = new XorShiftRandom(seed);
            var teams = LeagueGenerator.Generate(data, rng);
            // Um time do computador de força média (nível 2); se não houver, o primeiro do computador.
            var baseTeam = teams.FirstOrDefault(t => !t.IsUserControlled && t.StrengthTier == 2)
                           ?? teams.First(t => !t.IsUserControlled);
            var (formationId, lineup) = AiManager.ChooseLineup(baseTeam, data);
            baseTeam.FormationId = formationId;
            baseTeam.LineupIds = lineup;
            baseTeam.BenchIds = AiManager.ChooseBench(baseTeam, lineup, data.Tuning);

            var seeds = new ulong[matchesPerTrait];
            for (int i = 0; i < seeds.Length; i++) seeds[i] = (ulong)rng.Next(1, int.MaxValue);

            float baseline = Gain(baseTeam, null, null, data, seeds);
            var result = new Dictionary<string, float>();
            foreach (var trait in data.Traits.Values.OrderBy(t => t.Id, StringComparer.Ordinal))
            {
                string holder = MedianStarter(baseTeam, trait);
                result[trait.Id] = holder == null ? 0f : Gain(baseTeam, holder, trait.Id, data, seeds) - baseline;
            }
            return result;
        }

        // Titular de nível médio entre os que podem ter o traço (posição compatível). null = nenhum.
        static string MedianStarter(Team team, TraitDef trait)
        {
            var fits = team.LineupIds.Select(team.Find)
                .Where(p => Array.IndexOf(trait.Positions, p.Position) >= 0)
                .OrderBy(p => p.Level).ThenBy(p => p.Id, StringComparer.Ordinal)
                .ToList();
            return fits.Count == 0 ? null : fits[fits.Count / 2].Id;
        }

        // Taxa de vitória de A sobre B, com o traço (ou sem nada) no jogador 'holderId' de A.
        static float Gain(Team baseTeam, string holderId, string traitId, GameData data, ulong[] seeds)
        {
            int winsA = 0, winsB = 0;
            for (int i = 0; i < seeds.Length; i++)
            {
                var a = MirrorMatch.Copy(baseTeam, "A");
                var b = MirrorMatch.Copy(baseTeam, "B");
                if (traitId != null) a.Find("A_" + holderId).TraitIds.Add(traitId);
                int r = MirrorMatch.Play(a, b, aHome: i % 2 == 0, data, seeds[i],
                    rng => new SmartController(data, rng), rng => new SmartController(data, rng));
                if (r > 0) winsA++; else if (r < 0) winsB++;
            }
            return MirrorMatch.WinRateGainPoints(winsA, winsB, seeds.Length);
        }
    }
}
