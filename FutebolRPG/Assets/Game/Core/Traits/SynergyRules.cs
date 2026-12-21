using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Sinergias: bônus de dupla. Partnership vale com jogos juntos; TraitPair vale com dois traços em campo.
    public static class SynergyRules
    {
        // Em que etapa a sinergia age.
        enum Phase { Defense, Midfield, Attack }

        // Sinergias ativas do time com estes jogadores em campo (na ordem de synergies.json).
        public static List<SynergyDef> Active(Team team, IReadOnlyList<string> onField, GameData data)
        {
            var players = onField.Select(id => team.Find(id)).Where(p => p != null).ToList();
            return data.Synergies.Where(s => IsActive(s, team, players)).ToList();
        }

        static bool IsActive(SynergyDef s, Team team, List<Player> players)
        {
            if (s.Type == SynergyType.Partnership)
            {
                var group = players.Where(p => s.PositionGroup != null && s.PositionGroup.Contains(p.Position)).ToList();
                for (int i = 0; i < group.Count; i++)
                    for (int j = i + 1; j < group.Count; j++)
                        if (team.PartnershipGames.TryGetValue(Team.PartnershipKey(group[i].Id, group[j].Id), out int games)
                            && games >= s.MinGamesTogether)
                            return true;
                return false;
            }
            // TraitPair: um jogador com cada traço, e não o mesmo jogador.
            foreach (var a in players.Where(p => p.TraitIds.Contains(s.TraitA)))
                foreach (var b in players.Where(p => p.TraitIds.Contains(s.TraitB)))
                    if (a != b) return true;
            return false;
        }

        static Phase PhaseOf(SynergyDef s)
        {
            if (s.Type == SynergyType.TraitPair) return Phase.Attack;
            var g = s.PositionGroup ?? new Position[0];
            if (g.Contains(Position.ATA)) return Phase.Attack;
            if (g.Contains(Position.ZAG) || g.Contains(Position.LAT) || g.Contains(Position.GOL)) return Phase.Defense;
            return Phase.Midfield;
        }

        // Soma os bônus no contexto e registra cada sinergia uma vez por partida.
        internal static void Apply(LanceContext ctx, GameData data)
        {
            var attack = Active(ctx.Sim.State(ctx.AttackSide).Team, ctx.Sim.State(ctx.AttackSide).OnField, data);
            var defense = Active(ctx.Sim.State(ctx.DefendSide).Team, ctx.Sim.State(ctx.DefendSide).OnField, data);

            if (ctx.Stage == LanceStage.Construcao)
            {
                foreach (var s in attack) Announce(ctx, ctx.AttackSide, s);
                foreach (var s in defense) Announce(ctx, ctx.DefendSide, s);
                foreach (var s in attack.Where(s => PhaseOf(s) == Phase.Midfield)) ctx.BuildUpBonus += s.Value;
                foreach (var s in defense.Where(s => PhaseOf(s) == Phase.Defense)) ctx.BuildUpBonus -= s.Value;
            }
            else
            {
                foreach (var s in attack.Where(s => PhaseOf(s) == Phase.Attack)) ctx.GoalBonus += s.Value;
            }
        }

        static void Announce(LanceContext ctx, Side side, SynergyDef s)
            => ctx.Sim.LogSynergyOnce(side, s, $"{ctx.Minute}' 🤝 {ctx.Sim.TeamOf(side).Name}: sinergia \"{s.Name}\" entra em ação.");
    }
}
