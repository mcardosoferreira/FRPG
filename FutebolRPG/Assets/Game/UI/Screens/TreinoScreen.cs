using System.Collections.Generic;
using Game.Core;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Treino da semana: um foco por jogador (só atributos da posição), limitado pelas vagas.
    // As escolhas ficam no rascunho do view model; "Confirmar treino" aplica no Core.
    public class TreinoScreen : IScreen, IHasDraft
    {
        // A partir de quanta fadiga a barra muda de cor (só visual).
        const int FadigaMedia = 50, FadigaAlta = 70;

        GameApp app;
        TrainingViewModel vm;
        // Depois de um Act (confirmar) o Refresh mantém o rascunho; ao entrar na tela, começa um novo.
        bool manterRascunho;
        Label vagas, motivo, dica;
        VisualElement barrasVagas;
        Button automatico, confirmar;
        ScrollView lista;

        public ScreenId Id => ScreenId.Treino;

        public bool HasUnsavedChanges => vm != null && vm.HasChanges;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            vagas = root.Q<Label>("vagas");
            motivo = root.Q<Label>("motivo");
            dica = root.Q<Label>("dica");
            barrasVagas = root.Q("barras-vagas");
            automatico = root.Q<Button>("automatico");
            confirmar = root.Q<Button>("confirmar");
            lista = root.Q<ScrollView>("lista-treino");

            UiKit.OnClick(automatico, () =>
            {
                vm.Auto();
                Desenhar();
            });
            UiKit.OnClick(confirmar, PedirConfirmacao);
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            if (!manterRascunho || vm == null) vm = new TrainingViewModel(app.Session);
            manterRascunho = false;
            Desenhar();
        }

        // Com vaga livre, pergunta antes (cancelar mantém o rascunho); com tudo cheio, confirma direto.
        void PedirConfirmacao()
        {
            if (vm.OpenSlots > 0) app.Confirm(ScreenTexts.TrainingOpenSlots(vm), Confirmar);
            else Confirmar();
        }

        void Confirmar()
        {
            List<LevelUp> subidas = null;
            manterRascunho = true; // se o Core recusar, o rascunho não se perde (voltado a false no finally)
            try
            {
                app.Act(() =>
                {
                    app.Session.SetTraining(vm.ToPlan());
                    subidas = app.Session.ApplyTraining();
                });
            }
            finally
            {
                manterRascunho = false; // um Act que falhou não deixa rascunho velho para a próxima visita
            }
            if (subidas == null) return;
            app.Toast(ScreenTexts.TrainingConfirmed);
            string aviso = ScreenTexts.LevelUps(app.Session, subidas);
            if (aviso != "") app.Toast(aviso, false, true);
        }

        // Reconstrói a lista a partir do rascunho (barato: um elenco tem poucas dezenas de jogadores).
        void Desenhar()
        {
            vagas.text = ScreenTexts.TrainingSlots(vm);
            motivo.text = vm.Note ?? "";
            dica.text = ScreenTexts.TrainingHint(vm);
            UiKit.SetShown(motivo, vm.Note != null);
            UiKit.SetShown(dica, vm.Note == null);
            barrasVagas.Clear();
            for (int i = 0; i < vm.Slots; i++)
            {
                var barra = new VisualElement();
                barra.AddToClassList("barra-vaga");
                barra.EnableInClassList("barra-vaga--ocupada", i < vm.Assignments.Count);
                barrasVagas.Add(barra);
            }
            automatico.SetEnabled(vm.CanConfirm);
            confirmar.SetEnabled(vm.CanConfirm);

            lista.Clear();
            foreach (var row in vm.Rows)
            {
                bool escolhido = vm.Assignments.TryGetValue(row.Id, out var foco);
                // A célula dá o espaço entre os cartões da grade.
                var celula = new VisualElement();
                celula.AddToClassList("celula-treino");
                var linha = new VisualElement { name = "linha-" + row.Id };
                linha.AddToClassList("linha-treino");
                if (escolhido) linha.AddToClassList("linha-treino--escolhida");

                // Clicar em qualquer ponto do cartão liga e desliga o jogador; os quadrados tratam o próprio clique (foco).
                linha.RegisterCallback<ClickEvent>(e =>
                {
                    if (e.target is Button) return;
                    vm.Toggle(row.Id);
                    Desenhar();
                });

                var topo = new VisualElement();
                topo.AddToClassList("treino__topo");
                topo.Add(UiKit.PaintPosition(UiKit.NewLabel(row.PositionShort, "pos-fundo"), row.PositionShort));
                topo.Add(UiKit.Named(UiKit.NewLabel(row.Name, "treino__nome"), "nome"));
                topo.Add(UiKit.NewLabel(ScreenTexts.LevelShort(row.Level), "treino__nivel"));
                linha.Add(topo);

                var xp = new MeterBar { name = "xp" };
                xp.SetFractions(row.XpProgress, row.XpForecast);
                linha.Add(Medida("XP", xp, ""));
                var fadiga = new MeterBar { name = "fadiga" };
                fadiga.AddToClassList("medidor--fadiga");
                fadiga.SetFractions((float)row.Fatigue / Player.MaxMeter, (float)row.FatigueForecast / Player.MaxMeter);
                var medidaFadiga = Medida("Fadiga", fadiga, ScreenTexts.FatigueForecast(row));
                medidaFadiga.EnableInClassList("fadiga--media", row.Fatigue >= FadigaMedia && row.Fatigue < FadigaAlta);
                medidaFadiga.EnableInClassList("fadiga--alta", row.Fatigue >= FadigaAlta);
                linha.Add(medidaFadiga);

                var focos = new VisualElement();
                focos.AddToClassList("treino__focos");
                linha.Add(focos);
                foreach (var attr in row.Options)
                {
                    var atual = attr;
                    bool ativo = escolhido && foco == attr;
                    var chip = new Button { name = "foco-" + attr, text = "" };
                    chip.AddToClassList("chip");
                    chip.AddToClassList("chip--atributo");
                    chip.Add(UiKit.NewLabel(Texts.AttrShort(attr), "chip__sigla"));
                    chip.Add(UiKit.NewLabel(row.Values[attr].ToString(), "chip__valor"));
                    foreach (var filho in chip.Children()) filho.pickingMode = PickingMode.Ignore;
                    if (ativo) chip.AddToClassList("chip--ativo");
                    // Sem vaga: só desliga quem não está no treino (o motivo aparece no topo).
                    chip.SetEnabled(vm.CanToggle(row.Id, attr));
                    UiKit.OnClick(chip, () =>
                    {
                        // Clicar no foco já escolhido tira o jogador do treino.
                        if (ativo) vm.Remove(row.Id);
                        else vm.Assign(row.Id, atual);
                        Desenhar();
                    });
                    focos.Add(chip);
                }
                celula.Add(linha);
                lista.Add(celula);
            }
        }

        // Uma linha do cartão: nome da medida, barra e o número ("" = sem número).
        static VisualElement Medida(string rotulo, MeterBar barra, string valor)
        {
            var linha = new VisualElement();
            linha.AddToClassList("treino__medida");
            linha.Add(UiKit.NewLabel(rotulo, "treino__rotulo"));
            linha.Add(barra);
            linha.Add(UiKit.NewLabel(valor, "treino__valor"));
            return linha;
        }
    }
}
