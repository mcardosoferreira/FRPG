using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Presentation;
using Game.Unity;
using NUnit.Framework;

namespace Game.App.Tests
{
    // Pós-jogo, escolha de traço e fim de temporada: o que cada tela mostra.
    public class PostMatchTests
    {
        static GameSession Nova(ulong seed) => GameSession.NewSeason(GameDataProvider.Load(), seed);

        // Joga a partida do usuário inteira no automático e fecha a rodada.
        static PostMatchReport JogarRodada(GameSession g)
        {
            var (formacao, ids) = AiManager.ChooseLineup(g.UserTeam, g.Data);
            g.SetLineup(formacao, ids);
            var sim = g.StartUserMatch();
            var ia = g.CreateAiController();
            MatchRunner.RunToEnd(sim, ia, ia);
            return g.FinishRound(sim);
        }

        // Deixa o jogador a 1 XP do próximo nível.
        static void QuaseSubindo(GameSession g, Player p)
        {
            p.Xp = new ProgressionService(g.Data).XpForLevel(p.Level + 1) - 1;
        }

        // ---- Pós-jogo ----

        [Test] public void PosJogo_SubidasDaSemana_IncluemTreinoEventoEPartida()
        {
            var g = Nova(4);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var jovens = g.UserTeam.Squad.Where(p => p.IsYouth && p.Level < p.PotentialLevel).Take(2).ToList();
            var doTreino = jovens[0];
            var doEvento = jovens[1];

            // Treino: o primeiro jovem sobe de nível.
            QuaseSubindo(g, doTreino);
            g.SetTraining(new TrainingPlan { Assignments = { [doTreino.Id] = Attr.Passe } });
            var subidaTreino = g.ApplyTraining().First(u => u.PlayerId == doTreino.Id);

            // Evento: XP para o time todo, o bastante para o segundo jovem subir.
            int falta = new ProgressionService(g.Data).XpForLevel(doEvento.Level + 1) - doEvento.Xp;
            g.Data.Events.Add(new EventDef
            {
                Id = "teste_xp", Title = "t", Text = "t", Condition = new EventCondition { Type = ConditionType.Always },
                Choices = { new EventChoice { Text = "a", Effects = { new EventEffect { Target = EffectTarget.Team, Stat = EffectStat.Xp, Amount = falta } } } }
            });
            g.State.PendingEvents.Add(new ActiveEvent { EventId = "teste_xp" });
            var subidaEvento = g.ResolveEvent(g.State.PendingEvents.Count - 1, 0).First(u => u.PlayerId == doEvento.Id);

            int antes = PostMatchViewModel.UserPosition(g);
            var report = JogarRodada(g);
            var vm = PostMatchViewModel.From(g, report, antes);

            Assert.AreEqual(report.LevelUps.Count, vm.LevelUps.Count, "toda subida do relatório aparece");
            var t = vm.LevelUps.First(l => l.PlayerId == doTreino.Id && l.NewLevel == subidaTreino.NewLevel);
            var e = vm.LevelUps.First(l => l.PlayerId == doEvento.Id && l.NewLevel == subidaEvento.NewLevel);
            Assert.AreEqual(doTreino.Name, t.PlayerName);
            Assert.AreEqual($"+{subidaTreino.PointsGained} {Texts.Attr(subidaTreino.AttributeRaised)}", t.AttributeRaisedText);
            Assert.AreEqual($"+{subidaEvento.PointsGained} {Texts.Attr(subidaEvento.AttributeRaised)}", e.AttributeRaisedText);
        }

