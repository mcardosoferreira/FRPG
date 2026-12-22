using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Um evento pendente da semana. As consequências NÃO aparecem antes da escolha
    // (para manter a tensão); depois dela, OutcomeOf/DescribeOutcome montam o resumo.
    public class EventViewModel
    {
        public string Title, Text;
        // Nome do jogador do evento (null se o evento não envolve um jogador).
        public string SubjectName;
        public List<string> Choices = new List<string>();

        EventDef def;
        GameData data;

        // null se não existe evento pendente nesse índice (a tela mostra "nenhum evento").
        public static EventViewModel From(GameSession g, int pendingIndex)
        {
            var pending = g.State.PendingEvents;
            if (pendingIndex < 0 || pendingIndex >= pending.Count) return null;
            var active = pending[pendingIndex];
            var def = g.Data.Events.FirstOrDefault(e => e.Id == active.EventId);
            if (def == null) return null;
            return new EventViewModel
            {
                Title = def.Title,
                Text = def.Text,
                SubjectName = active.SubjectPlayerId == null ? null : g.UserTeam.Find(active.SubjectPlayerId)?.Name,
                Choices = def.Choices.Select(c => c.Text).ToList(),
                def = def,
                data = g.Data,
            };
        }

        // O resumo da escolha, já com o nome do jogador do evento.
        // Chamar ANTES de resolver: depois o evento sai da lista de pendentes.
        public List<string> OutcomeOf(int choice) => DescribeOutcome(def, choice, data, SubjectName);

        // Uma linha por efeito, ex.: "Moral do elenco +4". subjectName null => "do jogador".
        public static List<string> DescribeOutcome(EventDef e, int choice, GameData data, string subjectName = null)
        {
            var lines = new List<string>();
            if (e == null || choice < 0 || choice >= e.Choices.Count) return lines;
            foreach (var fx in e.Choices[choice].Effects)
                lines.Add(Describe(fx, subjectName));
            return lines;
        }

        static string Describe(EventEffect fx, string subjectName)
        {
            string amount = Signed(fx.Amount);
            if (fx.Target == EffectTarget.Coach) return "Pontos de habilidade " + amount;

            // "do elenco" para o time todo; "de Fulano" (ou "do jogador") para o jogador do evento.
            string of = fx.Target == EffectTarget.Team ? "do elenco"
                : subjectName != null ? "de " + subjectName : "do jogador";
            switch (fx.Stat)
            {
                case EffectStat.Morale: return "Moral " + of + " " + amount;
                case EffectStat.Xp: return "XP " + of + " " + amount;
                case EffectStat.Attribute:
                    string attr = fx.Attribute.HasValue ? Texts.Attr(fx.Attribute.Value) : "Atributo";
                    return attr + " " + of + " " + amount;
                default: return fx.Stat + " " + of + " " + amount;
            }
        }

        // "+4" ou "−3" (sinal de menos de verdade, U+2212, mais legível que o hífen).
        static string Signed(int n) => n < 0 ? "−" + (-n) : "+" + n;
    }
}
