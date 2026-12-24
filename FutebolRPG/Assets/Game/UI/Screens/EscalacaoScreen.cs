using System;
using System.Collections.Generic;
using System.Linq;
using Game.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Escalação: a tática (campo e banco de reservas) à esquerda e o elenco completo à direita.
    // Um jogador muda de lugar de três jeitos: clicar nele e depois no destino, arrastar até o destino,
    // ou pelo menu que abre ao clicar na posição dele na lista. Destino ocupado = os dois trocam.
    // Tudo fica num rascunho (LineupViewModel); só "Confirmar escalação" mexe na sessão, via Act.
    public class EscalacaoScreen : IScreen, IHasSubPanel, IHasDraft
    {
        // Quanto o mouse precisa andar (px) com o botão apertado para virar arraste em vez de clique.
        const float DistanciaDeArraste = 8f;
        // Largura mínima de uma coluna de número (min-width de .col-valor no Theme.uss).
        const float MinimoValor = 32f;
        // O mesmo para idade e nível (.col-idade), que têm título mais comprido.
        const float MinimoIdade = 46f;

        GameApp app;
        LineupViewModel vm;
        // Depois de um Act (confirmar) o Refresh mantém o rascunho; ao entrar na tela, começa um novo.
        bool manterRascunho;
        // Jogador escolhido para mover (null = nenhum) e jogador com o menu de posição aberto (null = fechado).
        string escolhido, menuDe;
        // Acabou de soltar um arraste: o clique que o mouse gera ao soltar não conta.
        bool acabouDeArrastar;

        PitchElement campo;
        VisualElement raiz, titulosElenco, formacoes, painelEscolha, banco;
        ScrollView listaEscolha, elenco;
        Label tituloEscolha, tituloBanco, dica, avisos, motivo, escalacaoAdversario, fantasma, nomeCompleto;
        Button automatico, confirmar;
        readonly List<Button> cadeiras = new List<Button>();

        public ScreenId Id => ScreenId.Escalacao;

        // O Esc fecha o menu de posição antes de sair da tela.
        public bool SubPanelOpen => menuDe != null;
        public void CloseSubPanel()
        {
            menuDe = null;
            Desenhar();
        }

        public bool HasUnsavedChanges => vm != null && vm.HasChanges;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            raiz = uxml.Instantiate();
            formacoes = raiz.Q("formacoes");
            painelEscolha = raiz.Q("painel-escolha");
            listaEscolha = raiz.Q<ScrollView>("lista-escolha");
            elenco = raiz.Q<ScrollView>("elenco");
            banco = raiz.Q("banco");
            tituloEscolha = raiz.Q<Label>("titulo-escolha");
            tituloBanco = raiz.Q<Label>("titulo-banco");
            dica = raiz.Q<Label>("dica");
            avisos = raiz.Q<Label>("avisos");
            motivo = raiz.Q<Label>("motivo");
            escalacaoAdversario = raiz.Q<Label>("escalacao-adversario");
            automatico = raiz.Q<Button>("automatico");
            confirmar = raiz.Q<Button>("confirmar");

            campo = new PitchElement { Upright = true };
            campo.AddToClassList("campo--escalacao");
            campo.SlotClicked += i => ClicarNoLugar(Place.Slot(i));
            raiz.Q("campo").Add(campo);
            titulosElenco = raiz.Q("titulos-elenco");
            CriarCabecalho(titulosElenco);
            // O viewport (e não a lista) também muda quando a barra de rolagem aparece.
            elenco.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => AjustarColunas());

            // Nome que acompanha o mouse durante o arraste.
            fantasma = UiKit.NewLabel("", "fantasma");
            fantasma.pickingMode = PickingMode.Ignore;
            UiKit.SetShown(fantasma, false);
            raiz.Add(fantasma);

            // Nome inteiro, ao passar o mouse num nome cortado da lista.
            nomeCompleto = UiKit.Named(UiKit.NewLabel("", "nome-completo"), "nome-completo");
            nomeCompleto.pickingMode = PickingMode.Ignore;
            UiKit.SetShown(nomeCompleto, false);
            raiz.Add(nomeCompleto);

            UiKit.OnClick(automatico, () => Mudar(() => vm.Auto()));
            UiKit.OnClick(confirmar, PedirConfirmacao);
            return raiz;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            if (!manterRascunho || vm == null) vm = new LineupViewModel(app.Session);
            manterRascunho = false;
            escolhido = null;
            menuDe = null;
            Desenhar();
        }

        // Com vaga livre no banco, pergunta antes (cancelar mantém o rascunho).
        void PedirConfirmacao()
        {
            if (vm.OpenBenchSeats > 0) app.Confirm(ScreenTexts.LineupOpenBench(vm), Confirmar);
            else Confirmar();
        }

        void Confirmar()
        {
            bool feito = false;
            manterRascunho = true; // se o Core recusar, o rascunho não se perde (voltado a false no finally)
            try
            {
                app.Act(() =>
                {
                    app.Session.SetLineup(vm.FormationId, vm.ToIds(), vm.ToBenchIds());
                    feito = true;
                });
            }
            finally
            {
                manterRascunho = false;
            }
            if (feito) app.Toast(ScreenTexts.LineupConfirmed);
        }

        // ---------- Escolher e mover ----------

        // Muda o rascunho, solta a escolha, fecha o menu e redesenha.
        void Mudar(Action mudanca)
        {
            mudanca();
            escolhido = null;
            menuDe = null;
            Desenhar();
        }

        // Clicar no nome escolhe o jogador; clicar de novo solta.
        void Escolher(string playerId)
        {
            escolhido = escolhido == playerId ? null : playerId;
            menuDe = null;
            Desenhar();
        }

        // Clicar num lugar da tática: com alguém escolhido, ele vai para lá; sem ninguém, escolhe quem está ali.
        void ClicarNoLugar(Place lugar)
        {
            if (acabouDeArrastar) return;
            string ali = vm.PlayerAt(lugar);
            if (escolhido != null && ali != escolhido) Mudar(() => vm.Move(escolhido, lugar));
            else if (ali != null) Escolher(ali);
        }

        // Deixa arrastar o jogador a partir deste elemento e soltar numa vaga do campo ou do banco,
        // ou em cima de outro jogador da lista (os dois trocam de lugar).
        void PermitirArrastar(VisualElement fonte, string playerId, string nome)
        {
            if (playerId == null || vm.Frozen) return;
            int ponteiro = -1;
            bool arrastando = false;
            Vector2 inicio = Vector2.zero;

            fonte.RegisterCallback<PointerDownEvent>(e =>
            {
                // O botão de posição, dentro da linha, só abre o menu.
                if (e.button != 0 || (e.target is Button && e.target != fonte)) return;
                ponteiro = e.pointerId;
                inicio = e.position;
                arrastando = false;
                fonte.CapturePointer(ponteiro);
            });
            fonte.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != ponteiro) return;
                Vector2 agora = e.position;
                if (!arrastando && (agora - inicio).magnitude < DistanciaDeArraste) return;
                arrastando = true;
                fantasma.text = nome;
                UiKit.SetShown(fantasma, true);
                Vector2 local = raiz.WorldToLocal(agora);
                fantasma.style.left = local.x + 12;
                fantasma.style.top = local.y + 12;
                MarcarAlvo(LinhaEm(agora, playerId));
            });
            fonte.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != ponteiro) return;
                bool soltou = arrastando;
                Terminar();
                if (!soltou) return;
                acabouDeArrastar = true;
                raiz.schedule.Execute(() => acabouDeArrastar = false);
                var destino = LugarEm(e.position);
                string outro = LinhaEm(e.position, playerId)?.userData as string;
                if (destino.HasValue) Mudar(() => vm.Move(playerId, destino.Value));
                else if (outro != null) Mudar(() => vm.Swap(playerId, outro));
            });
            fonte.RegisterCallback<PointerCaptureOutEvent>(_ => Terminar());

            void Terminar()
            {
                int p = ponteiro;
                ponteiro = -1;
                arrastando = false;
                UiKit.SetShown(fantasma, false);
                MarcarAlvo(null);
                if (p >= 0 && fonte.HasPointerCapture(p)) fonte.ReleasePointer(p);
            }
        }

        // A linha de outro jogador da lista neste ponto da tela. null = nenhuma (só vale a parte visível da lista).
        VisualElement LinhaEm(Vector2 ponto, string arrastado)
            => !elenco.contentViewport.worldBound.Contains(ponto) ? null
             : elenco.Children().FirstOrDefault(l => l.worldBound.Contains(ponto) && (string)l.userData != arrastado);

        // Destaca a linha com quem o jogador arrastado vai trocar.
        void MarcarAlvo(VisualElement alvo)
        {
            foreach (var linha in elenco.Children()) linha.EnableInClassList("linha-elenco--alvo", linha == alvo);
        }

        // Que vaga (do campo ou do banco) está neste ponto da tela. null = nenhuma.
        Place? LugarEm(Vector2 ponto)
        {
            for (int i = 0; i < campo.SlotButtons.Count; i++)
                if (campo.SlotButtons[i].worldBound.Contains(ponto)) return Place.Slot(i);
            for (int i = 0; i < cadeiras.Count; i++)
                if (cadeiras[i].worldBound.Contains(ponto)) return Place.Bench(i);
            return null;
        }

        // ---------- Desenho ----------

        // Reconstrói tudo a partir do rascunho (poucos elementos). Os valores vêm do view model,
        // que lê da sessão a cada chamada.
        void Desenhar()
        {
            DesenharFormacoes();
            DesenharCampo();
            DesenharBanco();
            DesenharElenco();
            DesenharMenu();

            dica.text = ScreenTexts.LineupHint(vm.RowOf(escolhido));
            avisos.text = string.Join(" · ", vm.Warnings());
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
                var chip = new Button { name = "formacao-" + id, text = f.Name };
                chip.AddToClassList("chip");
                if (id == vm.FormationId) chip.AddToClassList("chip--ativo");
                chip.SetEnabled(!vm.Frozen);
                UiKit.OnClick(chip, () => Mudar(() => vm.SetFormation(id)));
                formacoes.Add(chip);
            }
        }

        void DesenharCampo()
        {
            campo.SetSlots(vm.Slots.Select(s => (s.X, s.Y, ScreenTexts.PitchSlot(vm, s))).ToList());
            for (int i = 0; i < campo.SlotButtons.Count; i++)
                Preparar(campo.SlotButtons[i], vm.RowOf(vm.Slots[i].PlayerId));
        }

        void DesenharBanco()
        {
            tituloBanco.text = ScreenTexts.BenchTitle(vm);
            banco.Clear();
            cadeiras.Clear();
            for (int i = 0; i < vm.BenchSeats.Count; i++)
            {
                var lugar = Place.Bench(i);
                var row = vm.RowOf(vm.BenchSeats[i]);
                var cadeira = new Button { name = "banco-" + i, text = ScreenTexts.BenchSeat(row) };
                cadeira.AddToClassList("slot-campo");
                cadeira.AddToClassList("slot-banco");
                UiKit.OnClick(cadeira, () => ClicarNoLugar(lugar));
                Preparar(cadeira, row);
                banco.Add(cadeira);
                cadeiras.Add(cadeira);
            }
        }

        // O que vagas do campo e do banco têm em comum: o cartão (posição, nome, nível, atributos e fadiga),
        // a marca vermelha de fora de posição, o destaque do escolhido e o arraste.
        void Preparar(Button lugar, LineupViewModel.PlayerRow row)
        {
            lugar.clickable = null; // o clique vem do ClickEvent; o Clickable prenderia o mouse e impediria o arraste
            lugar.SetEnabled(!vm.Frozen);
            if (row == null) return;
            lugar.EnableInClassList("slot-campo--escolhido", row.Id == escolhido);
            lugar.text = "";
            lugar.Add(Cartao(row));
            if (row.Penalty > 0)
            {
                var marca = UiKit.Named(UiKit.NewLabel("!", "marca-fora"), "fora-de-posicao");
                marca.pickingMode = PickingMode.Ignore;
                lugar.Add(marca);
                lugar.BringToFront(); // a marca passa da borda: não pode ficar atrás do cartão vizinho
            }
            PermitirArrastar(lugar, row.Id, row.Name);
        }

        // O mouse passa direto por tudo aqui dentro: quem recebe clique e arraste é o botão da vaga.
        VisualElement Cartao(LineupViewModel.PlayerRow row)
        {
            bool noCampo = row.Place.Kind == PlaceKind.Slot;
            var cartao = Caixa("cartao");
            var rosto = UiKit.Named(Caixa("rosto"), "rosto");
            rosto.AddToClassList("rosto--" + row.FaceId);
            string sigla = noCampo ? row.PlaceText : row.PositionShort;
            var posicao = UiKit.PaintPosition(UiKit.NewLabel(sigla, "pos-fundo", "cartao__posicao"), sigla);
            var nome = UiKit.Named(UiKit.NewLabel(ScreenTexts.CardName(row), "cartao__nome"), "nome-cartao");
            var nivel = UiKit.Named(UiKit.NewLabel(ScreenTexts.CardLevel(row), "cartao__nivel"), "nivel-cartao");

            // No campo a imagem divide o topo com o nome, e o nível fica logo abaixo dele.
            // No banco o cartão é baixo e largo: a imagem ocupa o lado esquerdo inteiro.
            var corpo = cartao;
            var topo = Caixa("cartao__topo");
            if (noCampo)
            {
                var textos = Caixa("cartao__textos");
                var linha = Caixa("cartao__linha");
                linha.Add(nivel);
                linha.Add(posicao);
                textos.Add(nome);
                textos.Add(linha);
                topo.Add(rosto);
                topo.Add(textos);
            }
            else
            {
                cartao.AddToClassList("cartao--banco");
                corpo = Caixa("cartao__corpo");
                cartao.Add(rosto);
                cartao.Add(corpo);
                topo.Add(nivel);
                topo.Add(nome);
                topo.Add(posicao);
            }
            corpo.Add(topo);

            var atributos = Caixa("cartao__atributos");
            foreach (var (attr, valor) in vm.CardAttrs(row))
            {
                var coluna = Caixa("cartao__atributo");
                coluna.Add(UiKit.NewLabel(Game.Presentation.Texts.AttrShort(attr), "cartao__sigla"));
                coluna.Add(UiKit.NewLabel(valor.ToString(), "cartao__valor"));
                atributos.Add(coluna);
            }
            corpo.Add(atributos);

            var barra = FadigaComValor(row);
            barra.AddToClassList("cartao__fadiga");
            corpo.Add(barra);
            cartao.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            return cartao;
        }

        static VisualElement Caixa(string classe)
        {
            var caixa = new VisualElement();
            caixa.AddToClassList(classe);
            return caixa;
        }

        // A barra de fadiga com o número dentro.
        static MeterBar FadigaComValor(LineupViewModel.PlayerRow row)
        {
            var barra = Fadiga(row, "medidor--com-valor");
            barra.Add(UiKit.Named(UiKit.NewLabel(row.Fatigue.ToString(), "fonte-rotulo", "medidor__valor"), "fadiga-valor"));
            return barra;
        }

        static MeterBar Fadiga(LineupViewModel.PlayerRow row, string classe)
        {
            var barra = UiKit.Named(new MeterBar(), "fadiga");
            barra.AddToClassList(classe);
            barra.EnableInClassList("medidor--cansado", row.IsTired);
            barra.pickingMode = PickingMode.Ignore;
            barra.Set(row.Fatigue, Game.Core.Player.MaxMeter);
            return barra;
        }

        static void CriarCabecalho(VisualElement linha)
        {
            void Titulo(string texto, string classe) => linha.Add(UiKit.NewLabel(texto, "rotulo", classe));
            Titulo("Escalado", "col-lugar");
            Titulo("Orig.", "col-origem");
            Titulo("Nome", "col-jogador");
            linha.Add(UiKit.NewLabel("Idade", "rotulo", "col-valor", "col-idade"));
            linha.Add(UiKit.NewLabel("Nível", "rotulo", "col-valor", "col-idade"));
            Titulo("Fadiga", "col-fadiga");
            foreach (var a in LineupViewModel.AllAttrs) linha.Add(UiKit.NewLabel(Game.Presentation.Texts.AttrShort(a), "rotulo", "col-valor", "atributo"));
        }

        // Em janela muito estreita, esconde os últimos atributos que não cabem na linha
        // (cortar um número ao meio mostraria outro valor).
        void AjustarColunas()
        {
            const float Fixas = 16 + 100 + 58 + 240 + 2 * MinimoIdade + 76; // as larguras mínimas do Theme.uss
            float largura = elenco.contentViewport.layout.width;
            if (float.IsNaN(largura) || largura <= 0) return;
            int cabem = Mathf.Clamp(Mathf.FloorToInt((largura - Fixas) / MinimoValor), 0, LineupViewModel.AllAttrs.Count);
            Ajustar(titulosElenco);
            foreach (var linha in elenco.Children()) Ajustar(linha);

            void Ajustar(VisualElement linha)
            {
                var atributos = linha.Query(className: "atributo").ToList();
                for (int i = 0; i < atributos.Count; i++) UiKit.SetShown(atributos[i], i < cabem);
            }
        }

        // Nome cortado ("...") mostra o nome inteiro por cima enquanto o mouse está nele.
        void MostrarNomeInteiro(Label nome)
        {
            nome.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (!nome.isElided) return;
                Vector2 canto = raiz.WorldToLocal(nome.worldBound.position);
                nomeCompleto.text = nome.text;
                nomeCompleto.style.left = canto.x - 8;
                nomeCompleto.style.top = canto.y - 6;
                UiKit.SetShown(nomeCompleto, true);
            });
            nome.RegisterCallback<PointerLeaveEvent>(_ => UiKit.SetShown(nomeCompleto, false));
        }

        void DesenharElenco()
        {
            UiKit.SetShown(nomeCompleto, false);
            elenco.Clear();
            foreach (var row in vm.SquadRows())
            {
                string id = row.Id;
                var linha = UiKit.Named(new VisualElement(), "linha-" + id);
                linha.userData = id;
                linha.AddToClassList("linha-elenco");
                linha.AddToClassList(row.Place.Kind == PlaceKind.Slot ? "linha-elenco--titular"
                                   : row.Place.Kind == PlaceKind.Bench ? "linha-elenco--banco" : "linha-elenco--fora");
                linha.EnableInClassList("linha-elenco--escolhida", id == escolhido);

                var posicao = new Button { name = "posicao", text = row.PlaceText };
                posicao.AddToClassList("chip");
                posicao.AddToClassList("col-lugar");
                posicao.EnableInClassList("chip--fora", row.Penalty > 0);
                UiKit.PaintPosition(posicao, row.PlaceText); // "Banco" e "Fora" ficam sem cor
                posicao.SetEnabled(!vm.Frozen);
                UiKit.OnClick(posicao, () =>
                {
                    menuDe = menuDe == id ? null : id;
                    escolhido = null;
                    Desenhar();
                });
                linha.Add(posicao);

                linha.Add(UiKit.PaintPosition(UiKit.NewLabel(row.PositionShort, "col-origem"), row.PositionShort));
                var nome = UiKit.Named(UiKit.NewLabel(row.Name, "col-jogador"), "nome");
                MostrarNomeInteiro(nome);
                linha.Add(nome);
                linha.Add(UiKit.Named(UiKit.NewLabel(row.Age.ToString(), "fonte-rotulo", "col-valor", "col-idade"), "idade"));
                linha.Add(UiKit.Named(UiKit.NewLabel(row.Level.ToString(), "fonte-rotulo", "col-valor", "col-idade"), "nivel"));
                var fadiga = new VisualElement();
                fadiga.AddToClassList("col-fadiga");
                fadiga.Add(FadigaComValor(row));
                linha.Add(fadiga);
                foreach (int v in row.Values) linha.Add(UiKit.NewLabel(v.ToString(), "fonte-rotulo", "col-valor", "atributo"));

                linha.RegisterCallback<ClickEvent>(e =>
                {
                    if (e.target is Button || vm.Frozen || acabouDeArrastar) return;
                    Escolher(id);
                });
                PermitirArrastar(linha, id, row.Name);
                elenco.Add(linha);
            }
            AjustarColunas();
        }

        // Menu de posição do jogador: as vagas da formação, o banco e fora da lista.
        void DesenharMenu()
        {
            UiKit.SetShown(painelEscolha, menuDe != null);
            listaEscolha.Clear();
            if (menuDe == null) return;

            string id = menuDe;
            tituloEscolha.text = ScreenTexts.ChoosePlace(vm.RowOf(id));
            var opcoes = vm.PlaceOptions(id);
            for (int i = 0; i < opcoes.Count; i++)
            {
                var o = opcoes[i];
                var botao = Opcao("opcao-" + i, o.Text, () => vm.Move(id, o.Place));
                botao.SetEnabled(o.Enabled);
                if (o.Penalty > 0) botao.AddToClassList("linha-jogador--fora");
                if (o.IsCurrent) botao.AddToClassList("linha-jogador--atual");
                listaEscolha.Add(botao);
            }
            listaEscolha.Add(Opcao("fechar-escolha", ScreenTexts.CloseList, () => { }));
        }

        // Uma linha clicável do menu: faz a mudança, fecha o menu e redesenha.
        Button Opcao(string nome, string texto, Action mudar)
        {
            var botao = new Button { name = nome, text = texto };
            botao.AddToClassList("linha-jogador");
            UiKit.OnClick(botao, () => Mudar(mudar));
            return botao;
        }
    }
}
