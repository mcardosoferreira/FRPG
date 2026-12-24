using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Banco de reservas e jogador fora de posição.
    public class PositionTests
    {
        [Test] public void Perda_PorDistancia()
        {
            var t = TestData.Load().Tuning;
            float P(Position a, Position b)
            {
                float ida = PositionRules.Penalty(a, b, t);
                Assert.AreEqual(ida, PositionRules.Penalty(b, a, t), "vale igual nos dois sentidos");
                return ida;
            }
            foreach (Position p in System.Enum.GetValues(typeof(Position))) Assert.AreEqual(0f, P(p, p));
            foreach (var (a, b) in new[] { (Position.ZAG, Position.LAT), (Position.ZAG, Position.VOL),
                                           (Position.VOL, Position.MEI), (Position.MEI, Position.ATA) })
                Assert.AreEqual(0.05f, P(a, b), a + "-" + b);
            foreach (var (a, b) in new[] { (Position.LAT, Position.VOL), (Position.LAT, Position.MEI), (Position.LAT, Position.ATA),
                                           (Position.ZAG, Position.MEI), (Position.ZAG, Position.ATA), (Position.VOL, Position.ATA) })
                Assert.AreEqual(0.2f, P(a, b), a + "-" + b);
            foreach (Position p in System.Enum.GetValues(typeof(Position)))
                if (p != Position.GOL) Assert.AreEqual(0.5f, P(Position.GOL, p), "GOL-" + p);
        }

        [Test] public void ForaDePosicao_RendeMenos_ESoNaPartida()
        {
            // Mandante com goleiro e atacante trocados de vaga.
            var (sim, data) = TestFactory.Match(3);
            var team = sim.TeamOf(Side.Home);
            (team.LineupIds[0], team.LineupIds[10]) = (team.LineupIds[10], team.LineupIds[0]);
            sim = new MatchSimulation(new MatchSetup { Home = team, Away = sim.TeamOf(Side.Away) }, data, new XorShiftRandom(3));

            var atacante = team.Find(team.LineupIds[0]);
            Assert.AreEqual(Position.ATA, atacante.Position);
            Assert.AreEqual(Position.GOL, sim.RoleOf(Side.Home, atacante.Id));
            int antes = atacante.GetAttr(Attr.Reflexo);
            var lances = new LanceResolver(sim, data.Tuning, new XorShiftRandom(1));
            Assert.AreEqual(antes * 0.5, lances.Eff(atacante, Attr.Reflexo), 1e-5);
            var zagueiro = team.Find(team.LineupIds[2]);
            Assert.AreEqual(zagueiro.GetAttr(Attr.Defesa), lances.Eff(zagueiro, Attr.Defesa), 1e-5, "na posição dele não perde nada");
            Assert.AreEqual(antes, atacante.GetAttr(Attr.Reflexo), "o atributo guardado não muda");
        }

        [Test] public void QuemEstaNaVagaDoGol_DefendeOsChutes()
        {
            var (sim, data) = TestFactory.Match(3);
            var team = sim.TeamOf(Side.Home);
            string goleiro = team.LineupIds[0], atacante = team.LineupIds[10];
            (team.LineupIds[0], team.LineupIds[10]) = (atacante, goleiro);
            int defesasDoAtacante = 0, defesasDoGoleiro = 0;
            for (ulong seed = 1; seed <= 10; seed++)
            {
                foreach (var p in team.Squad) p.Fatigue = 0;
                sim = new MatchSimulation(new MatchSetup { Home = team, Away = sim.TeamOf(Side.Away) }, data, new XorShiftRandom(seed));
                var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
                defesasDoAtacante += r.Stats[atacante].Saves;
                defesasDoGoleiro += r.Stats[goleiro].Saves;
            }
            Assert.Greater(defesasDoAtacante, 0);
            Assert.AreEqual(0, defesasDoGoleiro);
        }

        [Test] public void Substituicao_SoDoBanco_EHerdaAVaga()
        {
            var (sim, data) = TestFactory.Match(5);
            var team = sim.TeamOf(Side.Home);
            var fora = team.Squad.First(p => !team.LineupIds.Contains(p.Id) && !team.BenchIds.Contains(p.Id));
            var reserva = team.BenchIds.Select(team.Find).First(p => p.Position == Position.MEI);
            string sai = team.LineupIds[2]; // zagueiro
            sim.Advance();
            Assert.IsFalse(sim.CanEnter(Side.Home, fora.Id));
            Assert.AreEqual(OrderResult.InvalidArgs, sim.ApplyOrder(Side.Home, "substituicao",
                new OrderArgs { PlayerOutId = sai, PlayerInId = fora.Id }), "quem está fora da lista não entra");
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "substituicao",
                new OrderArgs { PlayerOutId = sai, PlayerInId = reserva.Id }));
            Assert.AreEqual(Position.ZAG, sim.RoleOf(Side.Home, reserva.Id));
            var lances = new LanceResolver(sim, data.Tuning, new XorShiftRandom(1));
            Assert.AreEqual(reserva.GetAttr(Attr.Defesa) * 0.8, lances.Eff(reserva, Attr.Defesa), 1e-5);
        }

        [Test] public void BancoAutomatico_UmDeCadaPosicao_SemRepetirTitular()
        {
            var data = TestData.Load();
            foreach (var t in GameSession.NewSeason(data, 9).State.Teams)
            {
                Assert.AreEqual(data.Tuning.BenchSize, t.BenchIds.Count, t.Name);
                Assert.AreEqual(t.BenchIds.Count, t.BenchIds.Distinct().Count());
                Assert.IsFalse(t.BenchIds.Any(t.LineupIds.Contains), "titular no banco");
                // Um de cada posição que ainda tem reserva; e um goleiro só (o resto é de linha).
                var sobra = t.Squad.Where(p => !t.LineupIds.Contains(p.Id)).Select(p => p.Position).Distinct();
                CollectionAssert.IsSubsetOf(sobra, t.BenchIds.Select(id => t.Find(id).Position).Distinct().ToList());
                Assert.AreEqual(1, t.BenchIds.Count(id => t.Find(id).Position == Position.GOL));
            }
        }
    }
}
