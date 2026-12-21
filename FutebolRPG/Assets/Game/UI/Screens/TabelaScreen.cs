using System.Collections.Generic;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Tabela do campeonato, com a linha do usuário em destaque.
    public class TabelaScreen : IScreen
    {
        static readonly string[] Colunas = { "pos", "time", "p", "j", "v", "e", "d", "gp", "gc", "sg" };

        GameApp app;
        ListView lista;
        List<TableViewModel.Row> linhas = new List<TableViewModel.Row>();

        public ScreenId Id => ScreenId.Tabela;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            UiKit.OnClick(root.Q<Button>("voltar"), () => app.Back());
            lista = root.Q<ListView>("lista-tabela");
            lista.makeItem = CriarLinha;
            lista.bindItem = (e, i) => PreencherLinha(e, linhas[i]);
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            linhas = TableViewModel.From(app.Session).Rows;
            lista.itemsSource = linhas;
            lista.Rebuild();
        }

        static VisualElement CriarLinha()
        {
            var linha = new VisualElement();
            linha.AddToClassList("linha");
            foreach (var coluna in Colunas)
            {
                var label = UiKit.NewLabel("", coluna == "time" ? "col-nome" : "col-num", "fonte-rotulo");
                label.name = coluna;
                linha.Add(label);
            }
            return linha;
        }

        static void PreencherLinha(VisualElement linha, TableViewModel.Row r)
        {
            linha.EnableInClassList("linha--usuario", r.IsUser);
            linha.Q<Label>("pos").text = r.Pos.ToString();
            linha.Q<Label>("time").text = r.TeamName;
            linha.Q<Label>("p").text = r.P.ToString();
            linha.Q<Label>("j").text = r.J.ToString();
            linha.Q<Label>("v").text = r.V.ToString();
            linha.Q<Label>("e").text = r.E.ToString();
            linha.Q<Label>("d").text = r.D.ToString();
            linha.Q<Label>("gp").text = r.GP.ToString();
            linha.Q<Label>("gc").text = r.GC.ToString();
            linha.Q<Label>("sg").text = r.SG.ToString();
        }
    }
}
