using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public static class EventResolver
    {
        // Aplica os efeitos da escolha. Moral e atributos passam pelos métodos que limitam a faixa;
        // XP passa por AwardXp (com o bônus de "Aprendiz rápido"). Devolve as subidas de nível que o XP deu.
        public static List<LevelUp> Apply(SeasonState s, ActiveEvent e, int choiceIndex, GameData data,
                                          ProgressionService prog, IRandom rng)
        {
            var def = data.Events.FirstOrDefault(d => d.Id == e.EventId)
                      ?? throw new ArgumentException($"Evento desconhecido: {e.EventId}", nameof(e));
            if (choiceIndex < 0 || choiceIndex >= def.Choices.Count)
                throw new ArgumentOutOfRangeException(nameof(choiceIndex), choiceIndex, "Escolha inexistente");
            var user = s.UserTeam;

            // Primeiro resolve e valida todos os alvos; só depois muda o estado (nada fica pela metade).
            var plan = new List<(EventEffect fx, List<Player> targets)>();
            foreach (var fx in def.Choices[choiceIndex].Effects)
            {
                if (fx.Target == EffectTarget.Coach)
                {
                    if (fx.Stat != EffectStat.SkillPoints)
                        throw new InvalidOperationException($"Evento '{def.Id}': o técnico só recebe SkillPoints");
                    plan.Add((fx, null));
                    continue;
                }
                if (fx.Stat == EffectStat.Attribute && fx.Attribute == null)
                    throw new InvalidOperationException($"Evento '{def.Id}': efeito de atributo sem Attribute");
                if (fx.Stat == EffectStat.SkillPoints)
                    throw new InvalidOperationException($"Evento '{def.Id}': {fx.Stat} não vale para jogadores");
                plan.Add((fx, Targets(fx, e, user, def)));
            }

            var ups = new List<LevelUp>();
            foreach (var (fx, targets) in plan)
            {
                if (targets == null)
                {
                    s.Coach.SkillPoints = Math.Max(0, s.Coach.SkillPoints + fx.Amount);
                    continue;
                }
                foreach (var p in targets)
                    switch (fx.Stat)
                    {
                        case EffectStat.Morale: p.AddMorale(fx.Amount); break;
                        case EffectStat.Attribute:
                            if (fx.Attribute == null)
                                throw new InvalidOperationException($"Evento '{def.Id}': efeito de atributo sem Attribute");
                            p.AddAttr(fx.Attribute.Value, fx.Amount);
                            break;
                        case EffectStat.Xp: ups.AddRange(prog.AwardXp(p, fx.Amount, rng)); break;
                        default:
                            throw new InvalidOperationException($"Evento '{def.Id}': {fx.Stat} não vale para jogadores");
                    }
            }
            return ups;
        }

        static List<Player> Targets(EventEffect fx, ActiveEvent e, Team user, EventDef def)
        {
            if (fx.Target == EffectTarget.Team) return user.Squad.ToList();
            var subject = user.Find(e.SubjectPlayerId);
            if (subject == null)
                throw new InvalidOperationException($"Evento '{def.Id}' precisa de um jogador-alvo válido");
            return new List<Player> { subject };
        }
    }
}
