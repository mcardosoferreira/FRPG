using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Quem toma as decisões de um lado nos momentos de decisão.
    public interface IMatchController
    {
        void Decide(MatchSimulation sim, Side side);
    }

    // Não dá nenhuma ordem.
    public class PassiveController : IMatchController
    {
        public void Decide(MatchSimulation sim, Side side) { }
    }

    // Técnico do computador: gasta PA conforme placar, fadiga e momento.
    public class SmartController : IMatchController
    {
        readonly GameData _data;
        readonly IRandom _rng;

        public SmartController(GameData data, IRandom rng)
        {
            _data = data; _rng = rng;
        }

        public void Decide(MatchSimulation sim, Side side)
        {
            var decision = sim.PendingDecision;
            if (decision == null) return;
            var other = side == Side.Home ? Side.Away : Side.Home;
            int diff = sim.Goals(side) - sim.Goals(other);
            var t = _data.Tuning;

            switch (decision.Kind)
            {
                case DecisionKind.Inicio:
                    // Guarda PA para depois; só levanta um time desanimado.
                    if (AvgMorale(sim, side) < t.AiSpeechMoraleThreshold) Try(sim, side, OrderType.Discurso);
                    break;
                case DecisionKind.AposSofrerGol:
                    Try(sim, side, OrderType.Discurso);
                    break;
                case DecisionKind.Intervalo:
                case DecisionKind.RetaFinal:
                    if (diff < 0)
                        // Perdendo: vai para cima (sorteia entre as duas ordens ofensivas).
                        Try(sim, side, _rng.Next(0, 2) == 0 ? OrderType.AtacarPelosLados : OrderType.Pressionar);
                    else if (diff > 0 && decision.Kind == DecisionKind.RetaFinal)
                        Try(sim, side, OrderType.Recuar); // ganhando no fim: segura o resultado
                    SubstituteTired(sim, side);
                    break;
            }
        }

        // Troca os mais cansados (acima do limite da IA) por reservas descansados da posição em que atuam.
        // O goleiro não é trocado por cansaço.
        void SubstituteTired(MatchSimulation sim, Side side)
        {
            var team = sim.TeamOf(side);
            var order = FindOrder(OrderType.Substituicao);
            if (order == null) return;
            // Empate de fadiga: troca primeiro quem está mais à frente na escalação (ataque antes da defesa).
            var field = sim.OnField(side).ToList();
            var tired = field.Select(team.Find)
                .Where(p => sim.RoleOf(side, p.Id) != Position.GOL && p.Fatigue >= _data.Tuning.AiSubFatigueThreshold)
                .OrderByDescending(p => p.Fatigue).ThenByDescending(p => field.IndexOf(p.Id)).ToList();
            foreach (var p in tired)
            {
                var sub = team.Squad.Where(b => b.Position == sim.RoleOf(side, p.Id) && sim.CanEnter(side, b.Id))
                    .OrderBy(b => b.Fatigue).ThenByDescending(AutoLineup.PositionScore).FirstOrDefault();
                if (sub == null) continue;
                var result = sim.ApplyOrder(side, order.Id, new OrderArgs { PlayerOutId = p.Id, PlayerInId = sub.Id });
                if (result != OrderResult.Ok) break; // sem PA ou sem trocas
            }
        }

        bool Try(MatchSimulation sim, Side side, OrderType type)
        {
            var order = FindOrder(type);
            return order != null && sim.ApplyOrder(side, order.Id) == OrderResult.Ok;
        }

        OrderDef FindOrder(OrderType type) => _data.Orders.Values.FirstOrDefault(o => o.Type == type);

        static double AvgMorale(MatchSimulation sim, Side side)
        {
            var team = sim.TeamOf(side);
            return sim.OnField(side).Average(id => team.Find(id).Morale);
        }
    }

    // Escalação automática: para cada vaga da formação, o melhor jogador disponível daquela posição.
    public static class AutoLineup
    {
        // Também monta o banco com quem sobrou (AiManager.ChooseBench).
        public static void Apply(Team team, FormationDef formation, Tuning tuning)
        {
            team.FormationId = formation.Id;
            team.LineupIds = Pick(team, formation);
            team.BenchIds = AiManager.ChooseBench(team, team.LineupIds, tuning);
        }

        public static List<string> Pick(Team team, FormationDef formation)
        {
            var used = new HashSet<string>();
            var lineup = new List<string>();
            foreach (var slot in formation.Slots)
            {
                var best = Best(team.Squad.Where(p => !used.Contains(p.Id) && p.Position == slot))
                    // Sem ninguém da posição: o melhor que sobrou (goleiro só vai para o gol).
                    ?? Best(team.Squad.Where(p => !used.Contains(p.Id) && (p.Position == Position.GOL) == (slot == Position.GOL)))
                    ?? Best(team.Squad.Where(p => !used.Contains(p.Id)));
                if (best == null) break;
                used.Add(best.Id);
                lineup.Add(best.Id);
            }
            return lineup;
        }

        // Soma dos atributos principais da posição do jogador.
        public static int PositionScore(Player p) => LeagueGenerator.KeyAttrs(p.Position).Sum(p.GetAttr);

        static Player Best(IEnumerable<Player> candidates)
            => candidates.OrderByDescending(PositionScore).FirstOrDefault();
    }
}
