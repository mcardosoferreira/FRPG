using System;
using System.Collections.Generic;

namespace Game.Core
{
    public class TrainingPlan
    {
        // id do jogador -> atributo que ele vai treinar na semana.
        public Dictionary<string, Attr> Assignments = new Dictionary<string, Attr>();
    }

    // Treino semanal: quem treina ganha XP e foco; todos recuperam fadiga (treinar recupera menos que descansar)
    // e a moral volta um pouco em direção à base. É a recuperação semanal, igual para o usuário e a IA.
    public static class Training
    {
        public static List<LevelUp> Apply(Team team, TrainingPlan plan, int slots, GameData data,
                                          ProgressionService prog, IRandom rng)
        {
            var assignments = plan?.Assignments ?? new Dictionary<string, Attr>();
            // Valida tudo antes de mexer em qualquer jogador.
            if (assignments.Count > slots)
                throw new ArgumentException("Mais jogadores no treino (" + assignments.Count + ") que vagas (" + slots + ")");
            foreach (var id in assignments.Keys)
                if (team.Find(id) == null) throw new ArgumentException("Jogador fora do elenco: " + id);

            var t = data.Tuning;
            var ups = new List<LevelUp>();
            // Percorre o elenco na ordem da lista (não o Dictionary) para o sorteio ser reproduzível.
            foreach (var p in team.Squad)
            {
                RecoverMorale(p, t);
                if (assignments.TryGetValue(p.Id, out var focus))
                {
                    p.TrainingFocus = focus;
                    p.AddFatigue(-t.FatigueRecoveryTrained);
                    int xp = (int)Math.Round(t.XpTrainingSession * (p.IsYouth ? t.YouthXpMultiplier : 1f), MidpointRounding.AwayFromZero);
                    ups.AddRange(prog.AwardXp(p, xp, rng));
                }
                else
                {
                    p.AddFatigue(-t.FatigueRecoveryRest);
                }
            }
            return ups;
        }

        // Moral da semana: anda até MoraleWeeklyRecovery pontos em direção a MoraleBaseline, sem passar dela.
        // Assim o time que perde não afunda para sempre e o que ganha não fica no teto (0 = desliga).
        public static void RecoverMorale(Player p, Tuning t)
        {
            int gap = t.MoraleBaseline - p.Morale;
            int step = Math.Min(Math.Abs(gap), t.MoraleWeeklyRecovery);
            p.AddMorale(Math.Sign(gap) * step);
        }
    }
}
