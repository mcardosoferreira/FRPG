using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game.Core
{
    // Resultado da simulação de balanceamento: uma média por meta de balance-targets.json.
    public class BalanceReport
    {
        // Níveis ganhos por temporada, em média, pelos jovens da base do usuário.
        public float YouthLevelUps;
        // Níveis ganhos por temporada, em média, pelos veteranos que jogaram bastante (todos os times).
        public float VeteranLevelUps;
        // Gols por partida, em média, em todas as partidas das temporadas.
        public float GoalsPerMatch;
        // Quanto usar bem os PA aumenta a taxa de vitória, em pontos percentuais (times espelhados).
        public float PaWinRateGainPoints;
        // Fração das temporadas em que o time mais forte no início foi campeão.
        public float StrongestTeamTitleRate;
        // Por traço: vezes escolhido / total de escolhas de traço na simulação (todos os times).
        // É esta parcela que a meta MaxTraitPickRateWhenOffered confere ("parcela máxima de todas as escolhas").
        public Dictionary<string, float> TraitPickShare = new Dictionary<string, float>();

        // Detalhes para o relatório em texto (não entram nas metas).
        public int Seasons;
        public int MatchesSimulated;
        // Por traço: vezes escolhido / vezes oferecido. Só informação: com ofertas de 3 opções,
        // a média dessa taxa é pelo menos 1/3, então ela não serve como meta.
        public Dictionary<string, float> TraitPickRateWhenOffered = new Dictionary<string, float>();
        public Dictionary<string, int> TraitTimesOffered = new Dictionary<string, int>();
        public Dictionary<string, int> TraitTimesChosen = new Dictionary<string, int>();
        public Dictionary<string, float> TraitImpact = new Dictionary<string, float>();

        // Uma linha legível por meta fora da faixa. Lista vazia = tudo dentro das metas.
        public List<string> Failures(BalanceTargets t)
        {
            var list = new List<string>();
            Check(list, "YouthLevelUps", YouthLevelUps, t.YouthLevelUps);
            Check(list, "VeteranLevelUps", VeteranLevelUps, t.VeteranLevelUps);
            Check(list, "GoalsPerMatch", GoalsPerMatch, t.GoalsPerMatch);
            Check(list, "PaWinRateGainPoints", PaWinRateGainPoints, t.PaWinRateGainPoints);
            Check(list, "StrongestTeamTitleRate", StrongestTeamTitleRate, t.StrongestTeamTitleRate);
            // Só o traço mais escolhido importa: se ele está dentro do limite, todos estão.
            var top = TraitPickShare.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal)
                                    .FirstOrDefault();
            if (top.Key != null && top.Value > t.MaxTraitPickRateWhenOffered)
                list.Add($"TraitPickShare[{top.Key}] {F(top.Value)} acima de {F(t.MaxTraitPickRateWhenOffered)} " +
                         "(parcela máxima de todas as escolhas de traço)");
            return list;
        }

        static void Check(List<string> list, string name, float value, Range r)
        {
            if (r == null) { list.Add(name + ": meta ausente em balance-targets.json"); return; }
            if (!r.Contains(value)) list.Add($"{name} {F(value)} fora de [{F(r.Min)}, {F(r.Max)}]");
        }

        // Número com até 2 casas, sempre com ponto (o relatório não muda com o idioma do Windows).
        internal static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    }

    // Escolhe, em cada oferta, o traço de maior impacto estimado e conta ofertas e escolhas.
    // Empate de impacto: o menor id (ordem fixa).
    public class ImpactChooser : ITraitChooser
    {
        readonly Dictionary<string, float> _impact;
        public Dictionary<string, int> TimesOffered { get; } = new Dictionary<string, int>();
        public Dictionary<string, int> TimesChosen { get; } = new Dictionary<string, int>();

        public ImpactChooser(Dictionary<string, float> impact) { _impact = impact; }

        public string Choose(Player p, IReadOnlyList<string> options)
        {
            string best = null;
            float bestImpact = float.MinValue;
            foreach (var id in options.OrderBy(id => id, StringComparer.Ordinal))
            {
                Add(TimesOffered, id);
                float impact = _impact.TryGetValue(id, out var v) ? v : 0f;
                if (impact > bestImpact) { bestImpact = impact; best = id; }
            }
            if (best != null) Add(TimesChosen, best);
            return best;
        }

        static void Add(Dictionary<string, int> d, string id) => d[id] = (d.TryGetValue(id, out var n) ? n : 0) + 1;
    }
}
