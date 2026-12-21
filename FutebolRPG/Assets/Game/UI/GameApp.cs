using System;
using Game.Core;
using Game.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Ponto de entrada do jogo na cena Main. Por enquanto só carrega os dados e mostra o título;
    // as próximas tasks colocam aqui a troca de telas, o save e os avisos.
    [RequireComponent(typeof(UIDocument))]
    public class GameApp : MonoBehaviour
    {
        // Dados e ritmo carregados na abertura; ficam nulos se o carregamento falhar.
        public GameData Data { get; private set; }
        public UiSettings Settings { get; private set; }

        // O UIDocument monta o rootVisualElement no OnEnable dele, que roda antes deste.
        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();

            var app = new VisualElement();
            app.AddToClassList("app");
            root.Add(app);

            try
            {
                Data = GameDataProvider.Load();
                Settings = UiSettings.Load();
                var titulo = new Label("Futebol RPG");
                titulo.AddToClassList("titulo");
                titulo.AddToClassList("fonte-placar");
                app.Add(titulo);
            }
            catch (Exception e)
            {
                // Nunca fechar o jogo: a mensagem (em pt-BR, citando o arquivo) vai para a tela.
                Debug.LogError("Falha ao carregar os dados do jogo: " + e);
                var erro = new Label(e.Message);
                erro.AddToClassList("erro");
                app.Add(erro);
            }
        }
    }
}
