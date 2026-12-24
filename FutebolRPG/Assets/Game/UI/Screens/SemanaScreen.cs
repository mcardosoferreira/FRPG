using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // A semana: os 11 titulares no campo, a lista do que falta fazer e o campeonato.
    // O caminho para as outras telas e o "Jogar partida" ficam no menu do topo (TopMenu).
    public class SemanaScreen : IScreen
    {
        GameApp app;
        Label tituloEscalacao, escalacaoAdversario, objetivo;
        Button traco, tecnico, treino, escalacao, eventos;
        PitchElement campo;
        ScrollView classificacao;

        public ScreenId Id => ScreenId.Semana;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            tituloEscalacao = root.Q<Label>("titulo-escalacao");
            escalacaoAdversario = root.Q<Label>("escalacao-adversario");
            objetivo = root.Q<Label>("objetivo");
            classificacao = root.Q<ScrollView>("classificacao");
            campo = new PitchElement();
            campo.AddToClassList("campo--semana");
            root.Q("campo").Add(campo);

            traco = Tarefa(root, "escolher-traco", ScreenTexts.ChooseTraitButton);
            tecnico = Tarefa(root, "tarefa-tecnico", "Técnico");
            treino = Tarefa(root, "tarefa-treino", "Treino");
            escalacao = Tarefa(root, "tarefa-escalacao", "Escalação");
            eventos = Tarefa(root, "tarefa-eventos", "Eventos");
            UiKit.OnClick(traco, () =>
            {
                var alvo = TraitChoiceViewModel.FirstPending(app.Session);
                if (alvo != null) app.Show(ScreenId.EscolhaTraco, alvo);
            });
            UiKit.OnClick(tecnico, () => app.GoTo(ScreenId.Tecnico));
            UiKit.OnClick(treino, () => app.GoTo(ScreenId.Treino));
            UiKit.OnClick(escalacao, () => app.GoTo(ScreenId.Escalacao));
            UiKit.OnClick(eventos, () => app.GoTo(ScreenId.Evento));
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            var vm = WeekHubViewModel.From(app.Session);
            tituloEscalacao.text = ScreenTexts.LineupTitle(vm);
            escalacaoAdversario.text = ScreenTexts.OpponentLineup(vm);
            UiKit.SetShown(escalacaoAdversario, vm.OpponentLineup.Count > 0);
            objetivo.text = vm.ObjectiveText;

            UiKit.SetShown(traco, vm.HasPendingOffers);
            Marcar(traco, ScreenTexts.TraitOffers(vm), false);
            Marcar(tecnico, ScreenTexts.CoachTask(vm), vm.SkillPoints == 0);
            Marcar(treino, ScreenTexts.TrainingTask(vm), vm.TrainingDone);
            Marcar(escalacao, ScreenTexts.LineupTask(vm), vm.LineupReady);
            Marcar(eventos, ScreenTexts.EventsTask(vm), vm.PendingEvents == 0);

            DesenharTitulares();
            DesenharClassificacao(vm.ObjectiveTopN);
        }

        // Uma linha da lista: bolinha (feito ou pendente), nome e situação. Clicar leva à tela.
        static Button Tarefa(VisualElement root, string nome, string texto)
        {
            var linha = root.Q<Button>(nome);
            var ponto = UiKit.Named(new VisualElement(), "ponto");
            ponto.AddToClassList("tarefa__ponto");
            linha.Add(ponto);
            linha.Add(UiKit.NewLabel(texto, "tarefa__texto"));
            linha.Add(UiKit.Named(UiKit.NewLabel("", "tarefa__valor"), "valor"));
            foreach (var filho in linha.Children()) filho.pickingMode = PickingMode.Ignore;
            return linha;
        }

        static void Marcar(Button linha, string valor, bool feito)
        {
            linha.Q<Label>("valor").text = valor;
            linha.Q("ponto").EnableInClassList("tarefa__ponto--feito", feito);
        }

        // A escalação confirmada, com o campo deitado: o nosso gol à esquerda.
        void DesenharTitulares()
        {
            campo.Clear();
            var time = new LineupViewModel(app.Session);
            foreach (var slot in time.Slots)
            {
                var row = time.RowOf(slot.PlayerId);
                var jogador = new VisualElement { name = "titular-" + slot.Index };
                jogador.AddToClassList("titular");
                jogador.style.left = Length.Percent((1f - slot.Y) * 100f);
                jogador.style.top = Length.Percent(slot.X * 100f);
                jogador.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));

                if (row != null)
                {
                    var rosto = new VisualElement();
                    rosto.AddToClassList("rosto");
                    rosto.AddToClassList("rosto--" + row.FaceId);
                    jogador.Add(rosto);
                }
                var nome = new VisualElement();
                nome.AddToClassList("titular__nome");
                string posicao = Texts.PositionShort(slot.Position);
                nome.Add(UiKit.PaintPosition(UiKit.NewLabel(posicao, "titular__posicao"), posicao));
                nome.Add(UiKit.NewLabel(row == null ? ScreenTexts.FreeSeat : ScreenTexts.CardName(row)));
                jogador.Add(nome);
                campo.Add(jogador);
            }
        }

        void DesenharClassificacao(int topo)
        {
            classificacao.Clear();
            foreach (var r in TableViewModel.From(app.Session).Rows)
            {
                var linha = new VisualElement();
                linha.AddToClassList("linha-classificacao");
                linha.EnableInClassList("linha-classificacao--topo", r.Pos <= topo);
                linha.EnableInClassList("linha-classificacao--usuario", r.IsUser);
                linha.Add(UiKit.NewLabel(r.Pos.ToString(), "col-pos-tabela"));
                linha.Add(UiKit.NewLabel(r.TeamName, "col-clube"));
                linha.Add(UiKit.NewLabel(r.J.ToString(), "col-curta"));
                linha.Add(UiKit.NewLabel(r.V.ToString(), "col-curta"));
                linha.Add(UiKit.NewLabel(r.P.ToString(), "col-curta"));
                classificacao.Add(linha);
            }
        }
    }
}
