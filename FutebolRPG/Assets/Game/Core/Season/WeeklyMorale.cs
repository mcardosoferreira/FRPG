using System;

namespace Game.Core
{
    // Moral da semana: anda até MoraleWeeklyRecovery pontos em direção a MoraleBaseline, sem passar dela.
    // Assim o time que perde não afunda para sempre e o que ganha não fica no teto (0 = desliga).
    // GameSession roda isto uma vez por semana, para todos os times, no começo do pós-jogo
    // (antes da moral do resultado). Por isso a moral do resultado e a dos eventos da semana
    // chegam inteiras ao jogo seguinte.
    public static class WeeklyMorale
    {
        public static void Recover(Team team, Tuning t)
        {
            foreach (var p in team.Squad) Recover(p, t);
        }

        public static void Recover(Player p, Tuning t)
        {
            int gap = t.MoraleBaseline - p.Morale;
            int step = Math.Min(Math.Abs(gap), t.MoraleWeeklyRecovery);
            p.AddMorale(Math.Sign(gap) * step);
        }
    }
}