        [Test] public void PosJogo_PlacarNotasXpEOutrosResultados()
        {
            var g = Nova(7);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            int antes = PostMatchViewModel.UserPosition(g);
            var report = JogarRodada(g);
            var vm = PostMatchViewModel.From(g, report, antes);
            var m = report.UserMatch;

            string casa = g.State.Teams.First(t => t.Id == m.HomeId).Name;
            string fora = g.State.Teams.First(t => t.Id == m.AwayId).Name;
            Assert.AreEqual($"{casa} {m.HomeGoals} × {m.AwayGoals} {fora}", vm.ScoreLine);
            int meus = m.HomeId == g.UserTeam.Id ? m.HomeGoals : m.AwayGoals;
            int deles = m.HomeId == g.UserTeam.Id ? m.AwayGoals : m.HomeGoals;
            string esperado = meus > deles ? "Vitória" : meus == deles ? "Empate" : "Derrota";
            Assert.AreEqual(esperado, vm.Result);

            // Só quem é do elenco do usuário e entrou em campo, com o XP que o Core calcula.
            var prog = new ProgressionService(g.Data);
            var jogaram = m.Stats.Keys.Where(id => g.UserTeam.Find(id) != null).ToList();
            CollectionAssert.AreEquivalent(jogaram, vm.Ratings.Select(r => r.PlayerId).ToList());
            foreach (var r in vm.Ratings)
            {
                var st = m.Stats[r.PlayerId];
                var p = g.UserTeam.Find(r.PlayerId);
                Assert.AreEqual(p.Name, r.Name);
                Assert.AreEqual(st.Minutes, r.Minutes);
                Assert.AreEqual(st.Goals, r.Goals);
                Assert.AreEqual((float)Math.Round(st.Rating, 1), r.Rating, 0.0001f, "uma casa decimal");
                Assert.AreEqual(prog.AwardedMatchXp(p, st), r.XpGained, "o XP vem do ProgressionService");
            }
            for (int i = 1; i < vm.Ratings.Count; i++)
                Assert.GreaterOrEqual(vm.Ratings[i - 1].Rating, vm.Ratings[i].Rating, "melhor nota primeiro");

            // A rodada inteira: 4 jogos (o do usuário marcado).
            Assert.AreEqual(1 + report.OtherResults.Count, vm.OtherResults.Count);
            Assert.AreEqual(1, vm.OtherResults.Count(o => o.IsUser));
            Assert.IsTrue(vm.OtherResults.Any(o => o.Text == vm.ScoreLine && o.IsUser));

            // Tabela e variação de posição.
            Assert.AreEqual(g.State.Teams.Count, vm.TableTop.Rows.Count);
            Assert.AreEqual(antes, vm.UserPositionBefore);
            Assert.AreEqual(PostMatchViewModel.UserPosition(g), vm.UserPositionNow);
            Assert.AreEqual(ScreenTexts.PositionChange(antes, vm.UserPositionNow), vm.PositionChangeText);
        }

        [Test] public void PosJogo_OfertaPendente_TemIndice_ResolvidaFicaSemIndice()
        {
            var g = Nova(4);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var jovem = g.UserTeam.Squad.First(p => p.IsYouth && p.Level < p.PotentialLevel);
            QuaseSubindo(g, jovem);
            g.SetTraining(new TrainingPlan { Assignments = { [jovem.Id] = Attr.Passe } });
            g.ApplyTraining();
            int antes = PostMatchViewModel.UserPosition(g);
            var report = JogarRodada(g);

            var vm = PostMatchViewModel.From(g, report, antes);
            var subida = vm.LevelUps.First(l => l.PlayerId == jovem.Id);
            Assert.IsTrue(subida.HasPendingOffer);
            Assert.GreaterOrEqual(subida.OfferIndex, 0);
            CollectionAssert.AreEqual(report.LevelUps.First(l => l.PlayerId == jovem.Id).TraitOffer,
                                      jovem.PendingTraitOffers[subida.OfferIndex]);

            // Escolhendo, o cartão continua na lista, mas sem oferta para abrir.
            string traco = jovem.PendingTraitOffers[subida.OfferIndex].First(TraitOffers.Eligible(jovem, g.Data).Contains);
            g.ChooseTrait(jovem.Id, subida.OfferIndex, traco);
            var depois = PostMatchViewModel.From(g, report, antes).LevelUps.First(l => l.PlayerId == jovem.Id);
            Assert.IsFalse(depois.HasPendingOffer);
            Assert.AreEqual(-1, depois.OfferIndex);
        }

