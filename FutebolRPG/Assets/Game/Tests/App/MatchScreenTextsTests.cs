using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Presentation;
using NUnit.Framework;

namespace Game.App.Tests
{
    // O que a tela da partida mostra: títulos das pausas, cores do relato, placar, PA,
    // resultado das ordens, a bola no campo e o Esc desligado.
    public class MatchScreenTextsTests
    {
        [Test] public void TituloDaPausa_PorTipo()
        {
            Assert.AreEqual("Início", ScreenTexts.DecisionTitle(DecisionKind.Inicio));
            Assert.AreEqual("Depois do gol sofrido", ScreenTexts.DecisionTitle(DecisionKind.AposSofrerGol));
            Assert.AreEqual("Intervalo", ScreenTexts.DecisionTitle(DecisionKind.Intervalo));
            Assert.AreEqual("Reta final", ScreenTexts.DecisionTitle(DecisionKind.RetaFinal));
        }

        static MatchLogEntry Linha(LogKind kind, Side side) => new MatchLogEntry { Kind = kind, Side = side };

        [Test] public void CorDoRelato_PeloSentido()
        {
            var nos = Side.Away;
            var eles = Side.Home;
            Assert.AreEqual("relato--traco", MatchLogStyle.ClassFor(Linha(LogKind.Traco, nos), nos));
            Assert.AreEqual("relato--traco", MatchLogStyle.ClassFor(Linha(LogKind.Sinergia, eles), nos));
            Assert.AreEqual("relato--gol", MatchLogStyle.ClassFor(Linha(LogKind.Gol, nos), nos), "gol nosso: giz em negrito");
            Assert.AreEqual("relato--tensao", MatchLogStyle.ClassFor(Linha(LogKind.Gol, eles), nos), "gol sofrido");
            Assert.AreEqual("relato--tensao", MatchLogStyle.ClassFor(Linha(LogKind.Cartao, nos), nos));
            Assert.AreEqual("relato--tensao", MatchLogStyle.ClassFor(Linha(LogKind.Expulsao, eles), nos));
            Assert.AreEqual("relato--estrategia", MatchLogStyle.ClassFor(Linha(LogKind.Ordem, nos), nos));
            Assert.AreEqual("relato--estrategia", MatchLogStyle.ClassFor(Linha(LogKind.Substituicao, nos), nos), "troca custa PA, como toda ordem");
            foreach (var k in new[] { LogKind.Lance, LogKind.Defesa, LogKind.Intervalo, LogKind.Fim })
                Assert.AreEqual("", MatchLogStyle.ClassFor(Linha(k, nos), nos), k.ToString());
            // Do ponto de vista do mandante, o mesmo gol muda de cor.
            Assert.AreEqual("relato--gol", MatchLogStyle.ClassFor(Linha(LogKind.Gol, eles), eles));
        }

        [Test] public void Placar_Minuto_E_PA()
        {
            Assert.AreEqual("Leões 2 × 1 Tubarões", ScreenTexts.Scoreboard("Leões", 2, 1, "Tubarões"));
            Assert.AreEqual("45'", ScreenTexts.MatchMinute(45));
            Assert.AreEqual("3 PA restantes", ScreenTexts.ActionPointsLeft(3));
            Assert.AreEqual("1 PA restante", ScreenTexts.ActionPointsLeft(1));
            Assert.AreEqual("0 PA restantes", ScreenTexts.ActionPointsLeft(0));
            var o = new OrderOption { Name = "Pressionar", Cost = 2 };
            Assert.AreEqual("Pressionar · 2 PA", ScreenTexts.OrderButton(o));
        }

        [Test] public void ResultadoDaOrdem_DadaOuRecusada()
        {
            Assert.AreEqual("Ordem dada.", ScreenTexts.OrderFeedback(null));
            Assert.AreEqual("acento-estrategia", ScreenTexts.OrderFeedbackClass(null));
            Assert.AreEqual("Pontos de ação insuficientes.", ScreenTexts.OrderFeedback("Pontos de ação insuficientes."));
            Assert.AreEqual("acento-tensao", ScreenTexts.OrderFeedbackClass("Pontos de ação insuficientes."));
        }

