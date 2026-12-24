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
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static Game.PlayMode.Tests.TelasDeTeste;

namespace Game.PlayMode.Tests
{
    // A temporada inteira pela interface, só clicando nos botões que o jogador usa
    // (nada de SeasonAutoPilot), e o que acontece se o jogo fechar no meio da partida.
    public class FullSeasonTests
    {
        // Semente fixa: a temporada do teste é sempre a mesma.
        const ulong Semente = 20261220;
        // Ritmo do relato no teste: o mínimo (a tela usa pelo menos 1 ms). Só muda a cópia
        // carregada na memória; o ui.json do jogo fica como está.
        const float RitmoDeTeste = 0.001f;

        readonly List<string> problemas = new List<string>();
        string pasta;

        // Exceção, erro, ou um aviso do GameApp ("Ação recusada", "Falha ...") são problemas.
        void AoLogar(string mensagem, string pilha, LogType tipo)
        {
            bool avisoDoJogo = tipo == LogType.Warning && (mensagem.StartsWith("Ação recusada") || mensagem.StartsWith("Falha"));
            if (tipo == LogType.Exception || tipo == LogType.Error || tipo == LogType.Assert || avisoDoJogo)
                problemas.Add(tipo + ": " + mensagem);
        }

        [SetUp] public void Preparar()
        {
            problemas.Clear();
            pasta = Path.Combine(Path.GetTempPath(), "futebolrpg-temporada-" + Guid.NewGuid().ToString("N"));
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

        static void Acelerar(GameApp app)
        {
            app.Ui.LanceDelaySeconds = RitmoDeTeste;
            app.Ui.FastLanceDelaySeconds = RitmoDeTeste;
        }

        // ---------- A semana, passo a passo pela tela ----------

        // Do hub: abre a tela de eventos e resolve um por um com a escolha 0, até voltar ao hub.
        static IEnumerator ResolverEventos(GameApp app)
        {
            if (app.Session.State.PendingEvents.Count == 0) yield break;
            Clicar(app.Root.Q<Button>("menu-eventos"));
            yield return null;
            Assert.AreEqual(ScreenId.Evento, app.Current);
            int guarda = 0;
            while (app.Current == ScreenId.Evento)
            {
                Assert.Less(++guarda, 20, "os eventos não acabaram");
                Clicar(app.Root.Q<Button>("escolha-0"));
                yield return null;
                Clicar(app.Root.Q<Button>("continuar"));
                yield return null;
            }
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(0, app.Session.State.PendingEvents.Count);
        }

        // Do hub: abre uma tela (treino ou escalação), aperta "Automático", confirma e volta.
        static IEnumerator AutomaticoEConfirmar(GameApp app, string botaoDoHub, ScreenId tela)
        {
            Clicar(app.Root.Q<Button>(botaoDoHub));
            yield return null;
            Assert.AreEqual(tela, app.Current);
            var automatico = app.Root.Q<Button>("automatico");
            if (automatico.enabledSelf) Clicar(automatico);
            yield return null;
            var confirmar = app.Root.Q<Button>("confirmar");
            Assert.IsTrue(confirmar.enabledSelf, tela + ": depois do automático dá para confirmar. Motivo: " + app.Root.Q<Label>("motivo").text);
            Clicar(confirmar);
            yield return null;
            // O automático poupa os cansados: com vaga livre, o treino pergunta antes de confirmar.
            var pergunta = app.Root.Q(className: "modal");
            if (pergunta != null)
            {
                Assert.AreEqual(ScreenId.Treino, tela, "só o treino pergunta");
                Clicar(pergunta.Q<Button>("confirmar"));
                yield return null;
                Assert.IsTrue(app.Session.State.TrainingDoneThisWeek);
            }
            Clicar(app.Root.Q<Button>("menu-semana"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
        }

        // Na pausa: dá a primeira ordem ligada (se houver). Substituição: o último que pode sair
        // e o primeiro que pode entrar. Devolve true se uma ordem foi aceita.
        static bool DarUmaOrdem(GameApp app)
        {
            var ligada = app.Root.Q("ordens").Query<Button>().ToList().FirstOrDefault(b => b.enabledSelf);
            if (ligada == null) return false;
            Clicar(ligada);
            if (Visivel(app.Root.Q("painel-troca")))
            {
                var sai = app.Root.Q<ScrollView>("lista-sai").Query<Button>().ToList();
                var entra = app.Root.Q<ScrollView>("lista-entra").Query<Button>().ToList();
                if (sai.Count > 0) Clicar(sai.Last());
                if (entra.Count > 0) Clicar(entra.First());
                var confirmar = app.Root.Q<Button>("confirmar-troca");
                if (!confirmar.enabledSelf)
                {
                    Clicar(app.Root.Q<Button>("cancelar-troca"));
                    return false;
                }
                Clicar(confirmar);
            }
            Assert.AreEqual("Ordem dada.", app.Root.Q<Label>("resultado-ordem").text, "a ordem ligada é aceita pelo Core");
            return true;
        }

        // Na escolha de traço: a primeira carta que dá para escolher; sem nenhuma, "Escolher depois".
        // Devolve true se escolheu.
        static IEnumerator EscolherPrimeiroTraco(GameApp app, Action<bool> escolheu)
        {
            Assert.AreEqual(ScreenId.EscolhaTraco, app.Current);
            var carta = app.Root.Q("cartas").Query<Button>().ToList().FirstOrDefault(b => b.enabledSelf);
            Clicar(carta ?? app.Root.Q<Button>("depois"));
            yield return null;
            escolheu(carta != null);
        }

        // No pós-jogo: abre cada cartão de subida com oferta e escolhe o primeiro traço que vale.
        static IEnumerator EscolherTracosDoPosJogo(GameApp app)
        {
            var tentados = new HashSet<string>();
            int guarda = 0;
            while (true)
            {
                Assert.Less(++guarda, 30, "as ofertas do pós-jogo não acabaram");
                var botao = app.Root.Q("subidas").Query<Button>().ToList().FirstOrDefault(b => !tentados.Contains(b.name));
                if (botao == null) yield break;
                tentados.Add(botao.name);
                Clicar(botao);
                yield return null;
                yield return EscolherPrimeiroTraco(app, _ => { });
                Assert.AreEqual(ScreenId.PosJogo, app.Current, "a escolha de traço volta ao pós-jogo");
            }
        }

        // No hub: ofertas que sobraram (do treino ou de eventos). Escolhe enquanto der.
        static IEnumerator EscolherTracosDoHub(GameApp app)
        {
            int guarda = 0;
            while (Visivel(app.Root.Q<Button>("escolher-traco")))
            {
                Assert.Less(++guarda, 30, "as ofertas do hub não acabaram");
                Clicar(app.Root.Q<Button>("escolher-traco"));
                yield return null;
                bool escolheu = false;
                yield return EscolherPrimeiroTraco(app, e => escolheu = e);
                Assert.AreEqual(ScreenId.Semana, app.Current);
                if (!escolheu) yield break; // nenhuma opção vale: a oferta fica pendente e a semana segue
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TemporadaInteira_PelaInterface()
        {
            yield return AbrirJogo();
            var app = App;
            Acelerar(app);
            app.NewSeason(Semente);
            yield return null;
            var g = app.Session;
            int rodadas = g.State.Schedule.Count;
            Assert.AreEqual(14, rodadas);
            int ordensDadas = 0;

            for (int r = 0; r < rodadas; r++)
            {
                Assert.AreEqual(ScreenId.Semana, app.Current, "rodada " + (r + 1));
                StringAssert.StartsWith($"Rodada {r + 1} de {rodadas},", app.Root.Q<Label>("rodada").text);

                yield return ResolverEventos(app);
                yield return AutomaticoEConfirmar(app, "menu-treino", ScreenId.Treino);
                yield return AutomaticoEConfirmar(app, "menu-escalacao", ScreenId.Escalacao);
                yield return EscolherTracosDoHub(app);
                Assert.IsTrue(app.Root.Q<Button>("jogar").enabledSelf,
                    "rodada " + (r + 1) + ": a semana está pronta. Motivo: " + app.Root.Q<Label>("motivo-bloqueio").text);

                yield return JogarPartidaAteOFim(app, a => { if (DarUmaOrdem(a)) ordensDadas++; });
                Clicar(app.Root.Q<Button>("ver-pos-jogo"));
                yield return null;
                Assert.AreEqual(ScreenId.PosJogo, app.Current);
                Assert.AreEqual(r + 1, g.State.CurrentRound);

                yield return EscolherTracosDoPosJogo(app);
                Clicar(app.Root.Q<Button>("continuar"));
                yield return null;
            }

            // Fim da temporada: a tela final, a tabela completa e o save que abre.
            Assert.AreEqual(ScreenId.FimDeTemporada, app.Current);
            Assert.IsTrue(g.IsSeasonOver);
            Assert.AreEqual(g.State.Teams.Count, app.Root.Q("tabela").childCount, "a tabela final tem todos os times");
            Assert.Greater(ordensDadas, 0, "o teste deu ordens nas pausas");
            Assert.IsFalse(File.Exists(SavePath), "sem o jogador pedir, nada é gravado");
            Assert.IsTrue(app.Save());
            var carregado = new SaveStore(pasta).TryLoad(app.Data);
            Assert.IsNull(carregado.Error, "o save do fim da temporada abre");
            Assert.IsTrue(carregado.Session.IsSeasonOver);
            Assert.AreEqual(g.Save(), File.ReadAllText(SavePath));

            // "Iniciar novo jogo" (com tudo salvo, sem perguntar) leva à escolha de time e volta à rodada 1.
            Clicar(app.Root.Q<Button>("novo-jogo"));
            yield return null;
            Assert.AreEqual(ScreenId.EscolhaTime, app.Current);
            Clicar(app.Root.Q<Button>("time-0"));
            Clicar(app.Root.Q<Button>("escolher"));
            yield return null;
            Clicar(app.Root.Q("slot-2").Q<Button>("usar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(0, app.Session.State.CurrentRound);
            StringAssert.StartsWith($"Rodada 1 de {rodadas},", app.Root.Q<Label>("rodada").text);
            CollectionAssert.IsEmpty(problemas);
        }

        // Review Focus 1: fechar o jogo no meio da partida e abrir de novo.
        [UnityTest] public IEnumerator FecharNoMeioDaPartida_ReabreNaSemanaAntesDoJogo()
        {
            yield return HubPronto();
            var app = App;
            Acelerar(app);
            var g = app.Session;
            // A escalação muda antes do jogo (formação de outra IA): precisa voltar igual depois.
            yield return AutomaticoEConfirmar(app, "menu-escalacao", ScreenId.Escalacao);
            int rodada = g.State.CurrentRound;
            string semanaAntes = g.Save();
            yield return SalvarPelasConfiguracoes(app);
            string arquivoAntes = File.ReadAllText(SavePath);
            Assert.AreEqual(semanaAntes, arquivoAntes, "o save está em dia antes do jogo");
            var escalacao = g.UserTeam.LineupIds.ToList();
            string formacao = g.UserTeam.FormationId;

            // Começa a partida e anda até uma pausa (com uma ordem dada).
            Clicar(app.Root.Q<Button>("jogar"));
            yield return null;
            Assert.AreEqual(WeekPhase.Partida, g.State.Phase);
            Clicar(app.Root.Q<Button>("pular"));
            yield return null;
            Assert.IsTrue(Visivel(app.Root.Q("painel-decisao")));
            Assert.IsTrue(DarUmaOrdem(app));
            Assert.AreEqual(arquivoAntes, File.ReadAllText(SavePath), "nada foi salvo durante a partida");

            // "Fecha o jogo": a cena é carregada de novo, com um GameApp novo na mesma pasta.
            yield return AbrirJogo();
            var novo = App;
            Assert.AreNotSame(app, novo, "é outro GameApp");
            Assert.AreEqual(ScreenId.Inicio, novo.Current);
            Assert.IsTrue(novo.Root.Q<Button>("continuar").enabledSelf);

            Clicar(novo.Root.Q<Button>("continuar"));
            yield return null;
            var s = novo.Session;
            Assert.AreEqual(ScreenId.Semana, novo.Current);
            Assert.AreEqual(WeekPhase.Semana, s.State.Phase);
            Assert.AreEqual(rodada, s.State.CurrentRound, "a mesma rodada");
            Assert.AreEqual(semanaAntes, s.Save(), "a semana é a de antes da partida: nem eventos sorteados de novo, nem partida pela metade");
            Assert.IsEmpty(s.State.PendingEvents, "os eventos já resolvidos não voltam");
            CollectionAssert.AreEqual(escalacao, s.UserTeam.LineupIds, "a escalação fica");
            Assert.AreEqual(formacao, s.UserTeam.FormationId);

            // A partida começa do zero e vai até o fim.
            Assert.IsTrue(novo.Root.Q<Button>("jogar").enabledSelf);
            yield return JogarPartidaAteOFim(novo);
            Clicar(novo.Root.Q<Button>("ver-pos-jogo"));
            yield return null;
            Assert.AreEqual(ScreenId.PosJogo, novo.Current);
            Assert.AreEqual(rodada + 1, s.State.CurrentRound, "a rodada fecha uma vez só");
            CollectionAssert.IsEmpty(problemas);
        }
    }
}
