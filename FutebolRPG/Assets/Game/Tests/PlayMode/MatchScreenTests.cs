using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Presentation;
using Game.UI;
using Game.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.PlayMode.Tests
{
    // A partida inteira pela tela, clicando nos mesmos botões que o jogador usa.
    public class MatchScreenTests
    {
        readonly List<string> excecoes = new List<string>();
        string pasta;

        void AoLogar(string mensagem, string pilha, LogType tipo)
        {
            if (tipo == LogType.Exception) excecoes.Add(mensagem);
        }

        [SetUp] public void Preparar()
        {
            excecoes.Clear();
            pasta = Path.Combine(Path.GetTempPath(), "futebolrpg-partida-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pasta);
            GameApp.SaveDirectoryOverride = pasta;
            Application.logMessageReceived += AoLogar;
        }

        [TearDown] public void Limpar()
        {
            Application.logMessageReceived -= AoLogar;
            GameApp.SaveDirectoryOverride = null;
            PartidaScreen.NextOverride = null;
            if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
        }

        const string FalhaDeTeste = "Falha de teste no andamento da partida.";

        // Faz o próximo Next da tela lançar uma vez; depois volta ao normal.
        static void FalharUmaVez()
        {
            PartidaScreen.NextOverride = mp =>
            {
                PartidaScreen.NextOverride = null;
                throw new InvalidOperationException(FalhaDeTeste);
            };
        }

        static List<string> Avisos(GameApp app)
            => app.Root.Query<Label>(className: "aviso").ToList().Select(l => l.text).ToList();

        // Abre o jogo, começa a temporada e resolve os eventos: o hub fica pronto para jogar.
        static IEnumerator HubProntoParaJogar()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            var app = App;
            app.NewSeason();
            yield return null;
            var g = app.Session;
            app.Act(() => { while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0); });
            yield return null;
            Assert.IsTrue(app.Root.Q<Button>("jogar").enabledSelf);
        }

        // Volta ao hub com a semana de antes da partida e o aviso; o próximo "Jogar" funciona.
        IEnumerator ConferirVoltaAoHub_E_JogarDeNovo(GameApp app, string semanaAntes)
        {
            Assert.AreEqual(ScreenId.Semana, app.Current, "um erro na partida não prende a tela");
            Assert.AreEqual(WeekPhase.Semana, app.Session.State.Phase);
            Assert.AreEqual(semanaAntes, app.Session.Save(), "a semana volta a ser a de antes da partida");
            Assert.IsTrue(Avisos(app).Any(t => t.Contains(FalhaDeTeste)), "o erro aparece num aviso: " + string.Join(" | ", Avisos(app)));

            Clicar(app.Root.Q<Button>("jogar"));
            yield return null;
            Assert.AreEqual(ScreenId.Partida, app.Current);
            Assert.AreEqual(WeekPhase.Partida, app.Session.State.Phase);
            Clicar(app.Root.Q<Button>("pular")); // mostra o que vem antes da pausa do Início
            Assert.IsTrue(Visivel(app.Root.Q("painel-decisao")), "a nova partida para no Início");
            Assert.AreEqual("Início", app.Root.Q<Label>("titulo-decisao").text);
            Assert.AreEqual(app.Session.CurrentMatch.Log.Count, Relato(app).Count, "o relato começa do zero (nada da tentativa que falhou)");
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator FalhaAoComecar_VoltaAoHub_E_OSegundoJogarFunciona()
        {
            yield return HubProntoParaJogar();
            var app = App;
            string semanaAntes = app.Session.Save();

            FalharUmaVez();
            Clicar(app.Root.Q<Button>("jogar"));
            yield return null;
            yield return ConferirVoltaAoHub_E_JogarDeNovo(app, semanaAntes);
        }

        [UnityTest] public IEnumerator FalhaAoContinuar_VoltaAoHub_E_OSegundoJogarFunciona()
        {
            yield return HubProntoParaJogar();
            var app = App;
            string semanaAntes = app.Session.Save();

            Clicar(app.Root.Q<Button>("jogar"));
            yield return null;
            Clicar(app.Root.Q<Button>("pular")); // mostra o que vem antes da pausa do Início
            Assert.IsTrue(Visivel(app.Root.Q("painel-decisao")));
            // Continue fecha a decisão no Core e o Next em seguida falha.
            FalharUmaVez();
            Clicar(app.Root.Q<Button>("continuar-decisao"));
            yield return null;
            yield return ConferirVoltaAoHub_E_JogarDeNovo(app, semanaAntes);
        }

        // Mostrar a Partida de novo sem vir do "Jogar" do hub (ex.: voltando do pós-jogo) não começa outra partida.
        [UnityTest] public IEnumerator PartidaSemPedidoDoHub_NaoComecaOutra()
        {
            yield return HubProntoParaJogar();
            var app = App;
            string semanaAntes = app.Session.Save();

            app.Show(ScreenId.Partida);
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(WeekPhase.Semana, app.Session.State.Phase, "não chamou StartUserMatch");
            Assert.AreEqual(semanaAntes, app.Session.Save());
            CollectionAssert.IsEmpty(excecoes);
        }

        string SavePath => Path.Combine(pasta, SaveStore.FileName);

        static GameApp App => UnityEngine.Object.FindAnyObjectByType<GameApp>();

        static void Clicar(Button botao)
        {
            Assert.IsNotNull(botao, "botão não encontrado");
            using (var e = ClickEvent.GetPooled())
            {
                e.target = botao;
                botao.SendEvent(e);
            }
        }

        static bool Visivel(VisualElement e) => e.style.display.value != DisplayStyle.None;

        static List<Label> Relato(GameApp app) => app.Root.Q<ScrollView>("relato").Query<Label>().ToList();

        [UnityTest] public IEnumerator Partida_PulaEContinuaEmCadaPausa_ChegaAoFim_E_FechaARodada()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            var app = App;
            app.NewSeason();
            yield return null;
            var g = app.Session;

            // Resolve os eventos da semana pela mesma API da tela de eventos.
            app.Act(() => { while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0); });
            yield return null;
            var jogar = app.Root.Q<Button>("jogar");
            Assert.IsTrue(jogar.enabledSelf, "com os eventos resolvidos, a partida libera");
            Assert.AreEqual("Jogar partida", jogar.text);
            string saveAntes = File.ReadAllText(SavePath);

            Clicar(jogar);
            yield return null;
            Assert.AreEqual(ScreenId.Partida, app.Current);
            Assert.AreEqual(WeekPhase.Partida, g.State.Phase);
            StringAssert.Contains(" 0 × 0 ", app.Root.Q<Label>("placar").text);

            // Esc/Voltar não sai da partida.
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.Partida, app.Current);

            // "Rápido" troca o texto do botão (e o ritmo do relato).
            var rapido = app.Root.Q<Button>("rapido");
            Clicar(rapido);
            Assert.AreEqual("Velocidade normal", rapido.text);
            Clicar(rapido);
            Assert.AreEqual("Rápido", rapido.text);

            var painel = app.Root.Q("painel-decisao");
            var verPosJogo = app.Root.Q<Button>("ver-pos-jogo");
            var titulos = new List<string>();
            bool deuOrdem = false, trocou = false, conferiuRitmo = false;
            int guarda = 0;
            while (!Visivel(verPosJogo))
            {
                Assert.Less(++guarda, 100, "a partida não terminou");
                Clicar(app.Root.Q<Button>("pular"));
                yield return null;
                if (!Visivel(painel)) continue;

                // Pausa aberta: o relato já mostrou tudo até aqui.
                Assert.AreEqual(g.CurrentMatch.Log.Count, Relato(app).Count, "o painel só abre com o relato em dia");
                titulos.Add(app.Root.Q<Label>("titulo-decisao").text);
                StringAssert.Contains("PA", app.Root.Q<Label>("pa").text);

                if (!deuOrdem)
                {
                    // A ordem aparece no relato na hora, na cor de estratégia.
                    Clicar(app.Root.Q<Button>("ordem-discurso"));
                    Assert.AreEqual("Ordem dada.", app.Root.Q<Label>("resultado-ordem").text);
                    var ultima = Relato(app).Last();
                    Assert.IsTrue(ultima.ClassListContains("relato--estrategia"), ultima.text);
                    deuOrdem = true;
                }
                else if (!trocou && app.Root.Q<Button>("ordem-substituicao").enabledSelf)
                {
                    // Substituição: escolhe quem sai e quem entra, depois confirma.
                    Clicar(app.Root.Q<Button>("ordem-substituicao"));
                    Assert.IsTrue(Visivel(app.Root.Q("painel-troca")));
                    Assert.IsFalse(app.Root.Q<Button>("confirmar-troca").enabledSelf, "falta escolher os dois");
                    Clicar(app.Root.Q<ScrollView>("lista-sai").Query<Button>().ToList().Last());
                    Clicar(app.Root.Q<ScrollView>("lista-entra").Query<Button>().ToList().First());
                    Clicar(app.Root.Q<Button>("confirmar-troca"));
                    Assert.AreEqual(1, g.CurrentMatch.SubstitutionsUsed(g.UserSide));
                    Assert.IsFalse(Visivel(app.Root.Q("painel-troca")));
                    Assert.AreEqual("Ordem dada.", app.Root.Q<Label>("resultado-ordem").text);
                    trocou = true;
                }

                int mostradas = Relato(app).Count;
                Clicar(app.Root.Q<Button>("continuar-decisao"));
                Assert.IsFalse(Visivel(painel));
                if (!conferiuRitmo && g.CurrentMatch.Log.Count > mostradas + 1)
                {
                    // Sem "pular", os lances novos não aparecem todos de uma vez.
                    Assert.Less(Relato(app).Count, g.CurrentMatch.Log.Count, "o relato vem um lance por vez");
                    conferiuRitmo = true;
                }
                yield return null;
            }

            CollectionAssert.IsSubsetOf(new[] { "Início", "Intervalo", "Reta final" }, titulos);
            Assert.IsTrue(deuOrdem && trocou, "o teste precisa dar uma ordem e fazer uma troca");
            Assert.IsTrue(g.CurrentMatch.IsFinished);
            Assert.AreEqual(Relato(app).Count, g.CurrentMatch.Log.Count, "o fim aparece com o relato completo");
            Assert.AreEqual(0, g.State.CurrentRound, "a rodada só fecha no \"Ver pós-jogo\"");
            Assert.AreEqual(saveAntes, File.ReadAllText(SavePath), "durante a partida nada é salvo");

            // "Ver pós-jogo": fecha a rodada, salva e abre o pós-jogo.
            Clicar(verPosJogo);
            yield return null;
            Assert.AreEqual(1, g.State.CurrentRound);
            Assert.AreEqual(WeekPhase.Semana, g.State.Phase);
            Assert.AreEqual(g.Save(), File.ReadAllText(SavePath), "fechar a rodada salva");
            Assert.IsTrue(conferiuRitmo, "o teste precisa conferir o ritmo do relato");
            Assert.AreEqual(ScreenId.PosJogo, app.Current);

            // Depois da partida, Voltar não leva de volta a ela (nem sai do pós-jogo).
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.PosJogo, app.Current);
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual("Rodada 2 de 14", app.Root.Q<Label>("rodada").text);
            CollectionAssert.IsEmpty(excecoes, "não pode haver exceção na partida");
        }
    }
}
