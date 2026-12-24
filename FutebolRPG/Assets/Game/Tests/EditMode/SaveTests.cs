using System.Linq;
using NUnit.Framework;
using Newtonsoft.Json.Linq;

namespace Game.Core.Tests
{
    public class SaveTests
    {
        [Test] public void SaveSemAno_EhDoPrimeiroAno()
        {
            var o = JObject.Parse(GameSession.NewSeason(TestData.Load(), 21).Save());
            Assert.IsTrue(o.Remove("Year"));
            Assert.AreEqual(2026, GameSession.Load(TestData.Load(), o.ToString()).State.Year);
        }

        [Test] public void SalvarNoMeioDaSemana_RestauraTudo()
        {
            var g = GameSession.NewSeason(TestData.Load(), 21);
            for (int i = 0; i < 3; i++) TestFactory.PlayWeekAuto(g, keepTraitOffersPending: true);
            // Agora: eventos pendentes da semana 4 e ofertas de traço não escolhidas.
            Assert.AreEqual(3, g.State.CurrentRound);
            Assert.Greater(g.State.PendingEvents.Count, 0, "precisa haver evento pendente para o teste valer");
            int offers = g.UserTeam.Squad.Sum(p => p.PendingTraitOffers.Count);
            Assert.Greater(offers, 0, "precisa haver oferta de traço pendente para o teste valer");

            var json = g.Save();
            var h = GameSession.Load(TestData.Load(), json);

            Assert.AreEqual(json, h.Save());
            Assert.AreEqual(g.State.PendingEvents.Count, h.State.PendingEvents.Count);
            for (int i = 0; i < g.State.PendingEvents.Count; i++)
            {
                Assert.AreEqual(g.State.PendingEvents[i].EventId, h.State.PendingEvents[i].EventId);
                Assert.AreEqual(g.State.PendingEvents[i].SubjectPlayerId, h.State.PendingEvents[i].SubjectPlayerId);
            }
            Assert.AreEqual(offers, h.UserTeam.Squad.Sum(p => p.PendingTraitOffers.Count));
            Assert.AreEqual(WeekPhase.Semana, h.State.Phase);
            Assert.AreEqual(g.State.CurrentRound, h.State.CurrentRound);
            Assert.AreEqual(g.State.Coach.SkillPoints, h.State.Coach.SkillPoints);
            CollectionAssert.AreEqual(g.State.Table.Standings().Select(r => r.Points), h.State.Table.Standings().Select(r => r.Points));
            Assert.AreEqual(g.State.Rng.S0, h.State.Rng.S0);
            Assert.AreEqual(g.State.Rng.S1, h.State.Rng.S1);
        }

        [Test] public void AposCarregar_RestoDaTemporadaIdentico()
        {
            var g = GameSession.NewSeason(TestData.Load(), 33);
            for (int i = 0; i < 5; i++) TestFactory.PlayWeekAuto(g);
            Assert.AreEqual(5, g.State.CurrentRound);
            var h = GameSession.Load(TestData.Load(), g.Save());

            while (!g.IsSeasonOver) TestFactory.PlayWeekAuto(g);
            while (!h.IsSeasonOver) TestFactory.PlayWeekAuto(h);

            var a = g.State.Table.Standings();
            var b = h.State.Table.Standings();
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].TeamId, b[i].TeamId);
                Assert.AreEqual(a[i].Points, b[i].Points);
                Assert.AreEqual(a[i].GoalsFor, b[i].GoalsFor);
                Assert.AreEqual(a[i].GoalsAgainst, b[i].GoalsAgainst);
            }
            // O estado inteiro (jogadores, técnico, gerador) também termina igual.
            Assert.AreEqual(g.Save(), h.Save());
        }

        [Test] public void SaveDeVersaoDesconhecida_Recusado()
        {
            var data = TestData.Load();
            var o = JObject.Parse(GameSession.NewSeason(data, 21).Save());
            Assert.AreEqual(SeasonState.CurrentSaveVersion, o["SaveVersion"].Value<int>(), "o save grava a versão atual");

            o["SaveVersion"] = SeasonState.CurrentSaveVersion + 1; // save de uma versão mais nova do jogo
            var ex = Assert.Throws<System.InvalidOperationException>(() => GameSession.Load(data, o.ToString()));
            StringAssert.Contains("versão", ex.Message);

            // Carreira de antes do elenco de 23: não abre, e a mensagem diz o que fazer.
            o["SaveVersion"] = SeasonState.OldestSaveVersion - 1;
            ex = Assert.Throws<System.InvalidOperationException>(() => GameSession.Load(data, o.ToString()));
            StringAssert.Contains("nova temporada", ex.Message);

            o.Remove("SaveVersion"); // save sem versão: desconhecido
            Assert.Throws<System.InvalidOperationException>(() => GameSession.Load(data, o.ToString()));
        }

        [Test] public void NaoSalvaDuranteAPartida()
        {
            var g = GameSession.NewSeason(TestData.Load(), 21);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            g.StartUserMatch();
            Assert.Throws<System.InvalidOperationException>(() => g.Save());
        }
    }
}
