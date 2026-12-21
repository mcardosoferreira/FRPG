using System.Collections.Generic;
using Game.Core;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Treino da semana: um foco por jogador (só atributos da posição), limitado pelas vagas.
    // As escolhas ficam no rascunho do view model; "Confirmar treino" aplica no Core.
    public class TreinoScreen : IScreen
    {
        GameApp app;
        TrainingViewModel vm;
        // Depois de um Act (confirmar) o Refresh mantém o rascunho; ao entrar na tela, começa um novo.
        bool manterRascunho;
        Label vagas, motivo;
        Button automatico, confirmar;
        ScrollView lista;

        public ScreenId Id => ScreenId.Treino;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            vagas = root.Q<Label>("vagas");
            motivo = root.Q<Label>("motivo");
            automatico = root.Q<Button>("automatico");
            confirmar = root.Q<Button>("confirmar");
            lista = root.Q<ScrollView>("lista-treino");

            UiKit.OnClick(root.Q<Button>("voltar"), () => app.Back());
            UiKit.OnClick(automatico, () =>
            {
                vm.Auto();
                Desenhar();
            });
            UiKit.OnClick(confirmar, Confirmar);
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            if (!manterRascunho || vm == null) vm = new TrainingViewModel(app.Session);
            manterRascunho = false;
            Desenhar();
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
            automatico.SetEnabled(vm.CanConfirm);
            confirmar.SetEnabled(vm.CanConfirm);

            lista.Clear();
            foreach (var row in vm.Rows)
            {
                bool escolhido = vm.Assignments.TryGetValue(row.Id, out var foco);
                var linha = new VisualElement { name = "linha-" + row.Id };
                linha.AddToClassList("linha-treino");
                if (escolhido) linha.AddToClassList("linha-treino--escolhida");

                linha.Add(UiKit.NewLabel(row.PositionShort, "col-pos", "fonte-rotulo"));
                linha.Add(UiKit.NewLabel(row.Name, "col-nome"));
                linha.Add(UiKit.NewLabel(row.Level.ToString(), "col-num", "fonte-rotulo"));
                var fadiga = new MeterBar();
                fadiga.AddToClassList("col-barra");
                fadiga.Set(row.Fatigue, Player.MaxMeter);
                linha.Add(fadiga);

                foreach (var attr in row.Options)
                {
                    var atual = attr;
                    bool ativo = escolhido && foco == attr;
                    var chip = new Button { name = "foco-" + attr, text = Texts.AttrShort(attr) };
                    chip.AddToClassList("chip");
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
                    linha.Add(chip);
                }
                lista.Add(linha);
            }
        }
    }
}
