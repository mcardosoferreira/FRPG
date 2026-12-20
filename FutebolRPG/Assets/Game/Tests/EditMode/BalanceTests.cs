using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class BalanceTests
    {
        // A meta do jogo: simula muitas temporadas e confere TODAS as faixas de balance-targets.json.
        // As faixas vêm do arquivo; para mudar uma meta, basta editar o JSON.
        // 200 temporadas: com 40, a taxa de títulos do mais forte varia uns ±8 pontos só por sorte
        // (a faixa-alvo tem 10 de largura); com 200, uns ±3,5.
        [Test, Timeout(600000)]
        public void MetasDeBalanceamento()
        {
            var data = TestData.Load();
            var report = new BalanceSimulator(data).Run(seasons: 200, seed: 2026);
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
                TraitPickRateWhenOffered = new Dictionary<string, float> { ["maestro"] = t.MaxTraitPickRateWhenOffered / 2 },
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
            report.TraitPickRateWhenOffered["lider"] = t.MaxTraitPickRateWhenOffered + 0.1f;

            var falhas = report.Failures(t);
            Assert.AreEqual(5, falhas.Count, string.Join("\n", falhas));
            foreach (var nome in new[] { "YouthLevelUps", "VeteranLevelUps", "PaWinRateGainPoints", "StrongestTeamTitleRate", "lider" })
                Assert.IsTrue(falhas.Any(f => f.Contains(nome)), "faltou a falha de " + nome + ":\n" + string.Join("\n", falhas));
            Assert.IsFalse(falhas.Any(f => f.Contains("maestro")), "maestro está abaixo do máximo");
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
            CollectionAssert.AreEquivalent(a.TraitPickRateWhenOffered, b.TraitPickRateWhenOffered);
            Assert.Greater(a.GoalsPerMatch, 0f, "as partidas da temporada foram contadas");
            Assert.IsNotEmpty(a.TraitPickRateWhenOffered, "houve ofertas de traço");
        }
    }
}
