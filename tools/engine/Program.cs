using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Game.Core;
using Game.Core.Tests;
using NUnit.Framework;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

// Só vale aqui: no Unity os testes continuam um de cada vez.
[assembly: Parallelizable(ParallelScope.Fixtures)]

namespace FutebolRPG.Engine
{
    // Uso:
    //   testes [--rapidos] [--filtro texto]
    //   temporadas [quantas] [--sementes 2026,1,2] [--nucleos N]
    // Sai com 0 se tudo passou, 1 se algo falhou e 2 se o comando está errado.
    static class Program
    {
        // Os testes que simulam temporadas; --rapidos deixa estes de fora.
        static readonly string[] Longos = { "MetasDeBalanceamento", "Simulador_MesmaSementeMesmoRelatorio" };

        static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            try
            {
                if (args.Length > 0 && args[0] == "testes") return Testes(args.Skip(1).ToList());
                if (args.Length > 0 && args[0] == "temporadas") return Temporadas(args.Skip(1).ToList());
                Console.Error.WriteLine("Comandos: testes [--rapidos] [--filtro texto] | temporadas [quantas] [--sementes 2026,1] [--nucleos N]");
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is OverflowException)
            {
                Console.Error.WriteLine(e.Message);
            }
            return 2;
        }

        // ---------- testes ----------

        static int Testes(List<string> args)
        {
            bool rapidos = args.Remove("--rapidos");
            string filtro = Opcao(args, "--filtro");
            SemSobras(args);

            var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
            runner.Load(Assembly.GetExecutingAssembly(), new Dictionary<string, object>
            {
                [NUnit.FrameworkPackageSettings.NumberOfTestWorkers] = Nucleos(),
            });
            var tempo = Stopwatch.StartNew();
            var r = runner.Run(new Ouvinte(), new Filtro(filtro, rapidos));

            int falhas = r.FailCount;
            Console.WriteLine($"{r.PassCount} passaram, {falhas} falharam, {r.SkipCount + r.InconclusiveCount} sem resultado ({tempo.Elapsed.TotalSeconds:0.0}s)");
            if (r.TotalCount == 0) Console.Error.WriteLine("Nenhum teste encontrado.");
            // ResultState cobre também erros fora dos testes (SetUp de classe, carga da biblioteca).
            return r.TotalCount > 0 && falhas == 0 && r.ResultState.Status != TestStatus.Failed ? 0 : 1;
        }

        class Filtro : TestFilter
        {
            readonly string _texto;
            readonly bool _rapidos;
            public Filtro(string texto, bool rapidos) { _texto = texto; _rapidos = rapidos; }

            public override bool Match(ITest t) =>
                !t.IsSuite
                && (_texto == null || t.FullName.IndexOf(_texto, StringComparison.OrdinalIgnoreCase) >= 0)
                && !(_rapidos && Longos.Contains(t.MethodName));

            public override bool Pass(ITest t, bool negated) => t.IsSuite ? t.Tests.Any(x => Pass(x, negated)) : Match(t);
            public override bool IsExplicitMatch(ITest t) => false;
            public override TNode AddToXml(TNode parent, bool recursive) => parent.AddElement("filter");
        }

        class Ouvinte : ITestListener
        {
            // Guardada antes da rodada: durante os testes o NUnit captura o Console.
            readonly System.IO.TextWriter _saida = Console.Out;

            public void TestStarted(ITest test) { }
            public void TestOutput(TestOutput output) { }
            public void SendMessage(TestMessage message) { }

            public void TestFinished(ITestResult r)
            {
                if (r.ResultState.Status != TestStatus.Failed) return;
                // Uma classe só aparece se o erro for dela, e não de um teste já mostrado.
                if (r.Test.IsSuite && r.ResultState.Site == FailureSite.Child) return;
                lock (this) _saida.WriteLine($"FALHOU {r.FullName}\n{r.Message}\n{r.StackTrace}\n");
            }
        }

        // ---------- temporadas ----------

        static int Temporadas(List<string> args)
        {
            var sementes = (Opcao(args, "--sementes") ?? "2026").Split(',')
                .Select(s => ulong.Parse(s, CultureInfo.InvariantCulture)).ToArray();
            string n = Opcao(args, "--nucleos");
            int nucleos = n == null ? Nucleos() : int.Parse(n, CultureInfo.InvariantCulture);
            if (nucleos < 1) throw new ArgumentException("--nucleos precisa ser pelo menos 1.");
            int temporadas = TestData.Load().Targets.SimulationSeasons;
            if (args.Count > 0 && !args[0].StartsWith("--"))
            {
                temporadas = int.Parse(args[0], CultureInfo.InvariantCulture);
                args.RemoveAt(0);
            }
            if (temporadas < 1) throw new ArgumentException("O número de temporadas precisa ser pelo menos 1.");
            SemSobras(args);

            var tempo = Stopwatch.StartNew();
            var relatorios = new BalanceReport[sementes.Length];
            // Cada semente em um núcleo, com os seus próprios dados.
            Parallel.For(0, sementes.Length, new ParallelOptions { MaxDegreeOfParallelism = nucleos },
                i => relatorios[i] = new BalanceSimulator(TestData.Load()).Run(temporadas, sementes[i]));

            var metas = TestData.Load().Targets;
            int comFalha = 0;
            for (int i = 0; i < sementes.Length; i++)
            {
                var r = relatorios[i];
                Console.WriteLine($"Semente {sementes[i]}, {temporadas} temporadas ({r.MatchesSimulated} partidas)");
                Linha("Níveis por temporada, jovens", r.YouthLevelUps, metas.YouthLevelUps);
                Linha("Níveis por temporada, veteranos", r.VeteranLevelUps, metas.VeteranLevelUps);
                Linha("Gols por partida", r.GoalsPerMatch, metas.GoalsPerMatch);
                Linha("Ganho de vitória com os PA (pontos %)", r.PaWinRateGainPoints, metas.PaWinRateGainPoints);
                Linha("Títulos do time mais forte", r.StrongestTeamTitleRate, metas.StrongestTeamTitleRate);
                var falhas = r.Failures(metas);
                Console.WriteLine(falhas.Count == 0 ? "  Todas as metas passaram." : "  Metas fora da faixa:");
                foreach (var f in falhas) Console.WriteLine("    " + f);
                Console.WriteLine();
                if (falhas.Count > 0) comFalha++;
            }
            Console.WriteLine($"{sementes.Length - comFalha} de {sementes.Length} sementes com todas as metas ({tempo.Elapsed.TotalSeconds:0.0}s)");
            return comFalha == 0 ? 0 : 1;
        }

        static void Linha(string nome, float valor, Game.Core.Range faixa) =>
            Console.WriteLine($"  {nome,-40}{valor,7:0.00}   de {faixa.Min:0.##} a {faixa.Max:0.##}   {(faixa.Contains(valor) ? "OK" : "FORA")}");

        // ---------- ajudantes ----------

        // Metade dos núcleos, para o computador continuar usável.
        static int Nucleos() => Math.Max(1, Environment.ProcessorCount / 2);

        static string Opcao(List<string> args, string nome)
        {
            int i = args.IndexOf(nome);
            if (i < 0) return null;
            if (i + 1 >= args.Count) throw new ArgumentException("Falta o valor de " + nome + ".");
            string v = args[i + 1];
            args.RemoveRange(i, 2);
            return v;
        }

        static void SemSobras(List<string> args)
        {
            if (args.Count > 0) throw new ArgumentException("Não entendi: " + string.Join(" ", args));
        }
    }
}