        [Test] public void PosJogo_Textos()
        {
            Assert.AreEqual("↑ Subiu de 5º para 3º na tabela", ScreenTexts.PositionChange(5, 3));
            Assert.AreEqual("↓ Caiu de 3º para 4º na tabela", ScreenTexts.PositionChange(3, 4));
            Assert.AreEqual("= Continua em 2º na tabela", ScreenTexts.PositionChange(2, 2));
            Assert.AreEqual("7,3", ScreenTexts.RatingText(7.3f));
            Assert.AreEqual("6,0", ScreenTexts.RatingText(6f));
            Assert.AreEqual("+45 XP", ScreenTexts.XpGained(45));
            Assert.AreEqual("Marina subiu para o nível 4 · +2 Finalização", ScreenTexts.LevelUpCard("Marina", 4, "+2 Finalização"));
            Assert.AreEqual("Subiu de nível!", ScreenTexts.LevelUpTitle);
        }

        // O XP mostrado é o que o jogador de fato recebeu, inclusive o bônus de "Aprendiz rápido".
        [Test] public void PosJogo_XpMostrado_IncluiBonusDeAprendizRapido_ECasaComOGanhoReal()
        {
            var g = Nova(7);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var def = g.Data.Traits.Values.First(t => t.Effect == TraitEffectType.FastLearner);
            var (formacao, ids) = AiManager.ChooseLineup(g.UserTeam, g.Data);
            g.SetLineup(formacao, ids);
            var rapido = g.UserTeam.Find(ids[1]); // titular de linha (o 0 é o goleiro)
            rapido.TraitIds.Add(def.Id);
            var antes = g.UserTeam.Squad.ToDictionary(p => p.Id, p => p.Xp);

            var report = JogarRodada(g);
            var vm = PostMatchViewModel.From(g, report, 1);

            var linha = vm.Ratings.First(r => r.PlayerId == rapido.Id);
            var st = report.UserMatch.Stats[rapido.Id];
            Assert.Greater(linha.XpGained, new ProgressionService(g.Data).MatchXp(st, rapido.IsYouth), "o bônus entra na conta");
            foreach (var r in vm.Ratings)
                Assert.AreEqual(g.UserTeam.Find(r.PlayerId).Xp - antes[r.PlayerId], r.XpGained, r.Name);
        }

        [Test] public void PosJogo_IsDefeat_SoNaDerrota()
        {
            var g = Nova(7);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var vm = PostMatchViewModel.From(g, JogarRodada(g), 1);
            Assert.AreEqual(vm.Result == "Derrota", vm.IsDefeat);
        }

        [Test] public void FimDeTemporada_OfertasPendentes_ContaETemAtalho()
        {
            var g = TemporadaCompleta(4);
            foreach (var p in g.UserTeam.Squad) p.PendingTraitOffers.Clear();
            Assert.AreEqual(0, SeasonEndViewModel.From(g).PendingTraitOffers);
            Assert.AreEqual("", ScreenTexts.SeasonPendingOffers(0));
            var linha = JogadoresDeLinha(g);
            ComOfertaViva(g, linha[0]);
            ComOfertaViva(g, linha[2]);
            var vm = SeasonEndViewModel.From(g);
            Assert.AreEqual(2, vm.PendingTraitOffers);
            Assert.AreEqual("2 escolhas de traço ainda pendentes", ScreenTexts.SeasonPendingOffers(2));
            Assert.AreEqual("1 escolha de traço ainda pendente", ScreenTexts.SeasonPendingOffers(1));
            Assert.IsNotNull(TraitChoiceViewModel.FirstPending(g));
        }

        // ---- Ofertas sem opção válida (mortas) ----

        // Jogador de linha (com pelo menos 3 traços possíveis) cuja oferta 0 morre: ele já tem todas as cartas dela.
        static Player ComOfertaMorta(GameSession g, Player p)
        {
            var oferta = TraitOffers.Eligible(p, g.Data).Take(3).ToList();
            Assert.GreaterOrEqual(oferta.Count, 1);
            p.PendingTraitOffers.Add(oferta);
            p.TraitIds.AddRange(oferta);
            Assert.IsFalse(oferta.Any(TraitOffers.Eligible(p, g.Data).Contains), "a oferta precisa estar morta");
            return p;
        }

