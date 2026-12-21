using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.PlayMode.Tests
{
    // Abre a cena Main como o jogo abriria e confere que a tela inicial apareceu, sem erro e sem exceção.
    public class BootTests
    {
        readonly List<string> excecoes = new List<string>();
        string pasta;

        void AoLogar(string mensagem, string pilha, LogType tipo)
        {
            if (tipo == LogType.Exception) excecoes.Add(mensagem);
        }

        // Pasta de save vazia: o teste não depende de um save que exista na máquina.
        [SetUp] public void Preparar()
        {
            pasta = Path.Combine(Path.GetTempPath(), "futebolrpg-boot-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pasta);
            GameApp.SaveDirectoryOverride = pasta;
        }

        [TearDown] public void Limpar()
        {
            GameApp.SaveDirectoryOverride = null;
            if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
        }

        [UnityTest] public IEnumerator CenaMain_Abre_ComInterface_SemExcecao()
        {
            Application.logMessageReceived += AoLogar;
            try
            {
                SceneManager.LoadScene("Main");
                // Espera dois quadros: um para a cena carregar e outro para o OnEnable montar a tela.
                yield return null;
                yield return null;

                var doc = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
                Assert.IsNotNull(doc, "a cena Main precisa de um UIDocument");
                var root = doc.rootVisualElement;
                Assert.IsNotNull(root);
                Assert.Greater(root.childCount, 0, "a tela não pode ficar vazia");

                // Sem isso o teste passaria mesmo se a abertura mostrasse só a mensagem de erro.
                Assert.IsNotNull(root.Q<Button>("nova-temporada"), "a tela inicial precisa aparecer");
                var erros = root.Query<Label>(className: "erro").ToList().Where(l => !string.IsNullOrEmpty(l.text)).Select(l => l.text);
                CollectionAssert.IsEmpty(erros, "a abertura não pode mostrar erro");
                CollectionAssert.IsEmpty(excecoes, "não pode haver exceção ao abrir o jogo");
            }
            finally
            {
                Application.logMessageReceived -= AoLogar;
            }
        }
    }
}
