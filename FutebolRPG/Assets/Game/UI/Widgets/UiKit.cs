using System;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Pequenos atalhos de UI Toolkit usados por todas as telas.
    public static class UiKit
    {
        // Liga um clique de mouse ao botão. Botão desligado não reage.
        public static void OnClick(Button button, Action action)
        {
            button.RegisterCallback<ClickEvent>(_ =>
            {
                if (button.enabledInHierarchy) action();
            });
        }

        // Mostra ou esconde (sem ocupar espaço).
        public static void SetShown(VisualElement element, bool shown)
        {
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Tabela curta (posição, time, pontos) usada no pós-jogo e no fim da temporada; destaca o time do usuário.
        public static void FillShortTable(VisualElement host, Game.Presentation.TableViewModel table)
        {
            host.Clear();
            foreach (var r in table.Rows)
            {
                var linha = new VisualElement();
                linha.AddToClassList("linha");
                linha.EnableInClassList("linha--usuario", r.IsUser);
                linha.Add(NewLabel(r.Pos.ToString(), "col-num", "fonte-rotulo"));
                linha.Add(NewLabel(r.TeamName, "col-nome"));
                linha.Add(NewLabel(r.P.ToString(), "col-num", "fonte-rotulo"));
                host.Add(linha);
            }
        }

        public static Label NewLabel(string text, params string[] classes)
        {
            var label = new Label(text);
            foreach (var c in classes) label.AddToClassList(c);
            return label;
        }

        static readonly string[] Positions = { "GOL", "ZAG", "LAT", "VOL", "MEI", "ATA" };

        // Pinta o texto com a cor da posição ("GOL", "ZAG"...). Outro texto ("Banco") fica sem cor de posição.
        // Pode ser chamado de novo no mesmo elemento: a cor anterior sai.
        public static T PaintPosition<T>(T element, string position) where T : VisualElement
        {
            foreach (var p in Positions) element.EnableInClassList("pos--" + p, p == position);
            return element;
        }

        // Dá um nome ao elemento (para achar com Q depois) e devolve o próprio elemento.
        public static T Named<T>(T element, string name) where T : VisualElement
        {
            element.name = name;
            return element;
        }
    }
}
