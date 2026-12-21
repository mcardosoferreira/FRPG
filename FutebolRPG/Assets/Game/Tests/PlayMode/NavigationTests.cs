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

        string SavePath => Path.Combine(pasta, SaveStore.FileName);

        // Carrega a cena Main e espera o GameApp montar a primeira tela.
        static IEnumerator AbrirJogo()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
        }

        static GameApp App => UnityEngine.Object.FindAnyObjectByType<GameApp>();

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
            Assert.IsTrue(File.Exists(SavePath), "nova temporada já salva");
            Assert.IsNotNull(app.Root.Q<Label>("adversario"));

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
            Clicar(app.Root.Q<Button>("voltar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);

            // Até a Task 8 a partida fica desligada.
            Assert.IsFalse(app.Root.Q<Button>("jogar").enabledSelf);
            CollectionAssert.IsEmpty(excecoes, "não pode haver exceção na navegação");
        }

        [UnityTest] public IEnumerator SaveRuim_TelaInicialMostraErro_NovaTemporadaFunciona()
        {
            const string ruim = "{ isto não é json";
            File.WriteAllText(SavePath, ruim);

            yield return AbrirJogo();
            var app = App;
            Assert.AreEqual(ScreenId.Inicio, app.Current);
            var erro = app.Root.Q<Label>("erro-save");
            Assert.AreEqual("O arquivo de save está corrompido e não pôde ser lido.", erro.text);
            Assert.IsFalse(app.Root.Q<Button>("continuar").enabledSelf, "com save ruim não dá para continuar");

            Clicar(app.Root.Q<Button>("nova-temporada"));
            yield return null;

            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(ruim, File.ReadAllText(SavePath + ".corrompido"), "o save ruim é guardado, não apagado");
            var carregado = new SaveStore(pasta).TryLoad(app.Data);
            Assert.IsNull(carregado.Error, "o save novo precisa abrir");
            CollectionAssert.IsEmpty(excecoes);
        }

        [UnityTest] public IEnumerator SaveValido_NovaTemporadaPedeConfirmacao_ContinuarAbreSemana()
        {
            yield return AbrirJogo();
            App.NewSeason();
            string primeiroSave = File.ReadAllText(SavePath);

            // Reabre o jogo: agora existe um save válido.
            yield return AbrirJogo();
            var app = App;
            Assert.AreEqual(ScreenId.Inicio, app.Current);
            Assert.IsTrue(app.Root.Q<Button>("continuar").enabledSelf);

            // Nova temporada com save válido pede confirmação; Cancelar não muda nada.
            Clicar(app.Root.Q<Button>("nova-temporada"));
            yield return null;
            Assert.IsNotNull(app.Root.Q<Button>("confirmar"), "precisa abrir a confirmação");
            Clicar(app.Root.Q<Button>("cancelar"));
            yield return null;
            Assert.IsNull(app.Root.Q<Button>("confirmar"), "a confirmação fecha");
            Assert.AreEqual(ScreenId.Inicio, app.Current);
            Assert.AreEqual(primeiroSave, File.ReadAllText(SavePath));

            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;
            Assert.AreEqual(ScreenId.Semana, app.Current);
            Assert.AreEqual(primeiroSave, app.Session.Save(), "continuar abre a temporada salva");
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

            Assert.AreEqual(ScreenId.Semana, app.Current, "o jogo segue mesmo sem salvar");
            var avisos = app.Root.Query<Label>(className: "aviso").ToList().Select(l => l.text).ToList();
            Assert.IsTrue(avisos.Any(t => t.StartsWith("Não foi possível salvar")), "aviso de falha: " + string.Join(" | ", avisos));
            CollectionAssert.IsEmpty(excecoes);
        }
    }
}
