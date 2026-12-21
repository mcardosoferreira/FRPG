using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // O que a tela recebe a cada Next: as linhas novas do relato e, se for o caso, a decisão do usuário.
    public class MatchStep
    {
        // Só as entradas novas desde o último Next (nem repete, nem pula).
        public List<MatchLogEntry> NewEntries = new List<MatchLogEntry>();
        // A decisão aberta para o usuário (null quando a tela não precisa parar para ele).
        public DecisionPoint Decision;
        public bool Finished;
    }

    // Um botão de ordem: ligado ou desligado, e o motivo em pt-BR quando desligado.
    public class OrderOption
    {
        public string OrderId;
        public string Name;
        public int Cost;
        public bool Enabled;
        public string DisabledReason; // null quando ligado
        public bool NeedsSubstitution; // a tela precisa pedir quem sai e quem entra
    }

    // Andamento da partida do usuário para a tela.
    // Roda os lances até o usuário precisar decidir; o técnico do computador decide sozinho.
    public class MatchPlayer
    {
        readonly GameSession _g;
        readonly IMatchController _ai;
        int _logShown;          // quantas entradas do relato a tela já recebeu
        bool _roundFinished;    // FinishRound já foi chamado

        public MatchSimulation Sim { get; }
        public Side UserSide { get; }
        public string HomeName => Sim.TeamOf(Side.Home).Name;
        public string AwayName => Sim.TeamOf(Side.Away).Name;

        // Há uma decisão aberta que inclui o lado do usuário: a tela espera ordens ou "Continuar".
        public bool AwaitingUser => Sim.PendingDecision != null && Sim.PendingDecision.Sides.Contains(UserSide);
        public bool IsFinished => Sim.IsFinished;

        public MatchPlayer(GameSession g)
        {
            _g = g ?? throw new ArgumentNullException(nameof(g));
            Sim = g.StartUserMatch();
            UserSide = g.UserSide;
            _ai = g.CreateAiController();
        }

        // ---------- Andamento ----------

        // Avança até o próximo ponto em que a tela precisa parar: uma decisão do usuário ou o fim do jogo.
        // Decisões só do computador são resolvidas aqui mesmo, sem parar.
        // Com a decisão do usuário ainda aberta, não avança e devolve um passo vazio.
        public MatchStep Next()
        {
            if (AwaitingUser)
                return new MatchStep { Decision = Sim.PendingDecision, Finished = Sim.IsFinished };

            while (!Sim.IsFinished)
            {
                int logBefore = Sim.Log.Count, minuteBefore = Sim.Minute;
                Sim.Advance();
                var decision = Sim.PendingDecision;
                if (decision == null)
                {
                    // Advance só volta sem decisão no fim do jogo. Se voltou sem decisão, sem fim,
                    // sem relato novo e no mesmo minuto, nada andou: repetir travaria o jogo para sempre.
                    // Melhor um erro claro (o GameApp mostra como aviso) do que um laço infinito.
                    if (!Sim.IsFinished && Sim.Log.Count == logBefore && Sim.Minute == minuteBefore)
                        throw new InvalidOperationException("A partida parou de avançar sem decisão nem fim de jogo.");
                    continue;
                }

                // O computador decide na hora, antes de o usuário ver a pausa.
                foreach (var side in decision.Sides)
                    if (side != UserSide) _ai.Decide(Sim, side);

                if (decision.Sides.Contains(UserSide)) break; // agora é a vez do usuário
                Sim.ContinueAfterDecision();                  // decisão só do computador: segue
            }

            var step = new MatchStep { Decision = AwaitingUser ? Sim.PendingDecision : null, Finished = Sim.IsFinished };
            step.NewEntries = Drain();
            return step;
        }

        // As entradas do relato que a tela ainda não recebeu (desde o último Next ou Drain).
        // Serve para mostrar na hora a linha de uma ordem dada na pausa, sem esperar o próximo Next.
        // Next e Drain dividem o mesmo marcador, então nenhuma entrada se perde nem se repete.
        public List<MatchLogEntry> Drain()
        {
            var entries = new List<MatchLogEntry>();
            for (int i = _logShown; i < Sim.Log.Count; i++) entries.Add(Sim.Log[i]);
            _logShown = Sim.Log.Count;
            return entries;
        }

        // "Continuar": fecha a decisão do usuário. Sempre funciona; fora de uma decisão não faz nada.
        public void Continue()
        {
            if (AwaitingUser) Sim.ContinueAfterDecision();
        }

        // ---------- Ordens ----------

        // Um botão por ordem do jogo, com o primeiro motivo que o desliga.
        // Tudo sai do estado da partida: nunca tenta a ordem para descobrir.
        public IReadOnlyList<OrderOption> Options()
        {
            var options = new List<OrderOption>();
            foreach (var order in _g.Data.Orders.Values)
            {
                string reason = DisabledReason(order);
                options.Add(new OrderOption
                {
                    OrderId = order.Id,
                    Name = order.Name,
                    Cost = order.PaCost,
                    Enabled = reason == null,
                    DisabledReason = reason,
                    NeedsSubstitution = order.Type == OrderType.Substituicao,
                });
            }
            return options;
        }

        string DisabledReason(OrderDef order)
        {
            if (!AwaitingUser) return Texts.Order(OrderResult.NoDecisionOpen);
            if (Sim.ActionPoints(UserSide) < order.PaCost) return Texts.Order(OrderResult.NotEnoughPoints);
            if (order.Type == OrderType.Substituicao)
            {
                if (Sim.SubstitutionsUsed(UserSide) >= _g.Data.Tuning.MaxSubstitutions) return ScreenTexts.OrderNoSubstitutionsLeft;
                if (SubstitutionInCandidates().Count == 0) return ScreenTexts.OrderBenchEmpty;
                return null;
            }
            if (order.Type == OrderType.Discurso) return null;
            // Ordem tática: repetir a que já está ativa não muda nada.
            if (Sim.ActiveTactic(UserSide) == order.Type) return ScreenTexts.OrderTacticActive;
            return null;
        }

        // Dá a ordem. null = deu certo; senão, a mensagem para o aviso (e os PA não mudam).
        public string Order(string orderId, OrderArgs args = null)
        {
            var option = Options().FirstOrDefault(o => o.OrderId == orderId);
            if (option != null && !option.Enabled) return option.DisabledReason;

            var result = Sim.ApplyOrder(UserSide, orderId, args);
            return result == OrderResult.Ok ? null : Texts.Order(result);
        }

        // Quem pode sair: quem está em campo agora (expulso e substituído já não estão).
        public IReadOnlyList<string> SubstitutionOutCandidates() => Sim.OnField(UserSide).ToList();

        // Quem pode entrar: reservas do elenco que ainda não jogaram nesta partida, na ordem do elenco.
        public IReadOnlyList<string> SubstitutionInCandidates()
            => Sim.TeamOf(UserSide).Squad.Where(p => Sim.CanEnter(UserSide, p.Id)).Select(p => p.Id).ToList();

        // "Confirmar troca" só liga com os dois escolhidos: quem sai está em campo e quem entra está no banco.
        public bool CanConfirmSubstitution(string outId, string inId)
            => outId != null && inId != null
               && SubstitutionOutCandidates().Contains(outId) && SubstitutionInCandidates().Contains(inId);

        // ---------- Fim ----------

        // Fecha a rodada (outros jogos, tabela, XP). Uma vez só por partida.
        public PostMatchReport Finish()
        {
            if (_roundFinished) throw new InvalidOperationException("A rodada desta partida já foi fechada.");
            var report = _g.FinishRound(Sim); // lança se a partida ainda não acabou
            _roundFinished = true;
            return report;
        }
    }
}