        static void ComOfertaViva(GameSession g, Player p)
        {
            var elegiveis = TraitOffers.Eligible(p, g.Data);
            Assert.GreaterOrEqual(elegiveis.Count, 1);
            p.PendingTraitOffers.Add(elegiveis.Take(3).ToList());
        }

        static List<Player> JogadoresDeLinha(GameSession g)
            => g.UserTeam.Squad.Where(x => x.Position != Position.GOL).ToList();

        [Test] public void OfertaMorta_NaoBloqueiaAOfertaViva_DeOutroJogador()
        {
            var g = Nova(7);
            var linha = JogadoresDeLinha(g);
            var a = ComOfertaMorta(g, linha[0]);
            var b = linha[1];
            ComOfertaViva(g, b);

            var alvo = TraitChoiceViewModel.FirstPending(g);
            Assert.AreEqual(b.Id, alvo.PlayerId);
            Assert.AreEqual(0, alvo.OfferIndex);
            Assert.IsNull(TraitChoiceViewModel.FirstPending(g, a.Id), "só tem a morta");
            Assert.AreEqual(b.Id, TraitChoiceViewModel.FirstPending(g, b.Id).PlayerId);
        }

        [Test] public void OfertaMorta_NoIndice0_AViva_NoIndice1_EhAAberta()
        {
            var g = Nova(7);
            var a = ComOfertaMorta(g, JogadoresDeLinha(g)[0]);
            ComOfertaViva(g, a);
            Assert.AreEqual(2, a.PendingTraitOffers.Count);

            Assert.AreEqual(1, TraitChoiceViewModel.FirstPending(g, a.Id).OfferIndex);
            var geral = TraitChoiceViewModel.FirstPending(g);
            Assert.AreEqual(a.Id, geral.PlayerId);
            Assert.AreEqual(1, geral.OfferIndex);
            Assert.IsNull(TraitChoiceViewModel.FirstPending(g, "ninguem"));
        }

        [Test] public void OfertaMorta_NaoContaNemMostraAtalho()
        {
            var g = Nova(7);
            var a = ComOfertaMorta(g, JogadoresDeLinha(g)[0]);
            Assert.IsNull(TraitChoiceViewModel.FirstPending(g));
            Assert.AreEqual(1, a.PendingTraitOffers.Count, "no Core ela continua pendente");

            var hub = WeekHubViewModel.From(g);
            Assert.AreEqual(0, hub.PendingTraitOffers);
            Assert.IsFalse(hub.HasPendingOffers);
            Assert.AreEqual("", ScreenTexts.TraitOffers(hub));
            Assert.IsFalse(SquadViewModel.From(g).Rows.First(r => r.Id == a.Id).HasPendingOffer);
            var ficha = PlayerSheetViewModel.From(g, a.Id);
            Assert.AreEqual(0, ficha.PendingTraitOffers);
            Assert.IsFalse(ficha.HasPendingOffers);

            ComOfertaViva(g, a);
            Assert.AreEqual(1, WeekHubViewModel.From(g).PendingTraitOffers);
            Assert.IsTrue(WeekHubViewModel.From(g).HasPendingOffers);
            Assert.IsTrue(SquadViewModel.From(g).Rows.First(r => r.Id == a.Id).HasPendingOffer);
            Assert.IsTrue(PlayerSheetViewModel.From(g, a.Id).HasPendingOffers);
        }

        [Test] public void OfertaMorta_FimDeTemporada_NaoConta()
        {
            var g = TemporadaCompleta(4);
            foreach (var p in g.UserTeam.Squad) p.PendingTraitOffers.Clear();
            var linha = JogadoresDeLinha(g);
            ComOfertaMorta(g, linha[0]);
            Assert.AreEqual(0, SeasonEndViewModel.From(g).PendingTraitOffers);
            Assert.IsFalse(SeasonEndViewModel.From(g).HasPendingOffers);
            ComOfertaViva(g, linha[1]);
            Assert.AreEqual(1, SeasonEndViewModel.From(g).PendingTraitOffers);
            Assert.IsTrue(SeasonEndViewModel.From(g).HasPendingOffers);
        }

        // ---- XP do pós-jogo ----

