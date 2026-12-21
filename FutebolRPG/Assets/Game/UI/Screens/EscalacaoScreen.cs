using System.Collections.Generic;
using System.Linq;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Escalação: o campo com os 11 slots, o banco ao lado e a formação no topo.
    // Tudo fica num rascunho (LineupViewModel); só "Confirmar escalação" mexe na sessão, via Act.
    public class EscalacaoScreen : IScreen
    {
        GameApp app;
        LineupViewModel vm;
        // Depois de um Act (confirmar) o Refresh mantém o rascunho; ao entrar na tela, começa um novo.
        bool manterRascunho;
        // Slot cuja lista de escolha está aberta (-1 = nenhum).
        int escolhendo = -1;

        PitchElement campo;
        VisualElement formacoes, painelEscolha;
        ScrollView listaEscolha, banco;
        Label tituloEscolha, avisos, motivo, escalacaoAdversario;
        Button automatico, confirmar;

        public ScreenId Id => ScreenId.Escalacao;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            formacoes = root.Q("formacoes");
            painelEscolha = root.Q("painel-escolha");
            listaEscolha = root.Q<ScrollView>("lista-escolha");
            banco = root.Q<ScrollView>("banco");
            tituloEscolha = root.Q<Label>("titulo-escolha");
            avisos = root.Q<Label>("avisos");
            motivo = root.Q<Label>("motivo");
            escalacaoAdversario = root.Q<Label>("escalacao-adversario");
            automatico = root.Q<Button>("automatico");
            confirmar = root.Q<Button>("confirmar");

            campo = new PitchElement();
            campo.SlotClicked += AbrirEscolha;
            root.Q("campo").Add(campo);

            UiKit.OnClick(root.Q<Button>("voltar"), () => app.Back());
            UiKit.OnClick(automatico, () =>
            {
                vm.Auto();
                escolhendo = -1;
                Desenhar();
            });
            UiKit.OnClick(confirmar, Confirmar);
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            if (!manterRascunho || vm == null)
            {
                vm = new LineupViewModel(app.Session);
                escolhendo = -1;
            }
            manterRascunho = false;
            Desenhar();
        }

        void Confirmar()
        {
            bool feito = false;
            manterRascunho = true; // se o Core recusar, o rascunho não se perde (voltado a false no finally)
            try
            {
                app.Act(() =>
                {
                    app.Session.SetLineup(vm.FormationId, vm.ToIds());
                    feito = true;
                });
            }
            finally
            {
                manterRascunho = false;
            }
            if (feito) app.Toast(ScreenTexts.LineupConfirmed);
        }

        void AbrirEscolha(int slot)
        {
            escolhendo = slot;
            Desenhar();
        }

        // Reconstrói tudo a partir do rascunho (poucos elementos: formações, 11 slots, o elenco).
        // Moral e fadiga vêm do view model, que lê da sessão a cada chamada.
        void Desenhar()
        {
            DesenharFormacoes();
            DesenharCampo();
            DesenharBanco();
            DesenharEscolha();

            avisos.text = string.Join("\n", vm.Warnings());
            motivo.text = vm.ConfirmBlockedReason ?? "";
            automatico.SetEnabled(!vm.Frozen);
            confirmar.SetEnabled(vm.CanConfirm);
            // A escalação do adversário só aparece com a habilidade que a revela (o texto vem vazio sem ela).
            escalacaoAdversario.text = ScreenTexts.OpponentLineup(WeekHubViewModel.From(app.Session));
        }

        void DesenharFormacoes()
        {
            formacoes.Clear();
            foreach (var f in vm.Formations)
            {
                string id = f.Id;
                bool ativa = id == vm.FormationId;
                var chip = new Button { name = "formacao-" + id, text = f.Name };
                chip.AddToClassList("chip");
                if (ativa) chip.AddToClassList("chip--ativo");
                chip.SetEnabled(!vm.Frozen);
                UiKit.OnClick(chip, () =>
                {
                    vm.SetFormation(id);
                    escolhendo = -1;
                    Desenhar();
                });
                formacoes.Add(chip);
            }
        }

        void DesenharCampo()
        {
            var pontos = vm.Slots.Select(s => (s.X, s.Y, ScreenTexts.PitchSlot(vm, s))).ToList();
            campo.SetSlots(pontos);
            for (int i = 0; i < campo.SlotButtons.Count; i++)
            {
                campo.SlotButtons[i].SetEnabled(!vm.Frozen);
                if (i == escolhendo) campo.SlotButtons[i].AddToClassList("slot-campo--escolhido");
            }
        }

        void DesenharBanco()
        {
            banco.Clear();
            foreach (var row in vm.BenchRows())
            {
                var linha = UiKit.NewLabel(row.Name + "  " + ScreenTexts.LineupRowStats(row), "linha-jogador-banco");
                linha.name = "banco-" + row.Id;
                banco.Add(linha);
            }
        }

        // Lista dos jogadores que podem ir para o slot aberto, mais "Tirar" e "Fechar".
        void DesenharEscolha()
        {
            UiKit.SetShown(painelEscolha, escolhendo >= 0);
            listaEscolha.Clear();
            if (escolhendo < 0) return;

            var slot = vm.Slots[escolhendo];
            tituloEscolha.text = ScreenTexts.ChooseSlot(Game.Presentation.Texts.PositionShort(slot.Position));

            if (slot.PlayerId != null) listaEscolha.Add(Opcao("tirar", ScreenTexts.RemoveFromSlot, () => vm.Clear(escolhendo)));
            foreach (var row in vm.Candidates(escolhendo))
            {
                string id = row.Id;
                var botao = Opcao("jogador-" + id, row.Name + "  " + ScreenTexts.LineupRowStats(row), () => vm.Put(escolhendo, id));
                if (row.IsCurrent) botao.AddToClassList("linha-jogador--atual");
                listaEscolha.Add(botao);
            }
            listaEscolha.Add(Opcao("fechar-escolha", ScreenTexts.CloseList, () => { }));
        }

        // Uma linha clicável da lista: faz a mudança, fecha a lista e redesenha.
        Button Opcao(string nome, string texto, System.Action mudar)
        {
            var botao = new Button { name = nome, text = texto };
            botao.AddToClassList("linha-jogador");
            UiKit.OnClick(botao, () =>
            {
                mudar();
                escolhendo = -1;
                Desenhar();
            });
            return botao;
        }
    }
}
