using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Uma tela do jogo. O GameApp monta cada tela uma vez (Build) e chama Refresh sempre que
    // ela aparece ou o estado muda. Refresh reconstrói tudo a partir do view model da tela.
    // Tela com um subpainel que o Esc fecha antes de sair da tela (ex.: a troca na partida).
    public interface IHasSubPanel
    {
        bool SubPanelOpen { get; }
        void CloseSubPanel();
    }

    // Tela com um rascunho que só vale depois de confirmar (treino e escalação).
    // Com mudanças não confirmadas, o GameApp pergunta antes de sair dela.
    public interface IHasDraft
    {
        bool HasUnsavedChanges { get; }
    }

    public interface IScreen
    {
        ScreenId Id { get; }

        // Cria os elementos a partir do UXML e liga os cliques. Roda uma vez só.
        VisualElement Build(VisualTreeAsset uxml);

        // arg: o que a tela precisa saber além da sessão (ex.: o id do jogador na Ficha).
        void Refresh(GameApp app, object arg);
    }
}
