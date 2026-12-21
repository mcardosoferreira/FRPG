using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Hub da semana: resumo da rodada e os caminhos para as outras telas.
    public class SemanaScreen : IScreen
    {
        GameApp app;
        Label rodada, adversario, escalacaoAdversario, posicao, objetivo, ofertasTraco, motivoBloqueio;
        Button eventos, treino, tecnico, jogar, escolherTraco;

        public ScreenId Id => ScreenId.Semana;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            rodada = root.Q<Label>("rodada");
            adversario = root.Q<Label>("adversario");
            escalacaoAdversario = root.Q<Label>("escalacao-adversario");
            posicao = root.Q<Label>("posicao");
            objetivo = root.Q<Label>("objetivo");
            ofertasTraco = root.Q<Label>("ofertas-traco");
            motivoBloqueio = root.Q<Label>("motivo-bloqueio");
            eventos = root.Q<Button>("eventos");
            treino = root.Q<Button>("treino");
            tecnico = root.Q<Button>("tecnico");
            jogar = root.Q<Button>("jogar");
            escolherTraco = root.Q<Button>("escolher-traco");

            UiKit.OnClick(eventos, () => app.Show(ScreenId.Evento));
            UiKit.OnClick(treino, () => app.Show(ScreenId.Treino));
            UiKit.OnClick(root.Q<Button>("escalacao"), () => app.Show(ScreenId.Escalacao));
            UiKit.OnClick(root.Q<Button>("elenco"), () => app.Show(ScreenId.Elenco));
            UiKit.OnClick(tecnico, () => app.Show(ScreenId.Tecnico));
            UiKit.OnClick(root.Q<Button>("tabela"), () => app.Show(ScreenId.Tabela));
            UiKit.OnClick(root.Q<Button>("menu"), () => app.Show(ScreenId.Inicio));
            UiKit.OnClick(escolherTraco, () =>
            {
                var alvo = TraitChoiceViewModel.FirstPending(app.Session);
                if (alvo != null) app.Show(ScreenId.EscolhaTraco, alvo);
            });
            // Um pedido novo a cada clique: a tela da partida só começa uma partida por pedido.
            UiKit.OnClick(jogar, () => app.Show(ScreenId.Partida, new NewMatchRequest()));
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            var vm = WeekHubViewModel.From(app.Session);
            rodada.text = ScreenTexts.Round(vm);
            adversario.text = ScreenTexts.Opponent(vm);
            escalacaoAdversario.text = ScreenTexts.OpponentLineup(vm);
            posicao.text = ScreenTexts.UserPosition(vm);
            objetivo.text = vm.ObjectiveText;
            ofertasTraco.text = ScreenTexts.TraitOffers(vm);
            escolherTraco.text = ScreenTexts.ChooseTraitButton;
            UiKit.SetShown(escolherTraco, vm.PendingTraitOffers > 0);
            eventos.text = ScreenTexts.Events(vm);
            treino.text = ScreenTexts.Training(vm);
            tecnico.text = ScreenTexts.Coach(vm);

            // Só dá para jogar com a semana pronta; senão o motivo (eventos, escalação, fim da temporada) aparece ao lado.
            jogar.SetEnabled(vm.CanPlay);
            motivoBloqueio.text = vm.PlayBlockedReason ?? "";
        }
    }
}
