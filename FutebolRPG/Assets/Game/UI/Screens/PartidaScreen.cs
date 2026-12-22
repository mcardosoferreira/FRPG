using System.Collections.Generic;
using Game.Core;
using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // A partida: placar, campo 2D com a bola, relato lance a lance e o painel de PA nas pausas.
    //
    // Como anda:
    // 1. O MatchPlayer calcula de uma vez tudo até a próxima pausa (Next) e a tela põe numa fila.
    // 2. Um relógio do UI Toolkit (schedule) mostra uma linha da fila a cada UiSettings.LanceDelaySeconds
    //    (ou FastLanceDelaySeconds com "Rápido"). "Pular até a próxima decisão" esvazia a fila na hora.
    // 3. Com a fila vazia: se é a vez do usuário, abre o painel de PA; se o jogo acabou, mostra "Ver pós-jogo".
    // 4. "Continuar" fecha a pausa e volta ao passo 1.
    //
    // Esc não sai daqui (AppFlow.CanGoBack). Durante a partida nada é salvo: se o jogo fechar,
    // o save continua o de antes dela.
    public class PartidaScreen : IScreen, IHasSubPanel
    {
        GameApp app;
        MatchPlayer mp;
        GameSession dono; // a sessão desta partida (outra sessão = outra partida)
        NewMatchRequest pedidoAtendido; // o último pedido do hub que já virou partida
        string semanaAntes; // a sessão salva logo antes da partida, para desfazer se der erro

        readonly Queue<MatchLogEntry> fila = new Queue<MatchLogEntry>();
        RevealedScore placarMostrado = new RevealedScore();
        bool rapido;
        IVisualElementScheduledItem relogio;

        // Substituição em andamento: a ordem e quem foi escolhido para sair e entrar.
        string ordemTroca, sai, entra;

        VisualElement raiz, painelDecisao, ordens, painelTroca;
        Label placar, minuto, tituloDecisao, pa, resultadoOrdem;
        ScrollView relato, listaSai, listaEntra;
        Button botaoRapido, pular, verPosJogo, confirmarTroca;
        PitchElement campo;

        public ScreenId Id => ScreenId.Partida;

        // Só para testes: troca o Next do MatchPlayer (ex.: para simular uma falha no andamento).
        // null = o Next normal. O teste volta para null no fim.
        internal static System.Func<MatchPlayer, MatchStep> NextOverride;

        MatchStep Proximo() => NextOverride != null ? NextOverride(mp) : mp.Next();

        public VisualElement Build(VisualTreeAsset uxml)
        {
            raiz = uxml.Instantiate();
            placar = raiz.Q<Label>("placar");
            minuto = raiz.Q<Label>("minuto");
            relato = raiz.Q<ScrollView>("relato");
            painelDecisao = raiz.Q("painel-decisao");
            tituloDecisao = raiz.Q<Label>("titulo-decisao");
            pa = raiz.Q<Label>("pa");
            ordens = raiz.Q("ordens");
            resultadoOrdem = raiz.Q<Label>("resultado-ordem");
            painelTroca = raiz.Q("painel-troca");
            listaSai = raiz.Q<ScrollView>("lista-sai");
            listaEntra = raiz.Q<ScrollView>("lista-entra");
            confirmarTroca = raiz.Q<Button>("confirmar-troca");
            botaoRapido = raiz.Q<Button>("rapido");
            pular = raiz.Q<Button>("pular");
            verPosJogo = raiz.Q<Button>("ver-pos-jogo");

            campo = new PitchElement();
            campo.AddToClassList("campo--partida");
            raiz.Q("campo").Add(campo);

            UiKit.OnClick(botaoRapido, TrocarVelocidade);
            UiKit.OnClick(pular, MostrarTudo);
            UiKit.OnClick(raiz.Q<Button>("continuar-decisao"), Continuar);
            UiKit.OnClick(confirmarTroca, ConfirmarTroca);
            UiKit.OnClick(raiz.Q<Button>("cancelar-troca"), FecharTroca);
            UiKit.OnClick(verPosJogo, VerPosJogo);
            return raiz;
        }

        // Só começa uma partida com um pedido novo do hub (NewMatchRequest). Os outros Refresh
        // (o Act de uma ordem, ou a tela mostrada de novo depois do fim, quando o pós-jogo voltar)
        // não começam outra: com a partida em andamento, ela continua como está; sem partida, é erro
        // (o GameApp mostra o aviso e fica na tela de antes).
        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            if (arg is NewMatchRequest pedido && pedido != pedidoAtendido)
            {
                pedidoAtendido = pedido;
                Comecar();
                return;
            }
            if (mp == null || dono != app.Session)
                throw new System.InvalidOperationException(ScreenTexts.NoMatchInProgress);
        }

        void Comecar()
        {
            // A semana de antes da partida, para desfazer se algo der errado no meio dela.
            semanaAntes = app.Session.Save();
            try
            {
                // Lança se a semana não estiver pronta (o hub só liga o botão quando dá para jogar).
                mp = new MatchPlayer(app.Session);
                dono = app.Session;
                Preparar();
                Receber(Proximo());
            }
            catch
            {
                // Nada fica pela metade: a tela esquece a partida e a sessão volta à semana.
                // O GameApp mostra o aviso e fica no hub; o próximo "Jogar" começa do zero.
                Esquecer();
                app.RestoreWeekBeforeMatch(semanaAntes);
                throw;
            }
        }

        // Tela limpa para uma partida nova.
        void Preparar()
        {
            PararRelogio();
            fila.Clear();
            relato.Clear();
            placarMostrado = new RevealedScore();
            AtualizarPlacar();
            campo.SetBall(BallZone.Centro, 0);
            UiKit.SetShown(painelDecisao, false);
            UiKit.SetShown(verPosJogo, false);
            botaoRapido.text = ScreenTexts.SpeedButton(rapido);
        }

        // A tela solta a partida (fim ou erro). Depois disso só um pedido novo do hub começa outra.
        void Esquecer()
        {
            PararRelogio();
            fila.Clear();
            mp = null;
            dono = null;
        }

        // Erro no meio da partida: a sessão volta à semana de antes dela (como se o jogo tivesse
        // fechado no meio da partida) e o jogador volta ao hub. O aviso do erro já foi mostrado pelo Act.
        void Desistir()
        {
            Esquecer();
            app.RestoreWeekBeforeMatch(semanaAntes);
            app.Continue();
        }

        // ---------- Relato ----------

        // Põe as linhas novas na fila e começa a mostrar. Sem linhas, vai direto para a parada.
        void Receber(MatchStep passo)
        {
            foreach (var e in passo.NewEntries) fila.Enqueue(e);
            if (fila.Count == 0)
            {
                ChegouNaParada();
                return;
            }
            pular.SetEnabled(true);
            LigarRelogio();
        }

        void LigarRelogio()
        {
            PararRelogio();
            float segundos = rapido ? app.Ui.FastLanceDelaySeconds : app.Ui.LanceDelaySeconds;
            // Pelo menos 1 ms: um intervalo 0 faria o relógio disparar sem parar.
            long ms = System.Math.Max(1L, (long)(segundos * 1000));
            relogio = raiz.schedule.Execute(MostrarProxima).StartingIn(ms).Every(ms);
        }

        void PararRelogio()
        {
            relogio?.Pause();
            relogio = null;
        }

        // Uma linha por vez. Quando a fila acaba, a tela para (pausa ou fim).
        void MostrarProxima()
        {
            if (fila.Count > 0) Mostrar(fila.Dequeue());
            if (fila.Count == 0)
            {
                PararRelogio();
                ChegouNaParada();
            }
        }

        // "Pular até a próxima decisão": mostra o que falta de uma vez.
        void MostrarTudo()
        {
            if (fila.Count == 0) return;
            PararRelogio();
            while (fila.Count > 0) Mostrar(fila.Dequeue());
            ChegouNaParada();
        }

        void Mostrar(MatchLogEntry entrada)
        {
            var linha = UiKit.NewLabel(entrada.Text, "relato-linha");
            string cor = MatchLogStyle.ClassFor(entrada, mp.UserSide);
            if (cor != "") linha.AddToClassList(cor);
            relato.Add(linha);
            // Rola até a linha nova depois do layout (antes dele a linha ainda não tem tamanho).
            // Se o relato foi limpo nesse meio-tempo (partida nova), a linha já saiu: não rola.
            relato.schedule.Execute(() =>
            {
                if (linha.hierarchy.parent == relato.contentContainer) relato.ScrollTo(linha);
            });

            placarMostrado.Reveal(entrada);
            AtualizarPlacar();
            campo.SetBall(entrada.Zone, entrada.Minute);
        }

        void AtualizarPlacar()
        {
            placar.text = ScreenTexts.Scoreboard(mp.HomeName, placarMostrado.Home, placarMostrado.Away, mp.AwayName);
            minuto.text = ScreenTexts.MatchMinute(placarMostrado.Minute);
        }

        void TrocarVelocidade()
        {
            rapido = !rapido;
            botaoRapido.text = ScreenTexts.SpeedButton(rapido);
            if (relogio != null) LigarRelogio(); // o novo ritmo vale já para a próxima linha
        }

        // ---------- Paradas ----------

        void ChegouNaParada()
        {
            pular.SetEnabled(false);
            if (mp.AwaitingUser) AbrirPainel();
            else if (mp.IsFinished) UiKit.SetShown(verPosJogo, true);
        }

        void AbrirPainel()
        {
            UiKit.SetShown(painelDecisao, true);
            tituloDecisao.text = ScreenTexts.DecisionTitle(mp.Sim.PendingDecision.Kind);
            resultadoOrdem.text = "";
            FecharTroca();
            DesenharOpcoes();
        }

        // Um botão por ordem; a desligada mostra o motivo embaixo, em texto pequeno.
        void DesenharOpcoes()
        {
            pa.text = ScreenTexts.ActionPointsLeft(mp.Sim.ActionPoints(mp.UserSide));
            ordens.Clear();
            foreach (var opcao in mp.Options())
            {
                var o = opcao;
                var botao = new Button { name = "ordem-" + o.OrderId, text = ScreenTexts.OrderButton(o) };
                botao.AddToClassList("botao");
                botao.AddToClassList("botao--ordem");
                botao.SetEnabled(o.Enabled);
                UiKit.OnClick(botao, () =>
                {
                    if (o.NeedsSubstitution) AbrirTroca(o.OrderId);
                    else DarOrdem(o.OrderId, null);
                });
                ordens.Add(botao);
                if (!o.Enabled) ordens.Add(UiKit.NewLabel(o.DisabledReason, "motivo", "motivo--pequeno"));
            }
        }

        // Dá a ordem pelo Act (erro inesperado vira aviso). A linha da ordem entra no relato na hora.
        void DarOrdem(string ordemId, OrderArgs args)
        {
            string erro = null;
            bool rodou = false;
            app.Act(() =>
            {
                erro = mp.Order(ordemId, args);
                rodou = true;
            });
            if (!rodou) return;

            foreach (var e in mp.Drain()) Mostrar(e);
            resultadoOrdem.text = ScreenTexts.OrderFeedback(erro);
            resultadoOrdem.RemoveFromClassList("acento-estrategia");
            resultadoOrdem.RemoveFromClassList("acento-tensao");
            resultadoOrdem.AddToClassList(ScreenTexts.OrderFeedbackClass(erro));
            DesenharOpcoes();
        }

        // "Continuar": fecha a pausa e calcula o trecho até a próxima.
        void Continuar()
        {
            if (mp == null) return;
            MatchStep passo = null;
            app.Act(() =>
            {
                mp.Continue();
                passo = Proximo();
            });
            if (passo == null)
            {
                // O Continue pode ter fechado a decisão no Core antes do erro: o painel já não vale.
                // Em vez de deixar a tela fora de sincronia, volta ao hub com a semana de antes.
                Desistir();
                return;
            }
            UiKit.SetShown(painelDecisao, false);
            Receber(passo);
        }

        // ---------- Substituição ----------

        void AbrirTroca(string ordemId)
        {
            ordemTroca = ordemId;
            sai = null;
            entra = null;
            UiKit.SetShown(ordens, false);
            UiKit.SetShown(painelTroca, true);
            DesenharTroca();
        }

        public bool SubPanelOpen => ordemTroca != null;

        // Esc com a troca aberta: cancela a troca (nada é gasto).
        public void CloseSubPanel() => FecharTroca();

        void FecharTroca()
        {
            ordemTroca = null;
            UiKit.SetShown(painelTroca, false);
            UiKit.SetShown(ordens, true);
        }

        void DesenharTroca()
        {
            DesenharLista(listaSai, "sai-", mp.SubstitutionOutCandidates(), sai, id => sai = id);
            DesenharLista(listaEntra, "entra-", mp.SubstitutionInCandidates(), entra, id => entra = id);
            confirmarTroca.SetEnabled(mp.CanConfirmSubstitution(sai, entra));
        }

        void DesenharLista(ScrollView lista, string prefixo, IReadOnlyList<string> ids, string escolhido, System.Action<string> escolher)
        {
            lista.Clear();
            var time = mp.Sim.TeamOf(mp.UserSide);
            foreach (var id in ids)
            {
                string pid = id;
                var botao = new Button { name = prefixo + pid, text = ScreenTexts.SubstitutionRow(time.Find(pid)) };
                botao.AddToClassList("linha-jogador");
                if (pid == escolhido) botao.AddToClassList("linha-jogador--atual");
                UiKit.OnClick(botao, () =>
                {
                    escolher(pid);
                    DesenharTroca();
                });
                lista.Add(botao);
            }
        }

        void ConfirmarTroca()
        {
            string ordemId = ordemTroca;
            var args = new OrderArgs { PlayerOutId = sai, PlayerInId = entra };
            FecharTroca();
            DarOrdem(ordemId, args);
        }

        // ---------- Fim ----------

        // Fecha a rodada (salva, porque a fase volta a Semana) e abre o pós-jogo.
        void VerPosJogo()
        {
            if (mp == null) return; // a rodada já foi fechada
            PostMatchReport relatorio = null;
            // A posição de antes da rodada: depois do Finish a tabela já mudou.
            int posicaoAntes = PostMatchViewModel.UserPosition(app.Session);
            app.Act(() => relatorio = mp.Finish());
            if (relatorio == null)
            {
                // O erro já virou aviso. A rodada pode ter ficado pela metade: volta à semana de antes.
                Desistir();
                return;
            }

            Esquecer();
            UiKit.SetShown(verPosJogo, false);
            app.Show(ScreenId.PosJogo, PostMatchArg.Create(app.Session, relatorio, posicaoAntes));
            // Se o pós-jogo não abriu (o GameApp avisa e fica aqui), a rodada já foi fechada:
            // segue para a tela certa da temporada (hub ou fim da temporada), nunca presa na partida.
            if (app.Current == ScreenId.Partida) app.Continue();
        }
    }
}
