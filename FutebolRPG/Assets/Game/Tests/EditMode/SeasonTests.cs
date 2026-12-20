using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class SeasonTests
    {
        [Test] public void TemporadaCompleta_14Rodadas_TabelaFecha()
        {
            var g = GameSession.NewSeason(TestData.Load(), 9);
            int rounds = g.State.Schedule.Count;
            int teams = g.State.Teams.Count;
            Assert.AreEqual(14, rounds);
            Assert.AreEqual(8, teams);

            int weeks = 0;
            while (!g.IsSeasonOver) { TestFactory.PlayWeekAuto(g); weeks++; }

            Assert.AreEqual(rounds, weeks);
            Assert.AreEqual(WeekPhase.FimDeTemporada, g.State.Phase);
            var table = g.State.Table.Standings();
            Assert.AreEqual(teams, table.Count);
            Assert.IsTrue(table.All(r => r.Played == rounds));
            // 3 pontos por jogo decidido, 2 no total por empate (1 para cada lado).
            int games = teams * rounds / 2;
            int drawnGames = table.Sum(r => r.Drawn) / 2;
            Assert.AreEqual(games * 3 - drawnGames, table.Sum(r => r.Points));
            Assert.AreEqual(table.Sum(r => r.GoalsFor), table.Sum(r => r.GoalsAgainst));
            Assert.AreEqual(table[0].TeamId, g.Summary().ChampionId);
            Assert.IsNotNull(g.Summary().ChampionId);
            Assert.AreEqual(0, g.State.PendingEvents.Count);
            Assert.IsNull(g.CurrentFixture);
            Assert.Throws<InvalidOperationException>(() => { var side = g.UserSide; });
        }

        [Test] public void NaoComecaPartidaComEventoPendente()
        {
            var g = GameSession.NewSeason(TestData.Load(), 3);
            Assert.Greater(g.State.PendingEvents.Count, 0, "a semente precisa sortear ao menos um evento na semana 1");
            Assert.Throws<InvalidOperationException>(() => g.StartUserMatch());
            Assert.AreEqual(WeekPhase.Semana, g.State.Phase);

            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var sim = g.StartUserMatch();
            Assert.IsNotNull(sim);
            Assert.AreEqual(WeekPhase.Partida, g.State.Phase);
            // Fora da fase Semana também não começa outra partida.
            Assert.Throws<InvalidOperationException>(() => g.StartUserMatch());
        }

        [Test] public void EscalacaoInvalida_Lanca()
        {
            var data = TestData.Load();
            var g = GameSession.NewSeason(data, 5);
            var user = g.UserTeam;
            var (formationId, valid) = AiManager.ChooseLineup(user, data);
            var before = new List<string>(user.LineupIds);

            // 10 ids
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, valid.Take(10).ToList()));
            // 2 goleiros: troca um jogador de linha pelo goleiro reserva
            var reserveKeeper = user.Squad.First(p => p.Position == Position.GOL && !valid.Contains(p.Id));
            var twoKeepers = valid.Where(id => user.Find(id).Position != Position.GOL).Skip(1)
                .Concat(valid.Where(id => user.Find(id).Position == Position.GOL)).Concat(new[] { reserveKeeper.Id }).ToList();
            Assert.AreEqual(11, twoKeepers.Count);
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, twoKeepers));
            // id repetido
            var repeated = valid.Take(10).Concat(new[] { valid[1] }).ToList();
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, repeated));
            // id de outro time
            var other = g.State.Teams.First(t => t.Id != user.Id);
            var foreign = valid.Take(10).Concat(new[] { other.Squad.First(p => p.Position != Position.GOL).Id }).ToList();
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, foreign));
            // formação inexistente
            Assert.Throws<ArgumentException>(() => g.SetLineup("formacao-que-nao-existe", valid));

            CollectionAssert.AreEqual(before, user.LineupIds, "escalação recusada não muda nada");
            g.SetLineup(formationId, valid);
            CollectionAssert.AreEqual(valid, user.LineupIds);
        }

        [Test] public void FinishRound_ExigePartidaTerminada()
        {
            var g = GameSession.NewSeason(TestData.Load(), 4);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var sim = g.StartUserMatch();
            sim.Advance();
            Assert.IsFalse(sim.IsFinished);
            Assert.Throws<InvalidOperationException>(() => g.FinishRound(sim));
            Assert.AreEqual(0, g.State.CurrentRound);
            Assert.IsTrue(g.State.Table.Standings().All(r => r.Played == 0));
        }

        [Test] public void RecuperacaoSemanal_RodaUmaVezSoPorSemana()
        {
            var data = TestData.Load();
            var t = data.Tuning;
            var g = GameSession.NewSeason(data, 4);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var p = g.UserTeam.Squad[0];
            p.Fatigue = 60; p.Morale = 20;
            g.SetTraining(new TrainingPlan()); // ninguém treina: todos descansam

            // Recupera antes de escalar (como a IA)...
            g.ApplyTraining();
            Assert.AreEqual(60 - t.FatigueRecoveryRest, p.Fatigue);
            Assert.AreEqual(20 + t.MoraleWeeklyRecovery, p.Morale);
            int fatigue = p.Fatigue, morale = p.Morale;
            // ...e não de novo: nem chamando outra vez, nem ao começar a partida.
            Assert.Throws<InvalidOperationException>(() => g.ApplyTraining());
            Assert.Throws<InvalidOperationException>(() => g.SetTraining(new TrainingPlan()));
            var sim = g.StartUserMatch();
            Assert.AreEqual(fatigue, p.Fatigue);
            Assert.AreEqual(morale, p.Morale);

            // Na semana seguinte o treino volta a ser possível (uma vez).
            var ai = g.CreateAiController();
            MatchRunner.RunToEnd(sim, ai, ai);
            g.FinishRound(sim);
            Assert.IsFalse(g.State.TrainingDoneThisWeek);

            // Sem ApplyTraining, StartUserMatch aplica a recuperação (uma vez).
            var h = GameSession.NewSeason(TestData.Load(), 4);
            while (h.State.PendingEvents.Count > 0) h.ResolveEvent(0, 0);
            var q = h.UserTeam.Squad[0];
            q.Fatigue = 60; q.Morale = 20;
            h.StartUserMatch();
            Assert.AreEqual(60 - t.FatigueRecoveryRest, q.Fatigue);
            Assert.AreEqual(20 + t.MoraleWeeklyRecovery, q.Morale);
            Assert.IsTrue(h.State.TrainingDoneThisWeek);
        }

        [Test] public void JovensDoUsuarioSobemDeNivel()
        {
            var data = TestData.Load();
            var g = GameSession.NewSeason(data, 11);
            var youth = g.UserTeam.Squad.Where(p => p.IsYouth).ToList();
            Assert.AreEqual(data.Tuning.YouthCount, youth.Count);
            var start = youth.ToDictionary(p => p.Id, p => p.Level);

            while (!g.IsSeasonOver) TestFactory.PlayWeekAuto(g);

            int gained = youth.Sum(p => p.Level - start[p.Id]);
            Assert.Greater(gained, 0, "os jovens precisam subir de nível na temporada");
            // O resumo conta os mesmos níveis.
            var summary = g.Summary();
            Assert.AreEqual(gained, summary.UserPlayers.Where(u => youth.Any(y => y.Id == u.playerId)).Sum(u => u.levelsGained));
        }
    }
}
