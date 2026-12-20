using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class AiTests
    {
        static void AssertValidLineup(Team t, GameData data)
        {
            Assert.IsTrue(data.Formations.ContainsKey(t.FormationId), t.Name + ": formação inexistente");
            Assert.AreEqual(11, t.LineupIds.Count, t.Name);
            Assert.AreEqual(11, t.LineupIds.Distinct().Count(), t.Name + ": id repetido");
            Assert.IsTrue(t.LineupIds.All(id => t.Find(id) != null), t.Name + ": jogador fora do elenco");
            Assert.AreEqual(1, t.LineupIds.Count(id => t.Find(id).Position == Position.GOL), t.Name + ": precisa de 1 GOL");
        }

        [Test] public void Escalacao_11Valida_ComUmGoleiro()
        {
            var data = TestData.Load();
            var g = GameSession.NewSeason(data, 7);
            foreach (var t in g.State.Teams) AssertValidLineup(t, data);

            // Os cansados (acima do limite da IA) ficam fora quando há substituto.
            var team = g.State.Teams.First(t => !t.IsUserControlled);
            var starterAtacante = team.LineupIds.Select(team.Find).First(p => p.Position == Position.ATA);
            var starterGoleiro = team.LineupIds.Select(team.Find).First(p => p.Position == Position.GOL);
            starterAtacante.Fatigue = data.Tuning.AiLineupMaxFatigue + 1;
            starterGoleiro.Fatigue = data.Tuning.AiLineupMaxFatigue + 1;
            var (formationId, ids) = AiManager.ChooseLineup(team, data);
            team.FormationId = formationId; team.LineupIds = ids;
            AssertValidLineup(team, data);
            CollectionAssert.DoesNotContain(ids, starterAtacante.Id);
            CollectionAssert.DoesNotContain(ids, starterGoleiro.Id);

            // Todos cansados: ainda assim sai uma escalação válida.
            foreach (var p in team.Squad) p.Fatigue = Player.MaxMeter;
            (formationId, ids) = AiManager.ChooseLineup(team, data);
            team.FormationId = formationId; team.LineupIds = ids;
            AssertValidLineup(team, data);
        }

        [Test] public void TimesDoComputadorEvoluem()
        {
            var data = TestData.Load();
            var g = GameSession.NewSeason(data, 13);
            var ai = g.State.Teams.Where(t => !t.IsUserControlled).SelectMany(t => t.Squad).ToList();
            // Ponto de partida: logo após a geração da liga (e o treino da semana 1 da IA).
            var start = ai.ToDictionary(p => p.Id, p => p.Level);
            var startTraits = ai.ToDictionary(p => p.Id, p => p.TraitIds.Count);

            while (!g.IsSeasonOver) TestFactory.PlayWeekAuto(g);

            int levels = ai.Sum(p => p.Level - start[p.Id]);
            int withNewTrait = ai.Count(p => p.TraitIds.Count > startTraits[p.Id]);
            Assert.Greater(levels, 0, "jogadores do computador sobem de nível");
            Assert.Greater(withNewTrait, 0, "jogadores do computador escolhem traços");
            Assert.IsTrue(ai.Any(p => p.Level > start[p.Id] && p.TraitIds.Count > startTraits[p.Id]));
            // Traços escolhidos pela IA respeitam a posição e não se repetem.
            foreach (var p in ai)
            {
                Assert.AreEqual(p.TraitIds.Count, p.TraitIds.Distinct().Count());
                Assert.IsTrue(p.TraitIds.All(id => data.Traits[id].Positions.Contains(p.Position)));
            }
        }

        [Test] public void TimeDoComputador_NaoRecebeEventos()
        {
            var g = GameSession.NewSeason(TestData.Load(), 17);
            int seen = 0;
            while (!g.IsSeasonOver)
            {
                foreach (var e in g.State.PendingEvents)
                {
                    seen++;
                    if (e.SubjectPlayerId == null) continue;
                    Assert.IsNotNull(g.UserTeam.Find(e.SubjectPlayerId), "evento aponta jogador fora do elenco do usuário");
                }
                TestFactory.PlayWeekAuto(g);
            }
            Assert.Greater(seen, 0);
        }
    }
}
