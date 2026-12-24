using System;
using System.Collections.Generic;
using Game.Core;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // O topo das telas da semana: time, Configurações, próxima partida, "Jogar partida" e um bloco por tela.
    // Quem decide quando ele aparece é o GameApp (AppFlow.ShowsMenu); aqui só se desenha e se avisa o clique.
    public class TopMenu : VisualElement
    {
        class Block
        {
            public ScreenId Id;
            public Button Button;
            public MenuIcon Icon;
            public Label Badge;
        }

        readonly List<Block> blocks = new List<Block>();
        readonly Label team, round, blocked;
        readonly Button play;

        public TopMenu(Action<ScreenId> onGo, Action onPlay, Action onSettings)
        {
            name = "topo";
            AddToClassList("topo");

            var linha = new VisualElement();
            linha.AddToClassList("topo__linha");
            Add(linha);
            linha.Add(new ShieldIcon());
            team = UiKit.Named(UiKit.NewLabel("", "topo__time"), "nome-time");
            linha.Add(team);
            var configuracoes = new Button { name = "menu-configuracoes", text = ScreenTexts.Settings };
            configuracoes.AddToClassList("topo__configuracoes");
            UiKit.OnClick(configuracoes, onSettings);
            linha.Add(configuracoes);

            var partida = new VisualElement();
            partida.AddToClassList("topo__partida");
            round = UiKit.Named(UiKit.NewLabel("", "topo__rodada"), "rodada");
            blocked = UiKit.Named(UiKit.NewLabel("", "topo__motivo"), "motivo-bloqueio");
            partida.Add(round);
            partida.Add(blocked);
            linha.Add(partida);

            play = new Button { name = "jogar", text = ScreenTexts.PlayMatch };
            play.AddToClassList("topo__jogar");
            UiKit.OnClick(play, onPlay);
            linha.Add(play);

            var menu = new VisualElement();
            menu.AddToClassList("topo__menu");
            Add(menu);
            void Bloco(ScreenId id, string nome, string texto, MenuIcon.Kind icone)
            {
                var b = new Block { Id = id, Button = new Button { name = nome }, Icon = new MenuIcon(icone) };
                b.Button.AddToClassList("bloco");
                b.Button.Add(b.Icon);
                b.Button.Add(UiKit.NewLabel(texto, "bloco__texto"));
                b.Badge = UiKit.Named(UiKit.NewLabel("", "bloco__contagem"), "contagem");
                b.Button.Add(b.Badge);
                foreach (var filho in b.Button.Children()) filho.pickingMode = PickingMode.Ignore;
                UiKit.OnClick(b.Button, () => onGo(id));
                menu.Add(b.Button);
                blocks.Add(b);
            }
            Bloco(ScreenId.Semana, "menu-semana", "Semana", MenuIcon.Kind.Semana);
            Bloco(ScreenId.Evento, "menu-eventos", "Eventos", MenuIcon.Kind.Eventos);
            Bloco(ScreenId.Treino, "menu-treino", "Treino", MenuIcon.Kind.Treino);
            Bloco(ScreenId.Escalacao, "menu-escalacao", "Escalação", MenuIcon.Kind.Escalacao);
            Bloco(ScreenId.Elenco, "menu-elenco", "Elenco", MenuIcon.Kind.Elenco);
            Bloco(ScreenId.Tecnico, "menu-tecnico", "Técnico", MenuIcon.Kind.Tecnico);
            Bloco(ScreenId.Tabela, "menu-tabela", "Tabela", MenuIcon.Kind.Tabela);
        }

        public void Refresh(GameSession session, ScreenId current)
        {
            var vm = WeekHubViewModel.From(session);
            team.text = vm.TeamName;
            round.text = ScreenTexts.NextMatch(vm);
            // Só dá para jogar com a semana pronta; senão o motivo aparece ao lado do botão.
            play.SetEnabled(vm.CanPlay);
            blocked.text = vm.PlayBlockedReason ?? "";
            UiKit.SetShown(blocked, !vm.CanPlay);

            var active = AppFlow.MenuBlock(current);
            foreach (var b in blocks)
            {
                b.Button.EnableInClassList("bloco--ativo", b.Id == active);
                b.Icon.MarkDirtyRepaint(); // o ícone usa a cor do texto, que muda com o bloco ativo
                int count = vm.CountFor(b.Id);
                b.Badge.text = count > 0 ? count.ToString() : "";
                UiKit.SetShown(b.Badge, count > 0);
            }
        }
    }
}
