using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class BalanceTests
    {
        // A meta do jogo: simula muitas temporadas e confere TODAS as faixas de balance-targets.json.
        // As faixas vêm do arquivo; para mudar uma meta, basta editar o JSON.
        // Temporadas: SimulationSeasons de balance-targets.json (o mesmo número do BalanceReportCli).
        // Com 40, a taxa de títulos do mais forte varia uns ±8 pontos só por sorte
        // (a faixa-alvo tem 10 de largura); com 200, uns ±3,5.
        [Test, Timeout(600000)]
        public void MetasDeBalanceamento()
        {
            var data = TestData.Load();
            var report = new BalanceSimulator(data).Run(data.Targets.SimulationSeasons, seed: 2026);
            var falhas = report.Failures(data.Targets);
            Assert.IsEmpty(falhas, string.Join("\n", falhas));
        }

        // Relatório com cada métrica no meio da faixa do arquivo (nada de número fixo no teste).
        static BalanceReport ReportInsideTargets(BalanceTargets t)
        {
            float Mid(Range r) => (r.Min + r.Max) / 2;
            return new BalanceReport
            {
                YouthLevelUps = Mid(t.YouthLevelUps),
                VeteranLevelUps = Mid(t.VeteranLevelUps),
                GoalsPerMatch = Mid(t.GoalsPerMatch),
                PaWinRateGainPoints = Mid(t.PaWinRateGainPoints),
                StrongestTeamTitleRate = Mid(t.StrongestTeamTitleRate),
                TraitPickShare = new Dictionary<string, float> { ["maestro"] = t.MaxTraitPickRateWhenOffered / 2 },
                // Todos com o mesmo impacto: ninguém passa do limite em relação à mediana.
                TraitImpact = new Dictionary<string, float> { ["maestro"] = 1f, ["lider"] = 1f, ["xerife"] = 1f },
            };
        }

        [Test]
        public void Failures_UsaAsMetasDoArquivo()
        {
            var data = TestData.Load();
            var report = ReportInsideTargets(data.Targets);
            Assert.IsEmpty(report.Failures(data.Targets), "tudo no meio da faixa: nenhuma falha");

            // Meta alterada em memória: a mesma média de gols agora está fora.
            data.Targets.GoalsPerMatch = new Range { Min = 0, Max = 0.1f };
            var falhas = report.Failures(data.Targets);
            Assert.AreEqual(1, falhas.Count, string.Join("\n", falhas));
            StringAssert.Contains("GoalsPerMatch", falhas[0]);
            StringAssert.Contains("fora de", falhas[0]);
        }

        [Test]
        public void Failures_ApontaCadaMetaForaDaFaixa()
        {
            var data = TestData.Load();
            var t = data.Targets;
            var report = ReportInsideTargets(t);
            report.YouthLevelUps = t.YouthLevelUps.Max + 1;
            report.VeteranLevelUps = t.VeteranLevelUps.Min - 1;
            report.PaWinRateGainPoints = t.PaWinRateGainPoints.Max + 1;
            report.StrongestTeamTitleRate = t.StrongestTeamTitleRate.Min / 2;
            report.TraitPickShare["lider"] = t.MaxTraitPickRateWhenOffered + 0.1f;

            var falhas = report.Failures(t);
            Assert.AreEqual(5, falhas.Count, string.Join("\n", falhas));
            foreach (var nome in new[] { "YouthLevelUps", "VeteranLevelUps", "PaWinRateGainPoints", "StrongestTeamTitleRate", "lider" })
                Assert.IsTrue(falhas.Any(f => f.Contains(nome)), "faltou a falha de " + nome + ":\n" + string.Join("\n", falhas));
            Assert.IsFalse(falhas.Any(f => f.Contains("maestro")), "maestro está abaixo do máximo");
        }

        // A meta de traços é a parcela máxima de todas as escolhas; a taxa quando oferecido é só informação.
        [Test]
        public void Failures_TracoConfereSoAParcelaMaxima()
        {
            var data = TestData.Load();
            float max = data.Targets.MaxTraitPickRateWhenOffered;
            var report = ReportInsideTargets(data.Targets);
            report.TraitPickRateWhenOffered["maestro"] = 0.95f; // escolhido quase sempre que aparece...
            Assert.IsEmpty(report.Failures(data.Targets), "...mas a parcela dele é pequena: não é falha");

            report.TraitPickShare["lider"] = max + 0.05f;
            report.TraitPickShare["xerife"] = max + 0.10f;
            var falhas = report.Failures(data.Targets);
            Assert.AreEqual(1, falhas.Count, "só o traço mais escolhido vira linha: " + string.Join("\n", falhas));
            StringAssert.Contains("xerife", falhas[0]);
            StringAssert.Contains("parcela", falhas[0]);
        }

        // Segunda meta de traços: nenhum traço pode ter impacto maior que MaxTraitImpactVsMedian × a mediana.
        // Vale para todo traço (a parcela de escolhas não enxerga um traço forte de uma posição só).
        [Test]
        public void Failures_ImpactoMuitoAcimaDaMediana_UmaLinhaPorTraco()
        {
            var data = TestData.Load();
            float k = data.Targets.MaxTraitImpactVsMedian;
            var report = ReportInsideTargets(data.Targets);
            // Mediana 1: o limite é k.
            report.TraitImpact["muralha"] = k;
            report.TraitImpact["reflexo-felino"] = 1f;
            Assert.IsEmpty(report.Failures(data.Targets), "no limite ainda vale");

            report.TraitImpact["muralha"] = k + 0.5f;
            report.TraitImpact["reflexo-felino"] = k + 1f;
            var falhas = report.Failures(data.Targets);
            Assert.AreEqual(2, falhas.Count, string.Join("\n", falhas));
            foreach (var nome in new[] { "muralha", "reflexo-felino" })
                Assert.IsTrue(falhas.Any(f => f.Contains(nome) && f.Contains("mediana")), "faltou a falha de " + nome + ":\n" + string.Join("\n", falhas));
        }

        [Test]
        public void ImpactChooser_EscolheOMaiorImpactoEContaOfertas()
        {
            var chooser = new ImpactChooser(new Dictionary<string, float> { ["a"] = 1f, ["b"] = 3f, ["c"] = 2f });
            var p = TestFactory.Player();
            Assert.AreEqual("b", chooser.Choose(p, new List<string> { "a", "b", "c" }));
            Assert.AreEqual("c", chooser.Choose(p, new List<string> { "a", "c" }));

            Assert.AreEqual(2, chooser.TimesOffered["a"]);
            Assert.AreEqual(1, chooser.TimesOffered["b"]);
            Assert.AreEqual(2, chooser.TimesOffered["c"]);
            Assert.AreEqual(1, chooser.TimesChosen["b"]);
            Assert.AreEqual(1, chooser.TimesChosen["c"]);
            Assert.IsFalse(chooser.TimesChosen.ContainsKey("a"));
        }

        [Test]
        public void TraitImpactEstimator_UmValorPorTracoEReproduzivel()
        {
            var data = TestData.Load();
            var a = TraitImpactEstimator.Estimate(data, matchesPerTrait: 20, seed: 7);
            var b = TraitImpactEstimator.Estimate(data, matchesPerTrait: 20, seed: 7);
            CollectionAssert.AreEquivalent(data.Traits.Keys, a.Keys);
            foreach (var id in a.Keys) Assert.AreEqual(a[id], b[id], "mesma semente, mesmo impacto: " + id);
        }

        [Test, Timeout(600000)]
        public void Simulador_MesmaSementeMesmoRelatorio()
        {
            var data = TestData.Load();
            var a = new BalanceSimulator(data).Run(seasons: 2, seed: 11);
            var b = new BalanceSimulator(TestData.Load()).Run(seasons: 2, seed: 11);
            Assert.AreEqual(a.GoalsPerMatch, b.GoalsPerMatch);
            Assert.AreEqual(a.YouthLevelUps, b.YouthLevelUps);
            Assert.AreEqual(a.VeteranLevelUps, b.VeteranLevelUps);
            Assert.AreEqual(a.PaWinRateGainPoints, b.PaWinRateGainPoints);
            Assert.AreEqual(a.StrongestTeamTitleRate, b.StrongestTeamTitleRate);
            CollectionAssert.AreEquivalent(a.TraitPickShare, b.TraitPickShare);
            CollectionAssert.AreEquivalent(a.EventsPerSeason, b.EventsPerSeason);
            Assert.IsNotEmpty(a.EventsPerSeason, "houve eventos na temporada");
            Assert.Greater(a.GoalsPerMatch, 0f, "as partidas da temporada foram contadas");
            Assert.IsNotEmpty(a.TraitPickShare, "houve ofertas de traço");
            Assert.AreEqual(1f, a.TraitPickShare.Values.Sum(), 1e-4, "as parcelas somam todas as escolhas");
        }
    }
}
