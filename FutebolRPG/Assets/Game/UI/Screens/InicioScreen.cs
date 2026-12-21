using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Tela inicial: "Continuar" e "Nova temporada". As regras (quando continuar, quando confirmar,
    // qual mensagem) vêm do StartScreenViewModel.
    public class InicioScreen : IScreen
    {
        GameApp app;
        StartScreenViewModel vm;
        Button continuar, novaTemporada;
        Label motivoContinuar, erroSave;

        public ScreenId Id => ScreenId.Inicio;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            continuar = root.Q<Button>("continuar");
            novaTemporada = root.Q<Button>("nova-temporada");
            motivoContinuar = root.Q<Label>("motivo-continuar");
            erroSave = root.Q<Label>("erro-save");

            UiKit.OnClick(continuar, () => app.Continue());
            UiKit.OnClick(novaTemporada, AoPedirNovaTemporada);
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            vm = StartScreenViewModel.From(app.Session != null, app.LoadError);
            continuar.SetEnabled(vm.CanContinue);
            motivoContinuar.text = vm.ContinueBlockedReason;
            erroSave.text = vm.ErrorText;
        }

        void AoPedirNovaTemporada()
        {
            if (vm.NewSeasonNeedsConfirmation) app.Confirm(vm.ConfirmationText, app.NewSeason);
            else app.NewSeason();
        }
    }
}
