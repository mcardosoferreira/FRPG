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
    }
}
