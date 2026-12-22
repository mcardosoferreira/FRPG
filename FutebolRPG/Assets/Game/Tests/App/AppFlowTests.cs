using Game.Core;
using Game.Presentation;
using Game.Unity;
using NUnit.Framework;

namespace Game.App.Tests
{
    public class AppFlowTests
    {
        [Test] public void AppFlow_SemSessao_Inicio_FimDeTemporada_E_Semana()
        {
            Assert.AreEqual(ScreenId.Inicio, AppFlow.OnOpen(null));

            var g = GameSession.NewSeason(GameDataProvider.Load(), 7);
            Assert.AreEqual(ScreenId.Semana, AppFlow.OnOpen(g));
            Assert.AreEqual(ScreenId.Semana, AppFlow.AfterPostMatch(g));

            while (!g.IsSeasonOver) SeasonAutoPilot.PlayWeek(g);
            Assert.AreEqual(ScreenId.FimDeTemporada, AppFlow.OnOpen(g));
            Assert.AreEqual(ScreenId.FimDeTemporada, AppFlow.AfterPostMatch(g));
        }

        [Test] public void Esc_ConfirmacaoPrimeiro_DepoisSubpainel_DepoisVoltar()
        {
            Assert.AreEqual(EscapeAction.CloseConfirmation, AppFlow.OnEscape(ScreenId.Partida, true, true));
            Assert.AreEqual(EscapeAction.CloseSubPanel, AppFlow.OnEscape(ScreenId.Partida, false, true));
            Assert.AreEqual(EscapeAction.Back, AppFlow.OnEscape(ScreenId.Tabela, false, false));
            // Nas telas de onde não se volta, Esc sem janela aberta não faz nada.
            Assert.AreEqual(EscapeAction.None, AppFlow.OnEscape(ScreenId.Partida, false, false));
            Assert.AreEqual(EscapeAction.None, AppFlow.OnEscape(ScreenId.PosJogo, false, false));
        }
    }
}
