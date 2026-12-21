using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Hub da semana: resumo da rodada e os caminhos para as outras telas.
    public class SemanaScreen : IScreen
    {
        GameApp app;
        Label rodada, adversario, escalacaoAdversario, posicao, objetivo, ofertasTraco, motivoBloqueio;
        Button eventos, treino, tecnico, jogar;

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

            UiKit.OnClick(eventos, () => app.Show(ScreenId.Evento));
            UiKit.OnClick(treino, () => app.Show(ScreenId.Treino));
            UiKit.OnClick(root.Q<Button>("escalacao"), () => app.Show(ScreenId.Escalacao));
            UiKit.OnClick(root.Q<Button>("elenco"), () => app.Show(ScreenId.Elenco));
            UiKit.OnClick(tecnico, () => app.Show(ScreenId.Tecnico));
            UiKit.OnClick(root.Q<Button>("tabela"), () => app.Show(ScreenId.Tabela));
            UiKit.OnClick(root.Q<Button>("menu"), () => app.Show(ScreenId.Inicio));
            UiKit.OnClick(jogar, () => app.Show(ScreenId.Partida));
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
            eventos.text = ScreenTexts.Events(vm);
            treino.text = ScreenTexts.Training(vm);
            tecnico.text = ScreenTexts.Coach(vm);

            // A tela da partida chega na Task 8: até lá o botão fica desligado ("em breve"),
            // mas o motivo do Core (eventos, escalação, fim da temporada) já aparece ao lado.
            jogar.SetEnabled(false);
            motivoBloqueio.text = vm.PlayBlockedReason ?? "";
        }
    }
}
