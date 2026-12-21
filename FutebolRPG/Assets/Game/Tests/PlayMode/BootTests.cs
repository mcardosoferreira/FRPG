using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.PlayMode.Tests
{
    // Abre a cena Main como o jogo abriria e confere que a interface apareceu sem exceção.
    public class BootTests
    {
        readonly List<string> excecoes = new List<string>();

        void AoLogar(string mensagem, string pilha, LogType tipo)
        {
            if (tipo == LogType.Exception) excecoes.Add(mensagem);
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

                var doc = Object.FindAnyObjectByType<UIDocument>();
                Assert.IsNotNull(doc, "a cena Main precisa de um UIDocument");
                Assert.IsNotNull(doc.rootVisualElement);
                Assert.Greater(doc.rootVisualElement.childCount, 0, "a tela não pode ficar vazia");
                CollectionAssert.IsEmpty(excecoes, "não pode haver exceção ao abrir o jogo");
            }
            finally
            {
                Application.logMessageReceived -= AoLogar;
            }
        }
    }
}
