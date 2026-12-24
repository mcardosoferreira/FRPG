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
    // GameApp.Act (erro vira aviso, tela atualizada), Save (quando grava) e Show com tela que falha.
    public class GameAppTests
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
            pasta = Path.Combine(Path.GetTempPath(), "futebolrpg-app-" + Guid.NewGuid().ToString("N"));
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

        string SavePath => Path.Combine(pasta, SaveStore.FileName(0));

        // Abre o jogo e começa uma temporada (já no hub).
        IEnumerator AbrirNoHub()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            App.NewSeason();
            yield return null;
            Assert.AreEqual(ScreenId.Semana, App.Current);
        }

        static GameApp App => UnityEngine.Object.FindAnyObjectByType<GameApp>();

        static List<string> Avisos(GameApp app)
            => app.Root.Query<Label>(className: "aviso").ToList().Select(l => l.text).ToList();

        [UnityTest] public IEnumerator Act_NaoGrava_SoOSalvarGrava()
        {
            yield return AbrirNoHub();
            var app = App;
            Assert.IsTrue(app.HasUnsavedProgress, "a carreira nova ainda não foi salva");

            app.Act(() => app.Session.State.Coach.SkillPoints = 7);
            Assert.IsFalse(File.Exists(SavePath), "nada é gravado sem o jogador pedir");

            Assert.IsTrue(app.Save());
            Assert.AreEqual(7, new SaveStore(pasta).TryLoad(app.Data).Session.State.Coach.SkillPoints);
            Assert.IsFalse(app.HasUnsavedProgress);
            app.Act(() => app.Session.State.Coach.SkillPoints = 6);
            Assert.IsTrue(app.HasUnsavedProgress);
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator Salvar_NoFimDaTemporada()
        {
            yield return AbrirNoHub();
            var app = App;

            app.Act(() =>
            {
                while (!app.Session.IsSeasonOver) SeasonAutoPilot.PlayWeek(app.Session);
            });

            Assert.AreEqual(WeekPhase.FimDeTemporada, app.Session.State.Phase);
            Assert.IsTrue(app.Save());
            var salvo = new SaveStore(pasta).TryLoad(app.Data);
            Assert.IsNull(salvo.Error);
            Assert.IsTrue(salvo.Session.IsSeasonOver, "o fim da temporada fica salvo");
            Assert.AreEqual(app.Session.Save(), salvo.Session.Save());
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator Salvar_DuranteAPartida_NaoGrava()
        {
            yield return AbrirNoHub();
            var app = App;

            app.Act(() =>
            {
                while (app.Session.State.PendingEvents.Count > 0) app.Session.ResolveEvent(0, 0);
                app.Session.StartUserMatch();
            });

            Assert.AreEqual(WeekPhase.Partida, app.Session.State.Phase);
            Assert.IsFalse(app.Save());
            Assert.IsFalse(File.Exists(SavePath), "na Partida não salva");
            Assert.IsTrue(app.HasUnsavedProgress);
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator Act_ComExcecao_ViraAviso_EJogoSegue()
        {
            yield return AbrirNoHub();
            var app = App;

            app.Act(() => throw new InvalidOperationException("Ação de teste recusada."));

            CollectionAssert.Contains(Avisos(app), "Ação de teste recusada.");
            Assert.AreEqual(ScreenId.Semana, app.Current);
            // Continua funcionando: navega e volta.
            app.Show(ScreenId.Tabela);
            Assert.AreEqual(ScreenId.Tabela, app.Current);
            app.Back();
            Assert.AreEqual(ScreenId.Semana, app.Current);
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator Act_Recusa_NaoSalva()
        {
            yield return AbrirNoHub();
            var app = App;

            app.Act(() => throw new InvalidOperationException("Ação de teste recusada."));
            app.Act(() => throw new ArgumentException("Argumento de teste recusado."));

            Assert.IsFalse(File.Exists(SavePath), "mudança que lançou não salva");
            CollectionAssert.Contains(Avisos(app), "Argumento de teste recusado.");
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator Act_ErroInesperado_AvisoGenerico_SemMensagemCrua_NaoSalva()
        {
            yield return AbrirNoHub();
            var app = App;
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("segredo interno"));

            app.Act(() => throw new NullReferenceException("segredo interno em inglês"));

            var avisos = Avisos(app);
            CollectionAssert.Contains(avisos, ScreenTexts.ActionFailed);
            Assert.IsFalse(avisos.Any(t => t.Contains("segredo interno")), "a mensagem crua não vai para a tela");
            Assert.IsFalse(File.Exists(SavePath), "mudança que lançou não salva");
            Assert.AreEqual(ScreenId.Semana, app.Current);
            excecoes.Clear(); // o Debug.LogException esperado acima
        }

        [UnityTest] public IEnumerator Act_AtualizaATelaAtual()
        {
            yield return AbrirNoHub();
            var app = App;
            var pontos = app.Root.Q<Button>("menu-tecnico").Q<Label>("contagem");
            Assert.AreNotEqual("9", pontos.text);

            app.Act(() => app.Session.State.Coach.SkillPoints = 9);

            Assert.AreEqual("9", pontos.text, "o menu do topo");
            Assert.AreEqual("9 pontos para usar", app.Root.Q<Button>("tarefa-tecnico").Q<Label>("valor").text, "a tela");
        }

        // Tela de teste que falha ao montar ou ao atualizar.
        class TelaQueFalha : IScreen
        {
            readonly bool falhaNoBuild;
            public TelaQueFalha(bool falhaNoBuild) { this.falhaNoBuild = falhaNoBuild; }
            public ScreenId Id => ScreenId.Elenco;

            public VisualElement Build(VisualTreeAsset uxml)
            {
                if (falhaNoBuild) throw new InvalidOperationException("falha no Build");
                return new VisualElement();
            }

            public void Refresh(GameApp app, object arg) => throw new InvalidOperationException("falha no Refresh");
        }

        [UnityTest] public IEnumerator Show_TelaQueFalhaAoMontar_PilhaNaoMuda_MostraAviso()
        {
            GameApp.ScreenFactoryOverride = id => id == ScreenId.Elenco ? new TelaQueFalha(true) : null;
            yield return AbrirNoHub();
            var app = App;

            app.Show(ScreenId.Elenco);

            Assert.AreEqual(ScreenId.Semana, app.Current, "a pilha não muda");
            Assert.IsNotNull(app.Root.Q<Label>("titulo-escalacao"), "o hub continua na tela");
            CollectionAssert.Contains(Avisos(app), "Não foi possível abrir a tela: falha no Build");
            app.Back();
            Assert.AreEqual(ScreenId.Semana, app.Current, "nada empilhado por engano");
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator Show_TelaQueFalhaAoAtualizar_PilhaNaoMuda_MostraAviso()
        {
            GameApp.ScreenFactoryOverride = id => id == ScreenId.Elenco ? new TelaQueFalha(false) : null;
            yield return AbrirNoHub();
            var app = App;

            app.Show(ScreenId.Elenco);

            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.IsNotNull(app.Root.Q<Label>("titulo-escalacao"), "volta a mostrar o hub");
            CollectionAssert.Contains(Avisos(app), "Não foi possível abrir a tela: falha no Refresh");
            CollectionAssert.IsEmpty(excecoes);
        }
    }
}
