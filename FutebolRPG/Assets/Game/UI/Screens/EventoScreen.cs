using System.Collections.Generic;
using Game.Core;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Eventos da semana, um de cada vez (sempre o primeiro da fila, porque resolver tira da fila).
    // Depois de escolher, a tela mostra o resumo do que mudou e um "Continuar" que vai para o
    // próximo evento ou volta ao hub.
    public class EventoScreen : IScreen
    {
        GameApp app;
        Label titulo, texto, jogador, restantes, motivoVazio;
        VisualElement painelEvento, escolhas, painelResultado, linhasResultado;

        // Resumo da escolha que acabou de ser resolvida. O Refresh que o Act dispara mostra e esvazia.
        List<string> resumoPendente;

        public ScreenId Id => ScreenId.Evento;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            titulo = root.Q<Label>("titulo");
            texto = root.Q<Label>("texto");
            jogador = root.Q<Label>("jogador");
            restantes = root.Q<Label>("restantes");
            motivoVazio = root.Q<Label>("motivo-vazio");
            painelEvento = root.Q("painel-evento");
            escolhas = root.Q("escolhas");
            painelResultado = root.Q("painel-resultado");
            linhasResultado = root.Q("linhas-resultado");

            UiKit.OnClick(root.Q<Button>("voltar"), () => app.Back());
            UiKit.OnClick(root.Q<Button>("continuar"), Continuar);
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            int pendentes = app.Session.State.PendingEvents.Count;
            restantes.text = pendentes > 0 ? ScreenTexts.EventsLeft(pendentes) : "";

            if (resumoPendente != null)
            {
                MostrarResultado(resumoPendente);
                resumoPendente = null;
                return;
            }

            UiKit.SetShown(painelResultado, false);
            var vm = EventViewModel.From(app.Session, 0);
            UiKit.SetShown(painelEvento, vm != null);
            motivoVazio.text = vm == null ? ScreenTexts.NoEvents : "";
            if (vm == null) return;

            titulo.text = vm.Title;
            texto.text = vm.Text;
            jogador.text = vm.SubjectName == null ? "" : ScreenTexts.EventSubject(vm.SubjectName);
            UiKit.SetShown(jogador, vm.SubjectName != null);

            escolhas.Clear();
            for (int i = 0; i < vm.Choices.Count; i++)
            {
                int escolha = i;
                var botao = new Button { name = "escolha-" + i, text = vm.Choices[i] };
                botao.AddToClassList("botao");
                botao.AddToClassList("escolha");
                UiKit.OnClick(botao, () => Escolher(vm, escolha));
                escolhas.Add(botao);
            }
        }

        // Resolve o evento. O resumo é montado ANTES (depois de resolver o evento sai da fila).
        void Escolher(EventViewModel vm, int escolha)
        {
            var resumo = vm.OutcomeOf(escolha);
            List<LevelUp> subidas = null;
            app.Act(() =>
            {
                subidas = app.Session.ResolveEvent(0, escolha);
                // Só chega aqui se o Core aceitou: o Act então atualiza a tela já com o resumo.
                resumoPendente = resumo;
            });
            if (subidas == null) return;
            string aviso = ScreenTexts.LevelUps(app.Session, subidas);
            if (aviso != "") app.Toast(aviso, false, true);
        }

        void MostrarResultado(List<string> linhas)
        {
            UiKit.SetShown(painelEvento, false);
            motivoVazio.text = "";
            UiKit.SetShown(painelResultado, true);
            linhasResultado.Clear();
            foreach (var linha in linhas)
                linhasResultado.Add(UiKit.NewLabel(linha, "linha-resultado", "fonte-rotulo"));
        }

        // Próximo evento, se ainda houver; senão volta ao hub.
        void Continuar()
        {
            if (app.Session.State.PendingEvents.Count > 0) Refresh(app, null);
            else app.Back();
        }
    }
}
