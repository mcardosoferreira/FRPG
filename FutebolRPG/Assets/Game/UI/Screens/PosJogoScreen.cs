using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Pós-jogo: resultado, notas e XP, cartões de "Subiu de nível!", a rodada e a tabela.
    // arg do Refresh: o PostMatchArg que a partida entrega ao fechar a rodada.
    //
    // Esta tela NUNCA volta para a partida (ela já acabou): sai só pelo "Continuar", que segue o
    // AppFlow.AfterPostMatch (fim da temporada ou hub). O Esc também não sai daqui (AppFlow.CanGoBack).
    // A escolha de traço abre por cima e o Voltar dela traz de volta a este pós-jogo.
    public class PosJogoScreen : IScreen
    {
        GameApp app;
        Label placar, resultado, posicao;
        ScrollView notas;
        VisualElement subidas, outros, tabela;

        public ScreenId Id => ScreenId.PosJogo;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            placar = root.Q<Label>("placar");
            resultado = root.Q<Label>("resultado");
            posicao = root.Q<Label>("posicao");
            notas = root.Q<ScrollView>("notas");
            subidas = root.Q("subidas");
            outros = root.Q("outros-resultados");
            tabela = root.Q("tabela");
            UiKit.OnClick(root.Q<Button>("continuar"), Continuar);
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            // Sem o relatório não há o que mostrar: o erro vira aviso e o GameApp mantém a tela de antes.
            if (!(arg is PostMatchArg dados))
                throw new System.InvalidOperationException(ScreenTexts.NoPostMatch);

            var vm = PostMatchViewModel.From(app.Session, dados.Report, dados.UserPositionBefore);
            placar.text = vm.ScoreLine;
            resultado.text = vm.Result;
            resultado.EnableInClassList("acento-tensao", vm.Result == "Derrota");
            posicao.text = vm.PositionChangeText;

            DesenharNotas(vm);
            DesenharSubidas(vm);
            DesenharRodada(vm);
        }

        void DesenharNotas(PostMatchViewModel vm)
        {
            notas.Clear();
            foreach (var r in vm.Ratings)
            {
                var linha = new VisualElement();
                linha.AddToClassList("linha-nota");
                linha.Add(UiKit.NewLabel(r.Name, "col-nome", "texto"));
                linha.Add(UiKit.NewLabel(ScreenTexts.RatingText(r.Rating), "col-num", "fonte-rotulo"));
                linha.Add(UiKit.NewLabel(ScreenTexts.RatingRowDetail(r.Minutes, r.Goals), "col-attrs", "fonte-rotulo"));
                linha.Add(UiKit.NewLabel(ScreenTexts.XpGained(r.XpGained), "col-num", "fonte-rotulo"));
                notas.Add(linha);
            }
        }

        void DesenharSubidas(PostMatchViewModel vm)
        {
            subidas.Clear();
            UiKit.SetShown(subidas, vm.LevelUps.Count > 0);
            if (vm.LevelUps.Count == 0) return;
            subidas.Add(UiKit.NewLabel(ScreenTexts.LevelUpTitle, "rotulo", "acento-traco"));
            for (int i = 0; i < vm.LevelUps.Count; i++)
            {
                var up = vm.LevelUps[i];
                var cartao = new VisualElement { name = "subida-" + i };
                cartao.AddToClassList("cartao-nivel");
                cartao.Add(UiKit.NewLabel(ScreenTexts.LevelUpCard(up.PlayerName, up.NewLevel, up.AttributeRaisedText), "texto"));
                if (up.HasPendingOffer)
                {
                    var botao = new Button { name = "traco-" + i, text = ScreenTexts.ChooseTraitButton };
                    botao.AddToClassList("botao");
                    botao.AddToClassList("botao--pequeno");
                    botao.AddToClassList("acento-traco");
                    var alvo = new TraitChoiceTarget { PlayerId = up.PlayerId, OfferIndex = up.OfferIndex };
                    UiKit.OnClick(botao, () => app.Show(ScreenId.EscolhaTraco, alvo));
                    cartao.Add(botao);
                }
                subidas.Add(cartao);
            }
        }

        void DesenharRodada(PostMatchViewModel vm)
        {
            outros.Clear();
            foreach (var o in vm.OtherResults)
            {
                var linha = UiKit.NewLabel(o.Text, "texto");
                if (o.IsUser) linha.AddToClassList("fonte-texto-forte");
                outros.Add(linha);
            }

            tabela.Clear();
            foreach (var r in vm.TableTop.Rows)
            {
                var linha = new VisualElement();
                linha.AddToClassList("linha");
                linha.EnableInClassList("linha--usuario", r.IsUser);
                linha.Add(UiKit.NewLabel(r.Pos.ToString(), "col-num", "fonte-rotulo"));
                linha.Add(UiKit.NewLabel(r.TeamName, "col-nome"));
                linha.Add(UiKit.NewLabel(r.P.ToString(), "col-num", "fonte-rotulo"));
                tabela.Add(linha);
            }
        }

        // Sai do pós-jogo para onde o estado da temporada manda (hub ou fim da temporada).
        // Show de uma tela raiz zera o caminho de volta: não sobra nem a partida nem este pós-jogo.
        void Continuar() => app.Show(AppFlow.AfterPostMatch(app.Session));
    }
}
