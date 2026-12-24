using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Presentation;
using Game.UI;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Game.PlayMode.Tests
{
    // Ajudantes comuns dos testes PlayMode: abrir o jogo, achar o GameApp, clicar e jogar
    // uma partida pela tela. Assim cada teste fala só do que ele confere.
    static class TelasDeTeste
    {
        // O GameApp da cena carregada.
        public static GameApp App => UnityEngine.Object.FindAnyObjectByType<GameApp>();

        // Carrega a cena Main e espera o GameApp montar a primeira tela.
        public static IEnumerator AbrirJogo()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
        }

        // Abre o jogo, começa a temporada e resolve os eventos: o hub fica pronto para jogar.
        public static IEnumerator HubPronto()
        {
            yield return AbrirJogo();
            var app = App;
            app.NewSeason();
            yield return null;
            var g = app.Session;
            app.Act(() => { while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0); });
            yield return null;
            Assert.IsTrue(app.Root.Q<Button>("jogar").enabledSelf, "com os eventos resolvidos, a partida libera");
        }

        // Salva pelo caminho do jogador: Configurações, Salvar.
        public static IEnumerator SalvarPelasConfiguracoes(GameApp app)
        {
            Clicar(app.Root.Q<Button>("menu-configuracoes"));
            yield return null;
            Clicar(app.Root.Q<Button>("salvar"));
            yield return null;
            CollectionAssert.Contains(Avisos(app), ScreenTexts.Saved);
            Assert.IsFalse(app.HasUnsavedProgress);
        }

        // Clica como o mouse clicaria: o mesmo evento que o botão recebe no jogo.
        public static void Clicar(Button botao)
        {
            Assert.IsNotNull(botao, "botão não encontrado");
            using (var e = ClickEvent.GetPooled())
            {
                e.target = botao;
                botao.SendEvent(e);
            }
        }

        public static bool Visivel(VisualElement e) => e.style.display.value != DisplayStyle.None;

        public static List<string> Avisos(GameApp app)
            => app.Root.Query<Label>(className: "aviso").ToList().Select(l => l.text).ToList();

        public static List<Label> Relato(GameApp app) => app.Root.Q<ScrollView>("relato").Query<Label>().ToList();

        // Do hub até o botão "Ver pós-jogo": clica em "Jogar", pula e continua em cada pausa.
        // emCadaPausa (opcional) roda com o painel de decisão aberto, antes do "Continuar".
        public static IEnumerator JogarPartidaAteOFim(GameApp app, Action<GameApp> emCadaPausa = null)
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
                if (!Visivel(app.Root.Q("painel-decisao"))) continue;
                emCadaPausa?.Invoke(app);
                Clicar(app.Root.Q<Button>("continuar-decisao"));
            }
        }
    }
}