        [Test] public void PosJogo_XpMostrado_NaoMudaDepoisDeEscolherAprendizRapido()
        {
            var g = Nova(7);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var def = g.Data.Traits.Values.First(t => t.Effect == TraitEffectType.FastLearner);
            var (formacao, ids) = AiManager.ChooseLineup(g.UserTeam, g.Data);
            g.SetLineup(formacao, ids);
            var jogador = g.UserTeam.Find(ids[1]);
            var sim = g.StartUserMatch();
            var ia = g.CreateAiController();
            MatchRunner.RunToEnd(sim, ia, ia);
            var arg = PostMatchArg.Create(g, g.FinishRound(sim), 1);

            int antes = PostMatchViewModel.From(g, arg).Ratings.First(r => r.PlayerId == jogador.Id).XpGained;
            jogador.TraitIds.Add(def.Id); // escolheu o traço a partir do cartão desta partida
            var depois = PostMatchViewModel.From(g, arg);
            Assert.AreEqual(antes, depois.Ratings.First(r => r.PlayerId == jogador.Id).XpGained);
        }

        [Test] public void EscolhaDeTraco_TextosPadrao_VemDoScreenTexts()
        {
            var vm = TraitChoiceViewModel.From(Nova(7), "ninguem", 0);
            Assert.AreEqual(ScreenTexts.NoTraitAvailable, vm.NoneAvailableText);
            Assert.AreEqual(ScreenTexts.TraitOfferNotFound, vm.NotFoundText);
        }

        // ---- Escolha de traço ----

        // Jogador de linha com uma oferta de 3 traços.
        static (GameSession g, Player p) ComOferta(ulong seed = 7)
        {
            var g = Nova(seed);
            var p = g.UserTeam.Squad.First(x => x.Position == Position.ATA);
            var elegiveis = TraitOffers.Eligible(p, g.Data);
            Assert.GreaterOrEqual(elegiveis.Count, 3, "o jogador precisa de pelo menos 3 traços possíveis");
            p.PendingTraitOffers.Add(elegiveis.Take(3).ToList());
            return (g, p);
        }

        [Test] public void EscolhaDeTraco_MostraTresCartasComNomeDescricaoEPosicoes()
        {
            var (g, p) = ComOferta();
            var vm = TraitChoiceViewModel.From(g, p.Id, 0);
            Assert.IsTrue(vm.Found);
            Assert.AreEqual(p.Name, vm.PlayerName);
            Assert.AreEqual(3, vm.Options.Count);
            Assert.IsFalse(vm.NoneAvailable);
            foreach (var o in vm.Options)
            {
                var def = g.Data.Traits[o.TraitId];
                Assert.AreEqual(def.Name, o.Name);
                Assert.AreEqual(def.Description, o.Description);
                Assert.AreEqual(string.Join(", ", def.Positions.Select(Texts.Position)), o.PositionsText);
                Assert.IsTrue(o.Eligible);
            }
        }

        [Test] public void EscolhaDeTraco_SemOpcaoValida_NoneAvailable_E_NaoTrava()
        {
            var (g, p) = ComOferta();
            // O jogador passa a ter todos os traços que ele poderia receber: nenhuma opção vale mais.
            p.TraitIds.AddRange(TraitOffers.Eligible(p, g.Data));
            Assert.IsEmpty(TraitOffers.Eligible(p, g.Data));

            var vm = TraitChoiceViewModel.From(g, p.Id, 0);
            Assert.IsTrue(vm.Found);
            Assert.IsTrue(vm.NoneAvailable);
            Assert.AreEqual("Nenhum traço disponível para ele agora", vm.NoneAvailableText);
            Assert.IsTrue(vm.Options.All(o => !o.Eligible));

            // A oferta continua pendente e a semana segue: o hub conta a oferta e a partida roda.
            Assert.AreEqual(1, p.PendingTraitOffers.Count);
            Assert.AreEqual(0, WeekHubViewModel.From(g).PendingTraitOffers, "morta: não conta no hub");
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            Assert.IsTrue(WeekHubViewModel.From(g).CanPlay);
            var report = JogarRodada(g);
            Assert.IsNotNull(PostMatchViewModel.From(g, report, 1));
            Assert.AreEqual(1, p.PendingTraitOffers.Count, "jogar a rodada não apaga a oferta");
            Assert.AreEqual(AppFlow.AfterPostMatch(g), ScreenId.Semana);
        }

