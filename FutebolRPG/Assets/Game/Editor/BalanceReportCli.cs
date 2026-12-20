using System;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace FutebolRPG.EditorTools
{
    // Simula várias temporadas e escreve Reports/balanceamento.txt: cada métrica, a faixa-alvo e OK/FORA.
    // Uso: Unity.exe -batchmode -quit -nographics -projectPath FutebolRPG
    //      -executeMethod FutebolRPG.EditorTools.BalanceReportCli.Run -seasons 40 -seed 2026 -logFile -
    public static class BalanceReportCli
    {
        public static void Run()
        {
            try
            {
                int seasons = ReadIntArg("-seasons", 40);
                int seed = ReadIntArg("-seed", 2026);
                string path = Write(seasons, seed);
                Debug.Log("Relatório de balanceamento escrito em " + path);
            }
            catch (Exception e)
            {
                Debug.LogError("BalanceReportCli falhou: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        static string Write(int seasons, int seed)
        {
            var data = GameDataLoader.LoadFromDirectory(Path.Combine(Application.streamingAssetsPath, "Data"));
            var started = DateTime.Now;
            var report = new BalanceSimulator(data).Run(seasons, (ulong)seed);
            var t = data.Targets;

            var sb = new StringBuilder();
            sb.AppendLine($"BALANCEAMENTO — {seasons} temporadas, semente {seed}");
            sb.AppendLine($"Partidas de temporada simuladas: {report.MatchesSimulated} (tempo: {(DateTime.Now - started).TotalSeconds:0}s)");
            sb.AppendLine();
            sb.AppendLine("Meta                                              Valor     Faixa-alvo      Situação");
            Line(sb, "Níveis por temporada de um jovem da base", report.YouthLevelUps, t.YouthLevelUps);
            Line(sb, $"Níveis por temporada de um veterano ({t.VeteranMinAge}+ anos)", report.VeteranLevelUps, t.VeteranLevelUps);
            Line(sb, "Gols por partida", report.GoalsPerMatch, t.GoalsPerMatch);
            Line(sb, "Ganho de vitória ao usar os PA (pontos %)", report.PaWinRateGainPoints, t.PaWinRateGainPoints);
            Line(sb, "Títulos do time mais forte", report.StrongestTeamTitleRate, t.StrongestTeamTitleRate);
            sb.AppendLine();

            // A meta de traços é conferida como "parcela máxima de todas as escolhas" (ver BalanceTargets).
            sb.AppendLine($"Escolha de traços — meta: nenhum traço passa de {Num(t.MaxTraitPickRateWhenOffered)} de todas as escolhas");
            sb.AppendLine("(conferida como parcela máxima de todas as escolhas; a taxa quando oferecido é só informação)");
            sb.AppendLine("Traço                        Impacto   Oferecido  Escolhido  Taxa ofer.  Parcela  Situação");
            var neverPicked = new System.Collections.Generic.List<string>();
            foreach (var trait in data.Traits.Values.OrderBy(x => x.Id, StringComparer.Ordinal))
            {
                float impact = report.TraitImpact.TryGetValue(trait.Id, out var i) ? i : 0f;
                if (!report.TraitTimesOffered.TryGetValue(trait.Id, out var offered))
                {
                    neverPicked.Add(trait.Name);
                    sb.AppendLine($"{trait.Name,-28} {Num(impact),7}   {0,9}  {"-",9}  {"-",10}  {"-",7}  nunca oferecido");
                    continue;
                }
                int chosen = report.TraitTimesChosen[trait.Id];
                float share = report.TraitPickShare[trait.Id];
                if (chosen == 0) neverPicked.Add(trait.Name);
                string status = share <= t.MaxTraitPickRateWhenOffered ? "OK" : "FORA";
                sb.AppendLine($"{trait.Name,-28} {Num(impact),7}   {offered,9}  {chosen,9}  {Num(report.TraitPickRateWhenOffered[trait.Id]),10}  {Num(share),7}  {status}");
            }
            sb.AppendLine("(Impacto = ganho de taxa de vitória, em pontos %, quando um titular de nível médio recebe o traço.)");
            sb.AppendLine("Traços nunca escolhidos: " + (neverPicked.Count == 0 ? "nenhum" : string.Join(", ", neverPicked)));
            sb.AppendLine();

            var falhas = report.Failures(t);
            sb.AppendLine(falhas.Count == 0 ? "Resultado: todas as metas dentro da faixa."
                                            : "Resultado: " + falhas.Count + " meta(s) fora da faixa:");
            foreach (var f in falhas) sb.AppendLine("  " + f);

            // Reports/ fica na raiz do repositório, uma pasta acima do projeto Unity.
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Reports"));
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "balanceamento.txt");
            File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
            return file;
        }

        static void Line(StringBuilder sb, string name, float value, Game.Core.Range r)
        {
            string status = r.Contains(value) ? "OK" : "FORA";
            sb.AppendLine($"{name,-49} {Num(value),6}    [{Num(r.Min)}, {Num(r.Max)}]{"",-6} {status}");
        }

        static string Num(float v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        static int ReadIntArg(string name, int fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out var v) ? v : fallback;
        }
    }
}
