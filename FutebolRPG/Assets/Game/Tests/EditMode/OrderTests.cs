using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class OrderTests
    {
        [Test] public void OrdemForaDeDecisao_Recusada_SemMudarPA()
        {
            var (sim, _) = TestFactory.Match(seed: 2);
            sim.Advance(); // abre o Inicio
            sim.ContinueAfterDecision();
            Assert.IsNull(sim.PendingDecision);
            int pa = sim.ActionPoints(Side.Home);
            Assert.AreEqual(OrderResult.NoDecisionOpen, sim.ApplyOrder(Side.Home, "discurso"));
            Assert.AreEqual(pa, sim.ActionPoints(Side.Home));
        }

        [Test] public void SemPontosSuficientes_Recusada()
        {
            // Técnico com os atributos no mínimo: poucos PA (a conta é a de CoachService, com o piso MinActionPoints).
            var weak = new Coach { Tatica = 1, LeituraDeJogo = 1 };
            var (sim, data) = TestFactory.Match(seed: 2, setupOverride: s => s.HomeCoach = weak);
            int min = CoachService.ActionPointsFor(weak, data);
            Assert.Less(min, data.Orders["pressionar"].PaCost, "o teste precisa de uma ordem mais cara que os PA do técnico fraco");
            sim.Advance();
            Assert.AreEqual(min, sim.ActionPoints(Side.Home));
            Assert.AreEqual(OrderResult.NotEnoughPoints, sim.ApplyOrder(Side.Home, "pressionar"));
            Assert.AreEqual(min, sim.ActionPoints(Side.Home));
        }

        [Test] public void SemTecnico_ZeroPA()
        {
            var (sim, _) = TestFactory.Match(seed: 2, setupOverride: s => s.AwayCoach = null);
            sim.Advance();
            Assert.AreEqual(0, sim.ActionPoints(Side.Away));
            Assert.AreEqual(OrderResult.NotEnoughPoints, sim.ApplyOrder(Side.Away, "discurso"));
        }

        [Test] public void LadoQueNaoDecide_Recusado()
        {
            // Procura uma semente em que o mandante sofre o primeiro gol dele.
            for (int seed = 1; seed <= 100; seed++)
            {
                var (sim, _) = TestFactory.Match(seed: seed);
                while (!sim.IsFinished)
                {
                    sim.Advance();
                    var d = sim.PendingDecision;
                    if (d == null) continue;
                    if (d.Kind == DecisionKind.AposSofrerGol && d.Sides.Count == 1 && d.Sides[0] == Side.Home)
                    {
                        int paAway = sim.ActionPoints(Side.Away);
                        Assert.AreEqual(OrderResult.SideNotDeciding, sim.ApplyOrder(Side.Away, "discurso"));
                        Assert.AreEqual(paAway, sim.ActionPoints(Side.Away));
                        Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "discurso"));
                        return;
                    }
                    sim.ContinueAfterDecision();
                }
            }
            Assert.Fail("Nenhuma semente gerou AposSofrerGol do mandante.");
        }

        [Test] public void OrdemDesconhecida_Recusada()
        {
            var (sim, _) = TestFactory.Match(seed: 2);
            sim.Advance();
            int pa = sim.ActionPoints(Side.Home);
            Assert.AreEqual(OrderResult.InvalidArgs, sim.ApplyOrder(Side.Home, "nao-existe"));
            Assert.AreEqual(pa, sim.ActionPoints(Side.Home));
        }

        [Test] public void SubstituicaoInvalida_Recusada()
        {
            // PA de sobra para testar o limite de substituições, e não o de PA.
            var (sim, data) = TestFactory.Match(seed: 4, tuningOverride: t => t.BaseActionPoints = 20);
            var team = sim.TeamOf(Side.Home);
            sim.Advance(); // Inicio
            var bench = team.Squad.Select(p => p.Id).Where(id => !sim.OnField(Side.Home).Contains(id)).ToList();
            var field = sim.OnField(Side.Home).ToList();

            // Sem argumentos, reserva inexistente, jogador fora de campo como PlayerOut.
            AssertRefused(sim, null);
            AssertRefused(sim, new OrderArgs { PlayerOutId = field[1], PlayerInId = "ninguem" });
            AssertRefused(sim, new OrderArgs { PlayerOutId = bench[0], PlayerInId = bench[1] });
            // Titular não pode "entrar" de novo.
            AssertRefused(sim, new OrderArgs { PlayerOutId = field[1], PlayerInId = field[2] });

            // Uma troca válida; depois, quem saiu não volta e o reserva usado não entra de novo.
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "substituicao", new OrderArgs { PlayerOutId = field[1], PlayerInId = bench[0] }));
            AssertRefused(sim, new OrderArgs { PlayerOutId = field[2], PlayerInId = field[1] });
            AssertRefused(sim, new OrderArgs { PlayerOutId = field[2], PlayerInId = bench[0] });
            AssertRefused(sim, new OrderArgs { PlayerOutId = field[1], PlayerInId = bench[1] });

            // Completa o limite de substituições; a próxima é recusada.
            for (int i = 1; i < data.Tuning.MaxSubstitutions; i++)
                Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "substituicao",
                    new OrderArgs { PlayerOutId = field[i + 1], PlayerInId = bench[i] }));
            AssertRefused(sim, new OrderArgs { PlayerOutId = field[8], PlayerInId = bench[data.Tuning.MaxSubstitutions] });
        }

        [Test] public void SubstituirExpulso_Recusado()
        {
            var (sim, _) = TestFactory.Match(seed: 5, tuningOverride: t => { t.CardChancePerLance = 1f; t.RedCardShareOfCards = 1f; });
            while (!sim.IsFinished)
            {
                sim.Advance();
                var d = sim.PendingDecision;
                if (d == null) continue;
                foreach (var side in d.Sides)
                {
                    var sentOff = sim.ToResult().Stats.Where(kv => kv.Value.SentOff && sim.TeamOf(side).Find(kv.Key) != null)
                        .Select(kv => kv.Key).FirstOrDefault();
                    if (sentOff == null) continue;
                    var team = sim.TeamOf(side);
                    var result = sim.ToResult();
                    var benchId = team.Squad.Select(p => p.Id).First(id => !result.Stats.ContainsKey(id));
                    var before = sim.OnField(side).ToList();
                    int pa = sim.ActionPoints(side);
                    Assert.AreEqual(OrderResult.InvalidArgs, sim.ApplyOrder(side, "substituicao",
                        new OrderArgs { PlayerOutId = sentOff, PlayerInId = benchId }));
                    CollectionAssert.AreEqual(before, sim.OnField(side));
                    Assert.AreEqual(pa, sim.ActionPoints(side));
                    return;
                }
                sim.ContinueAfterDecision();
            }
            Assert.Fail("Nenhuma expulsão antes de um momento de decisão.");
        }

        [Test] public void Substituicao_Valida_TrocaEmCampo()
        {
            var (sim, data) = TestFactory.Match(seed: 6);
            var team = sim.TeamOf(Side.Home);
            sim.Advance();
            var outId = sim.OnField(Side.Home)[5];
            var inId = team.Squad.Select(p => p.Id).First(id => !sim.OnField(Side.Home).Contains(id));
            int pa = sim.ActionPoints(Side.Home);
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "substituicao", new OrderArgs { PlayerOutId = outId, PlayerInId = inId }));
            Assert.Contains(inId, sim.OnField(Side.Home).ToList());
            Assert.IsFalse(sim.OnField(Side.Home).Contains(outId));
            Assert.AreEqual(11, sim.OnField(Side.Home).Count);
            Assert.AreEqual(pa - data.Orders["substituicao"].PaCost, sim.ActionPoints(Side.Home));
            Assert.IsTrue(sim.Log.Any(l => l.Kind == LogKind.Substituicao && l.Side == Side.Home));
        }

        // Leitura para a tela: ordem tática ativa e trocas usadas, sem mudar nada na partida.
        [Test] public void Leitura_TaticaAtiva_E_TrocasUsadas()
        {
            var (sim, _) = TestFactory.Match(seed: 6);
            var team = sim.TeamOf(Side.Home);
            sim.Advance(); // Inicio
            Assert.IsNull(sim.ActiveTactic(Side.Home));
            Assert.AreEqual(0, sim.SubstitutionsUsed(Side.Home));

            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "recuar"));
            Assert.AreEqual(OrderType.Recuar, sim.ActiveTactic(Side.Home));
            Assert.IsNull(sim.ActiveTactic(Side.Away));

            var outId = sim.OnField(Side.Home)[5];
            var inId = team.Squad.Select(p => p.Id).First(id => !sim.OnField(Side.Home).Contains(id));
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "substituicao", new OrderArgs { PlayerOutId = outId, PlayerInId = inId }));
            Assert.AreEqual(1, sim.SubstitutionsUsed(Side.Home));
            Assert.AreEqual(0, sim.SubstitutionsUsed(Side.Away));

            // A tática vale até o próximo momento de decisão do lado: ao abrir a próxima, volta a null.
            sim.ContinueAfterDecision();
            while (sim.PendingDecision == null || !sim.PendingDecision.Sides.Contains(Side.Home))
            {
                if (sim.PendingDecision != null) sim.ContinueAfterDecision();
                sim.Advance();
            }
            Assert.IsNull(sim.ActiveTactic(Side.Home));
            Assert.AreEqual(1, sim.SubstitutionsUsed(Side.Home), "as trocas contam a partida inteira");
        }

        [Test] public void Discurso_AumentaMoralDeQuemEstaEmCampo()
        {
            var (sim, data) = TestFactory.Match(seed: 6);
            var team = sim.TeamOf(Side.Home);
            foreach (var p in team.Squad) p.Morale = 50;
            sim.Advance();
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "discurso"));
            int gain = (int)data.Orders["discurso"].Value;
            foreach (var id in sim.OnField(Side.Home)) Assert.AreEqual(50 + gain, team.Find(id).Morale);
            var benchId = team.Squad.Select(p => p.Id).First(id => !sim.OnField(Side.Home).Contains(id));
            Assert.AreEqual(50, team.Find(benchId).Morale);
        }

        static void AssertRefused(MatchSimulation sim, OrderArgs args)
        {
            var before = sim.OnField(Side.Home).ToList();
            int pa = sim.ActionPoints(Side.Home);
            Assert.AreEqual(OrderResult.InvalidArgs, sim.ApplyOrder(Side.Home, "substituicao", args));
            CollectionAssert.AreEqual(before, sim.OnField(Side.Home));
            Assert.AreEqual(pa, sim.ActionPoints(Side.Home));
        }
    }
}
