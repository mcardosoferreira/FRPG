using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class FaceTests
    {
        [Test] public void CarreiraNova_CadaTimeUsaAs23ImagensSemRepetir()
        {
            var g = GameSession.NewSeason(TestData.Load(), 5);
            foreach (var time in g.State.Teams)
                CollectionAssert.AreEquivalent(Enumerable.Range(1, FaceAssigner.FaceCount), time.Squad.Select(p => p.FaceId), time.Name);
        }

        [Test] public void Imagem_ContinuaAMesmaDepoisDeSalvarECarregar()
        {
            var g = GameSession.NewSeason(TestData.Load(), 6);
            var h = GameSession.Load(TestData.Load(), g.Save());
            CollectionAssert.AreEqual(g.State.Teams.SelectMany(t => t.Squad).Select(p => p.FaceId),
                                      h.State.Teams.SelectMany(t => t.Squad).Select(p => p.FaceId));
        }

        // A versão 2 do save é de antes das imagens: abre e cada jogador ganha a sua.
        [Test] public void SaveAnteriorAsImagens_AbreEGanhaImagens()
        {
            var g = GameSession.NewSeason(TestData.Load(), 7);
            var o = JObject.Parse(g.Save());
            o["SaveVersion"] = 2;
            foreach (var p in o["Teams"].SelectMany(t => t["Squad"]).Cast<JObject>().ToList())
                Assert.IsTrue(p.Remove("FaceId"));

            var h = GameSession.Load(TestData.Load(), o.ToString());
            foreach (var time in h.State.Teams)
                CollectionAssert.AreEquivalent(Enumerable.Range(1, FaceAssigner.FaceCount), time.Squad.Select(p => p.FaceId), time.Name);
            Assert.AreEqual(g.State.Rng.S0, h.State.Rng.S0, "as imagens não gastam sorteio do jogo");
        }

        [Test] public void QuemJaTemImagem_NaoTroca_EQuemFaltaGanhaUmaLivre()
        {
            var time = GameSession.NewSeason(TestData.Load(), 8).UserTeam;
            var antes = time.Squad.Select(p => p.FaceId).ToList();
            time.Squad[4].FaceId = 0;
            FaceAssigner.FillMissing(new[] { time }, 99);
            CollectionAssert.AreEqual(antes, time.Squad.Select(p => p.FaceId));
        }
    }
}
