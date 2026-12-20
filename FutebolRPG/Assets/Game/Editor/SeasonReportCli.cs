using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace FutebolRPG.EditorTools
{
    // Joga uma temporada inteira no automático e escreve Reports/temporada.txt.
    // Uso: Unity.exe -batchmode -quit -nographics -projectPath FutebolRPG
    //      -executeMethod FutebolRPG.EditorTools.SeasonReportCli.Run -seed 1 -logFile -
    public static class SeasonReportCli
    {
        public static void Run()
        {
            try
            {
                int seed = ReadIntArg("-seed", 1);
                string path = Write(seed);
                Debug.Log("Relatório da temporada escrito em " + path);
            }
            catch (Exception e)
            {
                Debug.LogError("SeasonReportCli falhou: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        static string Write(int seed)
        {
            var data = GameDataLoader.LoadFromDirectory(Path.Combine(Application.streamingAssetsPath, "Data"));
            var g = GameSession.NewSeason(data, (ulong)seed);
            var user = g.UserTeam;
            var youth = user.Squad.Where(p => p.IsYouth).ToList();

            // Trajetória dos jovens: nível no início e depois de cada rodada.
            var levels = youth.ToDictionary(p => p.Id, p => new List<int> { p.Level });
            var goals = new Dictionary<string, int>();
            PostMatchReport last = null;

            while (!g.IsSeasonOver)
            {
                last = SeasonAutoPilot.PlayWeek(g);
                foreach (var r in new[] { last.UserMatch }.Concat(last.OtherResults))
                    foreach (var kv in r.Stats.Where(kv => kv.Value.Goals > 0))
                        goals[kv.Key] = (goals.TryGetValue(kv.Key, out var n) ? n : 0) + kv.Value.Goals;
                foreach (var p in youth) levels[p.Id].Add(p.Level);
            }

            var summary = g.Summary();
            var sb = new StringBuilder();
            sb.AppendLine($"TEMPORADA — semente {seed}");
            sb.AppendLine($"Seu time: {user.Name}");
            sb.AppendLine();

            sb.AppendLine("Tabela final");
            sb.AppendLine("  #   Time                        J   V   E   D   GP  GC  SG  Pts");
            int pos = 1;
            foreach (var r in summary.FinalTable)
            {
                string mark = r.TeamId == user.Id ? "  <- você" : "";
                sb.AppendLine($"  {pos++,-3} {TeamName(g, r.TeamId),-26} {r.Played,2} {r.Won,3} {r.Drawn,3} {r.Lost,3} {r.GoalsFor,4} {r.GoalsAgainst,3} {r.GoalDiff,3} {r.Points,4}{mark}");
            }
            sb.AppendLine();
            sb.AppendLine("Campeão: " + TeamName(g, summary.ChampionId));
            sb.AppendLine($"Objetivo da diretoria (terminar entre os {g.State.ObjectiveTopN} primeiros): "
                          + (summary.ObjectiveMet ? "cumprido" : "não cumprido"));
            sb.AppendLine();

            sb.AppendLine("Artilheiros");
            foreach (var kv in goals.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(10))
            {
                var (player, team) = FindPlayer(g, kv.Key);
                sb.AppendLine($"  {kv.Value,2} gols  {player.Name,-24} ({player.Position}, {team.Name})");
            }
            sb.AppendLine();

            sb.AppendLine("Jovens da base");
            foreach (var p in youth)
            {
                var s = summary.UserPlayers.First(u => u.playerId == p.Id);
                sb.AppendLine($"  {p.Name} ({p.Position}) — nível {levels[p.Id][0]} → {p.Level} (+{s.levelsGained}), potencial {p.PotentialLevel}");
                sb.AppendLine("    Nível por rodada: " + string.Join(" ", levels[p.Id].Skip(1)));
                sb.AppendLine("    Minutos na temporada: " + (g.State.MinutesThisSeason.TryGetValue(p.Id, out var m) ? m : 0));
                sb.AppendLine("    Traços escolhidos: " + (s.traitsGained.Count == 0 ? "nenhum"
                    : string.Join(", ", s.traitsGained.Select(id => data.Traits[id].Name))));
                if (p.PendingTraitOffers.Count > 0)
                    sb.AppendLine("    Ofertas de traço ainda pendentes: " + p.PendingTraitOffers.Count);
            }
            sb.AppendLine();

            sb.AppendLine("Técnico");
            var coach = g.State.Coach;
            sb.AppendLine($"  Pontos de habilidade sobrando: {coach.SkillPoints}");
            sb.AppendLine("  Habilidades: " + (coach.UnlockedSkillIds.Count == 0 ? "nenhuma"
                : string.Join(", ", coach.UnlockedSkillIds.Select(id => $"{data.Skills[id].Name} ({data.Skills[id].Branch})"))));
            sb.AppendLine($"  Pontos de ação por partida: {CoachService.ActionPointsFor(coach, data)}; vagas de treino: {CoachService.TrainingSlotsFor(coach, data)}");
            sb.AppendLine();

            var um = last.UserMatch;
            sb.AppendLine($"Última partida: {TeamName(g, um.HomeId)} {um.HomeGoals} x {um.AwayGoals} {TeamName(g, um.AwayId)}");
            foreach (var l in um.Log) sb.AppendLine("  " + l.Text);

            // Reports/ fica na raiz do repositório, uma pasta acima do projeto Unity.
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Reports"));
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "temporada.txt");
            File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
            return file;
        }

        static string TeamName(GameSession g, string id) => g.State.Teams.First(t => t.Id == id).Name;

        static (Player, Team) FindPlayer(GameSession g, string id)
        {
            foreach (var t in g.State.Teams)
            {
                var p = t.Find(id);
                if (p != null) return (p, t);
            }
            throw new ArgumentException("Jogador desconhecido: " + id);
        }

        static int ReadIntArg(string name, int fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out var v) ? v : fallback;
        }
    }
}
