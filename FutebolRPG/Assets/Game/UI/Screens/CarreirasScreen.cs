using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Os slots de carreira. Sem argumento: "Carregar jogo" (carregar ou apagar).
    // Com um NewGameRequest: escolher onde guardar a carreira nova; slot ocupado pede confirmação.
    public class CarreirasScreen : IScreen
    {
        GameApp app;
        Label titulo, dica;
        VisualElement slots;

        public ScreenId Id => ScreenId.Carreiras;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            titulo = root.Q<Label>("titulo");
            dica = root.Q<Label>("dica");
            slots = root.Q("slots");
            UiKit.OnClick(root.Q<Button>("voltar"), () => app.Back());
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            var novo = arg as NewGameRequest;
            titulo.text = novo != null ? ScreenTexts.NewGameSlotTitle : ScreenTexts.LoadGameTitle;
            dica.text = novo != null ? ScreenTexts.NewGameSlotHint(novo.TeamName) : ScreenTexts.LoadGameHint;

            slots.Clear();
            foreach (var s in app.ReadSlots(out _))
            {
                var linha = new VisualElement { name = "slot-" + (s.Slot + 1) };
                linha.AddToClassList("linha-slot");
                linha.EnableInClassList("linha-slot--vazia", s.IsEmpty);
                linha.Add(UiKit.NewLabel(ScreenTexts.SlotName(s.Slot), "linha-slot__numero"));
                var textos = new VisualElement();
                textos.AddToClassList("linha-slot__textos");
                textos.Add(UiKit.Named(UiKit.NewLabel(s.Title, "linha-slot__titulo"), "titulo-slot"));
                if (s.Details != "") textos.Add(UiKit.Named(UiKit.NewLabel(s.Details, "anotacao"), "detalhe-slot"));
                linha.Add(textos);

                if (novo != null) Botao(linha, "usar", ScreenTexts.UseSlot, () => UsarSlot(s, novo.TeamName), true);
                else if (!s.IsEmpty)
                {
                    Botao(linha, "apagar", ScreenTexts.DeleteSlot,
                          () => app.Confirm(ScreenTexts.DeleteSlotConfirm(s), () => app.DeleteSave(s.Slot), ScreenTexts.DeleteSlot), false);
                    Botao(linha, "carregar", ScreenTexts.LoadSlot, () => app.LoadGame(s.Slot), true).SetEnabled(s.CanLoad);
                }
                slots.Add(linha);
            }
        }

        void UsarSlot(SlotViewModel s, string time)
        {
            if (s.IsEmpty) app.NewGame(time, s.Slot);
            else app.Confirm(ScreenTexts.ReplaceSlotConfirm(s), () => app.NewGame(time, s.Slot), ScreenTexts.ReplaceSlot);
        }

        static Button Botao(VisualElement linha, string nome, string texto, System.Action acao, bool primario)
        {
            var b = new Button { name = nome, text = texto };
            b.AddToClassList("botao");
            if (primario) b.AddToClassList("botao--primario");
            UiKit.OnClick(b, acao);
            linha.Add(b);
            return b;
        }
    }
}
