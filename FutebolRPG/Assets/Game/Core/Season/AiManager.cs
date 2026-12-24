using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Times do computador: evoluem de forma simplificada (spec 5.6).
    // Treinam no automático, escolhem traços por uma regra simples e escalam os melhores descansados.
    // Não recebem eventos e o técnico deles não tem árvore de habilidades.
    public static class AiManager
    {
        // Prepara a semana de um time do computador: treino, traços pendentes e escalação.
        // chooser: quem escolhe os traços (null = regra padrão da IA, pelo encaixe na posição).
        public static void PrepareWeek(Team t, GameData data, ProgressionService prog, IRandom rng,
                                       ITraitChooser chooser = null)
        {
            // Técnico do computador sem habilidades: as vagas são as do tuning.
            int slots = CoachService.TrainingSlotsFor(null, data);
            Training.Apply(t, AutoTrainingPlan(t, slots), slots, data, prog, rng);
            AutoPickTraits(t, data, rng, chooser);
            var (formationId, ids) = ChooseLineup(t, data);
            t.FormationId = formationId;
            t.LineupIds = ids;
            t.BenchIds = ChooseBench(t, ids, data.Tuning);
        }

        // Treino automático: as vagas vão para os de menor nível com maior potencial
        // (só quem ainda pode subir). Cada um treina o atributo principal mais fraco da posição.
        // maxFatigue: quem está acima disso fica de fora, mesmo que sobre vaga (padrão: ninguém fica).
        public static TrainingPlan AutoTrainingPlan(Team t, int slots, int maxFatigue = Player.MaxMeter)
        {
            var plan = new TrainingPlan();
            var chosen = t.Squad
                .Where(p => p.Level < p.PotentialLevel && p.Fatigue <= maxFatigue)
                .OrderBy(p => p.Level)
                .ThenByDescending(p => p.PotentialLevel)
                .ThenBy(p => p.Id, StringComparer.Ordinal)
                .Take(slots);
            foreach (var p in chosen)
                plan.Assignments[p.Id] = AutoFocus(p);
            return plan;
        }

        // Treino automático do time do usuário, onde treinar cansa: poupa quem passaria do limite
        // em que a escalação automática deixa o jogador fora (AiLineupMaxFatigue).
        public static TrainingPlan UserAutoTrainingPlan(Team t, int slots, Tuning tuning)
            => AutoTrainingPlan(t, slots, tuning.AiLineupMaxFatigue - tuning.FatigueGainTrained);

        // Foco automático: o atributo principal mais fraco da posição.
        public static Attr AutoFocus(Player p) => LeagueGenerator.KeyAttrs(p.Position).OrderBy(p.GetAttr).First();

        // Escalação automática: testa cada formação (em ordem de id) e fica com a de maior força.
        // Quem está com fadiga acima de AiLineupMaxFatigue fica de fora, a não ser que falte gente.
        public static (string formationId, List<string> ids) ChooseLineup(Team t, GameData data)
        {
            string bestId = null;
            List<string> bestIds = null;
            int bestScore = int.MinValue;
            foreach (var f in data.Formations.Values.OrderBy(f => f.Id, StringComparer.Ordinal))
            {
                var ids = PickRested(t, f, data.Tuning);
                int score = Strength(t, f, ids);
                if (score > bestScore) { bestScore = score; bestId = f.Id; bestIds = ids; }
            }
            if (bestId == null) throw new InvalidOperationException("Nenhuma formação em formations.json.");
            return (bestId, bestIds);
        }

        // Banco automático: primeiro um reserva de cada posição, depois os melhores que sobrarem na linha
        // (goleiro extra só se faltar gente). Descansados na frente dos cansados.
        public static List<string> ChooseBench(Team t, ICollection<string> lineup, Tuning tuning)
        {
            var left = t.Squad.Where(p => !lineup.Contains(p.Id))
                .OrderBy(p => p.Fatigue <= tuning.AiLineupMaxFatigue ? 0 : 1)
                .ThenByDescending(AutoLineup.PositionScore)
                .ThenBy(p => p.Id, StringComparer.Ordinal).ToList();
            var first = left.GroupBy(p => p.Position).OrderBy(g => (int)g.Key).Select(g => g.First()).ToList();
            var rest = left.Except(first).OrderBy(p => p.Position == Position.GOL ? 1 : 0); // OrderBy mantém a ordem acima
            return first.Concat(rest).Take(tuning.BenchSize).Select(p => p.Id).ToList();
        }

        // 1ª passada: só descansados (melhor da posição; na linha, se faltar, o melhor descansado de linha).
        // 2ª passada: as vagas que sobraram vão para os menos cansados dos outros (mesma posição primeiro).
        // Goleiro só vai para o gol e jogador de linha só vai para a linha, enquanto houver opção.
        internal static List<string> PickRested(Team t, FormationDef f, Tuning tuning)
        {
            int maxFatigue = tuning.AiLineupMaxFatigue;
            var slots = new string[f.Slots.Length];
            var used = new HashSet<string>();
            bool Free(Player p) => !used.Contains(p.Id);
            bool Fits(Player p, Position slot) => (p.Position == Position.GOL) == (slot == Position.GOL);

            for (int i = 0; i < slots.Length; i++)
            {
                var slot = f.Slots[i];
                var rested = t.Squad.Where(p => Free(p) && p.Fatigue <= maxFatigue).ToList();
                var best = BestByScore(rested.Where(p => p.Position == slot), slot, tuning)
                           ?? (slot != Position.GOL ? BestByScore(rested.Where(p => Fits(p, slot)), slot, tuning) : null);
                if (best != null) { slots[i] = best.Id; used.Add(best.Id); }
            }
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null) continue;
                var slot = f.Slots[i];
                var others = t.Squad.Where(Free).ToList();
                var pool = others.Where(p => Fits(p, slot)).ToList();
                if (pool.Count == 0) pool = others; // elenco sem opção certa: qualquer um
                var filler = pool
                    .OrderBy(p => p.Position == slot ? 0 : 1)
                    .ThenBy(p => p.Fatigue)
                    .ThenByDescending(AutoLineup.PositionScore)
                    .ThenBy(p => p.Id, StringComparer.Ordinal)
                    .FirstOrDefault();
                if (filler != null) { slots[i] = filler.Id; used.Add(filler.Id); }
            }
            return slots.Where(id => id != null).ToList();
        }

        // O melhor para a vaga, já contando o que perde quem não é da posição.
        static Player BestByScore(IEnumerable<Player> candidates, Position slot, Tuning tuning)
            => candidates.OrderByDescending(p => AutoLineup.PositionScore(p) * (1 - PositionRules.Penalty(p.Position, slot, tuning))).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();

        // Força da escalação: soma dos atributos principais de quem joga na própria posição.
        static int Strength(Team t, FormationDef f, List<string> ids)
        {
            int score = 0;
            for (int i = 0; i < ids.Count && i < f.Slots.Length; i++)
            {
                var p = t.Find(ids[i]);
                if (p.Position == f.Slots[i]) score += AutoLineup.PositionScore(p);
            }
            return score;
        }

        // Escolhe um traço de cada oferta pendente: o de melhor encaixe na posição, com um pouco de ruído.
        // Ofertas sem nenhuma opção ainda válida (o jogador já tem, ou um traço dele exclui) são descartadas.
        // Com um chooser (ex.: a simulação de balanceamento), é ele quem escolhe, sem ruído.
        public static void AutoPickTraits(Team t, GameData data, IRandom rng, ITraitChooser chooser = null)
        {
            foreach (var p in t.Squad)
            {
                while (p.PendingTraitOffers.Count > 0)
                {
                    var eligible = TraitOffers.Eligible(p, data);
                    var options = p.PendingTraitOffers[0].Where(eligible.Contains).ToList();
                    if (options.Count == 0) { p.PendingTraitOffers.RemoveAt(0); continue; }
                    if (chooser != null) { TraitOffers.Choose(p, 0, chooser.Choose(p, options)); continue; }

                    string best = null;
                    double bestScore = double.MinValue;
                    foreach (var id in options) // ordem da oferta (lista): o sorteio é reproduzível
                    {
                        double score = PositionFit(data.Traits[id]) + rng.NextDouble() * data.Tuning.AutoPickNoise;
                        if (score > bestScore) { bestScore = score; best = id; }
                    }
                    TraitOffers.Choose(p, 0, best);
                }
            }
        }

        // Encaixe na posição: traço feito para poucas posições é mais especializado (1 posição = 1,0; 2 = 0,5 ...).
        static double PositionFit(TraitDef trait) => 1.0 / trait.Positions.Length;
    }
}
