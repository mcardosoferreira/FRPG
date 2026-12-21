using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class MatchTests
    {
        [Test] public void PartidaTermina_ComPlacarConsistente()
        {
            var (sim, _) = TestFactory.Match(seed: 11);
            var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
            Assert.IsTrue(sim.IsFinished);
            Assert.AreEqual(r.HomeGoals, r.Log.Count(l => l.Kind == LogKind.Gol && l.Side == Side.Home));
            Assert.AreEqual(r.AwayGoals, r.Log.Count(l => l.Kind == LogKind.Gol && l.Side == Side.Away));
            Assert.AreEqual(LogKind.Fim, r.Log.Last().Kind);
        }

        [Test] public void MesmaSemente_MesmoJogo()
        {
            var (a, _) = TestFactory.Match(seed: 11);
            var (b, _) = TestFactory.Match(seed: 11);
            var ra = MatchRunner.RunToEnd(a, new PassiveController(), new PassiveController());
            var rb = MatchRunner.RunToEnd(b, new PassiveController(), new PassiveController());
            Assert.AreEqual(ra.HomeGoals, rb.HomeGoals);
            Assert.AreEqual(ra.AwayGoals, rb.AwayGoals);
            Assert.AreEqual(ra.Log.Count, rb.Log.Count);
            CollectionAssert.AreEqual(ra.Log.Select(l => l.Text), rb.Log.Select(l => l.Text));
        }

        [Test] public void PausaNosMomentosDeDecisao()
        {
            var (sim, _) = TestFactory.Match(seed: 3);
            var kinds = new List<DecisionKind>();
            while (!sim.IsFinished)
            {
                sim.Advance();
                if (sim.PendingDecision != null) { kinds.Add(sim.PendingDecision.Kind); sim.ContinueAfterDecision(); }
            }
            CollectionAssert.IsSubsetOf(new[] { DecisionKind.Inicio, DecisionKind.Intervalo, DecisionKind.RetaFinal }, kinds);
            // 3 fixos + no máximo 1 AposSofrerGol por lado
            Assert.That(kinds.Count, Is.LessThanOrEqualTo(5));
            Assert.That(kinds.Count(k => k == DecisionKind.AposSofrerGol), Is.LessThanOrEqualTo(2));
        }

        [Test] public void Advance_NaoFazNadaComDecisaoPendente()
        {
            var (sim, _) = TestFactory.Match(seed: 3);
            sim.Advance();
            Assert.AreEqual(DecisionKind.Inicio, sim.PendingDecision.Kind);
            int logCount = sim.Log.Count;
            sim.Advance();
            Assert.AreEqual(DecisionKind.Inicio, sim.PendingDecision.Kind);
            Assert.AreEqual(logCount, sim.Log.Count);
        }

        [Test] public void TimeMuitoMaisForte_VenceMaisEm200Jogos()
        {
            int wins = 0, losses = 0;
            const int games = 200;
            for (int i = 0; i < games; i++)
            {
                // Alterna o mando para o resultado não depender da vantagem de jogar em casa.
                bool strongHome = i % 2 == 0;
                var (sim, _) = TestFactory.Match(seed: i + 1, setupOverride: s =>
                {
                    SetAll(strongHome ? s.Home : s.Away, 16);
                    SetAll(strongHome ? s.Away : s.Home, 6);
                });
                var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
                int strong = strongHome ? r.HomeGoals : r.AwayGoals;
                int weak = strongHome ? r.AwayGoals : r.HomeGoals;
                if (strong > weak) wins++;
                else if (strong < weak) losses++;
            }
            Assert.That(wins, Is.GreaterThan(games * 0.70), "vitórias do forte");
            Assert.That(losses, Is.LessThan(games * 0.15), "derrotas do forte");
        }

        [Test] public void Expulsao_TimeSegueComDez()
        {
            var (sim, data) = TestFactory.Match(seed: 5, tuningOverride: t => { t.CardChancePerLance = 1f; t.RedCardShareOfCards = 1f; });
            var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
            Assert.IsTrue(sim.IsFinished);
            Assert.IsTrue(r.Stats.Values.Any(s => s.SentOff));
            Assert.IsTrue(r.Log.Any(l => l.Kind == LogKind.Expulsao));
            Assert.That(sim.OnField(Side.Home).Count, Is.LessThan(11));
            // Nunca abaixo do mínimo de jogadores em campo.
            Assert.That(sim.OnField(Side.Home).Count, Is.GreaterThanOrEqualTo(data.Tuning.MinPlayersOnField));
            Assert.That(sim.OnField(Side.Away).Count, Is.GreaterThanOrEqualTo(data.Tuning.MinPlayersOnField));
        }

        [Test] public void Fadiga_SobeParaQuemEstaEmCampo()
        {
            var (sim, data) = TestFactory.Match(seed: 7);
            var home = sim.TeamOf(Side.Home);
            var starter = home.Find(sim.OnField(Side.Home)[0]);
            var benchId = home.Squad.Select(p => p.Id).First(id => !sim.OnField(Side.Home).Contains(id));
            MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
            Assert.AreEqual(data.Tuning.LancesPerMatch * data.Tuning.FatiguePerLance, starter.Fatigue);
            Assert.AreEqual(0, home.Find(benchId).Fatigue);
        }

        [Test] public void SmartController_JogoCompletoSemErros()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var (sim, data) = TestFactory.Match(seed: seed);
                var r = MatchRunner.RunToEnd(sim, new SmartController(data, new XorShiftRandom((ulong)seed)),
                                                  new SmartController(data, new XorShiftRandom((ulong)seed + 100)));
                Assert.IsTrue(sim.IsFinished);
                Assert.That(sim.ActionPoints(Side.Home), Is.GreaterThanOrEqualTo(0));
                Assert.That(r.Log.Count(l => l.Kind == LogKind.Substituicao && l.Side == Side.Home),
                    Is.LessThanOrEqualTo(data.Tuning.MaxSubstitutions));
            }
        }

        [Test] public void Zona_GolDoMandante_NaAreaDoVisitante()
        {
            var (sim, _) = TestFactory.Match(seed: 3);
            MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
            foreach (var e in sim.Log.Where(e => e.Kind == LogKind.Gol))
                Assert.AreEqual(e.Side == Side.Home ? BallZone.AreaFora : BallZone.AreaCasa, e.Zone, e.Text);
        }

        [Test] public void Zona_PausasEOrdens_NoCentro()
        {
            var (sim, _) = TestFactory.Match(seed: 3);
            MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
            foreach (var e in sim.Log.Where(e => e.Kind == LogKind.Intervalo || e.Kind == LogKind.Fim))
                Assert.AreEqual(BallZone.Centro, e.Zone);
        }

        [Test] public void MesmaSemente_MesmoRelatoEZonas()
        {
            // Sem resultado gravado: só compara duas rodadas da mesma semente, para qualquer dado ou ajuste.
            for (int seed = 1; seed <= 20; seed++)
            {
                var (a, _) = TestFactory.Match(seed: seed);
                var (b, _) = TestFactory.Match(seed: seed);
                MatchRunner.RunToEnd(a, new PassiveController(), new PassiveController());
                MatchRunner.RunToEnd(b, new PassiveController(), new PassiveController());
                Assert.AreEqual(a.HomeGoals, b.HomeGoals, "semente " + seed);
                Assert.AreEqual(a.AwayGoals, b.AwayGoals, "semente " + seed);
                Assert.AreEqual(a.Log.Count, b.Log.Count, "semente " + seed);
                for (int i = 0; i < a.Log.Count; i++)
                {
                    Assert.AreEqual(a.Log[i].Text, b.Log[i].Text, $"semente {seed}, linha {i}");
                    Assert.AreEqual(a.Log[i].Zone, b.Log[i].Zone, $"semente {seed}, zona da linha {i}");
                }
            }
        }

        static void SetAll(Team team, int value)
        {
            foreach (var p in team.Squad)
                foreach (Attr a in Enum.GetValues(typeof(Attr))) p.Attributes[a] = value;
        }
    }
}
