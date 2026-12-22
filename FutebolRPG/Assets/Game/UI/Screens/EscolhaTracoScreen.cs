using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Escolha de traço: uma carta por opção da oferta. arg do Refresh: o TraitChoiceTarget.
    //
    // Nunca fica sem saída: "Escolher depois" (ou "Continuar", quando nenhuma opção vale) volta à tela
    // de antes e deixa a oferta pendente. Escolher grava pelo Act (que salva) e também volta.
    public class EscolhaTracoScreen : IScreen
    {
        GameApp app;
        Label titulo, jogador, motivoVazio;
        VisualElement cartas;
        Button depois;
        TraitChoiceTarget alvo;

        // O Act atualiza a tela logo depois de escolher; a oferta já saiu da lista, então esse Refresh
        // não tem o que mostrar. Esta marca faz ele não fazer nada (a tela sai em seguida).
        bool acabouDeEscolher;

        public ScreenId Id => ScreenId.EscolhaTraco;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            titulo = root.Q<Label>("titulo");
            jogador = root.Q<Label>("jogador");
            motivoVazio = root.Q<Label>("motivo-vazio");
            cartas = root.Q("cartas");
            depois = root.Q<Button>("depois");
            acabouDeEscolher = false;
            UiKit.OnClick(depois, () => app.Back());
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            if (acabouDeEscolher)
            {
                acabouDeEscolher = false;
                return;
            }
            alvo = arg as TraitChoiceTarget;
            var vm = TraitChoiceViewModel.From(app.Session, alvo?.PlayerId, alvo?.OfferIndex ?? -1);

            cartas.Clear();
            titulo.text = vm.Found ? ScreenTexts.TraitChoiceTitle(vm.PlayerName) : "";
            jogador.text = "";
            bool semOpcao = !vm.Found || vm.NoneAvailable;
            motivoVazio.text = !vm.Found ? vm.NotFoundText : vm.NoneAvailable ? vm.NoneAvailableText : "";
            depois.text = ScreenTexts.TraitLaterButton(semOpcao);
            if (!vm.Found) return;

            foreach (var o in vm.Options)
            {
                var carta = new VisualElement { name = "carta-" + o.TraitId };
                carta.AddToClassList("carta");
                carta.EnableInClassList("carta--indisponivel", !o.Eligible);

                var texto = new VisualElement();
                texto.Add(UiKit.NewLabel(o.Name, "carta__nome"));
                texto.Add(UiKit.NewLabel(o.Description, "texto"));
                texto.Add(UiKit.NewLabel(ScreenTexts.TraitCardPositions(o.PositionsText), "rotulo"));
                carta.Add(texto);

                var botao = new Button { name = "escolher-" + o.TraitId, text = o.Eligible ? ScreenTexts.TraitCardPick : ScreenTexts.TraitCardUnavailable };
                botao.AddToClassList("botao");
                botao.SetEnabled(o.Eligible);
                string id = o.TraitId, nome = o.Name;
                UiKit.OnClick(botao, () => Escolher(id, nome));
                carta.Add(botao);
                cartas.Add(carta);
            }
        }

        void Escolher(string traitId, string nome)
        {
            bool escolheu = false;
            app.Act(() =>
            {
                app.Session.ChooseTrait(alvo.PlayerId, alvo.OfferIndex, traitId);
                escolheu = true;
                acabouDeEscolher = true;
            });
            // A marca só vale para o Refresh de dentro do Act: nunca fica armada para um Refresh futuro.
            acabouDeEscolher = false;
            if (!escolheu) return; // o Core recusou: o aviso já apareceu e a tela continua aberta
            app.Toast(ScreenTexts.TraitNowHas + nome, false, true);
            app.Back();
        }
    }
}
