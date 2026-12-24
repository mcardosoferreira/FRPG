using System.Collections.Generic;
using Game.Core;
using Game.Presentation;
using Game.Unity;
using NUnit.Framework;

namespace Game.App.Tests
{
    // Textos montados para as telas de leitura e as regras da tela inicial.
    public class ScreenTextsTests
    {
        static GameSession Carreira(int rodada = 0)
        {
            var g = GameSession.NewSeason(GameDataProvider.Load(), 7, "Real Serra Alta");
            g.State.CurrentRound = rodada;
            return g;
        }

        static List<SlotViewModel> Slots(params SlotViewModel[] s) => new List<SlotViewModel>(s);

        [Test] public void Inicio_SemCarreira_ContinuarDesligadoComMotivo()
        {
            var vm = StartScreenViewModel.From(Slots(SlotViewModel.From(0, null, null), SlotViewModel.From(1, null, null)), -1);
            Assert.IsFalse(vm.CanContinue);
            Assert.AreEqual("Nenhuma carreira salva.", vm.ContinueBlockedReason);
        }

        [Test] public void Inicio_ComCarreira_MostraTimeAnoERodada()
        {
            var vm = StartScreenViewModel.From(Slots(SlotViewModel.From(0, null, "ruim"), SlotViewModel.From(1, Carreira(4), null)), 1);
            Assert.IsTrue(vm.CanContinue);
            Assert.AreEqual("Real Serra Alta", vm.CareerTeam);
            Assert.AreEqual("Temporada 2026, rodada 5 de 14", vm.CareerDetails);
            Assert.AreEqual("", vm.ContinueBlockedReason);
        }

        [Test] public void Inicio_SoComArquivoRuim_NaoContinua_EExplica()
        {
            var vm = StartScreenViewModel.From(Slots(SlotViewModel.From(0, null, "O arquivo de save está vazio.")), -1);
            Assert.IsFalse(vm.CanContinue);
            StringAssert.Contains("Carregar Jogo", vm.ContinueBlockedReason);
        }

        [Test] public void Slot_TextosDeCadaSituacao()
        {
            var vazio = SlotViewModel.From(2, null, null);
            Assert.IsTrue(vazio.IsEmpty);
            Assert.AreEqual("Vazio", vazio.Title);
            var ruim = SlotViewModel.From(0, null, "O arquivo de save está vazio.");
            Assert.IsFalse(ruim.IsEmpty || ruim.CanLoad);
            Assert.AreEqual("O arquivo de save está vazio.", ruim.Details);
            StringAssert.Contains("guardado à parte", ScreenTexts.ReplaceSlotConfirm(ruim));
            var fim = Carreira(14);
            fim.State.Phase = WeekPhase.FimDeTemporada;
            var cheio = SlotViewModel.From(1, fim, null);
            Assert.AreEqual("Temporada 2026 encerrada", cheio.Details);
            StringAssert.Contains("O Slot 2 já tem a carreira Real Serra Alta", ScreenTexts.ReplaceSlotConfirm(cheio));
            StringAssert.Contains("Não dá para desfazer", ScreenTexts.DeleteSlotConfirm(cheio));
        }

        [Test] public void Times_DoMaisForteAoMaisFraco()
        {
            var rows = TeamChoiceViewModel.From(GameDataProvider.Load()).Rows;
            Assert.AreEqual(8, rows.Count);
            CollectionAssert.AreEqual(new[] { 4, 4, 3, 3, 2, 2, 1, 1 }, rows.ConvertAll(r => r.Strength));
            Assert.AreEqual("Muito forte", rows[0].StrengthText);
            Assert.AreEqual("Fraco", rows[7].StrengthText);
        }

        [Test] public void AppFlow_RaizesSaoInicioSemanaEFim()
        {
            Assert.IsTrue(AppFlow.IsRoot(ScreenId.Inicio));
            Assert.IsTrue(AppFlow.IsRoot(ScreenId.Semana));
            Assert.IsTrue(AppFlow.IsRoot(ScreenId.FimDeTemporada));
            Assert.IsFalse(AppFlow.IsRoot(ScreenId.Elenco));
            Assert.IsFalse(AppFlow.IsRoot(ScreenId.Jogador));
        }

