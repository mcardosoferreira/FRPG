using Game.Core;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Ficha de um jogador: atributos, XP, moral, fadiga, traços e o que ganhou na temporada.
    // arg do Refresh: o id do jogador.
    public class JogadorScreen : IScreen
    {
        GameApp app;
        Label nome, cabecalho, nivelXp, temporada;
        VisualElement atributos, tracos;
        Button escolherTraco;
        string jogadorAtual;
        readonly MeterBar barraXp = new MeterBar();
        readonly MeterBar moral = new MeterBar();
        readonly MeterBar fadiga = new MeterBar();

        public ScreenId Id => ScreenId.Jogador;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            UiKit.OnClick(root.Q<Button>("voltar"), () => app.Back());
            nome = root.Q<Label>("nome");
            cabecalho = root.Q<Label>("cabecalho");
            nivelXp = root.Q<Label>("nivel-xp");
            temporada = root.Q<Label>("temporada");
            atributos = root.Q("atributos");
            tracos = root.Q("tracos");
            root.Q("barra-xp").Add(barraXp);
            barraXp.AddToClassList("medidor--traco");
            escolherTraco = root.Q<Button>("escolher-traco");
            UiKit.OnClick(escolherTraco, () =>
            {
                var alvo = TraitChoiceViewModel.FirstPending(app.Session, jogadorAtual);
                if (alvo != null) app.Show(ScreenId.EscolhaTraco, alvo);
            });
            root.Q("moral").Add(moral);
            fadiga.AddToClassList("medidor--fadiga");
            root.Q("fadiga").Add(fadiga);
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            atributos.Clear();
            tracos.Clear();

            var vm = PlayerSheetViewModel.From(app.Session, arg as string);
            jogadorAtual = vm?.Id;
            UiKit.SetShown(escolherTraco, vm != null && vm.HasPendingOffers);
            escolherTraco.text = ScreenTexts.ChooseTraitButton;
            if (vm == null)
            {
                nome.text = ScreenTexts.PlayerNotFound;
                cabecalho.text = nivelXp.text = temporada.text = "";
                return;
            }

            nome.text = vm.Name;
            cabecalho.text = ScreenTexts.SheetHeader(vm);
            nivelXp.text = ScreenTexts.LevelXp(vm);
            barraXp.SetFraction(ScreenTexts.XpProgress(vm));
            temporada.text = ScreenTexts.SeasonGains(vm);
            moral.Set(vm.Morale, Player.MaxMeter);
            fadiga.Set(vm.Fatigue, Player.MaxMeter);

            foreach (var a in vm.Attributes)
            {
                var linha = new VisualElement();
                linha.AddToClassList("linha-attr");
                linha.Add(UiKit.NewLabel(a.Name, "col-nome"));
                var barra = new MeterBar();
                barra.AddToClassList("col-barra-larga");
                barra.Set(a.Value, Player.MaxAttr);
                linha.Add(barra);
                linha.Add(UiKit.NewLabel(a.Value.ToString(), "col-num", "fonte-rotulo"));
                atributos.Add(linha);
            }

            string semTracos = ScreenTexts.TraitsEmpty(vm);
            if (semTracos != "") tracos.Add(UiKit.NewLabel(semTracos, "anotacao"));
            foreach (var t in vm.Traits)
            {
                tracos.Add(UiKit.NewLabel(t.Name, "texto", "fonte-texto-forte", "acento-traco"));
                tracos.Add(UiKit.NewLabel(t.Description, "anotacao"));
            }
        }
    }
}
