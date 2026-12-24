using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Tela inicial: "Continuar" (a carreira usada por último), "Carregar Jogo" e "Iniciar novo jogo".
    // As regras (quando continuar, qual motivo) vêm do StartScreenViewModel.
    public class InicioScreen : IScreen
    {
        GameApp app;
        int slotRecente;
        Button continuar;
        Label time, momento, motivo;

        public ScreenId Id => ScreenId.Inicio;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            continuar = root.Q<Button>("continuar");
            time = root.Q<Label>("carreira-time");
            momento = root.Q<Label>("carreira-momento");
            motivo = root.Q<Label>("motivo-continuar");
            root.Q<Label>("versao").text = ScreenTexts.Version;
            foreach (var filho in continuar.Children()) filho.pickingMode = PickingMode.Ignore;

            UiKit.OnClick(continuar, () => app.LoadGame(slotRecente));
            UiKit.OnClick(root.Q<Button>("carregar-jogo"), () => app.Show(ScreenId.Carreiras));
            UiKit.OnClick(root.Q<Button>("novo-jogo"), () => app.Show(ScreenId.EscolhaTime));
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            var vm = StartScreenViewModel.From(app.ReadSlots(out slotRecente), slotRecente);
            continuar.SetEnabled(vm.CanContinue);
            time.text = vm.CareerTeam;
            momento.text = vm.CareerDetails;
            UiKit.SetShown(time, vm.CanContinue);
            UiKit.SetShown(momento, vm.CanContinue);
            motivo.text = vm.ContinueBlockedReason;
            UiKit.SetShown(motivo, !vm.CanContinue);
        }
    }
}
