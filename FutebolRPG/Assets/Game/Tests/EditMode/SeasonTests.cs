using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Newtonsoft.Json.Linq;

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
            // id repetido
            var repeated = valid.Take(10).Concat(new[] { valid[1] }).ToList();
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, repeated));
            // id de outro time
            var other = g.State.Teams.First(t => t.Id != user.Id);
            var foreign = valid.Take(10).Concat(new[] { other.Squad.First(p => p.Position != Position.GOL).Id }).ToList();
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, foreign));
            // formação inexistente
            Assert.Throws<ArgumentException>(() => g.SetLineup("formacao-que-nao-existe", valid));

            // banco: gente demais, repetido, titular ou de outro time
            var rest = user.Squad.Select(p => p.Id).Where(id => !valid.Contains(id)).ToList();
            var benchBefore = new List<string>(user.BenchIds);
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, valid, rest.Take(data.Tuning.BenchSize + 1).ToList()));
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, valid, new List<string> { rest[0], rest[0] }));
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, valid, new List<string> { valid[3] }));
            Assert.Throws<ArgumentException>(() => g.SetLineup(formationId, valid, new List<string> { other.Squad[0].Id }));

            CollectionAssert.AreEqual(before, user.LineupIds, "escalação recusada não muda nada");
            CollectionAssert.AreEqual(benchBefore, user.BenchIds, "nem o banco");
            g.SetLineup(formationId, valid);
            CollectionAssert.AreEqual(valid, user.LineupIds);
            Assert.AreEqual(data.Tuning.BenchSize, user.BenchIds.Count, "sem banco informado, o jogo monta um");
            g.SetLineup(formationId, valid, new List<string> { rest[2] });
            CollectionAssert.AreEqual(new[] { rest[2] }, user.BenchIds, "banco com vagas livres é permitido");
        }

        [Test] public void Escalacao_QualquerUmPodeIrParaOGol()
        {
            var g = GameSession.NewSeason(TestData.Load(), 5);
            var ids = new List<string>(g.UserTeam.LineupIds);
            (ids[0], ids[10]) = (ids[10], ids[0]); // o goleiro vai para a linha e o atacante para o gol
            Assert.DoesNotThrow(() => g.SetLineup(g.UserTeam.FormationId, ids));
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

        [Test] public void DescansoDaRodada_ForaTudo_Banco70_QuemEntrouSomaOTempoJogado()
        {
            var g = GameSession.NewSeason(TestData.Load(), 4);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var team = g.UserTeam;
            var sim = g.StartUserMatch();
            var side = sim.TeamOf(Side.Home) == team ? Side.Home : Side.Away;
            var fora = team.Squad.First(p => !team.LineupIds.Contains(p.Id) && !team.BenchIds.Contains(p.Id));
            Player entra = team.Find(team.BenchIds[1]), fica = team.Find(team.BenchIds[2]);
            var titular = team.Find(team.LineupIds[1]);
            foreach (var p in new[] { fora, entra, fica }) p.Fatigue = 50;

            sim.Advance();
            while (sim.PendingDecision == null || sim.Minute == 0 || !sim.PendingDecision.Sides.Contains(side))
            {
                if (sim.PendingDecision != null) sim.ContinueAfterDecision();
                sim.Advance();
            }
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(side, "substituicao",
                new OrderArgs { PlayerOutId = team.LineupIds[5], PlayerInId = entra.Id }));
            sim.ContinueAfterDecision();
            MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
            int ganhouEmCampo = entra.Fatigue - 50, doTitular = titular.Fatigue;
            Assert.Greater(ganhouEmCampo, 0);
            Assert.Less(ganhouEmCampo, doTitular, "jogou menos tempo, cansou menos");

            g.FinishRound(sim);
            Assert.AreEqual(0, fora.Fatigue, "fora da partida descansa tudo");
            Assert.AreEqual(15, fica.Fatigue, "o banco descansa 70%");
            Assert.AreEqual(15 + ganhouEmCampo, entra.Fatigue, "descansa 70% e soma o que cansou em campo");
            Assert.AreEqual(doTitular, titular.Fatigue, "titular não descansa na rodada");
        }

        [Test] public void Treino_RecuperaFadigaUmaVezSoPorSemana_SemMexerNaMoral()
        {
            var data = TestData.Load();
            var t = data.Tuning;
            var g = GameSession.NewSeason(data, 4);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var p = g.UserTeam.Squad[0];
            // Fadiga no máximo: a conta "fadiga - recuperação" vale para qualquer valor do tuning.
            int expectedFatigue = Math.Max(Player.MinMeter, Player.MaxMeter - t.FatigueRecoveryRest);
            int startMorale = t.MoraleBaseline / 2;
            p.Fatigue = Player.MaxMeter; p.Morale = startMorale;
            g.SetTraining(new TrainingPlan()); // ninguém treina: todos descansam

            // Recupera a fadiga antes de escalar (como a IA)...
            g.ApplyTraining();
            Assert.AreEqual(expectedFatigue, p.Fatigue);
            // ...sem mexer na moral: ela volta à base só no pós-jogo.
            Assert.AreEqual(startMorale, p.Morale);
            // ...e não de novo: nem chamando outra vez, nem ao começar a partida.
            Assert.Throws<InvalidOperationException>(() => g.ApplyTraining());
            Assert.Throws<InvalidOperationException>(() => g.SetTraining(new TrainingPlan()));
            var sim = g.StartUserMatch();
            Assert.AreEqual(expectedFatigue, p.Fatigue);
            Assert.AreEqual(startMorale, p.Morale);

            // Na semana seguinte o treino volta a ser possível (uma vez).
            var ai = g.CreateAiController();
            MatchRunner.RunToEnd(sim, ai, ai);
            g.FinishRound(sim);
            Assert.IsFalse(g.State.TrainingDoneThisWeek);

            // Sem ApplyTraining, StartUserMatch aplica a recuperação (uma vez).
            var h = GameSession.NewSeason(TestData.Load(), 4);
            while (h.State.PendingEvents.Count > 0) h.ResolveEvent(0, 0);
            var q = h.UserTeam.Squad[0];
            q.Fatigue = Player.MaxMeter; q.Morale = startMorale;
            h.StartUserMatch();
            Assert.AreEqual(expectedFatigue, q.Fatigue);
            Assert.AreEqual(startMorale, q.Morale);
            Assert.IsTrue(h.State.TrainingDoneThisWeek);
        }

        // A moral volta à base uma vez por semana, para todos os times, no pós-jogo
        // (antes da moral do resultado). Do evento até o apito inicial, ninguém mexe nela.
        [Test] public void MoralVoltaABase_UmaVezPorSemana_NoPosJogo_TodosOsTimes()
        {
            var data = TestData.Load();
            var t = data.Tuning;
            Assert.Greater(t.MoraleWeeklyRecovery, 0, "o teste precisa da recuperação ligada");
            // Sem moral de resultado nem de gol: para quem não entrou em campo, só a volta semanal mexe na moral.
            t.MoraleAfterWin = t.MoraleAfterDraw = t.MoraleAfterLoss = t.MoraleNoMinutes = 0;
            t.MoraleGainOnGoal = t.MoraleLossOnConcede = 0;
            int low = Math.Max(Player.MinMeter, t.MoraleBaseline - 3 * t.MoraleWeeklyRecovery);

            var g = GameSession.NewSeason(data, 4);
            g.State.PendingEvents.Clear(); // sem eventos: nada além da regra testada mexe na moral
            foreach (var team in g.State.Teams)
                foreach (var p in team.Squad) p.Morale = low;

            var sim = g.StartUserMatch(); // aplica o treino da semana
            Assert.IsTrue(g.UserTeam.Squad.All(p => p.Morale == low), "treino e início da partida não mexem na moral");
            var ai = g.CreateAiController();
            MatchRunner.RunToEnd(sim, ai, ai);
            var report = g.FinishRound(sim);

            var played = new HashSet<string>(new[] { report.UserMatch }.Concat(report.OtherResults).SelectMany(r => r.Stats.Keys));
            foreach (var team in g.State.Teams)
            {
                var bench = team.Squad.Where(p => !played.Contains(p.Id)).ToList();
                Assert.IsNotEmpty(bench, team.Name + ": precisa de alguém que não jogou");
                foreach (var p in bench)
                    Assert.AreEqual(low + t.MoraleWeeklyRecovery, p.Morale, team.Name + "/" + p.Id + ": uma volta só por semana");
            }
        }

        // A moral que um evento dá (ou tira) chega inteira ao jogo seguinte.
        [Test] public void MoralDeEvento_ChegaInteiraAoProximoJogo()
        {
            var data = TestData.Load();
            const int amount = 5;
            data.Events.Add(new EventDef
            {
                Id = "teste_moral", Title = "t", Text = "t", Condition = new EventCondition { Type = ConditionType.Always },
                Choices =
                {
                    new EventChoice { Text = "a", Effects = { new EventEffect { Target = EffectTarget.Team, Stat = EffectStat.Morale, Amount = amount } } },
                    new EventChoice { Text = "b", Effects = { new EventEffect { Target = EffectTarget.Coach, Stat = EffectStat.SkillPoints, Amount = 1 } } },
                }
            });
            var g = GameSession.NewSeason(data, 4);
            TestFactory.PlayWeekAuto(g); // semana 2: depois de um pós-jogo, a moral de cada um já variou
            g.State.PendingEvents.Clear();
            g.State.PendingEvents.Add(new ActiveEvent { EventId = "teste_moral" });
            var before = g.UserTeam.Squad.ToDictionary(p => p.Id, p => p.Morale);

            g.ResolveEvent(0, 0);
            g.ApplyTraining();
            g.StartUserMatch();
            foreach (var p in g.UserTeam.Squad)
                Assert.AreEqual(Math.Min(Player.MaxMeter, before[p.Id] + amount), p.Morale, p.Id);
        }

        // A interface (Plano 2) pega a partida em andamento pela sessão, sem guardar a referência por conta própria.
        [Test] public void PartidaEmAndamento_FicaNaSessao()
        {
            var g = GameSession.NewSeason(TestData.Load(), 4);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            Assert.IsNull(g.CurrentMatch, "fora da partida não há partida em andamento");
            var sim = g.StartUserMatch();
            Assert.AreSame(sim, g.CurrentMatch);
            var ai = g.CreateAiController();
            MatchRunner.RunToEnd(g.CurrentMatch, ai, ai);
            g.FinishRound(g.CurrentMatch);
            Assert.IsNull(g.CurrentMatch, "depois do pós-jogo a partida sai da sessão");
        }

        // Evento com XP que sobe o nível de um jovem: o ResolveEvent devolve a subida e ela entra no pós-jogo.
        [Test] public void SubidaDeNivelDeEvento_VoltaDoResolveEEntraNoPosJogo()
        {
            var data = TestData.Load();
            var prog = new ProgressionService(data);
            var g = GameSession.NewSeason(data, 4);
            var youth = g.UserTeam.Squad.First(p => p.IsYouth && p.Level < p.PotentialLevel);
            int xpNeeded = prog.XpForLevel(youth.Level + 1) - youth.Xp;
            data.Events.Add(new EventDef
            {
                Id = "teste_xp", Title = "t", Text = "t", Condition = new EventCondition { Type = ConditionType.Always },
                Choices =
                {
                    new EventChoice { Text = "a", Effects = { new EventEffect { Target = EffectTarget.Team, Stat = EffectStat.Xp, Amount = xpNeeded } } },
                    new EventChoice { Text = "b", Effects = { new EventEffect { Target = EffectTarget.Coach, Stat = EffectStat.SkillPoints, Amount = 1 } } },
                }
            });
            g.State.PendingEvents.Clear();
            g.State.PendingEvents.Add(new ActiveEvent { EventId = "teste_xp" });

            var ups = g.ResolveEvent(0, 0);
            var up = ups.FirstOrDefault(u => u.PlayerId == youth.Id);
            Assert.IsNotNull(up, "o jovem subiu de nível com o XP do evento");
            var report = TestFactory.PlayWeekAuto(g);
            Assert.IsTrue(report.LevelUps.Any(u => u.PlayerId == youth.Id && u.NewLevel == up.NewLevel),
                "a subida do evento aparece no pós-jogo");
        }

        // Subida de nível no treino, save e load no meio da semana: o pós-jogo ainda mostra a subida.
        [Test] public void SubidasDaSemana_SobrevivemAoSave()
        {
            var data = TestData.Load();
            var prog = new ProgressionService(data);
            var g = GameSession.NewSeason(data, 4);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var youth = g.UserTeam.Squad.First(p => p.IsYouth && p.Level < p.PotentialLevel);
            youth.Xp = prog.XpForLevel(youth.Level + 1) - 1;
            g.SetTraining(new TrainingPlan { Assignments = { [youth.Id] = Attr.Passe } });
            var up = g.ApplyTraining().First(u => u.PlayerId == youth.Id);

            var h = GameSession.Load(TestData.Load(), g.Save());
            var sim = h.StartUserMatch();
            var ai = h.CreateAiController();
            MatchRunner.RunToEnd(sim, ai, ai);
            var report = h.FinishRound(sim);
            Assert.IsTrue(report.LevelUps.Any(u => u.PlayerId == youth.Id && u.NewLevel == up.NewLevel),
                "a subida do treino aparece no pós-jogo, mesmo depois de salvar e carregar");
            Assert.IsEmpty(h.State.WeekLevelUps, "a semana nova começa sem as subidas da anterior");
        }

        [Test] public void Carregar_SaveIncompleto_ErroClaro()
        {
            var data = TestData.Load();
            var json = GameSession.NewSeason(data, 21).Save();
            string Mutate(Action<JObject> change) { var o = JObject.Parse(json); change(o); return o.ToString(); }
            var cases = new Dictionary<string, string>
            {
                ["sem gerador"] = Mutate(o => o["Rng"] = JValue.CreateNull()),
                ["rodada negativa"] = Mutate(o => o["CurrentRound"] = -1),
                ["rodada depois do calendário"] = Mutate(o => o["CurrentRound"] = 999),
                ["sem calendário"] = Mutate(o => o["Schedule"] = JValue.CreateNull()),
                ["sem tabela"] = Mutate(o => o["Table"] = JValue.CreateNull()),
                ["sem times"] = Mutate(o => o["Teams"] = JValue.CreateNull()),
            };
            foreach (var kv in cases)
            {
                var ex = Assert.Throws<InvalidOperationException>(() => GameSession.Load(data, kv.Value), kv.Key);
                StringAssert.Contains("Save inválido", ex.Message, kv.Key);
            }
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