        [Test] public void EscolhaDeTraco_OfertaVazia_TambemNaoTrava()
        {
            var g = Nova(7);
            var p = g.UserTeam.Squad[0];
            p.PendingTraitOffers.Add(new List<string>());
            var vm = TraitChoiceViewModel.From(g, p.Id, 0);
            Assert.IsTrue(vm.Found);
            Assert.IsTrue(vm.NoneAvailable);
            Assert.IsEmpty(vm.Options);
        }

        [Test] public void EscolhaDeTraco_OfertaOuJogadorInexistente_NaoLanca()
        {
            var g = Nova(7);
            Assert.IsFalse(TraitChoiceViewModel.From(g, "ninguem", 0).Found);
            Assert.IsFalse(TraitChoiceViewModel.From(g, g.UserTeam.Squad[0].Id, 3).Found);
            Assert.IsFalse(TraitChoiceViewModel.From(g, g.UserTeam.Squad[0].Id, -1).Found);
            Assert.AreEqual("Oferta de traço não encontrada.", TraitChoiceViewModel.From(g, "ninguem", 0).NotFoundText);
        }

        [Test] public void EscolhaDeTraco_OpcaoQueDeixouDeValer_VemMarcadaNaoElegivel()
        {
            var (g, p) = ComOferta();
            var oferta = p.PendingTraitOffers[0];
            // O jogador ganha o primeiro traço da oferta por outro caminho: ele deixa de valer, os outros seguem.
            p.TraitIds.Add(oferta[0]);
            var vm = TraitChoiceViewModel.From(g, p.Id, 0);
            Assert.IsFalse(vm.Options.First(o => o.TraitId == oferta[0]).Eligible);
            Assert.IsFalse(vm.NoneAvailable, "ainda há opção válida");
        }

        [Test] public void EscolhaDeTraco_Escolher_RemoveAOferta_E_Salva()
        {
            var (g, p) = ComOferta();
            var vm = TraitChoiceViewModel.From(g, p.Id, 0);
            string escolhido = vm.Options.First(o => o.Eligible).TraitId;

            g.ChooseTrait(p.Id, 0, escolhido);

            Assert.IsEmpty(p.PendingTraitOffers);
            CollectionAssert.Contains(p.TraitIds, escolhido);
            Assert.AreEqual(0, WeekHubViewModel.From(g).PendingTraitOffers);

            // O que o GameApp grava depois do Act: o save já tem o traço e não tem a oferta.
            var carregado = GameSession.Load(GameDataProvider.Load(), g.Save());
            var q = carregado.UserTeam.Find(p.Id);
            CollectionAssert.Contains(q.TraitIds, escolhido);
            Assert.IsEmpty(q.PendingTraitOffers);
        }

        [Test] public void EscolhaDeTraco_PrimeiraPendente_AchaAOfertaDoElenco()
        {
            var g = Nova(7);
            Assert.IsNull(TraitChoiceViewModel.FirstPending(g));
            var p = JogadoresDeLinha(g)[4];
            ComOfertaViva(g, p);
            ComOfertaViva(g, p);
            var alvo = TraitChoiceViewModel.FirstPending(g);
            Assert.AreEqual(p.Id, alvo.PlayerId);
            Assert.AreEqual(0, alvo.OfferIndex);
        }

        // ---- Fim de temporada ----

        static GameSession TemporadaCompleta(ulong seed)
        {
            var g = Nova(seed);
            while (!g.IsSeasonOver) SeasonAutoPilot.PlayWeek(g);
            return g;
        }