        static WeekHubViewModel Hub() => new WeekHubViewModel
        {
            Round = 3, TotalRounds = 14, OpponentName = "Tubarões", IsHome = true, OpponentPosition = 2,
            UserPosition = 5, FormationName = "4-4-2", LineupReady = true, PendingEvents = 2, SkillPoints = 3, PendingTraitOffers = 1,
        };

        [Test] public void AppFlow_MenuDoTopo_SoNasTelasDaSemana()
        {
            bool Mostra(params ScreenId[] caminho) => AppFlow.ShowsMenu(caminho);
            Assert.IsTrue(Mostra(ScreenId.Semana));
            Assert.IsTrue(Mostra(ScreenId.Semana, ScreenId.Treino));
            Assert.IsTrue(Mostra(ScreenId.Semana, ScreenId.Elenco, ScreenId.Jogador, ScreenId.EscolhaTraco));
            Assert.IsFalse(Mostra());
            Assert.IsFalse(Mostra(ScreenId.Inicio));
            Assert.IsFalse(Mostra(ScreenId.Semana, ScreenId.Partida));
            Assert.IsFalse(Mostra(ScreenId.Semana, ScreenId.Partida, ScreenId.PosJogo, ScreenId.EscolhaTraco), "traço aberto no pós-jogo");
            Assert.IsFalse(Mostra(ScreenId.FimDeTemporada, ScreenId.EscolhaTraco));
            Assert.AreEqual(ScreenId.Elenco, AppFlow.MenuBlock(ScreenId.Jogador));
            Assert.AreEqual(ScreenId.Treino, AppFlow.MenuBlock(ScreenId.Treino));
        }

        [Test] public void Hub_TextosDaRodadaEAdversario()
        {
            var vm = Hub();
            Assert.AreEqual("Rodada 3 de 14", ScreenTexts.Round(vm));
            Assert.AreEqual("Rodada 3 de 14, contra Tubarões em casa", ScreenTexts.NextMatch(vm));
            vm.IsHome = false;
            Assert.AreEqual("Rodada 3 de 14, contra Tubarões fora", ScreenTexts.NextMatch(vm));
        }

        [Test] public void Hub_FimDaTemporada_SemAdversario()
        {
            var vm = Hub();
            vm.OpponentName = "";
            vm.OpponentPosition = 0;
            Assert.AreEqual("Rodada 3 de 14, sem próxima partida", ScreenTexts.NextMatch(vm));
        }

        [Test] public void Hub_TarefasEContagemDoMenu()
        {
            var vm = Hub();
            Assert.AreEqual("2 pendentes", ScreenTexts.EventsTask(vm));
            Assert.AreEqual("3 pontos para usar", ScreenTexts.CoachTask(vm));
            Assert.AreEqual("1 oferta pendente", ScreenTexts.TraitOffers(vm));
            Assert.AreEqual("A fazer", ScreenTexts.TrainingTask(vm));
            Assert.AreEqual("4-4-2 definido", ScreenTexts.LineupTask(vm));
            Assert.AreEqual(2, vm.CountFor(ScreenId.Evento));
            Assert.AreEqual(1, vm.CountFor(ScreenId.Elenco));
            Assert.AreEqual(3, vm.CountFor(ScreenId.Tecnico));
            Assert.AreEqual(0, vm.CountFor(ScreenId.Treino));

            vm.PendingEvents = 1; vm.SkillPoints = 1; vm.LineupReady = false;
            Assert.AreEqual("1 pendente", ScreenTexts.EventsTask(vm));
            Assert.AreEqual("1 ponto para usar", ScreenTexts.CoachTask(vm));
            Assert.AreEqual("Incompleta", ScreenTexts.LineupTask(vm));

            vm.PendingEvents = 0; vm.SkillPoints = 0; vm.PendingTraitOffers = 3; vm.TrainingDone = true;
            Assert.AreEqual("Nada pendente", ScreenTexts.EventsTask(vm));
            Assert.AreEqual("Nenhum ponto", ScreenTexts.CoachTask(vm));
            Assert.AreEqual("3 ofertas pendentes", ScreenTexts.TraitOffers(vm));
            Assert.AreEqual("Feito", ScreenTexts.TrainingTask(vm));

            vm.PendingTraitOffers = 0;
            Assert.AreEqual("", ScreenTexts.TraitOffers(vm));
        }

