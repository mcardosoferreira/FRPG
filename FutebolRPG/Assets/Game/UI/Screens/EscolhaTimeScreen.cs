using System.Collections.Generic;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Pedido de um novo jogo: a tela de slots escolhe onde guardar a carreira deste time.
    public sealed class NewGameRequest
    {
        public readonly string TeamName;
        public NewGameRequest(string teamName) { TeamName = teamName; }
    }

    // Novo jogo, passo 1: a lista de times. Clicar marca o time; "Escolher este time" vai para os slots.
    public class EscolhaTimeScreen : IScreen
    {
        GameApp app;
        ScrollView times;
        Button escolher;
        string escolhido;
        readonly List<(string time, Button linha)> linhas = new List<(string, Button)>();

        public ScreenId Id => ScreenId.EscolhaTime;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            times = root.Q<ScrollView>("times");
            escolher = root.Q<Button>("escolher");
            UiKit.OnClick(escolher, () => app.Show(ScreenId.Carreiras, new NewGameRequest(escolhido)));
            UiKit.OnClick(root.Q<Button>("voltar"), () => app.Back());
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            times.Clear();
            linhas.Clear();
            foreach (var r in TeamChoiceViewModel.From(app.Data).Rows)
            {
                var linha = new Button { name = "time-" + linhas.Count };
                linha.AddToClassList("linha-time");
                linha.Add(UiKit.NewLabel(r.Name, "linha-time__nome"));
                linha.Add(UiKit.NewLabel(r.StrengthText, "linha-time__forca"));
                var pontos = new VisualElement();
                pontos.AddToClassList("linha-time__pontos");
                for (int i = 1; i <= TeamChoiceViewModel.MaxStrength; i++)
                {
                    var ponto = new VisualElement();
                    ponto.AddToClassList("ponto-forca");
                    ponto.EnableInClassList("ponto-forca--cheio", i <= r.Strength);
                    pontos.Add(ponto);
                }
                linha.Add(pontos);
                foreach (var filho in linha.Children()) filho.pickingMode = PickingMode.Ignore;
                string nome = r.Name;
                UiKit.OnClick(linha, () => Marcar(nome));
                times.Add(linha);
                linhas.Add((nome, linha));
            }
            Marcar(escolhido);
        }

        void Marcar(string nome)
        {
            escolhido = nome;
            foreach (var (time, linha) in linhas) linha.EnableInClassList("linha-time--marcada", time == nome);
            escolher.SetEnabled(nome != null);
        }
    }
}