        [Test] public void FimDeTemporada_DadosBatemComSummary()
        {
            var g = TemporadaCompleta(4);
            var resumo = g.Summary();
            var vm = SeasonEndViewModel.From(g);

            Assert.AreEqual(g.State.Teams.First(t => t.Id == resumo.ChampionId).Name, vm.ChampionName);
            Assert.AreEqual(resumo.FinalTable.FindIndex(r => r.TeamId == g.UserTeam.Id) + 1, vm.UserFinalPosition);
            Assert.AreEqual(resumo.ObjectiveMet, vm.ObjectiveMet);
            Assert.AreEqual(resumo.ChampionId == g.UserTeam.Id, vm.UserIsChampion);
            StringAssert.Contains(g.State.ObjectiveTopN.ToString(), vm.BoardText);
            Assert.AreEqual(g.State.Teams.Count, vm.Table.Rows.Count);
            Assert.AreEqual(vm.ChampionName, vm.Table.Rows[0].TeamName);

            // Evolução de cada jogador, a que mais subiu primeiro.
            Assert.AreEqual(resumo.UserPlayers.Count, vm.Players.Count);
            foreach (var (id, niveis, tracos) in resumo.UserPlayers)
            {
                var linha = vm.Players.Single(p => p.PlayerId == id);
                Assert.AreEqual(g.UserTeam.Find(id).Name, linha.Name);
                Assert.AreEqual(niveis, linha.LevelsGained);
                CollectionAssert.AreEqual(tracos.Select(t => g.Data.Traits[t].Name).ToList(), linha.TraitNames, "nomes em pt-BR");
            }
            for (int i = 1; i < vm.Players.Count; i++)
                Assert.GreaterOrEqual(vm.Players[i - 1].LevelsGained, vm.Players[i].LevelsGained);
            Assert.IsTrue(vm.Players.Any(p => p.LevelsGained > 0), "uma temporada inteira rende níveis");
        }

        [Test] public void FimDeTemporada_NaoLeCurrentFixture()
        {
            var g = TemporadaCompleta(4);
            Assert.IsNull(g.CurrentFixture, "no fim da temporada não há partida do usuário");
            Assert.DoesNotThrow(() => SeasonEndViewModel.From(g));
            // Também a partir do save do fim da temporada (é o que o "Continuar" abre).
            var carregado = GameSession.Load(GameDataProvider.Load(), g.Save());
            Assert.IsTrue(carregado.IsSeasonOver);
            Assert.DoesNotThrow(() => SeasonEndViewModel.From(carregado));
            // E o hub não deixa jogar mais uma partida.
            var hub = WeekHubViewModel.From(carregado);
            Assert.IsFalse(hub.CanPlay);
            Assert.AreEqual("A temporada acabou.", hub.PlayBlockedReason);
        }

        [Test] public void FimDeTemporada_Textos()
        {
            Assert.AreEqual("Campeão: Serrano", ScreenTexts.Champion("Serrano"));
            Assert.AreEqual("Você terminou em 3º", ScreenTexts.FinalPosition(3));
            Assert.AreEqual("Objetivo cumprido: terminar entre os 4 primeiros.", ScreenTexts.BoardObjective(4, true));
            Assert.AreEqual("Objetivo não cumprido: a diretoria queria o time entre os 4 primeiros.", ScreenTexts.BoardObjective(4, false));
            Assert.AreEqual("Caio · +2 níveis · Faro de Gol, Líder", ScreenTexts.SeasonPlayer("Caio", 2, new List<string> { "Faro de Gol", "Líder" }));
            Assert.AreEqual("Caio · +1 nível", ScreenTexts.SeasonPlayer("Caio", 1, new List<string>()));
            Assert.AreEqual("Caio · sem novidades", ScreenTexts.SeasonPlayer("Caio", 0, new List<string>()));
            StringAssert.Contains("substitui", ScreenTexts.NewSeasonConfirm);
        }

        // ---- Fluxo entre telas ----

        [Test] public void AppFlow_EscCom_PosJogoEPartida_NaoVoltaParaAPartida()
        {
            Assert.IsFalse(AppFlow.CanGoBack(ScreenId.PosJogo), "voltar do pós-jogo cairia numa partida que já acabou");
            Assert.IsFalse(AppFlow.CanGoBack(ScreenId.Partida));
            Assert.IsTrue(AppFlow.CanGoBack(ScreenId.EscolhaTraco));
            Assert.IsTrue(AppFlow.IsRoot(ScreenId.FimDeTemporada));
            Assert.IsFalse(AppFlow.IsRoot(ScreenId.EscolhaTraco));
        }
    }
}
