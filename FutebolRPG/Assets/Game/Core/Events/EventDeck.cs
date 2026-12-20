using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Um evento sorteado para a semana. SubjectPlayerId só existe quando a condição aponta um jogador.
    public class ActiveEvent
    {
        public string EventId;
        public string SubjectPlayerId;
    }

    public static class EventDeck
    {
        // Condições que escolhem um jogador-alvo.
        public static bool HasSubject(ConditionType type)
            => type == ConditionType.YouthWithoutMinutes || type == ConditionType.PlayerMoraleBelow;

        // Sorteia entre EventsPerWeekMin e EventsPerWeekMax eventos distintos, válidos agora e fora do cooldown.
        public static List<ActiveEvent> Draw(SeasonState s, GameData data, IRandom rng)
        {
            var t = data.Tuning;
            var user = s.UserTeam;
            // Ordem fixa por id: o mesmo estado e a mesma semente dão sempre o mesmo sorteio.
            var pool = new List<(EventDef def, List<Player> subjects)>();
            foreach (var def in data.Events.OrderBy(e => e.Id, StringComparer.Ordinal))
            {
                if (s.EventLastRound.TryGetValue(def.Id, out var last) && s.CurrentRound - last < t.EventCooldownRounds)
                    continue;
                if (!IsValid(def.Condition, s, user, out var subjects)) continue;
                pool.Add((def, subjects));
            }

            var result = new List<ActiveEvent>();
            if (pool.Count == 0) return result;
            int wanted = Math.Min(rng.Next(t.EventsPerWeekMin, t.EventsPerWeekMax + 1), pool.Count);
            for (int i = 0; i < wanted; i++)
            {
                int idx = rng.Next(0, pool.Count);
                var (def, subjects) = pool[idx];
                pool.RemoveAt(idx);
                var ev = new ActiveEvent { EventId = def.Id };
                if (HasSubject(def.Condition.Type)) ev.SubjectPlayerId = subjects[rng.Next(0, subjects.Count)].Id;
                s.EventLastRound[def.Id] = s.CurrentRound;
                result.Add(ev);
            }
            return result;
        }

        // Diz se a condição vale; para condições com jogador, devolve os candidatos ordenados por id.
        static bool IsValid(EventCondition c, SeasonState s, Team user, out List<Player> subjects)
        {
            subjects = null;
            switch (c.Type)
            {
                case ConditionType.Always:
                    return true;
                case ConditionType.TeamMoraleBelow:
                    return user != null && user.Squad.Count > 0 && user.Squad.Average(p => p.Morale) < c.Value;
                case ConditionType.LosingStreakAtLeast:
                    return s.LosingStreak >= c.Value;
                case ConditionType.WinningStreakAtLeast:
                    return s.WinningStreak >= c.Value;
                case ConditionType.YouthWithoutMinutes:
                    // Value = rodadas já jogadas; o jovem segue sem nenhum minuto na temporada.
                    if (user == null || s.CurrentRound < c.Value) return false;
                    subjects = Sorted(user.Squad.Where(p => p.IsYouth && Minutes(s, p) == 0));
                    return subjects.Count > 0;
                case ConditionType.PlayerMoraleBelow:
                    if (user == null) return false;
                    subjects = Sorted(user.Squad.Where(p => p.Morale < c.Value));
                    return subjects.Count > 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(c), c.Type, "Condição de evento desconhecida");
            }
        }

        static int Minutes(SeasonState s, Player p) => s.MinutesThisSeason.TryGetValue(p.Id, out var m) ? m : 0;

        static List<Player> Sorted(IEnumerable<Player> players)
            => players.OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
    }
}
