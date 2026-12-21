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
    // Pós-jogo, escolha de traço e fim de temporada pela interface, clicando nos botões do jogador.
    public class PostMatchScreenTests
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
            pasta = Path.Combine(Path.GetTempPath(), "futebolrpg-posjogo-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pasta);
            GameApp.SaveDirectoryOverride = pasta;
            Application.logMessageReceived += AoLogar;
        }

        [TearDown] public void Limpar()
        {
            Application.logMessageReceived -= AoLogar;
            GameApp.SaveDirectoryOverride = null;
            GameApp.ScreenFactoryOverride = null;
            if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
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

        static List<string> Avisos(GameApp app)
            => app.Root.Query<Label>(className: "aviso").ToList().Select(l => l.text).ToList();

        // Abre o jogo, começa a temporada e resolve os eventos: o hub fica pronto para jogar.
        static IEnumerator HubPronto()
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
        }

        // Do hub até o botão "Ver pós-jogo": pula e continua em cada pausa.
        static IEnumerator JogarPartidaAteOFim(GameApp app)
        {
            Clicar(app.Root.Q<Button>("jogar"));
            yield return null;
            Assert.AreEqual(ScreenId.Partida, app.Current);
            var ver = app.Root.Q<Button>("ver-pos-jogo");
            int guarda = 0;
            while (!Visivel(ver))
            {
                Assert.Less(++guarda, 100, "a partida não terminou");
                Clicar(app.Root.Q<Button>("pular"));
                yield return null;
                if (Visivel(app.Root.Q("painel-decisao"))) Clicar(app.Root.Q<Button>("continuar-decisao"));
            }
        }

        // Um jogador de linha com uma oferta pendente de 3 traços.
        static Player DarOferta(GameSession g)
        {
            var p = g.UserTeam.Squad.First(x => x.Position == Game.Core.Position.ATA);
            p.PendingTraitOffers.Add(TraitOffers.Eligible(p, g.Data).Take(3).ToList());
            return p;
        }

        [UnityTest] public IEnumerator PosJogo_MostraResultado_EsqueceAPartida_ContinuarVaiAoHub()
        {
            yield return HubPronto();
            var app = App;
            var g = app.Session;
            yield return JogarPartidaAteOFim(app);

            Clicar(app.Root.Q<Button>("ver-pos-jogo"));
            yield return null;
            Assert.AreEqual(ScreenId.PosJogo, app.Current);
            Assert.AreEqual(1, g.State.CurrentRound);
            Assert.AreEqual(g.Save(), File.ReadAllText(SavePath), "fechar a rodada salva");
            Assert.IsNotEmpty(app.Root.Q<Label>("placar").text);
            CollectionAssert.Contains(new[] { "Vitória", "Empate", "Derrota" }, app.Root.Q<Label>("resultado").text);
            Assert.IsNotEmpty(app.Root.Q<Label>("posicao").text);
            Assert.AreEqual(4, app.Root.Q("outros-resultados").Query<Label>().ToList().Count, "a rodada inteira: 4 jogos");
            Assert.IsNotEmpty(app.Root.Q<ScrollView>("notas").Query<Label>().ToList());

            // Esc no pós-jogo não volta para a partida (ela já acabou): nada acontece.
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.PosJogo, app.Current);

            // "Continuar" vai ao hub da semana seguinte; dali o Esc também não leva à partida.
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual("Rodada 2 de 14", app.Root.Q<Label>("rodada").text);
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator PosJogo_QueFalhaAoAbrir_NaoPrendeNaPartida_VaiAoHub()
        {
            GameApp.ScreenFactoryOverride = id => id == ScreenId.PosJogo ? new PosJogoQueFalha() : null;
            yield return HubPronto();
            var app = App;
            yield return JogarPartidaAteOFim(app);

            Clicar(app.Root.Q<Button>("ver-pos-jogo"));
            yield return null;

            Assert.AreEqual(ScreenId.Semana, app.Current, "a rodada já fechou: segue para o hub");
            Assert.AreEqual(1, app.Session.State.CurrentRound);
            Assert.IsTrue(Avisos(app).Any(t => t.Contains("falha no pós-jogo")), string.Join(" | ", Avisos(app)));
            CollectionAssert.IsEmpty(excecoes);
        }

        class PosJogoQueFalha : IScreen
        {
            public ScreenId Id => ScreenId.PosJogo;
            public VisualElement Build(VisualTreeAsset uxml) => new VisualElement();
            public void Refresh(GameApp app, object arg) => throw new InvalidOperationException("falha no pós-jogo");
        }

        [UnityTest] public IEnumerator Traco_DoHub_Escolher_RemoveAOferta_Salva_EVoltaAoHub()
        {
            yield return HubPronto();
            var app = App;
            var g = app.Session;
            var p = DarOferta(g);
            var oferta = p.PendingTraitOffers[0].ToList();
            app.Show(ScreenId.Semana);
            yield return null;

            var botaoHub = app.Root.Q<Button>("escolher-traco");
            Assert.IsTrue(Visivel(botaoHub), "o hub oferece a escolha");
            Assert.AreEqual("1 oferta de traço pendente", app.Root.Q<Label>("ofertas-traco").text);
            Clicar(botaoHub);
            yield return null;

            Assert.AreEqual(ScreenId.EscolhaTraco, app.Current);
            Assert.AreEqual(3, app.Root.Q("cartas").childCount);
            Assert.IsEmpty(app.Root.Q<Label>("motivo-vazio").text);
            Assert.AreEqual("Escolher depois", app.Root.Q<Button>("depois").text);

            // "Escolher depois" deixa a oferta pendente.
            Clicar(app.Root.Q<Button>("depois"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(1, p.PendingTraitOffers.Count);

            // Esc também sai sem escolher.
            Clicar(app.Root.Q<Button>("escolher-traco"));
            yield return null;
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(1, p.PendingTraitOffers.Count);

            // Escolhe a segunda carta.
            Clicar(app.Root.Q<Button>("escolher-traco"));
            yield return null;
            Clicar(app.Root.Q<Button>("escolher-" + oferta[1]));
            yield return null;

            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.IsEmpty(p.PendingTraitOffers);
            CollectionAssert.Contains(p.TraitIds, oferta[1]);
            Assert.AreEqual(g.Save(), File.ReadAllText(SavePath), "escolher o traço salva");
            Assert.IsFalse(Visivel(app.Root.Q<Button>("escolher-traco")), "sem oferta o botão some");
            Assert.AreEqual("", app.Root.Q<Label>("ofertas-traco").text);
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator Traco_DoElencoEDaFicha_Abre_EVoltaParaATelaDeOrigem()
        {
            yield return HubPronto();
            var app = App;
            var p = DarOferta(app.Session);

            app.Show(ScreenId.Elenco);
            yield return null;
            Clicar(app.Root.Q<Button>("escolher-traco"));
            yield return null;
            Assert.AreEqual(ScreenId.EscolhaTraco, app.Current);
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.Elenco, app.Current);

            app.Show(ScreenId.Jogador, p.Id);
            yield return null;
            Assert.IsTrue(Visivel(app.Root.Q<Button>("escolher-traco")));
            Clicar(app.Root.Q<Button>("escolher-traco"));
            yield return null;
            Assert.AreEqual(ScreenId.EscolhaTraco, app.Current);
            Assert.AreEqual(p.Name, app.Root.Q<Label>("titulo").text.Replace("Novo traço para ", ""));
            Clicar(app.Root.Q<Button>("escolher-" + app.Session.UserTeam.Find(p.Id).PendingTraitOffers[0][0]));
            yield return null;
            Assert.AreEqual(ScreenId.Jogador, app.Current);
            Assert.IsFalse(Visivel(app.Root.Q<Button>("escolher-traco")), "oferta escolhida: o botão da ficha some");
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator Traco_SemOpcaoValida_MostraMensagem_NaoTrava_OfertaFicaPendente()
        {
            yield return HubPronto();
            var app = App;
            var g = app.Session;
            var p = DarOferta(g);
            p.TraitIds.AddRange(TraitOffers.Eligible(p, g.Data)); // nenhuma opção vale mais
            app.Show(ScreenId.Semana);
            yield return null;

            Clicar(app.Root.Q<Button>("escolher-traco"));
            yield return null;
            Assert.AreEqual(ScreenId.EscolhaTraco, app.Current);
            Assert.AreEqual("Nenhum traço disponível para ele agora", app.Root.Q<Label>("motivo-vazio").text);
            Assert.AreEqual("Continuar", app.Root.Q<Button>("depois").text);
            Assert.IsTrue(app.Root.Q("cartas").Query<Button>().ToList().All(b => !b.enabledSelf), "nenhuma carta clicável");

            Clicar(app.Root.Q<Button>("depois"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(1, p.PendingTraitOffers.Count, "a oferta fica pendente");

            // A semana segue: joga a partida, o pós-jogo abre e continua normalmente.
            yield return JogarPartidaAteOFim(app);
            Clicar(app.Root.Q<Button>("ver-pos-jogo"));
            yield return null;
            Assert.AreEqual(ScreenId.PosJogo, app.Current);
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(1, p.PendingTraitOffers.Count);
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator PosJogo_CartaoDeSubida_AbreEscolha_EVoltaAoPosJogo()
        {
            yield return HubPronto();
            var app = App;
            var g = app.Session;
            // Um jovem a 1 XP do próximo nível: o treino automático dele garante uma subida nesta semana.
            var prog = new ProgressionService(g.Data);
            var jovem = g.UserTeam.Squad.First(x => x.IsYouth && x.Level < x.PotentialLevel);
            jovem.Xp = prog.XpForLevel(jovem.Level + 1) - 1;
            app.Act(() => g.SetTraining(new TrainingPlan { Assignments = { [jovem.Id] = Attr.Passe } }));
            app.Act(() => g.ApplyTraining());
            yield return null;
            Assert.AreEqual(1, jovem.PendingTraitOffers.Count, "a subida gerou uma oferta");

            yield return JogarPartidaAteOFim(app);
            Clicar(app.Root.Q<Button>("ver-pos-jogo"));
            yield return null;
            Assert.AreEqual(ScreenId.PosJogo, app.Current);
            Assert.IsTrue(Visivel(app.Root.Q("subidas")));
            var cartoes = app.Root.Q("subidas").Query(className: "cartao-nivel").ToList();
            Assert.IsNotEmpty(cartoes);

            var botao = app.Root.Q("subidas").Query<Button>().ToList().First();
            Clicar(botao);
            yield return null;
            Assert.AreEqual(ScreenId.EscolhaTraco, app.Current);
            var escolher = app.Root.Q("cartas").Query<Button>().ToList().First(b => b.enabledSelf);
            Clicar(escolher);
            yield return null;

            // Voltou ao pós-jogo (não à partida); a oferta resolvida já não tem botão.
            Assert.AreEqual(ScreenId.PosJogo, app.Current);
            Assert.IsEmpty(jovem.PendingTraitOffers);
            Assert.IsNotEmpty(jovem.TraitIds);
            Assert.AreEqual(g.Save(), File.ReadAllText(SavePath));
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            CollectionAssert.IsEmpty(excecoes);
        }

        // Temporada inteira: 13 rodadas no automático, a última pela interface. Depois do pós-jogo vem o
        // fim da temporada; "Continuar" da tela inicial também chega nele; "Nova temporada" funciona dali.
        [UnityTest] public IEnumerator FimDeTemporada_AposUltimaRodada_MostraResumo_ENovaTemporadaFunciona()
        {
            yield return HubPronto();
            var app = App;
            var g = app.Session;
            while (g.State.CurrentRound < g.State.Schedule.Count - 1) SeasonAutoPilot.PlayWeek(g);
            app.Act(() => { }); // grava o estado e atualiza a tela
            app.Show(ScreenId.Semana);
            yield return null;
            app.Act(() => { while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0); });
            yield return null;
            Assert.AreEqual("Rodada 14 de 14", app.Root.Q<Label>("rodada").text);

            yield return JogarPartidaAteOFim(app);
            Clicar(app.Root.Q<Button>("ver-pos-jogo"));
            yield return null;
            Assert.AreEqual(ScreenId.PosJogo, app.Current);
            Assert.IsTrue(g.IsSeasonOver);
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;

            Assert.AreEqual(ScreenId.FimDeTemporada, app.Current);
            var vm = SeasonEndViewModel.From(g);
            Assert.AreEqual("Campeão: " + vm.ChampionName, app.Root.Q<Label>("campeao").text);
            Assert.AreEqual($"Você terminou em {vm.UserFinalPosition}º", app.Root.Q<Label>("posicao").text);
            Assert.AreEqual(vm.BoardText, app.Root.Q<Label>("objetivo").text);
            Assert.AreEqual(g.State.Teams.Count, app.Root.Q("tabela").childCount);
            Assert.AreEqual(vm.Players.Count, app.Root.Q<ScrollView>("historia").Query<Label>().ToList().Count);
            Assert.AreEqual(g.Save(), File.ReadAllText(SavePath), "o fim da temporada está salvo");

            // Esc não faz nada aqui.
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.FimDeTemporada, app.Current);

            // Pela tela inicial, "Continuar" abre o fim da temporada (sem ler a partida da rodada).
            Clicar(app.Root.Q<Button>("menu"));
            yield return null;
            Assert.AreEqual(ScreenId.Inicio, app.Current);
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;
            Assert.AreEqual(ScreenId.FimDeTemporada, app.Current);

            // "Nova temporada" pede confirmação; Cancelar não muda nada.
            string saveFim = File.ReadAllText(SavePath);
            Clicar(app.Root.Q<Button>("nova-temporada"));
            yield return null;
            Assert.IsNotNull(app.Root.Q<Button>("confirmar"));
            Clicar(app.Root.Q<Button>("cancelar"));
            yield return null;
            Assert.AreEqual(ScreenId.FimDeTemporada, app.Current);
            Assert.AreEqual(saveFim, File.ReadAllText(SavePath));

            Clicar(app.Root.Q<Button>("nova-temporada"));
            yield return null;
            Clicar(app.Root.Q<Button>("confirmar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.IsFalse(app.Session.IsSeasonOver);
            Assert.AreEqual("Rodada 1 de 14", app.Root.Q<Label>("rodada").text);
            Assert.AreNotEqual(saveFim, File.ReadAllText(SavePath), "a temporada nova sobrescreveu o save");
            CollectionAssert.IsEmpty(excecoes);
        }

        // No fim da temporada o hub, se alguém chegar nele, não oferece partida.
        [UnityTest] public IEnumerator HubNoFimDaTemporada_NaoOfereceJogarPartida()
        {
            yield return HubPronto();
            var app = App;
            var g = app.Session;
            while (!g.IsSeasonOver) SeasonAutoPilot.PlayWeek(g);
            app.Show(ScreenId.Semana);
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.IsFalse(app.Root.Q<Button>("jogar").enabledSelf);
            Assert.AreEqual("A temporada acabou.", app.Root.Q<Label>("motivo-bloqueio").text);
            CollectionAssert.IsEmpty(excecoes);
        }
    }
}
