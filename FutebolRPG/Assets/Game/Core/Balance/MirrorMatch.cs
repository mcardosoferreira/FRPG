using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Game.Core
{
    // Partidas entre dois times espelhados: as duas cópias do mesmo elenco, para medir
    // só o efeito de uma diferença (um traço a mais, o uso dos PA).
    internal static class MirrorMatch
    {
        // Cópia independente do time, com ids novos (prefixo) para os dois lados não se confundirem.
        public static Team Copy(Team source, string newId)
        {
            var copy = JsonConvert.DeserializeObject<Team>(JsonConvert.SerializeObject(source),
                new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
            string Map(string id) => newId + "_" + id;
            copy.Id = newId;
            copy.Name = source.Name + " (" + newId + ")";
            copy.IsUserControlled = false;
            foreach (var p in copy.Squad) p.Id = Map(p.Id);
            copy.LineupIds = source.LineupIds.Select(Map).ToList();
            copy.BenchIds = source.BenchIds.Select(Map).ToList();
            copy.PartnershipGames = new Dictionary<string, int>();
            return copy;
        }

        // Joga uma partida A x B (ou B x A, se aHome = false) com técnicos padrão.
        // O controlador de cada lado é criado com o gerador da própria partida.
        // Devolve +1 se A venceu, -1 se B venceu, 0 no empate.
        public static int Play(Team a, Team b, bool aHome, GameData data, ulong seed,
                               System.Func<IRandom, IMatchController> controllerA,
                               System.Func<IRandom, IMatchController> controllerB)
        {
            var rng = new XorShiftRandom(seed);
            var setup = new MatchSetup
            {
                Home = aHome ? a : b, Away = aHome ? b : a,
                HomeCoach = new Coach(), AwayCoach = new Coach(),
            };
            var sim = new MatchSimulation(setup, data, rng);
            var ctrlA = controllerA(rng);
            var ctrlB = controllerB(rng);
            var r = MatchRunner.RunToEnd(sim, aHome ? ctrlA : ctrlB, aHome ? ctrlB : ctrlA);
            int goalsA = aHome ? r.HomeGoals : r.AwayGoals;
            int goalsB = aHome ? r.AwayGoals : r.HomeGoals;
            return goalsA > goalsB ? 1 : goalsA < goalsB ? -1 : 0;
        }

        // Ganho de taxa de vitória de A, em pontos percentuais: (vitórias A − vitórias B) / partidas × 100 / 2.
        // Ex.: A vence 50% e B 25% → 12,5 pontos.
        public static float WinRateGainPoints(int winsA, int winsB, int matches)
            => matches == 0 ? 0f : (winsA - winsB) * 100f / matches / 2f;
    }
}
