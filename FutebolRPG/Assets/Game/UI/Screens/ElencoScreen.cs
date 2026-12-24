using System.Collections.Generic;
using Game.Core;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Lista do elenco com barras de moral e fadiga. Clicar numa linha abre a ficha.
    public class ElencoScreen : IScreen
    {
        GameApp app;
        ListView lista;
        Button escolherTraco;
        List<SquadViewModel.Row> linhas = new List<SquadViewModel.Row>();

        public ScreenId Id => ScreenId.Elenco;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            escolherTraco = root.Q<Button>("escolher-traco");
            UiKit.OnClick(escolherTraco, () =>
            {
                var alvo = TraitChoiceViewModel.FirstPending(app.Session);
                if (alvo != null) app.Show(ScreenId.EscolhaTraco, alvo);
            });
            lista = root.Q<ListView>("lista-elenco");
            lista.makeItem = CriarLinha;
            lista.bindItem = (e, i) => PreencherLinha(e, linhas[i]);
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            linhas = SquadViewModel.From(app.Session).Rows;
            escolherTraco.text = ScreenTexts.ChooseTraitButton;
            UiKit.SetShown(escolherTraco, linhas.Exists(l => l.HasPendingOffer));
            lista.itemsSource = linhas;
            lista.Rebuild();
        }

        // Cria uma linha vazia; o ListView reaproveita as linhas ao rolar e só chama PreencherLinha.
        VisualElement CriarLinha()
        {
            var linha = new VisualElement();
            linha.AddToClassList("linha");
            linha.AddToClassList("linha--clicavel");

            linha.Add(UiKit.Named(UiKit.NewLabel("", "col-pos", "fonte-rotulo"), "pos"));
            var nome = new VisualElement();
            nome.AddToClassList("col-nome");
            nome.AddToClassList("linha-nome");
            var marca = new VisualElement { name = "marca-traco" };
            marca.AddToClassList("marca-traco");
            nome.Add(marca);
            nome.Add(new Label { name = "nome" });
            nome.Add(new Label { name = "detalhe" });
            nome.Q<Label>("detalhe").AddToClassList("rotulo");
            linha.Add(nome);
            linha.Add(UiKit.Named(UiKit.NewLabel("", "col-num", "fonte-rotulo"), "nivel"));
            linha.Add(UiKit.Named(UiKit.NewLabel("", "col-num", "fonte-rotulo"), "idade"));
            linha.Add(UiKit.Named(UiKit.NewLabel("", "col-attrs", "fonte-rotulo"), "attrs"));
            linha.Add(new MeterBar { name = "moral" });
            linha.Add(new MeterBar { name = "fadiga" });
            linha.Q<MeterBar>("moral").AddToClassList("col-barra");
            linha.Q<MeterBar>("fadiga").AddToClassList("col-barra");
            linha.Q<MeterBar>("fadiga").AddToClassList("medidor--fadiga");

            // A linha guarda em userData qual jogador mostra (trocado a cada PreencherLinha).
            linha.RegisterCallback<ClickEvent>(_ =>
            {
                if (linha.userData is SquadViewModel.Row r) app.Show(ScreenId.Jogador, r.Id);
            });
            return linha;
        }

        static void PreencherLinha(VisualElement linha, SquadViewModel.Row r)
        {
            linha.userData = r;
            UiKit.PaintPosition(linha.Q<Label>("pos"), r.PositionShort).text = r.PositionShort;
            linha.Q<Label>("nome").text = r.Name;
            linha.Q<Label>("detalhe").text = ScreenTexts.SquadTags(r);
            UiKit.SetShown(linha.Q("marca-traco"), r.HasPendingOffer);
            linha.Q<Label>("nivel").text = r.Level.ToString();
            linha.Q<Label>("idade").text = r.Age.ToString();
            linha.Q<Label>("attrs").text = r.KeyAttrs;
            linha.Q<MeterBar>("moral").Set(r.Morale, Player.MaxMeter);
            linha.Q<MeterBar>("fadiga").Set(r.Fatigue, Player.MaxMeter);
        }
    }
}