        [Test] public void Hub_EscalacaoAdversaria_SoQuandoRevelada()
        {
            var vm = Hub();
            Assert.AreEqual("", ScreenTexts.OpponentLineup(vm));
            vm.OpponentLineup = new List<string> { "Ana", "Bia" };
            Assert.AreEqual("Escalação deles: Ana, Bia", ScreenTexts.OpponentLineup(vm));
        }

        [Test] public void Ficha_CabecalhoXpETemporada()
        {
            var s = new PlayerSheetViewModel { PositionName = "Meia", Age = 19, IsYouth = true, Level = 4, Xp = 30, XpForNext = 120 };
            Assert.AreEqual("Meia · 19 anos · base", ScreenTexts.SheetHeader(s));
            Assert.AreEqual("Nível 4 · XP 30 / 120 para o próximo", ScreenTexts.LevelXp(s));
            Assert.AreEqual(0.25f, ScreenTexts.XpProgress(s), 1e-4f);
            Assert.AreEqual("Nesta temporada: nada novo ainda.", ScreenTexts.SeasonGains(s));

            s.IsYouth = false; s.XpForNext = 0; s.LevelsThisSeason = 2; s.TraitsThisSeason = new List<string> { "Artilheiro" };
            Assert.AreEqual("Meia · 19 anos", ScreenTexts.SheetHeader(s));
            Assert.AreEqual("Nível 4 · no potencial máximo", ScreenTexts.LevelXp(s));
            Assert.AreEqual(1f, ScreenTexts.XpProgress(s));
            Assert.AreEqual("Nesta temporada: +2 níveis · Artilheiro", ScreenTexts.SeasonGains(s));

            s.LevelsThisSeason = 1; s.TraitsThisSeason.Clear();
            Assert.AreEqual("Nesta temporada: +1 nível", ScreenTexts.SeasonGains(s));
        }

        [Test] public void Elenco_MarcadoresTitularEBase()
        {
            var r = new SquadViewModel.Row();
            Assert.AreEqual("", ScreenTexts.SquadTags(r));
            r.IsStarter = true;
            Assert.AreEqual("TITULAR", ScreenTexts.SquadTags(r));
            r.IsYouth = true;
            Assert.AreEqual("TITULAR · BASE", ScreenTexts.SquadTags(r));
            r.IsStarter = false;
            Assert.AreEqual("BASE", ScreenTexts.SquadTags(r));
        }

        [Test] public void Ficha_CasosVazios()
        {
            Assert.AreEqual("Jogador não encontrado.", ScreenTexts.PlayerNotFound);
            var s = new PlayerSheetViewModel();
            Assert.AreEqual("Nenhum traço ainda.", ScreenTexts.TraitsEmpty(s));
            s.Traits.Add(new PlayerSheetViewModel.TraitLine { Name = "Artilheiro", Description = "..." });
            Assert.AreEqual("", ScreenTexts.TraitsEmpty(s));
        }

        [Test] public void Avisos_DoGameApp()
        {
            Assert.AreEqual("Esta tela chega numa próxima versão.", ScreenTexts.ScreenNotReady);
            Assert.AreEqual("Não foi possível salvar: disco cheio", ScreenTexts.SaveFailed("disco cheio"));
            Assert.AreEqual("Não foi possível abrir a tela: x", ScreenTexts.ScreenFailed("x"));
            Assert.AreEqual("Não foi possível começar a temporada: x", ScreenTexts.NewSeasonFailed("x"));
        }
    }
}
