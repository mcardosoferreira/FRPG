using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    // Navegação pelas telas de leitura usando a mesma API que os botões usam.
    // Cada teste usa uma pasta de save temporária (GameApp.SaveDirectoryOverride), apagada no fim.
    public class NavigationTests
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
            pasta = Path.Combine(Path.GetTempPath(), "futebolrpg-nav-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pasta);
            GameApp.SaveDirectoryOverride = pasta;
            Application.logMessageReceived += AoLogar;
        }

        [TearDown] public void Limpar()
        {
            Application.logMessageReceived -= AoLogar;
            GameApp.SaveDirectoryOverride = null;
            if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
        }

        string SavePath => Path.Combine(pasta, SaveStore.FileName(0));

        // Carrega a cena Main e espera o GameApp montar a primeira tela.
        static IEnumerator AbrirJogo()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
        }

        static GameApp App => UnityEngine.Object.FindAnyObjectByType<GameApp>();

        static string Sobrenome(Game.Core.GameSession g, string id) => g.UserTeam.Find(id).Name.Split(' ').Last();

        // O sobrenome no cartão de uma vaga do campo ou do banco.
        static string NoCartao(GameApp app, string vaga) => app.Root.Q<Button>(vaga).Q<Label>("nome-cartao").text;

        static void PassarOMouse(VisualElement alvo)
        {
            using (var e = PointerEnterEvent.GetPooled()) { e.target = alvo; alvo.SendEvent(e); }
        }

        static void ClicarEm(VisualElement alvo)
        {
            using (var e = ClickEvent.GetPooled()) { e.target = alvo; alvo.SendEvent(e); }
        }

        // Aperta no meio de um elemento, anda até o meio do outro e solta, como o mouse faria.
        static IEnumerator Arrastar(VisualElement de, VisualElement para)
        {
            Vector2 a = de.worldBound.center, b = para.worldBound.center;
            var raiz = de.panel.visualTree;
            void Enviar(EventType tipo, Vector2 ponto)
            {
                var bruto = new Event { type = tipo, mousePosition = ponto, button = 0, clickCount = 1 };
                using (EventBase e = tipo == EventType.MouseDown ? PointerDownEvent.GetPooled(bruto)
                                   : tipo == EventType.MouseUp ? (EventBase)PointerUpEvent.GetPooled(bruto)
                                   : PointerMoveEvent.GetPooled(bruto))
                {
                    e.target = de;
                    raiz.SendEvent(e);
                }
            }
            Enviar(EventType.MouseDown, a);
            yield return null;
            Enviar(EventType.MouseMove, (a + b) / 2);
            yield return null;
            Enviar(EventType.MouseMove, b);
            Enviar(EventType.MouseUp, b);
            yield return null;
            yield return null;
        }

        static void Clicar(Button botao)
        {
            using (var e = ClickEvent.GetPooled())
            {
                e.target = botao;
                botao.SendEvent(e);
            }
        }

        [UnityTest] public IEnumerator NovaTemporada_ElencoFicha_VoltaDuasVezes_ChegaNaSemana()
        {
            yield return AbrirJogo();
            var app = App;
            Assert.AreEqual(ScreenId.Inicio, app.Current);

            app.NewSeason();
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.IsFalse(File.Exists(SavePath), "a carreira nova só é gravada quando o jogador salva");
            Assert.AreEqual(11, app.Root.Query(className: "titular").ToList().Count, "os titulares no campo");
            Assert.IsTrue(TelasDeTeste.Visivel(app.Root.Q("topo")));

            app.Show(ScreenId.Elenco);
            yield return null;
            Assert.AreEqual(ScreenId.Elenco, app.Current);

            var primeiro = SquadViewModel.From(app.Session).Rows[0];
            app.Show(ScreenId.Jogador, primeiro.Id);
            yield return null;
            Assert.AreEqual(ScreenId.Jogador, app.Current);
            Assert.AreEqual(primeiro.Name, app.Root.Q<Label>("nome").text);

            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.Elenco, app.Current);
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);

            // No hub, voltar não faz nada.
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);

            app.Show(ScreenId.Tabela);
            yield return null;
            Assert.AreEqual(ScreenId.Tabela, app.Current);
            Clicar(app.Root.Q<Button>("menu-semana"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);

            // O botão "Jogar partida" segue a regra do hub (eventos, escalação, fim da temporada).
            Assert.AreEqual(WeekHubViewModel.From(app.Session).CanPlay, app.Root.Q<Button>("jogar").enabledSelf);
            CollectionAssert.IsEmpty(excecoes, "não pode haver exceção na navegação");
        }

        // Save corrompido, vazio ou de uma versão mais nova: "Continuar" desliga, o slot mostra o motivo,
        // e um novo jogo no mesmo slot guarda o arquivo à parte quando o jogador salva.
        [UnityTest] public IEnumerator SaveCorrompido_NaoAbre_NovoJogoGuardaOArquivo()
        {
            yield return SaveRuim("{ isto não é json", "corrompido");
        }

        [UnityTest] public IEnumerator SaveVazio_NaoAbre_NovoJogoGuardaOArquivo()
        {
            yield return SaveRuim("", "vazio");
        }

        [UnityTest] public IEnumerator SaveDeVersaoMaisNova_NaoAbre_NovoJogoGuardaOArquivo()
        {
            string atual = Game.Core.GameSession.NewSeason(GameDataProvider.Load(), 7).Save();
            string versao99 = System.Text.RegularExpressions.Regex.Replace(atual, "\"SaveVersion\"\\s*:\\s*\\d+", "\"SaveVersion\": 99");
            Assert.AreNotEqual(atual, versao99, "o teste precisa achar a versão no save");
            yield return SaveRuim(versao99, "versão desconhecida (99)");
        }

        IEnumerator SaveRuim(string conteudo, string trechoDaMensagem)
        {
            File.WriteAllText(SavePath, conteudo);

            yield return AbrirJogo();
            var app = App;
            Assert.AreEqual(ScreenId.Inicio, app.Current, "o jogo abre na tela inicial, sem fechar");
            Assert.IsFalse(app.Root.Q<Button>("continuar").enabledSelf);
            Assert.AreEqual(ScreenTexts.NoCareerOpens, app.Root.Q<Label>("motivo-continuar").text);

            Clicar(app.Root.Q<Button>("carregar-jogo"));
            yield return null;
            StringAssert.Contains(trechoDaMensagem, app.Root.Q("slot-1").Q<Label>("detalhe-slot").text);
            Assert.IsFalse(app.Root.Q("slot-1").Q<Button>("carregar").enabledSelf);
            app.Back();

            yield return EscolherTime(app, "time-0");
            Clicar(app.Root.Q("slot-1").Q<Button>("usar"));
            yield return null;
            Clicar(app.Root.Q<Button>("confirmar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(conteudo, File.ReadAllText(SavePath), "até salvar, o arquivo fica como estava");
            yield return TelasDeTeste.SalvarPelasConfiguracoes(app);
            Assert.AreEqual(conteudo, File.ReadAllText(SavePath + ".corrompido"), "o arquivo ruim é guardado, não apagado");
            Assert.IsNull(new SaveStore(pasta).TryLoad(app.Data).Error, "o save novo abre");
            CollectionAssert.IsEmpty(excecoes);
        }

        // Da tela inicial até a escolha do slot.
        static IEnumerator EscolherTime(GameApp app, string linha)
        {
            Clicar(app.Root.Q<Button>("novo-jogo"));
            yield return null;
            Assert.AreEqual(ScreenId.EscolhaTime, app.Current);
            Clicar(app.Root.Q<Button>(linha));
            Clicar(app.Root.Q<Button>("escolher"));
            yield return null;
            Assert.AreEqual(ScreenId.Carreiras, app.Current);
        }

        // O caminho inteiro: sem carreira, novo jogo com o time escolhido em dois slots, "Continuar" abre
        // o usado por último, "Carregar Jogo" abre o outro, substituir pede confirmação, e apagar também.
        [UnityTest] public IEnumerator Slots_NovoJogo_Continuar_Carregar_Substituir_Apagar()
        {
            yield return AbrirJogo();
            var app = App;
            Assert.IsFalse(app.Root.Q<Button>("continuar").enabledSelf, "sem carreira, Continuar fica desligado");
            Assert.AreEqual(ScreenTexts.NoCareer, app.Root.Q<Label>("motivo-continuar").text);
            Assert.AreEqual(ScreenTexts.Version, app.Root.Q<Label>("versao").text);

            Clicar(app.Root.Q<Button>("novo-jogo"));
            yield return null;
            Assert.AreEqual(8, app.Root.Q("times").Query<Button>().ToList().Count);
            Assert.IsFalse(app.Root.Q<Button>("escolher").enabledSelf, "falta escolher o time");
            app.Back();

            var times = TeamChoiceViewModel.From(app.Data).Rows;
            yield return EscolherTime(app, "time-0");
            Clicar(app.Root.Q("slot-2").Q<Button>("usar")); // slot vazio: sem pergunta
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(times[0].Name, app.Session.UserTeam.Name);
            Assert.AreEqual(times[0].Strength, app.Session.UserTeam.StrengthTier);
            yield return TelasDeTeste.SalvarPelasConfiguracoes(app);
            Assert.IsTrue(File.Exists(Path.Combine(pasta, SaveStore.FileName(1))));

            // Tudo salvo: volta ao início sem perguntar.
            Clicar(app.Root.Q<Button>("menu-configuracoes"));
            yield return null;
            Clicar(app.Root.Q<Button>("voltar-inicio"));
            yield return null;
            Assert.AreEqual(ScreenId.Inicio, app.Current);
            Assert.IsNull(app.Session);
            Assert.IsFalse(TelasDeTeste.Visivel(app.Root.Q("topo")));
            Assert.AreEqual(times[0].Name, app.Root.Q<Label>("carreira-time").text);
            Assert.AreEqual("Temporada 2026, rodada 1 de 14", app.Root.Q<Label>("carreira-momento").text);

            // Segunda carreira, no slot 1, com outro time: salvar ao sair a deixa como a mais recente.
            yield return EscolherTime(app, "time-7");
            Clicar(app.Root.Q("slot-1").Q<Button>("usar"));
            yield return null;
            Clicar(app.Root.Q<Button>("menu-configuracoes"));
            yield return null;
            Clicar(app.Root.Q<Button>("voltar-inicio"));
            yield return null;
            Clicar(app.Root.Q<Button>("salvar-e-sair"));
            yield return null;
            Assert.AreEqual(times[7].Name, app.Root.Q<Label>("carreira-time").text);

            // Carregar o slot 2 faz dele o mais recente, mesmo sem salvar.
            Clicar(app.Root.Q<Button>("carregar-jogo"));
            yield return null;
            Assert.IsNull(app.Root.Q("slot-3").Q<Button>("carregar"), "slot vazio não tem o que carregar");
            Clicar(app.Root.Q("slot-2").Q<Button>("carregar"));
            yield return null;
            Assert.AreEqual(times[0].Name, app.Session.UserTeam.Name);
            Assert.IsFalse(app.HasUnsavedProgress, "acabou de abrir");
            yield return AbrirJogo();
            app = App;
            Assert.AreEqual(times[0].Name, app.Root.Q<Label>("carreira-time").text);

            // Novo jogo em slot ocupado: cancelar fica na tela; confirmar não toca o arquivo até salvar.
            string slot2 = Path.Combine(pasta, SaveStore.FileName(1));
            string antes = File.ReadAllText(slot2);
            yield return EscolherTime(app, "time-3");
            Clicar(app.Root.Q("slot-2").Q<Button>("usar"));
            yield return null;
            Clicar(app.Root.Q<Button>("cancelar"));
            yield return null;
            Assert.AreEqual(ScreenId.Carreiras, app.Current);
            Clicar(app.Root.Q("slot-2").Q<Button>("usar"));
            yield return null;
            Clicar(app.Root.Q<Button>("confirmar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(antes, File.ReadAllText(slot2));
            Clicar(app.Root.Q<Button>("menu-configuracoes"));
            yield return null;
            Clicar(app.Root.Q<Button>("voltar-inicio"));
            yield return null;
            Clicar(app.Root.Q<Button>("sair-sem-salvar"));
            yield return null;
            Assert.AreEqual(antes, File.ReadAllText(slot2), "sair sem salvar mantém a carreira antiga");

            // Apagar pede confirmação e só mexe no slot dele.
            Clicar(app.Root.Q<Button>("carregar-jogo"));
            yield return null;
            Clicar(app.Root.Q("slot-2").Q<Button>("apagar"));
            yield return null;
            Clicar(app.Root.Q<Button>("cancelar"));
            Assert.IsTrue(File.Exists(slot2));
            Clicar(app.Root.Q("slot-2").Q<Button>("apagar"));
            yield return null;
            Clicar(app.Root.Q<Button>("confirmar"));
            yield return null;
            Assert.IsFalse(File.Exists(slot2));
            Assert.IsTrue(File.Exists(SavePath), "o slot 1 fica");
            Assert.AreEqual(ScreenTexts.SlotEmpty, app.Root.Q("slot-2").Q<Label>("titulo-slot").text);
            app.Back();
            yield return null;
            Assert.AreEqual(times[7].Name, app.Root.Q<Label>("carreira-time").text);
            CollectionAssert.IsEmpty(excecoes);
        }

        // O save único de antes dos slots vai para o slot 1 ao abrir o jogo, e o original fica guardado.
        [UnityTest] public IEnumerator SaveAntigo_VaiParaOSlot1()
        {
            string antigo = Game.Core.GameSession.NewSeason(GameDataProvider.Load(), 7).Save();
            File.WriteAllText(Path.Combine(pasta, SaveSlots.OldFileName), antigo);

            yield return AbrirJogo();
            var app = App;
            Assert.AreEqual(antigo, File.ReadAllText(SavePath));
            Assert.AreEqual(antigo, File.ReadAllText(Path.Combine(pasta, SaveSlots.OldFileKeptName)));
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(antigo, app.Session.Save());
            CollectionAssert.IsEmpty(excecoes);
        }

        // Salvar com um rascunho aberto avisa que o rascunho ficou de fora, e não o perde.
        [UnityTest] public IEnumerator Salvar_ComRascunhoAberto_AvisaEMantemORascunho()
        {
            yield return AbrirJogo();
            var app = App;
            app.NewSeason();
            yield return null;
            string linha = "linha-" + app.Session.UserTeam.Squad[0].Id;
            Clicar(app.Root.Q<Button>("menu-treino"));
            yield return null;
            ClicarEm(app.Root.Q(linha));
            yield return null;
            Clicar(app.Root.Q<Button>("menu-configuracoes"));
            yield return null;
            Clicar(app.Root.Q<Button>("salvar"));
            yield return null;
            CollectionAssert.Contains(TelasDeTeste.Avisos(app), ScreenTexts.SavedWithoutDraft);
            Assert.IsTrue(File.Exists(SavePath));
            Assert.IsTrue(app.Root.Q(linha).ClassListContains("linha-treino--escolhida"));
            CollectionAssert.IsEmpty(excecoes);
        }

        // Fechar a janela do jogo: só segura com progresso não salvo, e na partida não oferece salvar.
        [UnityTest] public IEnumerator FecharOJogo_ComProgressoNaoSalvo_PerguntaAntes()
        {
            yield return TelasDeTeste.AbrirJogo();
            Assert.IsTrue(App.OnWantsToQuit(), "na tela inicial fecha direto");
            yield return TelasDeTeste.HubPronto();
            var app = App;
            Assert.IsFalse(app.OnWantsToQuit());
            Clicar(app.Root.Q<Button>("cancelar"));
            Assert.IsFalse(app.OnWantsToQuit(), "cancelar não libera o próximo pedido");
            app.Escape();

            Clicar(app.Root.Q<Button>("jogar"));
            yield return null;
            Assert.IsFalse(app.OnWantsToQuit());
            Assert.IsNull(app.Root.Q<Button>("salvar-e-sair"), "a partida não pode ser salva");
            Clicar(app.Root.Q<Button>("cancelar"));
            Assert.AreEqual(ScreenId.Partida, app.Current);

            yield return TelasDeTeste.HubPronto();
            app = App;
            Assert.IsFalse(app.OnWantsToQuit());
            Clicar(app.Root.Q<Button>("salvar-e-sair"));
            Assert.IsTrue(File.Exists(SavePath));
            Assert.IsTrue(app.OnWantsToQuit(), "salvo: fecha");
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator SalvarFalha_MostraAviso_NaoQuebra()
        {
            // Uma pasta "dentro" de um arquivo não pode ser criada: o save vai falhar.
            string arquivo = Path.Combine(pasta, "bloqueio");
            File.WriteAllText(arquivo, "x");
            GameApp.SaveDirectoryOverride = Path.Combine(arquivo, "sub");

            yield return AbrirJogo();
            var app = App;
            app.NewSeason();
            yield return null;
            Assert.IsFalse(app.Save());

            Assert.AreEqual(ScreenId.Semana, app.Current, "o jogo segue mesmo sem salvar");
            Assert.IsTrue(app.HasUnsavedProgress);
            var avisos = app.Root.Query<Label>(className: "aviso").ToList().Select(l => l.text).ToList();
            Assert.IsTrue(avisos.Any(t => t.StartsWith("Não foi possível salvar")), "aviso de falha: " + string.Join(" | ", avisos));
            CollectionAssert.IsEmpty(excecoes);
        }

        // Caminho da semana: resolve os eventos, treina, compra uma habilidade e confere o hub.
        [UnityTest] public IEnumerator Semana_ResolveEventos_Treina_CompraHabilidade_HubLiberaPartida()
        {
            yield return AbrirJogo();
            var app = App;
            app.NewSeason();
            yield return null;
            var g = app.Session;

            // Garante 2 eventos pendentes (o sorteio da semana depende da semente, que vem do relógio).
            g.State.PendingEvents.Clear();
            g.State.PendingEvents.Add(new Game.Core.ActiveEvent { EventId = "proposta_outro_clube" });
            g.State.PendingEvents.Add(new Game.Core.ActiveEvent { EventId = "visita_patrocinador" });
            app.Show(ScreenId.Semana);
            yield return null;
            Assert.AreEqual("2", app.Root.Q<Button>("menu-eventos").Q<Label>("contagem").text);
            Assert.AreEqual("2 pendentes", app.Root.Q<Button>("tarefa-eventos").Q<Label>("valor").text);
            Assert.IsFalse(WeekHubViewModel.From(g).CanPlay);
            Assert.AreEqual("Resolva os eventos da semana.", app.Root.Q<Label>("motivo-bloqueio").text);

            // Primeiro evento: o texto aparece, as consequências não.
            Clicar(app.Root.Q<Button>("tarefa-eventos"));
            yield return null;
            Assert.AreEqual(ScreenId.Evento, app.Current);
            Assert.AreEqual("Proposta de outro clube", app.Root.Q<Label>("titulo").text);
            Assert.IsNotNull(app.Root.Q<Button>("escolha-2"));
            Clicar(app.Root.Q<Button>("escolha-0"));
            yield return null;
            Assert.AreEqual(1, g.State.PendingEvents.Count);
            var linhas = app.Root.Q("linhas-resultado").Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.AreEqual(new[] { "Moral do elenco +4" }, linhas);

            // Continuar vai para o segundo; depois do segundo, volta ao hub.
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;
            Assert.AreEqual("Visita do patrocinador", app.Root.Q<Label>("titulo").text);
            Clicar(app.Root.Q<Button>("escolha-1"));
            yield return null;
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(0, g.State.PendingEvents.Count);

            // Treino: automático enche as vagas; confirmar aplica.
            Clicar(app.Root.Q<Button>("menu-treino"));
            yield return null;
            Assert.AreEqual(ScreenId.Treino, app.Current);
            // Clicar na linha (em qualquer parte dela) põe no treino; clicar de novo tira.
            string linhaId = "linha-" + g.UserTeam.Squad[0].Id;
            foreach (string parte in new[] { "nome", "xp", "fadiga", null })
                foreach (bool dentro in new[] { true, false })
                {
                    var linha = app.Root.Q(linhaId);
                    var alvo = parte == null ? linha : linha.Q(parte);
                    using (var e = ClickEvent.GetPooled()) { e.target = alvo; alvo.SendEvent(e); }
                    yield return null;
                    Assert.AreEqual(dentro, app.Root.Q(linhaId).ClassListContains("linha-treino--escolhida"), parte ?? "linha");
                }
            // O chip só escolhe o foco: o clique dele não conta também como clique na linha.
            foreach (bool dentro in new[] { true, false })
            {
                Clicar(app.Root.Q(linhaId).Query<Button>(className: "chip").First());
                yield return null;
                Assert.AreEqual(dentro, app.Root.Q(linhaId).ClassListContains("linha-treino--escolhida"), "chip");
            }
            // Com vaga livre, confirmar pergunta antes; cancelar não treina e mantém os escolhidos.
            Clicar(app.Root.Q(linhaId).Query<Button>(className: "chip").First());
            yield return null;
            Clicar(app.Root.Q<Button>("confirmar"));
            yield return null;
            Assert.IsNotNull(app.Root.Q(className: "modal"), "vaga livre: precisa perguntar");
            Assert.IsFalse(g.State.TrainingDoneThisWeek);
            Clicar(app.Root.Q(className: "modal").Q<Button>("cancelar"));
            yield return null;
            Assert.IsNull(app.Root.Q(className: "modal"));
            Assert.IsFalse(g.State.TrainingDoneThisWeek);
            Assert.IsTrue(app.Root.Q(linhaId).ClassListContains("linha-treino--escolhida"), "cancelar mantém o rascunho");

            // Vagas cheias: confirma direto, sem pergunta.
            Clicar(app.Root.Q<Button>("automatico"));
            yield return null;
            int vagas = new TrainingViewModel(g).Slots;
            Assert.AreEqual($"{vagas} de {vagas} vagas", app.Root.Q<Label>("vagas").text);
            Clicar(app.Root.Q<Button>("confirmar"));
            yield return null;
            Assert.IsNull(app.Root.Q(className: "modal"), "vagas cheias: não pergunta");
            Assert.IsTrue(g.State.TrainingDoneThisWeek);
            Assert.IsFalse(app.Root.Q<Button>("confirmar").enabledSelf);
            Assert.IsTrue(app.Root.Query<Button>(className: "chip").ToList().All(c => !c.enabledSelf), "treino feito: nenhum foco clicável");
            Assert.AreEqual("O treino desta semana já foi feito.", app.Root.Q<Label>("motivo").text);
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current, "treino confirmado: volta sem perguntar");
            Assert.AreEqual("Feito", app.Root.Q<Button>("tarefa-treino").Q<Label>("valor").text);

            // Técnico: com 1 ponto dá para comprar a primeira habilidade de um ramo.
            g.State.Coach.SkillPoints = 1;
            Clicar(app.Root.Q<Button>("menu-tecnico"));
            yield return null;
            Assert.AreEqual(ScreenId.Tecnico, app.Current);
            Assert.IsFalse(app.Root.Q<Button>("habilidade-mot-vestiario-unido").enabledSelf, "falta o pré-requisito");
            Clicar(app.Root.Q<Button>("habilidade-mot-voz-de-comando"));
            yield return null;
            CollectionAssert.Contains(g.State.Coach.UnlockedSkillIds, "mot-voz-de-comando");
            Assert.AreEqual(0, g.State.Coach.SkillPoints);
            Assert.IsNull(app.Root.Q<Button>("habilidade-mot-voz-de-comando"), "comprada não tem mais botão");
            app.Back();
            yield return null;

            // Hub: com os eventos resolvidos a partida está liberada e o botão liga.
            var hub = WeekHubViewModel.From(g);
            Assert.IsTrue(hub.CanPlay);
            Assert.AreEqual("", app.Root.Q<Label>("motivo-bloqueio").text);
            Assert.IsTrue(app.Root.Q<Button>("jogar").enabledSelf);
            CollectionAssert.IsEmpty(excecoes);
        }

        // Treino e escalação com mudanças não confirmadas: o menu, o Esc e o "Jogar" perguntam antes de sair.
        [UnityTest] public IEnumerator MudancaNaoConfirmada_PerguntaAntesDeSair()
        {
            yield return AbrirJogo();
            var app = App;
            app.NewSeason();
            yield return null;
            var g = app.Session;
            g.State.PendingEvents.Clear();
            app.Act(() => { });

            // Sem mudança, o menu troca de tela direto, e o Esc sempre volta à semana.
            Clicar(app.Root.Q<Button>("menu-treino"));
            yield return null;
            Clicar(app.Root.Q<Button>("menu-escalacao"));
            yield return null;
            Assert.AreEqual(ScreenId.Escalacao, app.Current);
            app.Escape();
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);

            // Treino com alguém escolhido: ficar mantém a escolha; sair perde.
            string linha = "linha-" + g.UserTeam.Squad[0].Id;
            Clicar(app.Root.Q<Button>("menu-treino"));
            yield return null;
            ClicarEm(app.Root.Q(linha));
            yield return null;
            foreach (System.Action sair in new System.Action[]
                     { () => Clicar(app.Root.Q<Button>("menu-elenco")), () => Clicar(app.Root.Q<Button>("jogar")), () => app.Escape() })
            {
                sair();
                yield return null;
                Assert.AreEqual(ScreenId.Treino, app.Current);
                Clicar(app.Root.Q(className: "modal").Q<Button>("cancelar"));
                yield return null;
                Assert.IsTrue(app.Root.Q(linha).ClassListContains("linha-treino--escolhida"));
            }
            Clicar(app.Root.Q<Button>("menu-escalacao"));
            yield return null;
            Clicar(app.Root.Q(className: "modal").Q<Button>("confirmar"));
            yield return null;
            Assert.AreEqual(ScreenId.Escalacao, app.Current);
            Assert.IsFalse(g.State.TrainingDoneThisWeek);

            // Escalação com outra formação: também pergunta, e sair não grava.
            string formacao = g.UserTeam.FormationId;
            Clicar(app.Root.Q<Button>("formacao-" + g.Data.Formations.Keys.First(k => k != formacao)));
            yield return null;
            Clicar(app.Root.Q<Button>("menu-semana"));
            yield return null;
            Assert.IsNotNull(app.Root.Q(className: "modal"));
            Clicar(app.Root.Q(className: "modal").Q<Button>("confirmar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(formacao, g.UserTeam.FormationId);
            Clicar(app.Root.Q<Button>("menu-treino"));
            yield return null;
            Assert.IsFalse(app.Root.Q(linha).ClassListContains("linha-treino--escolhida"), "o rascunho antigo não volta");
            CollectionAssert.IsEmpty(excecoes);
        }

        // Escalação: o rascunho não toca a sessão até "Confirmar"; confirmar grava no Core.
        [UnityTest] public IEnumerator Escalacao_Rascunho_Confirmar()
        {
            yield return AbrirJogo();
            var app = App;
            app.NewSeason();
            yield return null;
            var g = app.Session;
            g.State.PendingEvents.Clear();
            string formacaoAntes = g.UserTeam.FormationId;
            var idsAntes = g.UserTeam.LineupIds.ToList();
            g.UserTeam.Find(idsAntes[3]).Name = "Maximiliano Bartolomeu de Vasconcelos Cavalcanti Albuquerque";

            Clicar(app.Root.Q<Button>("menu-escalacao"));
            yield return null;
            yield return null;
            Assert.AreEqual(ScreenId.Escalacao, app.Current);
            Assert.AreEqual(11, app.Root.Q("campo").Query<Button>(className: "slot-campo").ToList().Count);
            Assert.AreEqual(9, app.Root.Query<Button>(className: "slot-banco").ToList().Count);
            Assert.AreEqual(g.UserTeam.Squad.Count, app.Root.Q("elenco").Query(className: "linha-elenco").ToList().Count);

            // O valor da fadiga fica dentro da barra.
            var valor = app.Root.Q("linha-" + idsAntes[0]).Q<Label>("fadiga-valor");
            Assert.AreEqual(g.UserTeam.Find(idsAntes[0]).Fatigue.ToString(), valor.text);
            Assert.IsInstanceOf<MeterBar>(valor.parent);

            // Nome cortado mostra o nome inteiro ao passar o mouse; nome que cabe, não.
            var curto = app.Root.Q("linha-" + idsAntes[0]).Q<Label>("nome");
            var longo = app.Root.Q("linha-" + idsAntes[3]).Q<Label>("nome");
            var completo = app.Root.Q<Label>("nome-completo");
            PassarOMouse(curto);
            Assert.AreEqual(DisplayStyle.None, completo.resolvedStyle.display);
            PassarOMouse(longo);
            yield return null;
            Assert.AreEqual(DisplayStyle.Flex, completo.resolvedStyle.display);
            Assert.AreEqual(g.UserTeam.Find(idsAntes[3]).Name, completo.text);
            using (var e = PointerLeaveEvent.GetPooled()) { e.target = longo; longo.SendEvent(e); }
            yield return null;
            Assert.AreEqual(DisplayStyle.None, completo.resolvedStyle.display);

            // Clicar no nome na lista e depois numa vaga ocupada: os dois trocam, com a marca de fora de posição.
            string goleiro = idsAntes[0], atacante = idsAntes[10];
            ClicarEm(app.Root.Q("linha-" + goleiro).Q("nome"));
            yield return null;
            Assert.IsTrue(app.Root.Q("linha-" + goleiro).ClassListContains("linha-elenco--escolhida"));
            Clicar(app.Root.Q<Button>("slot-10"));
            yield return null;
            StringAssert.Contains(Sobrenome(g, goleiro), NoCartao(app, "slot-10"));
            StringAssert.Contains(Sobrenome(g, atacante), NoCartao(app, "slot-0"));
            Assert.IsNotNull(app.Root.Q<Button>("slot-0").Q("fora-de-posicao"));
            Assert.IsNull(app.Root.Q<Button>("slot-1").Q("fora-de-posicao"));
            // O cartão da vaga e o do banco: nível, fadiga e 6 atributos.
            foreach (var (vaga, id) in new[] { ("slot-1", idsAntes[1]), ("banco-0", g.UserTeam.BenchIds[0]) })
            {
                var cartao = app.Root.Q<Button>(vaga);
                Assert.AreEqual("Ovr " + g.UserTeam.Find(id).Level, cartao.Q<Label>("nivel-cartao").text);
                Assert.AreEqual(g.UserTeam.Find(id).Fatigue.ToString(), cartao.Q<Label>("fadiga-valor").text);
                Assert.AreEqual(6, cartao.Query(className: "cartao__atributo").ToList().Count);
                var rosto = cartao.Q("rosto");
                Assert.IsTrue(rosto.ClassListContains("rosto--" + g.UserTeam.Find(id).FaceId));
                Assert.IsNotNull(rosto.resolvedStyle.backgroundImage.texture, "a imagem do jogador carrega");
            }

            // Arrastar de volta: da vaga 10 para a 0. Um arraste não conta como clique.
            yield return Arrastar(app.Root.Q("slot-10"), app.Root.Q("slot-0"));
            StringAssert.Contains(Sobrenome(g, goleiro), NoCartao(app, "slot-0"));
            Assert.IsNull(app.Root.Q<Button>("slot-0").Q("fora-de-posicao"));
            Assert.IsEmpty(app.Root.Query(className: "slot-campo--escolhido").ToList(), "ninguém fica escolhido");

            // Da lista para o banco, também arrastando: troca com quem está na cadeira.
            string reserva = g.UserTeam.BenchIds[2];
            yield return Arrastar(app.Root.Q("linha-" + idsAntes[1]).Q("nome"), app.Root.Q("banco-2"));
            StringAssert.Contains(Sobrenome(g, idsAntes[1]), NoCartao(app, "banco-2"));
            StringAssert.Contains(Sobrenome(g, reserva), NoCartao(app, "slot-1"));

            // Da lista para outro nome da lista: os dois trocam (e de volta).
            yield return Arrastar(app.Root.Q("linha-" + idsAntes[0]).Q("nome"), app.Root.Q("linha-" + idsAntes[3]).Q("nome"));
            Assert.AreEqual(Sobrenome(g, idsAntes[0]), NoCartao(app, "slot-3"));
            Assert.AreEqual(Sobrenome(g, idsAntes[3]), NoCartao(app, "slot-0"));
            Assert.IsEmpty(app.Root.Query(className: "linha-elenco--alvo").ToList());
            yield return Arrastar(app.Root.Q("linha-" + idsAntes[0]).Q("nome"), app.Root.Q("linha-" + idsAntes[3]).Q("nome"));
            Assert.AreEqual(Sobrenome(g, idsAntes[0]), NoCartao(app, "slot-0"));

            // Menu de posição: Esc fecha só o menu; escolher outra vaga troca os dois.
            Clicar(app.Root.Q("linha-" + idsAntes[2]).Q<Button>("posicao"));
            yield return null;
            Assert.AreEqual(14, app.Root.Q("lista-escolha").Query<Button>().ToList().Count, "11 vagas, banco, fora e fechar");
            app.Escape();
            yield return null;
            Assert.AreEqual(ScreenId.Escalacao, app.Current);
            Assert.IsEmpty(app.Root.Q("lista-escolha").Query<Button>().ToList());
            Clicar(app.Root.Q("linha-" + idsAntes[2]).Q<Button>("posicao"));
            yield return null;
            Clicar(app.Root.Q<Button>("opcao-10"));
            yield return null;
            StringAssert.Contains(Sobrenome(g, idsAntes[2]), NoCartao(app, "slot-10"));

            // Banco com vaga livre: confirmar pergunta; cancelar não grava nada.
            Clicar(app.Root.Q("linha-" + idsAntes[1]).Q<Button>("posicao"));
            yield return null;
            Clicar(app.Root.Q<Button>("opcao-12")); // fora da lista
            yield return null;
            Clicar(app.Root.Q<Button>("confirmar"));
            yield return null;
            Assert.IsNotNull(app.Root.Q(className: "modal"), "vaga livre no banco: precisa perguntar");
            Clicar(app.Root.Q(className: "modal").Q<Button>("cancelar"));
            yield return null;
            CollectionAssert.AreEqual(idsAntes, g.UserTeam.LineupIds);

            // Troca de formação e tira um jogador: só o rascunho muda.
            string outra = g.Data.Formations.Keys.First(k => k != formacaoAntes);
            Clicar(app.Root.Q<Button>("formacao-" + outra));
            yield return null;
            Clicar(app.Root.Q("elenco").Query<Button>("posicao").First()); // o goleiro, primeiro da lista
            yield return null;
            Clicar(app.Root.Q<Button>("opcao-12"));
            yield return null;
            // A troca de formação pode já ter deixado vagas; seja quantas forem, há motivo e não confirma.
            StringAssert.Contains("jogador", app.Root.Q<Label>("motivo").text);
            Assert.IsFalse(app.Root.Q<Button>("confirmar").enabledSelf);
            Assert.AreEqual(formacaoAntes, g.UserTeam.FormationId);
            CollectionAssert.AreEqual(idsAntes, g.UserTeam.LineupIds);

            // Automático completa; confirmar grava no Core.
            Clicar(app.Root.Q<Button>("automatico"));
            yield return null;
            Assert.IsTrue(app.Root.Q<Button>("confirmar").enabledSelf);
            Clicar(app.Root.Q<Button>("confirmar"));
            yield return null;
            var (formacaoIa, idsIa) = Game.Core.AiManager.ChooseLineup(g.UserTeam, g.Data);
            Assert.IsNull(app.Root.Q(className: "modal"), "banco cheio: não pergunta");
            Assert.AreEqual(11, g.UserTeam.LineupIds.Count);
            Assert.AreEqual(9, g.UserTeam.BenchIds.Count);
            Assert.AreEqual(formacaoIa, g.UserTeam.FormationId);
            Assert.AreEqual(ScreenId.Escalacao, app.Current);

            // Esc/Voltar leva ao hub.
            app.Back();
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            CollectionAssert.IsEmpty(excecoes);
        }
    }
}
