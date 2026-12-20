using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public static class EventResolver
    {
        // Aplica os efeitos da escolha. Moral e atributos passam pelos métodos que limitam a faixa;
        // XP passa por AwardXp (com o bônus de "Aprendiz rápido").
        public static void Apply(SeasonState s, ActiveEvent e, int choiceIndex, GameData data,
                                 ProgressionService prog, IRandom rng)
        {
            var def = data.Events.FirstOrDefault(d => d.Id == e.EventId)
                      ?? throw new ArgumentException($"Evento desconhecido: {e.EventId}", nameof(e));
            if (choiceIndex < 0 || choiceIndex >= def.Choices.Count)
                throw new ArgumentOutOfRangeException(nameof(choiceIndex), choiceIndex, "Escolha inexistente");
            var user = s.UserTeam;

            foreach (var fx in def.Choices[choiceIndex].Effects)
            {
                if (fx.Target == EffectTarget.Coach)
                {
                    if (fx.Stat != EffectStat.SkillPoints)
                        throw new InvalidOperationException($"Evento '{def.Id}': o técnico só recebe SkillPoints");
                    s.Coach.SkillPoints = Math.Max(0, s.Coach.SkillPoints + fx.Amount);
                    continue;
                }
                foreach (var p in Targets(fx, e, user, def))
                    switch (fx.Stat)
                    {
                        case EffectStat.Morale: p.AddMorale(fx.Amount); break;
                        case EffectStat.Attribute:
                            if (fx.Attribute == null)
                                throw new InvalidOperationException($"Evento '{def.Id}': efeito de atributo sem Attribute");
                            p.AddAttr(fx.Attribute.Value, fx.Amount);
                            break;
                        case EffectStat.Xp: prog.AwardXp(p, fx.Amount, rng); break;
                        default:
                            throw new InvalidOperationException($"Evento '{def.Id}': {fx.Stat} não vale para jogadores");
                    }
            }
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
