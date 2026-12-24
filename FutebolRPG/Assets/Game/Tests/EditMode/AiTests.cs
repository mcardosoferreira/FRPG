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

        [Test] public void Escalacao_MantemDescansados_CompletaComMenosCansados()
        {
            var data = TestData.Load();
            int max = data.Tuning.AiLineupMaxFatigue;
            var g = GameSession.NewSeason(data, 7);
            var team = g.State.Teams.First(t => !t.IsUserControlled);

            // Só 10 descansados (1 GOL + os 9 primeiros de linha); os outros cansados, cada um com fadiga diferente.
            var keeper = team.Squad.First(p => p.Position == Position.GOL);
            var rested = new List<Player> { keeper };
            rested.AddRange(team.Squad.Where(p => p.Position != Position.GOL).Take(9));
            int k = 0;
            foreach (var p in team.Squad) p.Fatigue = rested.Contains(p) ? 0 : max + 1 + k++;

            var (formationId, ids) = AiManager.ChooseLineup(team, data);
            team.FormationId = formationId; team.LineupIds = ids;
            AssertValidLineup(team, data);
            foreach (var p in rested) CollectionAssert.Contains(ids, p.Id, "descansado não pode sair do time");

            // A vaga que faltou vai para o menos cansado (da posição da vaga, se houver).
            int idx = ids.FindIndex(id => !rested.Any(r => r.Id == id));
            var filler = team.Find(ids[idx]);
            var slot = data.Formations[formationId].Slots[idx];
            var others = team.Squad.Where(p => !ids.Contains(p.Id) && p.Position != Position.GOL).ToList();
            var samePos = others.Where(p => p.Position == slot).ToList();
            var pool = filler.Position == slot ? samePos : others;
            Assert.IsTrue(pool.All(p => p.Fatigue >= filler.Fatigue), "completou com alguém mais cansado que outra opção");

            // Todos os goleiros cansados (o resto descansado): entra o goleiro menos cansado.
            foreach (var p in team.Squad) p.Fatigue = 0;
            var keepers = team.Squad.Where(p => p.Position == Position.GOL).ToList();
            foreach (var p in keepers) p.Fatigue = max + 9;
            keepers[0].Fatigue = max + 5;
            keepers[1].Fatigue = max + 2;
            (formationId, ids) = AiManager.ChooseLineup(team, data);
            CollectionAssert.Contains(ids, keepers[1].Id);
            CollectionAssert.DoesNotContain(ids, keepers[0].Id);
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
            int seen = 0, withSubject = 0;
            // Moral 0 em um jogador do usuário e em todos do computador: os eventos de "moral baixa"
            // sempre têm candidatos, e um jogador do computador seria escolhido se o baralho olhasse para ele.
            void LowerMorale()
            {
                foreach (var t in g.State.Teams)
                    foreach (var p in t.Squad)
                        if (!t.IsUserControlled || p == g.UserTeam.Squad[0]) p.Morale = Player.MinMeter;
            }
            while (!g.IsSeasonOver)
            {
                // Os eventos da semana seguinte são sorteados no fim desta rodada: baixa a moral antes.
                LowerMorale();
                foreach (var e in g.State.PendingEvents)
                {
                    seen++;
                    if (e.SubjectPlayerId == null) continue;
                    withSubject++;
                    Assert.IsNotNull(g.UserTeam.Find(e.SubjectPlayerId), "evento aponta jogador fora do elenco do usuário");
                }
                TestFactory.PlayWeekAuto(g);
            }
            Assert.Greater(seen, 0);
            Assert.Greater(withSubject, 0, "precisa ter havido evento com jogador-alvo para o teste valer");
        }
    }
}