        [Test] public void BotaoDeVelocidade_E_LinhaDaTroca()
        {
            Assert.AreEqual("Rápido", ScreenTexts.SpeedButton(fast: false));
            Assert.AreEqual("Velocidade normal", ScreenTexts.SpeedButton(fast: true));
            var p = new Player { Name = "Caio Lima", Position = Position.MEI };
            Assert.AreEqual("Caio Lima (MEI)", ScreenTexts.SubstitutionRow(p));
            Assert.AreEqual("Nenhuma partida em andamento.", ScreenTexts.NoMatchInProgress);
        }

        [Test] public void Bola_XPelaZona_YPeloMinuto_SempreDentroDoCampo()
        {
            var zonas = new[] { BallZone.AreaCasa, BallZone.MeioCasa, BallZone.Centro, BallZone.MeioFora, BallZone.AreaFora };
            var xs = new[] { 0.1f, 0.3f, 0.5f, 0.7f, 0.9f }; // centro de cinco faixas iguais
            for (int i = 0; i < zonas.Length; i++)
                Assert.AreEqual(xs[i], PitchLayout.Ball(zonas[i], 30).x, 0.0001f, zonas[i].ToString());

            var ys = new HashSet<float>();
            for (int minuto = 0; minuto <= 95; minuto++)
            {
                var (x, y) = PitchLayout.Ball(BallZone.Centro, minuto);
                Assert.That(y, Is.InRange(0.19f, 0.81f), "a bola fica dentro do campo (0.2 a 0.8, com folga de arredondamento)");
                Assert.AreEqual(y, PitchLayout.Ball(BallZone.AreaFora, minuto).y, "y só depende do minuto");
                Assert.AreEqual(y, PitchLayout.Ball(BallZone.Centro, minuto).y, "sem sorteio: mesmo minuto, mesmo lugar");
                ys.Add(y);
            }
            Assert.GreaterOrEqual(ys.Count, 5, "a bola não fica sempre na mesma linha");
        }

        [Test] public void PlacarRevelado_SoContaOsGolsJaMostrados()
        {
            var placar = new RevealedScore();
            Assert.AreEqual((0, 0, 0), (placar.Home, placar.Away, placar.Minute));
            placar.Reveal(new MatchLogEntry { Kind = LogKind.Lance, Side = Side.Home, Minute = 12 });
            placar.Reveal(new MatchLogEntry { Kind = LogKind.Gol, Side = Side.Away, Minute = 15 });
            Assert.AreEqual((0, 1, 15), (placar.Home, placar.Away, placar.Minute));
            placar.Reveal(new MatchLogEntry { Kind = LogKind.Gol, Side = Side.Home, Minute = 40 });
            placar.Reveal(new MatchLogEntry { Kind = LogKind.Cartao, Side = Side.Home, Minute = 41 });
            Assert.AreEqual((1, 1, 41), (placar.Home, placar.Away, placar.Minute));
        }

        // Da partida e do pós-jogo o Esc não sai: voltar do pós-jogo cairia numa partida que já acabou.
        [Test] public void Esc_NaoSaiDaPartidaNemDoPosJogo()
        {
            Assert.IsFalse(AppFlow.CanGoBack(ScreenId.Partida));
            Assert.IsFalse(AppFlow.CanGoBack(ScreenId.PosJogo));
            foreach (var id in System.Enum.GetValues(typeof(ScreenId)).Cast<ScreenId>()
                         .Where(i => i != ScreenId.Partida && i != ScreenId.PosJogo))
                Assert.IsTrue(AppFlow.CanGoBack(id), id.ToString());
        }
    }
}
