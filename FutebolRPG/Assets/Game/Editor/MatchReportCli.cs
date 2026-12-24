using System;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace FutebolRPG.EditorTools
{
    // Joga uma partida (time 0 × time 1, os dois com SmartController) e escreve Reports/partida.txt.
    // Uso: Unity.exe -batchmode -quit -nographics -projectPath FutebolRPG
    //      -executeMethod FutebolRPG.EditorTools.MatchReportCli.Run -seed 1 -logFile -
    public static class MatchReportCli
    {
        public static void Run()
        {
            try
            {
                int seed = ReadIntArg("-seed", 1);
                string path = Write(seed, ReadIntArg("-traits", 0) == 1);
                Debug.Log("Relatório da partida escrito em " + path);
            }
            catch (Exception e)
            {
                Debug.LogError("MatchReportCli falhou: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        static string Write(int seed, bool withTraits)
        {
            var data = GameDataLoader.LoadFromDirectory(Path.Combine(Application.streamingAssetsPath, "Data"));
            var teams = LeagueGenerator.Generate(data, new XorShiftRandom((ulong)seed));
            var formation = data.Formations["4-4-2"];
            var setup = new MatchSetup { Home = teams[0], Away = teams[1], HomeCoach = new Coach(), AwayCoach = new Coach() };
            AutoLineup.Apply(setup.Home, formation, data.Tuning);
            AutoLineup.Apply(setup.Away, formation, data.Tuning);
            if (withTraits) GiveDemoTraits(data, setup.Home, setup.Away);

            var sim = new MatchSimulation(setup, data, new XorShiftRandom((ulong)seed));
            int paHome = sim.ActionPoints(Side.Home), paAway = sim.ActionPoints(Side.Away);
            var result = MatchRunner.RunToEnd(sim,
                new SmartController(data, new XorShiftRandom((ulong)seed + 1)),
                new SmartController(data, new XorShiftRandom((ulong)seed + 2)));

            var sb = new StringBuilder();
            sb.AppendLine($"PARTIDA — semente {seed}");
            sb.AppendLine($"{setup.Home.Name} {result.HomeGoals} x {result.AwayGoals} {setup.Away.Name}");
            sb.AppendLine();
            Lineup(sb, setup.Home, "Mandante", paHome);
            Lineup(sb, setup.Away, "Visitante", paAway);
            sb.AppendLine("RELATO");
            foreach (var l in result.Log) sb.AppendLine(l.Text);
            sb.AppendLine();
            Stats(sb, setup.Home, result);
            Stats(sb, setup.Away, result);

            // Reports/ fica na raiz do repositório, uma pasta acima do projeto Unity.
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Reports"));
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "partida.txt");
            File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
            return file;
        }

        static void Lineup(StringBuilder sb, Team team, string label, int pa)
        {
            sb.AppendLine($"ESCALAÇÃO — {team.Name} ({label}, nível {team.StrengthTier}, {team.FormationId}, {pa} PA)");
            foreach (var id in team.LineupIds)
            {
                var p = team.Find(id);
                sb.AppendLine($"  {p.Position,-3} {p.Name,-24} {KeyAttrsText(p)}");
            }
            var bench = team.Squad.Where(p => !team.LineupIds.Contains(p.Id)).Select(p => $"{p.Name} ({p.Position})");
            sb.AppendLine("  Reservas: " + string.Join(", ", bench));
            sb.AppendLine();
        }

        static string KeyAttrsText(Player p)
        {
            if (p.Position == Position.GOL)
                return $"Ref {p.GetAttr(Attr.Reflexo)} Pos {p.GetAttr(Attr.Posicionamento)}";
            return $"Fin {p.GetAttr(Attr.Finalizacao)} Pas {p.GetAttr(Attr.Passe)} Dri {p.GetAttr(Attr.Drible)} Def {p.GetAttr(Attr.Defesa)}";
        }

        static void Stats(StringBuilder sb, Team team, MatchResult r)
        {
            sb.AppendLine($"ESTATÍSTICAS — {team.Name}");
            sb.AppendLine("  Jogador                  Pos  Min  Gols  Desarmes  Defesas  Nota");
            foreach (var p in team.Squad.Where(p => r.Stats.ContainsKey(p.Id)))
            {
                var s = r.Stats[p.Id];
                string extra = s.SentOff ? "  (expulso)" : "";
                sb.AppendLine($"  {p.Name,-24} {p.Position,-3} {s.Minutes,4} {s.Goals,5} {s.Tackles,9} {s.Saves,8} {s.Rating,5:0.0}{extra}");
            }
            sb.AppendLine();
        }

        // Só para o relatório: cada jogador recebe um traço compatível (em ordem de id) e os pares do time têm jogos juntos,
        // (com o maior MinGamesTogether das sinergias) para os traços e sinergias aparecerem no relato. Uso: -traits 1
        static void GiveDemoTraits(GameData data, params Team[] teams)
        {
            int games = data.Synergies.Where(s => s.Type == SynergyType.Partnership).Select(s => s.MinGamesTogether).DefaultIfEmpty(0).Max();
            var traits = data.Traits.Values.OrderBy(t => t.Id, StringComparer.Ordinal).ToList();
            foreach (var team in teams)
            {
                int n = 0;
                foreach (var p in team.Squad)
                {
                    var fit = traits.Where(t => t.Positions.Contains(p.Position)).ToList();
                    if (fit.Count > 0) p.TraitIds.Add(fit[n++ % fit.Count].Id);
                }
                foreach (var a in team.Squad)
                    foreach (var b in team.Squad)
                        if (string.CompareOrdinal(a.Id, b.Id) < 0) team.PartnershipGames[Team.PartnershipKey(a.Id, b.Id)] = games;
            }
        }

        static int ReadIntArg(string name, int fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out var v) ? v : fallback;
        }
    }
}
